using LightMaze.Optics;
using UnityEngine;

namespace LightMaze.Gameplay
{
    public sealed class ColorFilterSurface : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float length = 2.0f;
        [SerializeField] private OpticalColorMask passMask = OpticalColorMask.Red;
        [SerializeField, Range(0f, 1f)] private float transmissivity = 0.92f;

        public EntityId ElementId => this.GetEntityId();
        public float Length => length;
        public OpticalColorMask PassMask => passMask;
        public float Transmissivity => transmissivity;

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

        private void OnEnable()
        {
            OpticalSceneRegistry.Register(this);
        }

        private void OnDisable()
        {
            OpticalSceneRegistry.Unregister(this);
        }

        public void Configure(float newLength, OpticalColorMask newPassMask, float newTransmissivity = 0.92f)
        {
            length = Mathf.Max(0.1f, newLength);
            passMask = newPassMask;
            transmissivity = Mathf.Clamp01(newTransmissivity);
        }

        public OpticalElement2D CreateElement()
        {
            return OpticalElement2D.ColorFilter(ElementId, Segment, passMask, transmissivity);
        }
    }
}
