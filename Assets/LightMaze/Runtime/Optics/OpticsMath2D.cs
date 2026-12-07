using UnityEngine;

namespace LightMaze.Optics
{
    public static class OpticsMath2D
    {
        public static float Cross(Vector2 a, Vector2 b)
        {
            return a.x * b.y - a.y * b.x;
        }

        public static Vector2 Reflect(Vector2 incident, Vector2 normal)
        {
            Vector2 unitIncident = incident.normalized;
            Vector2 unitNormal = normal.normalized;
            Vector2 reflected = unitIncident - 2f * Vector2.Dot(unitIncident, unitNormal) * unitNormal;
            return reflected.normalized;
        }

        public static bool TryRefract(
            Vector2 incident,
            Vector2 normal,
            float eta,
            out Vector2 refracted)
        {
            Vector2 unitIncident = incident.normalized;
            Vector2 unitNormal = normal.normalized;
            if (Vector2.Dot(unitIncident, unitNormal) > 0f)
            {
                unitNormal = -unitNormal;
            }

            float cosI = -Vector2.Dot(unitIncident, unitNormal);
            float sin2T = eta * eta * Mathf.Max(0f, 1f - cosI * cosI);
            if (sin2T > 1f)
            {
                refracted = default;
                return false;
            }

            float cosT = Mathf.Sqrt(Mathf.Max(0f, 1f - sin2T));
            refracted = (eta * unitIncident + (eta * cosI - cosT) * unitNormal).normalized;
            return true;
        }

        public static float FresnelSchlick(
            Vector2 incident,
            Vector2 normal,
            float r0,
            float maxReflectivity = 1f)
        {
            float cosTheta = Mathf.Clamp01(Mathf.Abs(Vector2.Dot(incident.normalized, normal.normalized)));
            float maxR = Mathf.Clamp01(maxReflectivity);
            float clampedR0 = Mathf.Clamp(r0, 0f, maxR);
            float fresnel = clampedR0 + (maxR - clampedR0) * Mathf.Pow(1f - cosTheta, 5f);
            return Mathf.Clamp(fresnel, 0f, maxR);
        }

        public static bool TryIntersectRaySegment(
            OpticalRay2D ray,
            Segment2D segment,
            float minDistance,
            float maxDistance,
            float parallelEpsilon,
            float endpointEpsilon,
            out Vector2 point,
            out Vector2 normal,
            out float distance)
        {
            return TryIntersectRaySegment(
                ray,
                segment,
                minDistance,
                maxDistance,
                parallelEpsilon,
                endpointEpsilon,
                out point,
                out normal,
                out distance,
                out _);
        }

        public static bool TryIntersectRaySegment(
            OpticalRay2D ray,
            Segment2D segment,
            float minDistance,
            float maxDistance,
            float parallelEpsilon,
            float endpointEpsilon,
            out Vector2 point,
            out Vector2 normal,
            out float distance,
            out float segmentParameter)
        {
            Vector2 segmentDelta = segment.Delta;
            float denominator = Cross(ray.Direction, segmentDelta);

            if (segmentDelta.sqrMagnitude < parallelEpsilon * parallelEpsilon ||
                Mathf.Abs(denominator) <= parallelEpsilon * Mathf.Max(1f, segmentDelta.magnitude))
            {
                point = default;
                normal = default;
                distance = 0f;
                segmentParameter = 0f;
                return false;
            }

            Vector2 originToA = segment.A - ray.Origin;
            float rayDistance = Cross(originToA, segmentDelta) / denominator;
            float rawParameter = Cross(originToA, ray.Direction) / denominator;

            if (rayDistance <= minDistance || rayDistance > maxDistance ||
                rawParameter < -endpointEpsilon || rawParameter > 1f + endpointEpsilon)
            {
                point = default;
                normal = default;
                distance = 0f;
                segmentParameter = 0f;
                return false;
            }

            distance = rayDistance;
            segmentParameter = Mathf.Clamp01(rawParameter);
            point = ray.GetPoint(rayDistance);
            normal = new Vector2(-segmentDelta.y, segmentDelta.x).normalized;
            return true;
        }

        public static bool TryIntersectRayPrism(
            OpticalRay2D ray,
            Prism2D prism,
            float minDistance,
            float maxDistance,
            float parallelEpsilon,
            float endpointEpsilon,
            out Vector2 point,
            out Vector2 outwardNormal,
            out float distance)
        {
            bool found = false;
            distance = maxDistance;
            point = default;
            outwardNormal = default;

            for (int edgeIndex = 0; edgeIndex < 3; edgeIndex++)
            {
                Segment2D edge = prism.GetEdge(edgeIndex);
                if (!TryIntersectRaySegment(
                    ray,
                    edge,
                    minDistance,
                    maxDistance,
                    parallelEpsilon,
                    endpointEpsilon,
                    out Vector2 hitPoint,
                    out Vector2 edgeNormal,
                    out float hitDistance,
                    out _))
                {
                    continue;
                }

                if (found && hitDistance >= distance)
                {
                    continue;
                }

                Vector2 mid = (edge.A + edge.B) * 0.5f;
                if (Vector2.Dot(mid - prism.Center, edgeNormal) < 0f)
                {
                    edgeNormal = -edgeNormal;
                }

                found = true;
                distance = hitDistance;
                point = hitPoint;
                outwardNormal = edgeNormal;
            }

            return found;
        }

        public static void MapPortalRay(
            float segmentParameter,
            Vector2 incidentDirection,
            Segment2D entry,
            Segment2D exit,
            float originBias,
            out Vector2 exitPoint,
            out Vector2 exitCalculationOrigin,
            out Vector2 exitDirection)
        {
            float u = Mathf.Clamp01(segmentParameter);
            exitPoint = Vector2.Lerp(exit.A, exit.B, u);

            Vector2 inT = entry.Delta.sqrMagnitude > 1e-10f ? entry.Delta.normalized : Vector2.right;
            Vector2 inN = new Vector2(-inT.y, inT.x);
            Vector2 outT = exit.Delta.sqrMagnitude > 1e-10f ? exit.Delta.normalized : Vector2.right;
            Vector2 outN = new Vector2(-outT.y, outT.x);

            Vector2 dir = incidentDirection.normalized;
            float dt = Vector2.Dot(dir, inT);
            float dn = Vector2.Dot(dir, inN);

            Vector2 mapped = dt * outT + dn * outN;
            exitDirection = mapped.sqrMagnitude > 1e-10f ? mapped.normalized : dir;
            exitCalculationOrigin = exitPoint + exitDirection * originBias;
        }

        public static bool TryIntersectRayCircle(
            OpticalRay2D ray,
            Circle2D circle,
            float minDistance,
            float maxDistance,
            out Vector2 point,
            out Vector2 normal,
            out float distance)
        {
            Vector2 offset = ray.Origin - circle.Center;
            float projected = Vector2.Dot(offset, ray.Direction);
            float constant = Vector2.Dot(offset, offset) - circle.Radius * circle.Radius;
            float discriminant = projected * projected - constant;
            float discriminantTolerance = 1e-6f * Mathf.Max(1f, circle.Radius * circle.Radius);

            if (circle.Radius <= 0f || discriminant < -discriminantTolerance)
            {
                point = default;
                normal = default;
                distance = 0f;
                return false;
            }

            discriminant = Mathf.Max(0f, discriminant);
            float root = Mathf.Sqrt(discriminant);
            float candidate = -projected - root;
            if (candidate <= minDistance)
            {
                candidate = -projected + root;
            }

            if (candidate <= minDistance || candidate > maxDistance)
            {
                point = default;
                normal = default;
                distance = 0f;
                return false;
            }

            distance = candidate;
            point = ray.GetPoint(candidate);
            normal = (point - circle.Center).normalized;
            return true;
        }

        public static float DistancePointToSegment(Vector2 point, Segment2D segment)
        {
            Vector2 delta = segment.Delta;
            if (delta.sqrMagnitude < 1e-12f)
            {
                return Vector2.Distance(point, segment.A);
            }

            float parameter = Mathf.Clamp01(Vector2.Dot(point - segment.A, delta) / delta.sqrMagnitude);
            Vector2 closest = segment.A + delta * parameter;
            return Vector2.Distance(point, closest);
        }
    }
}
