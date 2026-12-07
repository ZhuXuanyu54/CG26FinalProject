using LightMaze.Optics;
using NUnit.Framework;
using UnityEngine;

namespace LightMaze.Tests
{
    public sealed class OpticsMathTests
    {
        [Test]
        public void RaySegmentIntersection_ReturnsFiniteSegmentHit()
        {
            OpticalRay2D ray = new OpticalRay2D(Vector2.zero, Vector2.right);
            Segment2D segment = new Segment2D(new Vector2(5f, -1f), new Vector2(5f, 1f));

            bool hit = OpticsMath2D.TryIntersectRaySegment(
                ray,
                segment,
                1e-4f,
                20f,
                1e-6f,
                1e-5f,
                out Vector2 point,
                out _,
                out float distance);

            Assert.That(hit, Is.True);
            Assert.That(distance, Is.EqualTo(5f).Within(1e-5f));
            Assert.That(point.x, Is.EqualTo(5f).Within(1e-5f));
            Assert.That(point.y, Is.EqualTo(0f).Within(1e-5f));
        }

        [Test]
        public void RaySegmentIntersection_RejectsHitOutsideFiniteSegment()
        {
            OpticalRay2D ray = new OpticalRay2D(new Vector2(0f, 3f), Vector2.right);
            Segment2D segment = new Segment2D(new Vector2(5f, -1f), new Vector2(5f, 1f));

            bool hit = OpticsMath2D.TryIntersectRaySegment(
                ray,
                segment,
                1e-4f,
                20f,
                1e-6f,
                1e-5f,
                out _,
                out _,
                out _);

            Assert.That(hit, Is.False);
        }

        [Test]
        public void Reflect_UsesExplicitReflectionFormula()
        {
            Vector2 incident = new Vector2(1f, -1f).normalized;
            Vector2 reflected = OpticsMath2D.Reflect(incident, Vector2.up);

            Assert.That(reflected.x, Is.EqualTo(0.7071067f).Within(1e-5f));
            Assert.That(reflected.y, Is.EqualTo(0.7071067f).Within(1e-5f));
        }

        [Test]
        public void RayCircleIntersection_ReturnsNearSideOfReceiver()
        {
            OpticalRay2D ray = new OpticalRay2D(Vector2.zero, Vector2.right);
            Circle2D receiver = new Circle2D(new Vector2(4f, 0f), 0.5f);

            bool hit = OpticsMath2D.TryIntersectRayCircle(
                ray,
                receiver,
                1e-4f,
                20f,
                out Vector2 point,
                out _,
                out float distance);

            Assert.That(hit, Is.True);
            Assert.That(distance, Is.EqualTo(3.5f).Within(1e-5f));
            Assert.That(point.x, Is.EqualTo(3.5f).Within(1e-5f));
        }

        [Test]
        public void TryRefract_SatisfiesSnellsLawAndTotalInternalReflection()
        {
            // Entering glass (n = 1.5, eta = 1 / 1.5) at 30 deg from normal (0, 1)
            float rad30 = 30f * Mathf.Deg2Rad;
            Vector2 incident = new Vector2(Mathf.Sin(rad30), -Mathf.Cos(rad30));
            bool ok = OpticsMath2D.TryRefract(incident, Vector2.up, 1f / 1.5f, out Vector2 refracted);

            Assert.That(ok, Is.True);
            float expectedSinT = Mathf.Sin(rad30) / 1.5f;
            Assert.That(refracted.x, Is.EqualTo(expectedSinT).Within(1e-5f));
            Assert.That(refracted.y, Is.LessThan(0f));

            // Exiting glass (n = 1.5, eta = 1.5) at 60 deg (> critical angle ~41.8 deg) -> TIR!
            float rad60 = 60f * Mathf.Deg2Rad;
            Vector2 steepInternal = new Vector2(Mathf.Sin(rad60), -Mathf.Cos(rad60));
            bool exited = OpticsMath2D.TryRefract(steepInternal, Vector2.up, 1.5f, out _);
            Assert.That(exited, Is.False);
        }

        [Test]
        public void FresnelSchlick_IncreasesReflectanceAtGrazingAngles()
        {
            float normalR = OpticsMath2D.FresnelSchlick(Vector2.down, Vector2.up, 0.10f, 0.98f);
            Vector2 grazing = new Vector2(0.99f, -0.10f).normalized;
            float grazingR = OpticsMath2D.FresnelSchlick(grazing, Vector2.up, 0.10f, 0.98f);

            Assert.That(normalR, Is.EqualTo(0.10f).Within(1e-5f));
            Assert.That(grazingR, Is.GreaterThan(0.40f));
            Assert.That(grazingR, Is.LessThanOrEqualTo(0.98f));
        }
    }
}
