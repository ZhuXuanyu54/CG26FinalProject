using LightMaze.Optics;
using UnityEngine;

namespace LightMaze.Gameplay
{
    public sealed class PortalEndpointInteractable : MonoBehaviour, IInteractableOptical
    {
        private PortalGatePair _owner;
        private OpticalMovementMode _movementMode = OpticalMovementMode.RotateOnly;
        private Vector2 _initialPos;
        private float _initialAngle;
        private bool _hasInitialPose;
        private bool _hasSolutionHint;
        private Vector2 _solutionPosition;
        private float _solutionAngleDegrees;
        private string _title = "光学传送门";

        public EntityId ElementId => this.GetEntityId();
        public Transform Transform => transform;
        public OpticalMovementMode MovementMode => _movementMode;
        public bool CanMove => _movementMode == OpticalMovementMode.Free;
        public bool CanRotate => _movementMode != OpticalMovementMode.Locked;
        public Vector2 Position2D => OpticsPlaneXZ.ToPlane(transform.position);
        public float TangentAngleDegrees => -transform.eulerAngles.y;
        public float InteractionRadius => _owner != null ? Mathf.Max(0.95f, _owner.Width * 0.55f) : 1.1f;
        public float CollisionRadius => _owner != null ? Mathf.Max(0.5f, _owner.Width * 0.45f) : 0.8f;
        public Vector2 RailStart => Position2D;
        public Vector2 RailEnd => Position2D;
        public bool HasSolutionHint => _hasSolutionHint;
        public Vector2 SolutionPosition => _solutionPosition;
        public float SolutionAngleDegrees => _solutionAngleDegrees;
        public string DisplayTitle => _title;
        public string DisplayMetrics => _owner != null
            ? $"传能效率 {_owner.Efficiency * 100f:0}% · {(_movementMode == OpticalMovementMode.Free ? "自由移动" : "定点旋转")}"
            : "光学传送门";

        public void Configure(
            PortalGatePair owner,
            string title,
            OpticalMovementMode movementMode,
            Vector2 solutionPos = default,
            float solutionAngle = 0f,
            bool hasSolutionHint = false)
        {
            _owner = owner;
            _title = string.IsNullOrWhiteSpace(title) ? "光学传送门" : title;
            _movementMode = movementMode;
            _solutionPosition = solutionPos;
            _solutionAngleDegrees = solutionAngle;
            _hasSolutionHint = hasSolutionHint;
            _initialPos = Position2D;
            _initialAngle = TangentAngleDegrees;
            _hasInitialPose = true;
        }

        private void OnEnable()
        {
            OpticalSceneRegistry.Register(this);
        }

        private void OnDisable()
        {
            OpticalSceneRegistry.Unregister(this);
        }

        public bool HitTest(Vector2 planePoint, float selectionMargin, out float distance)
        {
            float width = _owner != null ? _owner.Width : 2f;
            Segment2D seg = PortalGatePair.BuildSegment(transform, width);
            distance = OpticsMath2D.DistancePointToSegment(planePoint, seg);
            return distance <= selectionMargin;
        }

        public void SetPosition(Vector2 planePosition)
        {
            if (_movementMode != OpticalMovementMode.Free)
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
            if (_movementMode == OpticalMovementMode.Locked)
            {
                return;
            }

            transform.rotation = Quaternion.Euler(0f, -angleDegrees, 0f);
        }

        public void ResetToInitialPose()
        {
            if (!_hasInitialPose)
            {
                return;
            }

            Vector3 p = transform.position;
            p.x = _initialPos.x;
            p.z = _initialPos.y;
            transform.position = p;
            transform.rotation = Quaternion.Euler(0f, -_initialAngle, 0f);
        }
    }

    public sealed class PortalGatePair : MonoBehaviour
    {
        [SerializeField, Min(0.3f)] private float width = 2.0f;
        [SerializeField, Range(0.1f, 1f)] private float efficiency = 0.94f;
        [SerializeField] private Transform portalA;
        [SerializeField] private Transform portalB;

        public float Width => width;
        public float Efficiency => efficiency;
        public Transform PortalA => portalA;
        public Transform PortalB => portalB;

        private void OnEnable()
        {
            OpticalSceneRegistry.Register(this);
        }

        private void OnDisable()
        {
            OpticalSceneRegistry.Unregister(this);
        }

        public void Configure(Transform a, Transform b, float newWidth, float newEfficiency = 0.94f)
        {
            portalA = a;
            portalB = b;
            width = Mathf.Max(0.3f, newWidth);
            efficiency = Mathf.Clamp01(newEfficiency);
        }

        public bool TryCreateElements(out OpticalElement2D aToB, out OpticalElement2D bToA)
        {
            if (portalA == null || portalB == null)
            {
                aToB = default;
                bToA = default;
                return false;
            }

            Segment2D segA = BuildSegment(portalA, width);
            Segment2D segB = BuildSegment(portalB, width);
            EntityId idA = portalA.gameObject.GetEntityId();
            EntityId idB = portalB.gameObject.GetEntityId();

            aToB = OpticalElement2D.Portal(idA, segA, segB, efficiency);
            bToA = OpticalElement2D.Portal(idB, segB, segA, efficiency);
            return true;
        }

        public static Segment2D BuildSegment(Transform portalTransform, float segmentWidth)
        {
            Vector2 center = OpticsPlaneXZ.ToPlane(portalTransform.position);
            Vector3 worldRight = portalTransform.right;
            Vector2 tangent = new Vector2(worldRight.x, worldRight.z).normalized;
            Vector2 half = tangent * (segmentWidth * 0.5f);
            return new Segment2D(center - half, center + half);
        }
    }
}
