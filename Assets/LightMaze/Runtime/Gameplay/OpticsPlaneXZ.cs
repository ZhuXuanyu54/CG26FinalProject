using LightMaze.Optics;
using UnityEngine;

namespace LightMaze.Gameplay
{
    public static class OpticsPlaneXZ
    {
        public static Vector2 ToPlane(Vector3 worldPoint)
        {
            return new Vector2(worldPoint.x, worldPoint.z);
        }

        public static Segment2D CenteredSegment(Transform surface, float length)
        {
            Vector2 center = ToPlane(surface.position);
            Vector2 half = ToPlane(surface.right).normalized * (length * 0.5f);
            return new Segment2D(center - half, center + half);
        }

        public static Vector3 ToWorld(Vector2 planePoint, float height)
        {
            return new Vector3(planePoint.x, height, planePoint.y);
        }
    }
}

