using System.Collections.Generic;
using LightMaze.Gameplay;
using LightMaze.Optics;
using UnityEngine;

namespace LightMaze.Presentation
{
    public sealed class MirrorInteractionController : MonoBehaviour
    {
        private enum DragAction
        {
            None,
            Move,
            RotateRing
        }

        [SerializeField] private Camera interactionCamera;
        [SerializeField] private Vector2 minimumBounds = new Vector2(-8f, -6f);
        [SerializeField] private Vector2 maximumBounds = new Vector2(8f, 6f);
        [SerializeField, Min(0.1f)] private float selectionRadius = 0.85f;
        [SerializeField, Min(1f)] private float rotationSpeed = 58f;
        [SerializeField] private float interactionPlaneHeight = 0.45f;

        private readonly Dictionary<MirrorSurface, MirrorPose> _initialPoses =
            new Dictionary<MirrorSurface, MirrorPose>();

        private IInteractableOptical _selectedOptical;
        private DragAction _dragAction;
        private Vector2 _dragOffset;
        private float _rotateStartPointerAngle;
        private float _rotateStartElementAngle;
        private OpticalAudioSynthesizer _audio;

        public MirrorSurface SelectedMirror => _selectedOptical as MirrorSurface;
        public IInteractableOptical SelectedOptical => _selectedOptical;

        public void Configure(Camera cameraToUse, Vector2 minBounds, Vector2 maxBounds)
        {
            Configure(cameraToUse, minBounds, maxBounds, 0.45f, null);
        }

        public void Configure(
            Camera cameraToUse,
            Vector2 minBounds,
            Vector2 maxBounds,
            float beamHeight,
            OpticalAudioSynthesizer audioSynthesizer)
        {
            interactionCamera = cameraToUse;
            minimumBounds = minBounds;
            maximumBounds = maxBounds;
            interactionPlaneHeight = beamHeight;
            _audio = audioSynthesizer;
            CaptureInitialPoses();
        }

        public void CaptureInitialPoses()
        {
            _initialPoses.Clear();
            IReadOnlyList<MirrorSurface> mirrors = OpticalSceneRegistry.Mirrors;
            for (int index = 0; index < mirrors.Count; index++)
            {
                MirrorSurface mirror = mirrors[index];
                if (mirror != null && mirror.IsMovable)
                {
                    _initialPoses[mirror] = mirror.CapturePose();
                }
            }
        }

        public void ResetMirrors()
        {
            Select(null);
            _dragAction = DragAction.None;

            IReadOnlyList<IInteractableOptical> interactables = OpticalSceneRegistry.Interactables;
            for (int i = 0; i < interactables.Count; i++)
            {
                interactables[i]?.ResetToInitialPose();
            }
        }

        public void SelectOptical(IInteractableOptical optical)
        {
            Select(optical);
        }

        public void StepSelectedAngle(float deltaDegrees)
        {
            if (_selectedOptical == null || !_selectedOptical.CanRotate)
            {
                return;
            }

            _selectedOptical.SetTangentAngle(_selectedOptical.TangentAngleDegrees + deltaDegrees);
        }

        private void Update()
        {
            if (interactionCamera == null)
            {
                interactionCamera = Camera.main;
            }

            if (interactionCamera == null)
            {
                return;
            }

            HandleSelectionAndDrag();
            HandleRotation();
            HandleReset();
        }

        private void OnDisable()
        {
            Select(null);
            _dragAction = DragAction.None;
        }

        private void HandleSelectionAndDrag()
        {
            if (Input.GetMouseButtonDown(0) && TryGetPointerOnPlane(out Vector2 pointer))
            {
                // First check if clicking the rotation ring of the already-selected element
                if (_selectedOptical != null && _selectedOptical.CanRotate)
                {
                    float ringR = Mathf.Max(1.35f, _selectedOptical.InteractionRadius * 1.18f);
                    float dToSelected = Vector2.Distance(pointer, _selectedOptical.Position2D);
                    if (Mathf.Abs(dToSelected - ringR) <= 0.42f)
                    {
                        _dragAction = DragAction.RotateRing;
                        Vector2 dir = pointer - _selectedOptical.Position2D;
                        _rotateStartPointerAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                        _rotateStartElementAngle = _selectedOptical.TangentAngleDegrees;
                        return;
                    }
                }

                IInteractableOptical nearest = FindNearestInteractable(pointer, out float distance);
                if (nearest != null && distance <= selectionRadius)
                {
                    Select(nearest);
                    _dragOffset = nearest.Position2D - pointer;
                    _dragAction = nearest.CanMove ? DragAction.Move : DragAction.None;
                }
                else
                {
                    Select(null);
                    _dragAction = DragAction.None;
                }
            }

            if (Input.GetMouseButtonUp(0))
            {
                _dragAction = DragAction.None;
            }

            if (_selectedOptical != null && Input.GetMouseButton(0) &&
                TryGetPointerOnPlane(out Vector2 dragPointer))
            {
                if (_dragAction == DragAction.RotateRing && _selectedOptical.CanRotate)
                {
                    Vector2 dir = dragPointer - _selectedOptical.Position2D;
                    if (dir.sqrMagnitude > 1e-4f)
                    {
                        float currentPointerAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                        float delta = Mathf.DeltaAngle(_rotateStartPointerAngle, currentPointerAngle);
                        float scale = (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) ? 0.25f : 1f;
                        float nextAngle = _rotateStartElementAngle + delta * scale;
                        if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                        {
                            nextAngle = Mathf.Round(nextAngle / 5f) * 5f;
                        }

                        _selectedOptical.SetTangentAngle(nextAngle);
                    }
                }
                else if (_dragAction == DragAction.Move && _selectedOptical.CanMove)
                {
                    Vector2 target = dragPointer + _dragOffset;
                    target.x = Mathf.Clamp(target.x, minimumBounds.x, maximumBounds.x);
                    target.y = Mathf.Clamp(target.y, minimumBounds.y, maximumBounds.y);

                    if (_selectedOptical.MovementMode == OpticalMovementMode.Rail)
                    {
                        _selectedOptical.SetPosition(target);
                    }
                    else
                    {
                        Vector2 safePos = ResolveCollisionFreePosition(_selectedOptical, _selectedOptical.Position2D, target);
                        _selectedOptical.SetPosition(safePos);
                    }
                }
            }
        }

        private void HandleRotation()
        {
            if (_selectedOptical == null || !_selectedOptical.CanRotate)
            {
                return;
            }

            float keyboard = 0f;
            if (Input.GetKey(KeyCode.Q)) keyboard += 1f;
            if (Input.GetKey(KeyCode.E)) keyboard -= 1f;

            bool fineMode = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            bool snapMode = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);

            float speedMul = fineMode ? 0.16f : 1f;
            float scrollMul = fineMode ? 0.6f : 4f;
            float scroll = Input.mouseScrollDelta.y * scrollMul;
            float delta = keyboard * rotationSpeed * speedMul * Time.deltaTime + scroll;

            if (Mathf.Abs(delta) < 1e-5f)
            {
                return;
            }

            float nextAngle = _selectedOptical.TangentAngleDegrees + delta;
            if (snapMode && Mathf.Abs(scroll) > 1e-4f)
            {
                nextAngle = Mathf.Round(nextAngle / 5f) * 5f;
            }

            _selectedOptical.SetTangentAngle(nextAngle);
        }

        private void HandleReset()
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                ResetMirrors();
            }
        }

        private Vector2 ResolveCollisionFreePosition(IInteractableOptical moving, Vector2 fromPos, Vector2 toPos)
        {
            if (!CollidesWithObstacles(moving, fromPos, toPos))
            {
                return toPos;
            }

            Vector2 tryX = new Vector2(toPos.x, fromPos.y);
            if (!CollidesWithObstacles(moving, fromPos, tryX))
            {
                return tryX;
            }

            Vector2 tryZ = new Vector2(fromPos.x, toPos.y);
            if (!CollidesWithObstacles(moving, fromPos, tryZ))
            {
                return tryZ;
            }

            return fromPos;
        }

        private bool CollidesWithObstacles(IInteractableOptical moving, Vector2 fromPos, Vector2 candidatePos)
        {
            float clearance = Mathf.Min(0.68f, moving.CollisionRadius * 0.55f);

            // Prevent passing through or overlapping interior absorber walls
            IReadOnlyList<AbsorberSurface> absorbers = OpticalSceneRegistry.Absorbers;
            for (int i = 0; i < absorbers.Count; i++)
            {
                AbsorberSurface blocker = absorbers[i];
                if (blocker == null || !blocker.isActiveAndEnabled) continue;
                Segment2D seg = blocker.Segment;
                if (OpticsMath2D.DistancePointToSegment(candidatePos, seg) < clearance)
                {
                    return true;
                }

                if (SegmentsCross(fromPos, candidatePos, seg.A, seg.B))
                {
                    return true;
                }
            }

            // Prevent overlapping receivers or hazards
            IReadOnlyList<LightReceiver> receivers = OpticalSceneRegistry.Receivers;
            for (int i = 0; i < receivers.Count; i++)
            {
                LightReceiver rec = receivers[i];
                if (rec == null || !rec.isActiveAndEnabled) continue;
                if (Vector2.Distance(candidatePos, OpticsPlaneXZ.ToPlane(rec.transform.position)) < rec.Radius + 0.42f)
                {
                    return true;
                }
            }

            IReadOnlyList<HazardCore> hazards = OpticalSceneRegistry.Hazards;
            for (int i = 0; i < hazards.Count; i++)
            {
                HazardCore haz = hazards[i];
                if (haz == null || !haz.isActiveAndEnabled) continue;
                if (Vector2.Distance(candidatePos, OpticsPlaneXZ.ToPlane(haz.transform.position)) < haz.Radius + 0.42f)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool SegmentsCross(Vector2 p1, Vector2 p2, Vector2 q1, Vector2 q2)
        {
            Vector2 dp = p2 - p1;
            if (dp.sqrMagnitude < 1e-8f) return false;
            Vector2 dq = q2 - q1;
            float den = OpticsMath2D.Cross(dp, dq);
            if (Mathf.Abs(den) < 1e-6f) return false;
            Vector2 diff = q1 - p1;
            float t = OpticsMath2D.Cross(diff, dq) / den;
            float u = OpticsMath2D.Cross(diff, dp) / den;
            return t >= 0f && t <= 1f && u >= -0.05f && u <= 1.05f;
        }

        private IInteractableOptical FindNearestInteractable(Vector2 point, out float nearestDistance)
        {
            IInteractableOptical nearest = null;
            nearestDistance = float.PositiveInfinity;

            IReadOnlyList<IInteractableOptical> list = OpticalSceneRegistry.Interactables;
            for (int index = 0; index < list.Count; index++)
            {
                IInteractableOptical item = list[index];
                if (item == null || item.MovementMode == OpticalMovementMode.Locked)
                {
                    continue;
                }

                if (!item.HitTest(point, selectionRadius, out float dist))
                {
                    continue;
                }

                if (dist < nearestDistance)
                {
                    nearest = item;
                    nearestDistance = dist;
                }
            }

            return nearest;
        }

        private bool TryGetPointerOnPlane(out Vector2 point)
        {
            Ray pointerRay = interactionCamera.ScreenPointToRay(Input.mousePosition);
            if (Mathf.Abs(pointerRay.direction.y) < 1e-6f)
            {
                point = default;
                return false;
            }

            float distance = (interactionPlaneHeight - pointerRay.origin.y) / pointerRay.direction.y;
            if (distance <= 0f)
            {
                point = default;
                return false;
            }

            Vector3 worldPoint = pointerRay.GetPoint(distance);
            point = OpticsPlaneXZ.ToPlane(worldPoint);
            return true;
        }

        private void Select(IInteractableOptical optical)
        {
            if (ReferenceEquals(_selectedOptical, optical))
            {
                return;
            }

            _selectedOptical = optical;
            if (_selectedOptical != null)
            {
                _audio?.PlaySelect();
            }
        }
    }
}
