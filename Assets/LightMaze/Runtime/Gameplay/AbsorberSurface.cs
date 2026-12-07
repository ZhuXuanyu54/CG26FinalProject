using LightMaze.Optics;
using UnityEngine;

namespace LightMaze.Gameplay
{
    public sealed class AbsorberSurface : MonoBehaviour
    {
        [SerializeField, Min(0.05f)] private float length = 5f;

        public EntityId ElementId => this.GetEntityId();

        public Segment2D Segment => OpticsPlaneXZ.CenteredSegment(transform, length);

        private void OnEnable()
        {
            OpticalSceneRegistry.Register(this);
        }

        private void OnDisable()
        {
            OpticalSceneRegistry.Unregister(this);
        }

        public void Configure(float newLength)
        {
            length = Mathf.Max(0.05f, newLength);
        }

        public OpticalElement2D CreateElement()
        {
            return OpticalElement2D.Absorber(ElementId, Segment);
        }
    }
}

