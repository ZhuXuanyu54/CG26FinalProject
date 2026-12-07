using System;
using System.Runtime.CompilerServices;
using LightMaze.Optics;
using UnityEngine;

[assembly: InternalsVisibleTo("LightMaze.EditModeTests")]

namespace LightMaze.Gameplay
{
    public sealed class LightReceiver : MonoBehaviour
    {
        [SerializeField, Min(0.05f)] private float radius = 0.5f;
        [SerializeField] private string receiverLabel = "Receiver";
        [SerializeField, Min(0.001f)] private float activationThreshold = 0.45f;
        [SerializeField] private OpticalColorMask requiredColorMask = OpticalColorMask.None;

        private float _pendingIntensity;
        private OpticalColorMask _pendingColorMask;

        public event Action<LightReceiver, bool> StateChanged;
        public event Action<LightReceiver, float> IntensityChanged;

        public EntityId ElementId => this.GetEntityId();
        public float Radius => radius;
        public string ReceiverLabel => receiverLabel;
        public float ActivationThreshold => activationThreshold;
        public OpticalColorMask RequiredColorMask => requiredColorMask;
        public OpticalColorMask ReceivedColorMask { get; private set; }
        public float ReceivedIntensity { get; private set; }
        public float IntensityRatio => activationThreshold > 1e-6f
            ? ReceivedIntensity / activationThreshold
            : 0f;
        public bool IsColorSatisfied =>
            requiredColorMask == OpticalColorMask.None ||
            (ReceivedColorMask & requiredColorMask) == requiredColorMask;
        public bool IsLit { get; private set; }

        private void OnEnable()
        {
            OpticalSceneRegistry.Register(this);
        }

        private void OnDisable()
        {
            OpticalSceneRegistry.Unregister(this);
        }

        public void Configure(
            string label,
            float newRadius,
            float threshold = 0.45f,
            OpticalColorMask newRequiredColor = OpticalColorMask.None)
        {
            receiverLabel = string.IsNullOrWhiteSpace(label) ? "Receiver" : label;
            radius = Mathf.Max(0.05f, newRadius);
            activationThreshold = Mathf.Max(0.001f, threshold);
            requiredColorMask = newRequiredColor;
        }

        public OpticalElement2D CreateElement()
        {
            Vector2 center = OpticsPlaneXZ.ToPlane(transform.position);
            return OpticalElement2D.Receiver(ElementId, new Circle2D(center, radius), requiredColorMask);
        }

        internal void BeginTraceFrame()
        {
            _pendingIntensity = 0f;
            _pendingColorMask = OpticalColorMask.None;
        }

        internal void RegisterIntensity(float intensity)
        {
            RegisterHit(intensity, OpticalColorMask.White);
        }

        internal void RegisterHit(float intensity, OpticalColorMask colorMask)
        {
            _pendingIntensity += Mathf.Max(0f, intensity);
            if (intensity > 1e-6f)
            {
                _pendingColorMask |= (colorMask == OpticalColorMask.None
                    ? OpticalColorMask.White
                    : colorMask);
            }
        }

        internal void CommitTraceFrame()
        {
            float nextIntensity = Mathf.Max(0f, _pendingIntensity);
            OpticalColorMask nextColor = _pendingColorMask;
            bool intensityChanged = !Mathf.Approximately(ReceivedIntensity, nextIntensity) ||
                                    ReceivedColorMask != nextColor;
            ReceivedIntensity = nextIntensity;
            ReceivedColorMask = nextColor;

            if (intensityChanged)
            {
                IntensityChanged?.Invoke(this, ReceivedIntensity);
            }

            bool shouldBeLit = ReceivedIntensity >= activationThreshold && IsColorSatisfied;
            if (IsLit == shouldBeLit)
            {
                return;
            }

            IsLit = shouldBeLit;
            StateChanged?.Invoke(this, IsLit);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = IsLit ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
