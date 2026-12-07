using LightMaze.Optics;
using UnityEngine;

namespace LightMaze.Gameplay
{
    public readonly struct MirrorPose
    {
        public Vector2 Position { get; }
        public float TangentAngleDegrees { get; }

        public MirrorPose(Vector2 position, float tangentAngleDegrees)
        {
            Position = position;
            TangentAngleDegrees = tangentAngleDegrees;
        }
    }

    public sealed class MirrorSurface : MonoBehaviour, IInteractableOptical
    {
        [SerializeField, Min(0.05f)] private float length = 3f;
        [SerializeField] private bool isMovable = true;
        [SerializeField, Range(0f, 1f)] private float reflectivity = 0.82f;
        [SerializeField] private MirrorVariant variant = MirrorVariant.Standard;
        [SerializeField] private OpticalMovementMode movementMode = OpticalMovementMode.Free;
        [SerializeField, Range(0f, 1f)] private float transmissivity = 0.48f;
        [SerializeField, Range(0f, 1f)] private float fresnelR0 = 0.12f;
        [SerializeField] private Vector2 railStart;
        [SerializeField] private Vector2 railEnd;

        private MirrorPose _initialPose;
        private bool _hasInitialPose;
        private bool _hasSolutionHint;
        private Vector2 _solutionPosition;
        private float _solutionAngleDegrees;

        public EntityId ElementId => this.GetEntityId();
        public Transform Transform => transform;
        public float Length => length;
        public bool IsMovable => isMovable && movementMode != OpticalMovementMode.Locked;
        public float Reflectivity => reflectivity;
        public MirrorVariant Variant => variant;
        public OpticalMovementMode MovementMode => movementMode;
        public float Transmissivity => transmissivity;
        public float FresnelR0 => fresnelR0;
        public bool CanMove => movementMode == OpticalMovementMode.Free || movementMode == OpticalMovementMode.Rail;
        public bool CanRotate => movementMode != OpticalMovementMode.Locked;
        public Vector2 Position2D => OpticsPlaneXZ.ToPlane(transform.position);
        public float InteractionRadius => Mathf.Max(0.95f, length * 0.55f);
        public float CollisionRadius => Mathf.Max(0.45f, length * 0.48f);
        public Vector2 RailStart => railStart;
        public Vector2 RailEnd => railEnd;
        public bool HasSolutionHint => _hasSolutionHint;
        public Vector2 SolutionPosition => _solutionPosition;
        public float SolutionAngleDegrees => _solutionAngleDegrees;

        public Segment2D Segment
        {
            get
            {
                Vector2 center = OpticsPlaneXZ.ToPlane(transform.position);
                Vector3 worldRight = transform.right;
                Vector2 tangent = new Vector2(worldRight.x, worldRight.z).normalized;
                Vector2 half = tangent * (length * 0.5f);
                return new Segment2D(center - half, center + half);
            }
        }

        public float TangentAngleDegrees
        {
            get
            {
                Vector2 tangent = Segment.Delta.normalized;
                return Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg;
            }
        }

        public string DisplayTitle
        {
            get
            {
                switch (variant)
                {
                    case MirrorVariant.BeamSplitter:
                        return "50/50 半透分光镜";
                    case MirrorVariant.Fresnel:
                        return "菲涅尔掠射镜";
                    default:
                        return reflectivity >= 0.88f ? "高反镀银镜" : "损耗镀膜镜";
                }
            }
        }

        public string DisplayMetrics
        {
            get
            {
                string modeLabel;
                switch (movementMode)
                {
                    case OpticalMovementMode.RotateOnly:
                        modeLabel = "定点旋转台";
                        break;
                    case OpticalMovementMode.Rail:
                        modeLabel = "滑轨约束";
                        break;
                    case OpticalMovementMode.Locked:
                        modeLabel = "已锁定";
                        break;
                    default:
                        modeLabel = "自由移动";
                        break;
                }

                switch (variant)
                {
                    case MirrorVariant.BeamSplitter:
                        return $"反射 {reflectivity * 100f:0}% · 透射 {transmissivity * 100f:0}% · {modeLabel}";
                    case MirrorVariant.Fresnel:
                        return $"R0={fresnelR0 * 100f:0}% (大角度掠射高反) · {modeLabel}";
                    default:
                        return $"反射率 {reflectivity * 100f:0}% · {modeLabel}";
                }
            }
        }

        private void OnEnable()
        {
            OpticalSceneRegistry.Register(this);
        }

        private void OnDisable()
        {
            OpticalSceneRegistry.Unregister(this);
        }

        public void Configure(float newLength, bool movable, float newReflectivity = 0.82f)
        {
            length = Mathf.Max(0.05f, newLength);
            isMovable = movable;
            reflectivity = Mathf.Clamp01(newReflectivity);
            variant = MirrorVariant.Standard;
            movementMode = movable ? OpticalMovementMode.Free : OpticalMovementMode.Locked;
            CaptureInitialPose();
        }

        public void ConfigureAdvanced(
            MirrorVariant mirrorVariant,
            float newLength,
            OpticalMovementMode mode,
            float newReflectivity,
            float newTransmissivity,
            float newFresnelR0,
            Vector2 newRailStart,
            Vector2 newRailEnd,
            Vector2 solutionPosition,
            float solutionAngleDegrees,
            bool hasSolutionHint)
        {
            variant = mirrorVariant;
            length = Mathf.Max(0.05f, newLength);
            movementMode = mode;
            isMovable = mode != OpticalMovementMode.Locked;
            reflectivity = Mathf.Clamp01(newReflectivity);
            transmissivity = Mathf.Clamp01(newTransmissivity);
            fresnelR0 = Mathf.Clamp01(newFresnelR0);
            railStart = newRailStart;
            railEnd = newRailEnd;
            _solutionPosition = solutionPosition;
            _solutionAngleDegrees = solutionAngleDegrees;
            _hasSolutionHint = hasSolutionHint;
            CaptureInitialPose();
        }

        public void CaptureInitialPose()
        {
            _initialPose = CapturePose();
            _hasInitialPose = true;
        }

        public OpticalElement2D CreateElement()
        {
            switch (variant)
            {
                case MirrorVariant.BeamSplitter:
                    return OpticalElement2D.BeamSplitter(ElementId, Segment, reflectivity, transmissivity);
                case MirrorVariant.Fresnel:
                    return OpticalElement2D.FresnelMirror(ElementId, Segment, fresnelR0, reflectivity);
                default:
                    return OpticalElement2D.Mirror(ElementId, Segment, reflectivity);
            }
        }

        public MirrorPose CapturePose()
        {
            return new MirrorPose(OpticsPlaneXZ.ToPlane(transform.position), TangentAngleDegrees);
        }

        public void SetPose(MirrorPose pose)
        {
            SetPosition(pose.Position);
            SetTangentAngle(pose.TangentAngleDegrees);
        }

        public void SetPosition(Vector2 planePosition)
        {
            Vector2 resolved = planePosition;
            if (movementMode == OpticalMovementMode.Rail)
            {
                Vector2 delta = railEnd - railStart;
                if (delta.sqrMagnitude > 1e-6f)
                {
                    float t = Mathf.Clamp01(Vector2.Dot(planePosition - railStart, delta) / delta.sqrMagnitude);
                    resolved = railStart + delta * t;
                }
            }
            else if (movementMode == OpticalMovementMode.RotateOnly || movementMode == OpticalMovementMode.Locked)
            {
                return;
            }

            Vector3 position = transform.position;
            position.x = resolved.x;
            position.z = resolved.y;
            transform.position = position;
        }

        public void SetTangentAngle(float tangentAngleDegrees)
        {
            if (movementMode == OpticalMovementMode.Locked)
            {
                return;
            }

            transform.rotation = Quaternion.Euler(0f, -tangentAngleDegrees, 0f);
        }

        public void ResetToInitialPose()
        {
            if (!_hasInitialPose)
            {
                return;
            }

            Vector3 position = transform.position;
            position.x = _initialPose.Position.x;
            position.z = _initialPose.Position.y;
            transform.position = position;
            transform.rotation = Quaternion.Euler(0f, -_initialPose.TangentAngleDegrees, 0f);
        }

        public bool HitTest(Vector2 planePoint, float selectionMargin, out float distance)
        {
            distance = OpticsMath2D.DistancePointToSegment(planePoint, Segment);
            return distance <= selectionMargin;
        }

        private void OnDrawGizmosSelected()
        {
            Segment2D segment = Segment;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(
                OpticsPlaneXZ.ToWorld(segment.A, transform.position.y),
                OpticsPlaneXZ.ToWorld(segment.B, transform.position.y));
        }
    }
}
