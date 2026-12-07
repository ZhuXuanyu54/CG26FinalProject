using System;
using System.Collections.Generic;
using LightMaze.Optics;
using UnityEngine;

namespace LightMaze.Gameplay
{
    [DefaultExecutionOrder(100)]
    public sealed class RayPropagationSystem : MonoBehaviour
    {
        [SerializeField, Range(0, 32)] private int maxReflections = 8;
        [SerializeField, Min(1f)] private float maxPathLength = 50f;
        [SerializeField, Min(0f)] private float distanceAttenuation = 0.035f;
        [SerializeField, Min(0f)] private float minimumIntensity = 0.01f;

        private readonly List<OpticalElement2D> _elementSnapshot = new List<OpticalElement2D>(64);
        private readonly Dictionary<EntityId, LightReceiver> _receiversById =
            new Dictionary<EntityId, LightReceiver>();
        private readonly Dictionary<EntityId, HazardCore> _hazardsById =
            new Dictionary<EntityId, HazardCore>();

        public event Action TraceFrameCompleted;

        public float DistanceAttenuation => distanceAttenuation;
        public float MinimumIntensity => minimumIntensity;
        public bool AnyHazardTriggered { get; private set; }
        public float TotalReceivedIntensity { get; private set; }
        public int TotalReflections { get; private set; }
        public int TotalSplits { get; private set; }
        public int TotalRefractions { get; private set; }
        public int TotalInternalReflections { get; private set; }

        private void LateUpdate()
        {
            TraceNow();
        }

        public void Configure(
            int reflectionLimit,
            float pathLengthLimit,
            float attenuation,
            float intensityCutoff)
        {
            maxReflections = Mathf.Clamp(reflectionLimit, 0, 32);
            maxPathLength = Mathf.Max(1f, pathLengthLimit);
            distanceAttenuation = Mathf.Max(0f, attenuation);
            minimumIntensity = Mathf.Max(0f, intensityCutoff);
        }

        public void TraceNow()
        {
            BuildElementSnapshot();

            IReadOnlyList<LightReceiver> receivers = OpticalSceneRegistry.Receivers;
            for (int index = 0; index < receivers.Count; index++)
            {
                LightReceiver receiver = receivers[index];
                if (receiver != null && receiver.isActiveAndEnabled)
                {
                    receiver.BeginTraceFrame();
                }
            }

            IReadOnlyList<HazardCore> hazards = OpticalSceneRegistry.Hazards;
            for (int index = 0; index < hazards.Count; index++)
            {
                HazardCore hazard = hazards[index];
                if (hazard != null && hazard.isActiveAndEnabled)
                {
                    hazard.BeginTraceFrame();
                }
            }

            RayTraceSettings settings = RayTraceSettings.Default;
            settings.MaxReflections = maxReflections;
            settings.MaxPathLength = maxPathLength;
            settings.DistanceAttenuation = distanceAttenuation;
            settings.MinIntensity = minimumIntensity;

            TotalReflections = 0;
            TotalSplits = 0;
            TotalRefractions = 0;
            TotalInternalReflections = 0;

            IReadOnlyList<BeamEmitter> emitters = OpticalSceneRegistry.Emitters;
            for (int index = 0; index < emitters.Count; index++)
            {
                BeamEmitter emitter = emitters[index];
                if (emitter == null || !emitter.isActiveAndEnabled)
                {
                    continue;
                }

                settings.InitialIntensity = emitter.InitialIntensity;
                settings.InitialColorMask = emitter.ColorMask;
                RayTraceResult result = emitter.GetWritableResult();
                RayTracer2D.Trace(emitter.Ray, _elementSnapshot, settings, result);

                TotalReflections += result.ReflectionCount;
                TotalSplits += result.SplitCount;
                TotalRefractions += result.RefractionCount;
                TotalInternalReflections += result.TotalInternalReflectionCount;

                foreach (KeyValuePair<EntityId, float> hit in result.HitReceiverIntensities)
                {
                    if (_receiversById.TryGetValue(hit.Key, out LightReceiver receiver))
                    {
                        OpticalColorMask hitColor = result.HitReceiverColors.TryGetValue(hit.Key, out OpticalColorMask mask)
                            ? mask
                            : OpticalColorMask.White;
                        receiver.RegisterHit(hit.Value, hitColor);
                    }
                }

                foreach (KeyValuePair<EntityId, float> hit in result.HitHazardIntensities)
                {
                    if (_hazardsById.TryGetValue(hit.Key, out HazardCore hazard))
                    {
                        hazard.RegisterIntensity(hit.Value);
                    }
                }

                emitter.PublishTrace();
            }

            float totalReceived = 0f;
            for (int index = 0; index < receivers.Count; index++)
            {
                LightReceiver receiver = receivers[index];
                if (receiver != null && receiver.isActiveAndEnabled)
                {
                    receiver.CommitTraceFrame();
                    totalReceived += receiver.ReceivedIntensity;
                }
            }

            bool anyHazard = false;
            for (int index = 0; index < hazards.Count; index++)
            {
                HazardCore hazard = hazards[index];
                if (hazard != null && hazard.isActiveAndEnabled)
                {
                    hazard.CommitTraceFrame();
                    if (hazard.IsTriggered)
                    {
                        anyHazard = true;
                    }
                }
            }

            TotalReceivedIntensity = totalReceived;
            AnyHazardTriggered = anyHazard;
            TraceFrameCompleted?.Invoke();
        }

        private void BuildElementSnapshot()
        {
            _elementSnapshot.Clear();
            _receiversById.Clear();
            _hazardsById.Clear();

            IReadOnlyList<MirrorSurface> mirrors = OpticalSceneRegistry.Mirrors;
            for (int index = 0; index < mirrors.Count; index++)
            {
                MirrorSurface mirror = mirrors[index];
                if (mirror != null && mirror.isActiveAndEnabled)
                {
                    _elementSnapshot.Add(mirror.CreateElement());
                }
            }

            IReadOnlyList<PrismSurface> prisms = OpticalSceneRegistry.Prisms;
            for (int index = 0; index < prisms.Count; index++)
            {
                PrismSurface prism = prisms[index];
                if (prism != null && prism.isActiveAndEnabled)
                {
                    _elementSnapshot.Add(prism.CreateElement());
                }
            }

            IReadOnlyList<PortalGatePair> portals = OpticalSceneRegistry.Portals;
            for (int index = 0; index < portals.Count; index++)
            {
                PortalGatePair portal = portals[index];
                if (portal != null && portal.isActiveAndEnabled &&
                    portal.TryCreateElements(out OpticalElement2D aToB, out OpticalElement2D bToA))
                {
                    _elementSnapshot.Add(aToB);
                    _elementSnapshot.Add(bToA);
                }
            }

            IReadOnlyList<ColorFilterSurface> filters = OpticalSceneRegistry.ColorFilters;
            for (int index = 0; index < filters.Count; index++)
            {
                ColorFilterSurface filter = filters[index];
                if (filter != null && filter.isActiveAndEnabled)
                {
                    _elementSnapshot.Add(filter.CreateElement());
                }
            }

            IReadOnlyList<AbsorberSurface> absorbers = OpticalSceneRegistry.Absorbers;
            for (int index = 0; index < absorbers.Count; index++)
            {
                AbsorberSurface absorber = absorbers[index];
                if (absorber != null && absorber.isActiveAndEnabled)
                {
                    _elementSnapshot.Add(absorber.CreateElement());
                }
            }

            IReadOnlyList<LightReceiver> receivers = OpticalSceneRegistry.Receivers;
            for (int index = 0; index < receivers.Count; index++)
            {
                LightReceiver receiver = receivers[index];
                if (receiver == null || !receiver.isActiveAndEnabled)
                {
                    continue;
                }

                _elementSnapshot.Add(receiver.CreateElement());
                _receiversById[receiver.ElementId] = receiver;
            }

            IReadOnlyList<HazardCore> hazards = OpticalSceneRegistry.Hazards;
            for (int index = 0; index < hazards.Count; index++)
            {
                HazardCore hazard = hazards[index];
                if (hazard == null || !hazard.isActiveAndEnabled)
                {
                    continue;
                }

                _elementSnapshot.Add(hazard.CreateElement());
                _hazardsById[hazard.ElementId] = hazard;
            }
        }
    }
}
