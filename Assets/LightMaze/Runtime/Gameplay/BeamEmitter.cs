using System;
using LightMaze.Optics;
using UnityEngine;

namespace LightMaze.Gameplay
{
    public sealed class BeamEmitter : MonoBehaviour, IInteractableOptical
    {
        [SerializeField] private Color beamColor = new Color(1f, 0.78f, 0.2f, 1f);
        [SerializeField] private string emitterLabel = "Emitter";
        [SerializeField, Min(0f)] private float initialIntensity = 1f;
        [SerializeField] private OpticalColorMask colorMask = OpticalColorMask.White;
        [SerializeField] private bool sandboxEditable;

        private readonly RayTraceResult _traceResult = new RayTraceResult();
        private Vector2 _lastValidDirection = Vector2.right;
        private Vector2 _initialPosition;
        private float _initialYaw;
        private bool _hasInitialPose;

        public event Action<RayTraceResult> TraceUpdated;

        public EntityId EmitterId => this.GetEntityId();
        public EntityId ElementId => this.GetEntityId();
        public Transform Transform => transform;
        public Color BeamColor => beamColor;
        public string EmitterLabel => emitterLabel;
        public float InitialIntensity => initialIntensity;
        public OpticalColorMask ColorMask => colorMask;
        public RayTraceResult LastTraceResult => _traceResult;

        public OpticalMovementMode MovementMode => sandboxEditable ? OpticalMovementMode.Free : OpticalMovementMode.Locked;
        public bool CanMove => sandboxEditable;
        public bool CanRotate => sandboxEditable;
        public Vector2 Position2D => OpticsPlaneXZ.ToPlane(transform.position);
        public float TangentAngleDegrees => -transform.eulerAngles.y;
        public float InteractionRadius => 0.95f;
        public float CollisionRadius => 0.55f;
        public Vector2 RailStart => Position2D;
        public Vector2 RailEnd => Position2D;
        public bool HasSolutionHint => false;
        public Vector2 SolutionPosition => Position2D;
        public float SolutionAngleDegrees => TangentAngleDegrees;
        public string DisplayTitle => $"激光发射器 ({OpticalColorUtility.FormatChineseName(colorMask)})";
        public string DisplayMetrics => $"初始强度 {initialIntensity:0.00} · {(sandboxEditable ? "自由调整" : "固定光源")}";

        public OpticalRay2D Ray
        {
            get
            {
                Vector3 forward = transform.forward;
                Vector2 direction = new Vector2(forward.x, forward.z);

                if (direction.sqrMagnitude < 1e-8f)
                {
                    direction = _lastValidDirection;
                }
                else
                {
                    _lastValidDirection = direction.normalized;
                }

                return new OpticalRay2D(OpticsPlaneXZ.ToPlane(transform.position), direction);
            }
        }

        private void OnEnable()
        {
            OpticalSceneRegistry.Register(this);
            if (sandboxEditable)
            {
                OpticalSceneRegistry.Register((IInteractableOptical)this);
            }
        }

        private void OnDisable()
        {
            OpticalSceneRegistry.Unregister(this);
            OpticalSceneRegistry.Unregister((IInteractableOptical)this);
        }

        public void Configure(
            string label,
            Color color,
            Vector2 direction,
            float intensity = 1f,
            OpticalColorMask newColorMask = OpticalColorMask.White,
            bool isSandboxEditable = false)
        {
            emitterLabel = string.IsNullOrWhiteSpace(label) ? "Emitter" : label;
            beamColor = color;
            initialIntensity = Mathf.Max(0f, intensity);
            colorMask = newColorMask == OpticalColorMask.None ? OpticalColorMask.White : newColorMask;
            sandboxEditable = isSandboxEditable;
            SetDirection(direction);

            _initialPosition = Position2D;
            _initialYaw = TangentAngleDegrees;
            _hasInitialPose = true;

            if (isActiveAndEnabled)
            {
                if (sandboxEditable)
                {
                    OpticalSceneRegistry.Register((IInteractableOptical)this);
                }
                else
                {
                    OpticalSceneRegistry.Unregister((IInteractableOptical)this);
                }
            }
        }

        public void SetColorMask(OpticalColorMask nextMask)
        {
            colorMask = nextMask == OpticalColorMask.None ? OpticalColorMask.White : nextMask;
        }

        public void CycleColorMask()
        {
            switch (colorMask)
            {
                case OpticalColorMask.White:
                    colorMask = OpticalColorMask.Red;
                    break;
                case OpticalColorMask.Red:
                    colorMask = OpticalColorMask.Green;
                    break;
                case OpticalColorMask.Green:
                    colorMask = OpticalColorMask.Blue;
                    break;
                case OpticalColorMask.Blue:
                    colorMask = OpticalColorMask.Cyan;
                    break;
                case OpticalColorMask.Cyan:
                    colorMask = OpticalColorMask.Magenta;
                    break;
                default:
                    colorMask = OpticalColorMask.White;
                    break;
            }
        }

        public void SetDirection(Vector2 direction)
        {
            if (direction.sqrMagnitude < 1e-8f)
            {
                direction = Vector2.right;
            }

            _lastValidDirection = direction.normalized;
            Vector3 forward = new Vector3(direction.x, 0f, direction.y).normalized;
            transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
        }

        public void SetPosition(Vector2 planePosition)
        {
            if (!sandboxEditable)
            {
                return;
            }

            Vector3 p = transform.position;
            p.x = planePosition.x;
            p.z = planePosition.y;
            transform.position = p;
        }

        public void SetTangentAngle(float angleDegrees)
        {
            if (!sandboxEditable)
            {
                return;
            }

            transform.rotation = Quaternion.Euler(0f, -angleDegrees, 0f);
            Vector3 forward = transform.forward;
            Vector2 dir = new Vector2(forward.x, forward.z);
            if (dir.sqrMagnitude > 1e-8f)
            {
                _lastValidDirection = dir.normalized;
            }
        }

        public void ResetToInitialPose()
        {
            if (!_hasInitialPose || !sandboxEditable)
            {
                return;
            }

            Vector3 p = transform.position;
            p.x = _initialPosition.x;
            p.z = _initialPosition.y;
            transform.position = p;
            transform.rotation = Quaternion.Euler(0f, -_initialYaw, 0f);
        }

        public bool HitTest(Vector2 planePoint, float selectionMargin, out float distance)
        {
            distance = Vector2.Distance(planePoint, Position2D);
            return sandboxEditable && distance <= 0.65f + selectionMargin * 0.5f;
        }

        internal RayTraceResult GetWritableResult()
        {
            return _traceResult;
        }

        internal void PublishTrace()
        {
            TraceUpdated?.Invoke(_traceResult);
        }
    }
}
