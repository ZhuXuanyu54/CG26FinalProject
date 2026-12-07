using System;
using LightMaze.Optics;
using UnityEngine;

namespace LightMaze.Gameplay
{
    public sealed class HazardCore : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float radius = 0.55f;
        [SerializeField] private string hazardLabel = "感光警报核心";
        [SerializeField, Min(0.001f)] private float triggerThreshold = 0.04f;

        private float _pendingIntensity;

        public event Action<HazardCore, bool> TriggeredChanged;

        public EntityId ElementId => this.GetEntityId();
        public float Radius => radius;
        public string HazardLabel => hazardLabel;
        public float ReceivedIntensity { get; private set; }
        public bool IsTriggered { get; private set; }

        private void OnEnable()
        {
            OpticalSceneRegistry.Register(this);
        }

        private void OnDisable()
        {
            OpticalSceneRegistry.Unregister(this);
        }

        public void Configure(string label, float newRadius, float threshold = 0.04f)
        {
            hazardLabel = string.IsNullOrWhiteSpace(label) ? "感光警报核心" : label;
            radius = Mathf.Max(0.1f, newRadius);
            triggerThreshold = Mathf.Max(0.001f, threshold);
        }

        public OpticalElement2D CreateElement()
        {
            return OpticalElement2D.Hazard(ElementId, new Circle2D(OpticsPlaneXZ.ToPlane(transform.position), radius));
        }

        internal void BeginTraceFrame()
        {
            _pendingIntensity = 0f;
        }

        internal void RegisterIntensity(float intensity)
        {
            _pendingIntensity += Mathf.Max(0f, intensity);
        }

        internal void CommitTraceFrame()
        {
            ReceivedIntensity = Mathf.Max(0f, _pendingIntensity);
            bool nextTriggered = ReceivedIntensity >= triggerThreshold;
            if (IsTriggered == nextTriggered)
            {
                return;
            }

            IsTriggered = nextTriggered;
            TriggeredChanged?.Invoke(this, IsTriggered);
        }
    }
}
