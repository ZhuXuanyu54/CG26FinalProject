using UnityEngine;

namespace LightMaze.Gameplay
{
    public enum OpticalMovementMode
    {
        Free,
        RotateOnly,
        Rail,
        Locked
    }

    public enum MirrorVariant
    {
        Standard,
        BeamSplitter,
        Fresnel
    }

    public interface IInteractableOptical
    {
        EntityId ElementId { get; }
        Transform Transform { get; }
        OpticalMovementMode MovementMode { get; }
        bool CanMove { get; }
        bool CanRotate { get; }
        Vector2 Position2D { get; }
        float TangentAngleDegrees { get; }
        float InteractionRadius { get; }
        float CollisionRadius { get; }
        Vector2 RailStart { get; }
        Vector2 RailEnd { get; }
        bool HasSolutionHint { get; }
        Vector2 SolutionPosition { get; }
        float SolutionAngleDegrees { get; }
        string DisplayTitle { get; }
        string DisplayMetrics { get; }
        bool HitTest(Vector2 planePoint, float selectionMargin, out float distance);
        void SetPosition(Vector2 planePosition);
        void SetTangentAngle(float angleDegrees);
        void ResetToInitialPose();
    }
}
