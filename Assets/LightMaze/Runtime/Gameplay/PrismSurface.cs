using LightMaze.Optics;
using UnityEngine;

namespace LightMaze.Gameplay
{
    public sealed class PrismSurface : MonoBehaviour, IInteractableOptical
    {
        [SerializeField, Min(0.25f)] private float radius = 1.65f;
        [SerializeField, Min(1.01f)] private float iorRed = 1.28f;
        [SerializeField, Min(1.01f)] private float iorGreen = 1.44f;
        [SerializeField, Min(1.01f)] private float iorBlue = 1.58f;
        [SerializeField, Range(0f, 1f)] private float transmittance = 0.94f;
        [SerializeField] private OpticalMovementMode movementMode = OpticalMovementMode.RotateOnly;
        [SerializeField] private Vector2 railStart;
        [SerializeField] private Vector2 railEnd;

        private Vector2 _initialPosition;
        private float _initialAngle;
        private bool _hasInitialPose;
        private bool _hasSolutionHint;
        private Vector2 _solutionPosition;
        private float _solutionAngleDegrees;

        public EntityId ElementId => this.GetEntityId();
        public Transform Transform => transform;
        public float Radius => radius;
        public float IorRed => iorRed;
        public float IorGreen => iorGreen;
        public float IorBlue => iorBlue;
        public float Transmittance => transmittance;
        public OpticalMovementMode MovementMode => movementMode;
        public bool CanMove => movementMode == OpticalMovementMode.Free || movementMode == OpticalMovementMode.Rail;
        public bool CanRotate => movementMode != OpticalMovementMode.Locked;
        public Vector2 Position2D => OpticsPlaneXZ.ToPlane(transform.position);
        public float TangentAngleDegrees => -transform.eulerAngles.y;
        public float InteractionRadius => radius * 1.15f;
        public float CollisionRadius => radius * 0.92f;
        public Vector2 RailStart => railStart;
        public Vector2 RailEnd => railEnd;
        public bool HasSolutionHint => _hasSolutionHint;
        public Vector2 SolutionPosition => _solutionPosition;
        public float SolutionAngleDegrees => _solutionAngleDegrees;

        public string DisplayTitle => "色散玻璃三棱镜";

        public string DisplayMetrics
        {
            get
            {
                string modeLabel = movementMode == OpticalMovementMode.RotateOnly
                    ? "定点旋转台"
                    : (movementMode == OpticalMovementMode.Rail ? "滑轨约束" : "自由移动");
                return $"nR={iorRed:0.00} nG={iorGreen:0.00} nB={iorBlue:0.00} · {modeLabel}";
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

        public void Configure(
            float newRadius,
            float redIor,
            float greenIor,
            float blueIor,
            float newTransmittance,
            OpticalMovementMode mode,
            Vector2 newRailStart = default,
            Vector2 newRailEnd = default,
            Vector2 solutionPosition = default,
            float solutionAngleDegrees = 0f,
            bool hasSolutionHint = false)
        {
            radius = Mathf.Max(0.25f, newRadius);
            iorRed = Mathf.Max(1.01f, redIor);
            iorGreen = Mathf.Max(1.01f, greenIor);
            iorBlue = Mathf.Max(1.01f, blueIor);
            transmittance = Mathf.Clamp01(newTransmittance);
            movementMode = mode;
            railStart = newRailStart;
            railEnd = newRailEnd;
            _solutionPosition = solutionPosition;
            _solutionAngleDegrees = solutionAngleDegrees;
            _hasSolutionHint = hasSolutionHint;
            CaptureInitialPose();
        }

        public void CaptureInitialPose()
        {
            _initialPosition = Position2D;
            _initialAngle = TangentAngleDegrees;
            _hasInitialPose = true;
        }

        public OpticalElement2D CreateElement()
        {
            Prism2D prism = new Prism2D(
                Position2D,
                radius,
                TangentAngleDegrees,
                iorRed,
                iorGreen,
                iorBlue,
                transmittance);
            return OpticalElement2D.CreatePrism(ElementId, prism);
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
            else if (movementMode != OpticalMovementMode.Free)
            {
                return;
            }

            Vector3 p = transform.position;
            p.x = resolved.x;
            p.z = resolved.y;
            transform.position = p;
        }

        public void SetTangentAngle(float angleDegrees)
        {
            if (movementMode == OpticalMovementMode.Locked)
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
            p.x = _initialPosition.x;
            p.z = _initialPosition.y;
            transform.position = p;
            transform.rotation = Quaternion.Euler(0f, -_initialAngle, 0f);
        }

        public bool HitTest(Vector2 planePoint, float selectionMargin, out float distance)
        {
            float centerDist = Vector2.Distance(planePoint, Position2D);
            distance = Mathf.Max(0f, centerDist - radius * 0.72f);
            return centerDist <= radius + selectionMargin * 0.65f;
        }
    }
}
