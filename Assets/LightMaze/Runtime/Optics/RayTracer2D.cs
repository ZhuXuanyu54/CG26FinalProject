using System.Collections.Generic;
using UnityEngine;

namespace LightMaze.Optics
{
    public static class RayTracer2D
    {
        private struct RayBranch
        {
            public Vector2 VisibleStart;
            public Vector2 CalculationOrigin;
            public Vector2 Direction;
            public float RemainingDistance;
            public float Intensity;
            public int Reflections;
            public int Interactions;
            public OpticalColorMask ColorMask;
        }

        private static readonly Queue<RayBranch> BranchQueue = new Queue<RayBranch>(32);

        public static void Trace(
            OpticalRay2D initialRay,
            IReadOnlyList<OpticalElement2D> elements,
            RayTraceSettings settings,
            RayTraceResult result)
        {
            result.Reset();
            BranchQueue.Clear();

            float initialIntensity = Mathf.Max(0f, settings.InitialIntensity);
            float attenuation = Mathf.Max(0f, settings.DistanceAttenuation);
            float minimumIntensity = Mathf.Max(0f, settings.MinIntensity);
            int maxInteractions = settings.MaxInteractions > 0
                ? settings.MaxInteractions
                : Mathf.Max(16, settings.MaxReflections * 3 + 6);
            int maxBranches = settings.MaxBranches > 0 ? settings.MaxBranches : 32;
            OpticalColorMask startColor = settings.InitialColorMask == OpticalColorMask.None
                ? OpticalColorMask.White
                : settings.InitialColorMask;

            if (initialIntensity <= minimumIntensity)
            {
                result.TerminationReason = RayTerminationReason.IntensityDepleted;
                return;
            }

            BranchQueue.Enqueue(new RayBranch
            {
                VisibleStart = initialRay.Origin,
                CalculationOrigin = initialRay.Origin,
                Direction = initialRay.Direction,
                RemainingDistance = Mathf.Max(0f, settings.MaxPathLength),
                Intensity = initialIntensity,
                Reflections = 0,
                Interactions = 0,
                ColorMask = startColor
            });

            int branchesProcessed = 0;
            bool anyReceiverHit = false;
            bool anyHazardHit = false;
            RayTerminationReason lastReason = RayTerminationReason.None;

            while (BranchQueue.Count > 0 && branchesProcessed < maxBranches)
            {
                RayBranch branch = BranchQueue.Dequeue();
                branchesProcessed++;

                while (branch.RemainingDistance > settings.MinHitDistance)
                {
                    float calculationOffset = Vector2.Distance(branch.VisibleStart, branch.CalculationOrigin);
                    float searchDistance = branch.RemainingDistance - calculationOffset;
                    if (searchDistance <= settings.MinHitDistance)
                    {
                        Vector2 budgetEnd = branch.VisibleStart + branch.Direction * branch.RemainingDistance;
                        float endIntensity = Attenuate(branch.Intensity, attenuation, branch.RemainingDistance);
                        result.AddSegment(new BeamSegment2D(
                            branch.VisibleStart,
                            budgetEnd,
                            branch.Reflections,
                            EntityId.None,
                            branch.Intensity,
                            endIntensity,
                            branch.ColorMask));
                        lastReason = RayTerminationReason.MaxDistance;
                        result.ReflectionCount = Mathf.Max(result.ReflectionCount, branch.Reflections);
                        break;
                    }

                    OpticalRay2D ray = new OpticalRay2D(branch.CalculationOrigin, branch.Direction);
                    if (!TryFindNearestHit(ray, elements, searchDistance, settings, out OpticalHit2D hit))
                    {
                        Vector2 end = branch.VisibleStart + branch.Direction * branch.RemainingDistance;
                        float endIntensity = Attenuate(branch.Intensity, attenuation, branch.RemainingDistance);
                        result.AddSegment(new BeamSegment2D(
                            branch.VisibleStart,
                            end,
                            branch.Reflections,
                            EntityId.None,
                            branch.Intensity,
                            endIntensity,
                            branch.ColorMask));
                        lastReason = RayTerminationReason.Escaped;
                        result.ReflectionCount = Mathf.Max(result.ReflectionCount, branch.Reflections);
                        break;
                    }

                    float visibleDistance = Vector2.Distance(branch.VisibleStart, hit.Point);
                    float hitIntensity = Attenuate(branch.Intensity, attenuation, visibleDistance);
                    result.AddSegment(new BeamSegment2D(
                        branch.VisibleStart,
                        hit.Point,
                        branch.Reflections,
                        hit.ElementId,
                        branch.Intensity,
                        hitIntensity,
                        branch.ColorMask));
                    branch.RemainingDistance -= visibleDistance;

                    if (hit.Kind == OpticalElementKind.Receiver)
                    {
                        result.AddReceiverHit(hit.ElementId, hitIntensity, branch.ColorMask);
                        result.AddHotspot(new BeamHotspot2D(
                            hit.Point,
                            hit.Normal,
                            hitIntensity,
                            branch.ColorMask,
                            hit.Kind));
                        anyReceiverHit = true;
                        lastReason = RayTerminationReason.ReceiverHit;
                        result.ReflectionCount = Mathf.Max(result.ReflectionCount, branch.Reflections);
                        break;
                    }

                    if (hit.Kind == OpticalElementKind.Hazard)
                    {
                        result.AddHazardHit(hit.ElementId, hitIntensity);
                        result.AddHotspot(new BeamHotspot2D(
                            hit.Point,
                            hit.Normal,
                            hitIntensity,
                            OpticalColorMask.Red,
                            hit.Kind));
                        anyHazardHit = true;
                        lastReason = RayTerminationReason.HazardHit;
                        result.ReflectionCount = Mathf.Max(result.ReflectionCount, branch.Reflections);
                        break;
                    }

                    if (hit.Kind == OpticalElementKind.Absorber)
                    {
                        result.AddHotspot(new BeamHotspot2D(
                            hit.Point,
                            hit.Normal,
                            hitIntensity * 0.45f,
                            branch.ColorMask,
                            hit.Kind));
                        lastReason = RayTerminationReason.Absorbed;
                        result.ReflectionCount = Mathf.Max(result.ReflectionCount, branch.Reflections);
                        break;
                    }

                    if (branch.Interactions >= maxInteractions)
                    {
                        lastReason = RayTerminationReason.MaxReflections;
                        result.ReflectionCount = Mathf.Max(result.ReflectionCount, branch.Reflections);
                        break;
                    }

                    if (hit.Kind == OpticalElementKind.Mirror ||
                        hit.Kind == OpticalElementKind.FresnelMirror)
                    {
                        if (branch.Reflections >= settings.MaxReflections)
                        {
                            lastReason = RayTerminationReason.MaxReflections;
                            result.ReflectionCount = Mathf.Max(result.ReflectionCount, branch.Reflections);
                            break;
                        }

                        float reflectivity = hit.Kind == OpticalElementKind.FresnelMirror
                            ? OpticsMath2D.FresnelSchlick(
                                branch.Direction,
                                hit.Normal,
                                hit.Element.FresnelR0,
                                hit.Reflectivity)
                            : hit.Reflectivity;

                        float nextIntensity = hitIntensity * reflectivity;
                        branch.Reflections++;
                        branch.Interactions++;
                        result.ReflectionCount = Mathf.Max(result.ReflectionCount, branch.Reflections);
                        result.AddHotspot(new BeamHotspot2D(
                            hit.Point,
                            hit.Normal,
                            hitIntensity,
                            branch.ColorMask,
                            hit.Kind));

                        if (nextIntensity <= minimumIntensity)
                        {
                            lastReason = RayTerminationReason.IntensityDepleted;
                            break;
                        }

                        branch.Intensity = nextIntensity;
                        branch.Direction = OpticsMath2D.Reflect(branch.Direction, hit.Normal);
                        branch.VisibleStart = hit.Point;
                        branch.CalculationOrigin = hit.Point + branch.Direction * settings.OriginBias;
                        continue;
                    }

                    if (hit.Kind == OpticalElementKind.BeamSplitter)
                    {
                        result.SplitCount++;
                        result.AddHotspot(new BeamHotspot2D(
                            hit.Point,
                            hit.Normal,
                            hitIntensity,
                            branch.ColorMask,
                            hit.Kind));

                        float transmittedIntensity = hitIntensity * hit.Element.Transmissivity;
                        float reflectedIntensity = hitIntensity * hit.Reflectivity;

                        bool canReflect = branch.Reflections < settings.MaxReflections &&
                                          reflectedIntensity > minimumIntensity;
                        bool canTransmit = transmittedIntensity > minimumIntensity;

                        if (canReflect && canTransmit &&
                            branchesProcessed + BranchQueue.Count < maxBranches)
                        {
                            Vector2 reflDir = OpticsMath2D.Reflect(branch.Direction, hit.Normal);
                            BranchQueue.Enqueue(new RayBranch
                            {
                                VisibleStart = hit.Point,
                                CalculationOrigin = hit.Point + reflDir * settings.OriginBias,
                                Direction = reflDir,
                                RemainingDistance = branch.RemainingDistance,
                                Intensity = reflectedIntensity,
                                Reflections = branch.Reflections + 1,
                                Interactions = branch.Interactions + 1,
                                ColorMask = branch.ColorMask
                            });
                            result.ReflectionCount = Mathf.Max(result.ReflectionCount, branch.Reflections + 1);
                        }

                        if (canTransmit)
                        {
                            branch.Intensity = transmittedIntensity;
                            branch.Interactions++;
                            branch.VisibleStart = hit.Point;
                            branch.CalculationOrigin = hit.Point + branch.Direction * settings.OriginBias;
                            continue;
                        }

                        if (canReflect)
                        {
                            branch.Reflections++;
                            branch.Interactions++;
                            branch.Intensity = reflectedIntensity;
                            branch.Direction = OpticsMath2D.Reflect(branch.Direction, hit.Normal);
                            branch.VisibleStart = hit.Point;
                            branch.CalculationOrigin = hit.Point + branch.Direction * settings.OriginBias;
                            result.ReflectionCount = Mathf.Max(result.ReflectionCount, branch.Reflections);
                            continue;
                        }

                        lastReason = branch.Reflections >= settings.MaxReflections
                            ? RayTerminationReason.MaxReflections
                            : RayTerminationReason.IntensityDepleted;
                        break;
                    }

                    if (hit.Kind == OpticalElementKind.ColorFilter)
                    {
                        OpticalColorMask filtered = branch.ColorMask & hit.Element.ColorMask;
                        result.AddHotspot(new BeamHotspot2D(
                            hit.Point,
                            hit.Normal,
                            hitIntensity,
                            filtered == OpticalColorMask.None ? branch.ColorMask : filtered,
                            hit.Kind));

                        if (filtered == OpticalColorMask.None)
                        {
                            lastReason = RayTerminationReason.Absorbed;
                            break;
                        }

                        float transmitted = hitIntensity * hit.Element.Transmissivity;
                        if (transmitted <= minimumIntensity)
                        {
                            lastReason = RayTerminationReason.IntensityDepleted;
                            break;
                        }

                        branch.ColorMask = filtered;
                        branch.Intensity = transmitted;
                        branch.Interactions++;
                        branch.VisibleStart = hit.Point;
                        branch.CalculationOrigin = hit.Point + branch.Direction * settings.OriginBias;
                        continue;
                    }

                    if (hit.Kind == OpticalElementKind.Portal)
                    {
                        float portalIntensity = hitIntensity * hit.Reflectivity;
                        result.AddHotspot(new BeamHotspot2D(
                            hit.Point,
                            hit.Normal,
                            hitIntensity,
                            branch.ColorMask,
                            hit.Kind));

                        if (portalIntensity <= minimumIntensity)
                        {
                            lastReason = RayTerminationReason.IntensityDepleted;
                            break;
                        }

                        OpticsMath2D.MapPortalRay(
                            hit.SegmentParameter,
                            branch.Direction,
                            hit.Element.Segment,
                            hit.Element.ExitSegment,
                            settings.OriginBias,
                            out Vector2 exitPoint,
                            out Vector2 exitCalcOrigin,
                            out Vector2 exitDir);

                        result.AddHotspot(new BeamHotspot2D(
                            exitPoint,
                            exitDir,
                            portalIntensity,
                            branch.ColorMask,
                            hit.Kind));

                        branch.Intensity = portalIntensity;
                        branch.Interactions++;
                        branch.Direction = exitDir;
                        branch.VisibleStart = exitPoint;
                        branch.CalculationOrigin = exitCalcOrigin;
                        continue;
                    }

                    if (hit.Kind == OpticalElementKind.Prism)
                    {
                        bool entering = Vector2.Dot(branch.Direction, hit.Normal) < 0f;
                        float surfaceGain = entering ? hit.Element.Prism.Transmittance : 1f;
                        int channelCount = OpticalColorUtility.CountPrimaryChannels(branch.ColorMask);

                        if (entering && channelCount > 1)
                        {
                            float perChannelIntensity = (hitIntensity * surfaceGain) / channelCount;
                            if (perChannelIntensity <= minimumIntensity)
                            {
                                lastReason = RayTerminationReason.IntensityDepleted;
                                break;
                            }

                            result.AddHotspot(new BeamHotspot2D(
                                hit.Point,
                                hit.Normal,
                                hitIntensity,
                                OpticalColorMask.White,
                                hit.Kind));

                            OpticalColorMask[] primaries =
                            {
                                OpticalColorMask.Red,
                                OpticalColorMask.Green,
                                OpticalColorMask.Blue
                            };

                            // Snapshot incoming branch state before mutating branch for the first channel
                            Vector2 incomingDir = branch.Direction;
                            OpticalColorMask incomingMask = branch.ColorMask;
                            float incomingRemaining = branch.RemainingDistance;
                            int incomingReflections = branch.Reflections;
                            int incomingInteractions = branch.Interactions;

                            bool continuedSelf = false;
                            for (int p = 0; p < primaries.Length; p++)
                            {
                                OpticalColorMask ch = primaries[p];
                                if ((incomingMask & ch) == 0)
                                {
                                    continue;
                                }

                                float ior = hit.Element.Prism.GetIor(ch);
                                bool refracted = OpticsMath2D.TryRefract(
                                    incomingDir,
                                    hit.Normal,
                                    1f / ior,
                                    out Vector2 nextDir);
                                if (refracted)
                                {
                                    result.RefractionCount++;
                                }
                                else
                                {
                                    nextDir = OpticsMath2D.Reflect(incomingDir, hit.Normal);
                                    result.TotalInternalReflectionCount++;
                                }

                                if (!continuedSelf)
                                {
                                    continuedSelf = true;
                                    branch.ColorMask = ch;
                                    branch.Intensity = perChannelIntensity;
                                    branch.Direction = nextDir;
                                    branch.Interactions = incomingInteractions + 1;
                                    branch.VisibleStart = hit.Point;
                                    branch.CalculationOrigin = hit.Point + nextDir * settings.OriginBias;
                                }
                                else if (branchesProcessed + BranchQueue.Count < maxBranches)
                                {
                                    BranchQueue.Enqueue(new RayBranch
                                    {
                                        VisibleStart = hit.Point,
                                        CalculationOrigin = hit.Point + nextDir * settings.OriginBias,
                                        Direction = nextDir,
                                        RemainingDistance = incomingRemaining,
                                        Intensity = perChannelIntensity,
                                        Reflections = incomingReflections,
                                        Interactions = incomingInteractions + 1,
                                        ColorMask = ch
                                    });
                                }
                            }

                            continue;
                        }

                        float singleIntensity = hitIntensity * surfaceGain;
                        if (singleIntensity <= minimumIntensity)
                        {
                            lastReason = RayTerminationReason.IntensityDepleted;
                            break;
                        }

                        float singleIor = hit.Element.Prism.GetIor(branch.ColorMask);
                        float eta = entering ? (1f / singleIor) : singleIor;
                        bool okRefract = OpticsMath2D.TryRefract(
                            branch.Direction,
                            hit.Normal,
                            eta,
                            out Vector2 outDir);
                        if (okRefract)
                        {
                            result.RefractionCount++;
                        }
                        else
                        {
                            outDir = OpticsMath2D.Reflect(branch.Direction, hit.Normal);
                            result.TotalInternalReflectionCount++;
                        }

                        result.AddHotspot(new BeamHotspot2D(
                            hit.Point,
                            hit.Normal,
                            hitIntensity,
                            branch.ColorMask,
                            hit.Kind,
                            !okRefract));

                        branch.Intensity = singleIntensity;
                        branch.Direction = outDir;
                        branch.Interactions++;
                        branch.VisibleStart = hit.Point;
                        branch.CalculationOrigin = hit.Point + outDir * settings.OriginBias;
                        continue;
                    }

                    lastReason = RayTerminationReason.Absorbed;
                    break;
                }
            }

            if (anyReceiverHit)
            {
                result.TerminationReason = RayTerminationReason.ReceiverHit;
            }
            else if (anyHazardHit)
            {
                result.TerminationReason = RayTerminationReason.HazardHit;
            }
            else
            {
                result.TerminationReason = lastReason;
            }
        }

        private static bool TryFindNearestHit(
            OpticalRay2D ray,
            IReadOnlyList<OpticalElement2D> elements,
            float maxDistance,
            RayTraceSettings settings,
            out OpticalHit2D nearestHit)
        {
            bool found = false;
            float nearestDistance = maxDistance;
            nearestHit = default;

            for (int index = 0; index < elements.Count; index++)
            {
                OpticalElement2D element = elements[index];
                bool intersects;
                Vector2 point;
                Vector2 normal;
                float distance;
                float segmentParameter = 0.5f;

                if (element.Kind == OpticalElementKind.Receiver ||
                    element.Kind == OpticalElementKind.Hazard)
                {
                    intersects = OpticsMath2D.TryIntersectRayCircle(
                        ray,
                        element.Circle,
                        settings.MinHitDistance,
                        maxDistance,
                        out point,
                        out normal,
                        out distance);
                }
                else if (element.Kind == OpticalElementKind.Prism)
                {
                    intersects = OpticsMath2D.TryIntersectRayPrism(
                        ray,
                        element.Prism,
                        settings.MinHitDistance,
                        maxDistance,
                        settings.ParallelEpsilon,
                        settings.EndpointEpsilon,
                        out point,
                        out normal,
                        out distance);
                }
                else
                {
                    intersects = OpticsMath2D.TryIntersectRaySegment(
                        ray,
                        element.Segment,
                        settings.MinHitDistance,
                        maxDistance,
                        settings.ParallelEpsilon,
                        settings.EndpointEpsilon,
                        out point,
                        out normal,
                        out distance,
                        out segmentParameter);
                }

                if (!intersects)
                {
                    continue;
                }

                bool isCloser = distance < nearestDistance - settings.TieEpsilon;
                bool winsTie = Mathf.Abs(distance - nearestDistance) <= settings.TieEpsilon &&
                               !found;

                if (!isCloser && !winsTie)
                {
                    continue;
                }

                found = true;
                nearestDistance = distance;
                nearestHit = new OpticalHit2D(
                    element.Id,
                    element.Kind,
                    point,
                    normal,
                    distance,
                    element.Reflectivity,
                    element,
                    segmentParameter);
            }

            return found;
        }

        private static float Attenuate(float intensity, float attenuation, float distance)
        {
            return Mathf.Max(0f, intensity) *
                   Mathf.Exp(-Mathf.Max(0f, attenuation) * Mathf.Max(0f, distance));
        }
    }
}
