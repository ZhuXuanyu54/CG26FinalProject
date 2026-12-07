using System.Collections.Generic;
using UnityEngine;

namespace LightMaze.Optics
{
    public enum RayTerminationReason
    {
        None,
        Escaped,
        ReceiverHit,
        Absorbed,
        MaxReflections,
        MaxDistance,
        IntensityDepleted,
        HazardHit
    }

    public struct RayTraceSettings
    {
        public int MaxReflections;
        public int MaxInteractions;
        public int MaxBranches;
        public float MaxPathLength;
        public float MinHitDistance;
        public float OriginBias;
        public float ParallelEpsilon;
        public float EndpointEpsilon;
        public float TieEpsilon;
        public float InitialIntensity;
        public float DistanceAttenuation;
        public float MinIntensity;
        public OpticalColorMask InitialColorMask;

        public static RayTraceSettings Default
        {
            get
            {
                return new RayTraceSettings
                {
                    MaxReflections = 8,
                    MaxInteractions = 24,
                    MaxBranches = 32,
                    MaxPathLength = 50f,
                    MinHitDistance = 1e-4f,
                    OriginBias = 2e-4f,
                    ParallelEpsilon = 1e-6f,
                    EndpointEpsilon = 1e-5f,
                    TieEpsilon = 1e-5f,
                    InitialIntensity = 1f,
                    DistanceAttenuation = 0.035f,
                    MinIntensity = 0.01f,
                    InitialColorMask = OpticalColorMask.White
                };
            }
        }
    }

    public sealed class RayTraceResult
    {
        private readonly List<BeamSegment2D> _segments = new List<BeamSegment2D>(24);
        private readonly HashSet<EntityId> _hitReceiverIds = new HashSet<EntityId>();
        private readonly Dictionary<EntityId, float> _hitReceiverIntensities =
            new Dictionary<EntityId, float>();
        private readonly Dictionary<EntityId, OpticalColorMask> _hitReceiverColors =
            new Dictionary<EntityId, OpticalColorMask>();
        private readonly HashSet<EntityId> _hitHazardIds = new HashSet<EntityId>();
        private readonly Dictionary<EntityId, float> _hitHazardIntensities =
            new Dictionary<EntityId, float>();
        private readonly List<BeamHotspot2D> _hotspots = new List<BeamHotspot2D>(16);

        public IReadOnlyList<BeamSegment2D> Segments => _segments;
        public IReadOnlyCollection<EntityId> HitReceiverIds => _hitReceiverIds;
        public IReadOnlyDictionary<EntityId, float> HitReceiverIntensities =>
            _hitReceiverIntensities;
        public IReadOnlyDictionary<EntityId, OpticalColorMask> HitReceiverColors =>
            _hitReceiverColors;
        public IReadOnlyCollection<EntityId> HitHazardIds => _hitHazardIds;
        public IReadOnlyDictionary<EntityId, float> HitHazardIntensities =>
            _hitHazardIntensities;
        public IReadOnlyList<BeamHotspot2D> Hotspots => _hotspots;
        public RayTerminationReason TerminationReason { get; internal set; }
        public int ReflectionCount { get; internal set; }
        public int SplitCount { get; internal set; }
        public int RefractionCount { get; internal set; }
        public int TotalInternalReflectionCount { get; internal set; }

        internal void Reset()
        {
            _segments.Clear();
            _hitReceiverIds.Clear();
            _hitReceiverIntensities.Clear();
            _hitReceiverColors.Clear();
            _hitHazardIds.Clear();
            _hitHazardIntensities.Clear();
            _hotspots.Clear();
            TerminationReason = RayTerminationReason.None;
            ReflectionCount = 0;
            SplitCount = 0;
            RefractionCount = 0;
            TotalInternalReflectionCount = 0;
        }

        internal void AddSegment(BeamSegment2D segment)
        {
            _segments.Add(segment);
        }

        internal void AddReceiverHit(EntityId receiverId, float intensity)
        {
            AddReceiverHit(receiverId, intensity, OpticalColorMask.White);
        }

        internal void AddReceiverHit(EntityId receiverId, float intensity, OpticalColorMask colorMask)
        {
            _hitReceiverIds.Add(receiverId);
            float clampedIntensity = Mathf.Max(0f, intensity);
            if (_hitReceiverIntensities.TryGetValue(receiverId, out float existing))
            {
                _hitReceiverIntensities[receiverId] = existing + clampedIntensity;
            }
            else
            {
                _hitReceiverIntensities.Add(receiverId, clampedIntensity);
            }

            OpticalColorMask effectiveMask = colorMask == OpticalColorMask.None
                ? OpticalColorMask.White
                : colorMask;
            if (_hitReceiverColors.TryGetValue(receiverId, out OpticalColorMask existingMask))
            {
                _hitReceiverColors[receiverId] = existingMask | effectiveMask;
            }
            else
            {
                _hitReceiverColors.Add(receiverId, effectiveMask);
            }
        }

        internal void AddHazardHit(EntityId hazardId, float intensity)
        {
            _hitHazardIds.Add(hazardId);
            float clampedIntensity = Mathf.Max(0f, intensity);
            if (_hitHazardIntensities.TryGetValue(hazardId, out float existing))
            {
                _hitHazardIntensities[hazardId] = existing + clampedIntensity;
            }
            else
            {
                _hitHazardIntensities.Add(hazardId, clampedIntensity);
            }
        }

        internal void AddHotspot(BeamHotspot2D hotspot)
        {
            _hotspots.Add(hotspot);
        }
    }
}
