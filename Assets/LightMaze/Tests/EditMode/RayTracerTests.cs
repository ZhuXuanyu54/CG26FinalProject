using System.Collections.Generic;
using LightMaze.Bootstrap;
using LightMaze.Gameplay;
using LightMaze.Optics;
using NUnit.Framework;
using UnityEngine;

namespace LightMaze.Tests
{
    public sealed class RayTracerTests
    {
        [Test]
        public void Trace_ReflectsFromMirrorIntoReceiver()
        {
            List<OpticalElement2D> elements = new List<OpticalElement2D>
            {
                OpticalElement2D.Mirror(
                    TestId(10),
                    new Segment2D(new Vector2(1f, -1f), new Vector2(3f, 1f))),
                OpticalElement2D.Receiver(TestId(20), new Circle2D(new Vector2(2f, 3f), 0.25f))
            };
            RayTraceResult result = new RayTraceResult();

            RayTracer2D.Trace(
                new OpticalRay2D(Vector2.zero, Vector2.right),
                elements,
                RayTraceSettings.Default,
                result);

            Assert.That(result.TerminationReason, Is.EqualTo(RayTerminationReason.ReceiverHit));
            Assert.That(result.ReflectionCount, Is.EqualTo(1));
            Assert.That(result.Segments.Count, Is.EqualTo(2));
            Assert.That(result.HitReceiverIds, Does.Contain(TestId(20)));
            Assert.That(result.Segments[0].End.x, Is.EqualTo(2f).Within(1e-4f));
            Assert.That(result.Segments[0].End.y, Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void Trace_UsesNearestHitForRenderingAndLogic()
        {
            List<OpticalElement2D> elements = new List<OpticalElement2D>
            {
                OpticalElement2D.Absorber(
                    TestId(30),
                    new Segment2D(new Vector2(8f, -2f), new Vector2(8f, 2f))),
                OpticalElement2D.Receiver(TestId(20), new Circle2D(new Vector2(4f, 0f), 0.5f))
            };
            RayTraceResult result = new RayTraceResult();

            RayTracer2D.Trace(
                new OpticalRay2D(Vector2.zero, Vector2.right),
                elements,
                RayTraceSettings.Default,
                result);

            Assert.That(result.TerminationReason, Is.EqualTo(RayTerminationReason.ReceiverHit));
            Assert.That(result.HitReceiverIds, Does.Contain(TestId(20)));
            Assert.That(result.Segments.Count, Is.EqualTo(1));
            Assert.That(result.Segments[0].End.x, Is.EqualTo(3.5f).Within(1e-4f));
        }

        [Test]
        public void CampaignSolutionAngles_ClearEveryLevelAtConfiguredThresholds()
        {
            DemoLevelDefinition[] levels = DemoLevelDefinition.CreateCampaign();

            for (int levelIndex = 0; levelIndex < levels.Length; levelIndex++)
            {
                DemoLevelDefinition definition = levels[levelIndex];
                if (definition.IsSandbox)
                {
                    continue;
                }

                List<OpticalElement2D> elements = definition.BuildSolutionElements(
                    1000 + levelIndex * 1000,
                    out List<EntityId> receiverIds,
                    out List<OpticalColorMask> requiredColors);

                RayTraceSettings settings = RayTraceSettings.Default;
                settings.MaxReflections = definition.MaxReflections;
                settings.MaxPathLength = definition.MaxPathLength;
                settings.DistanceAttenuation = definition.DistanceAttenuation;
                settings.MinIntensity = definition.MinimumIntensity;

                Dictionary<EntityId, float> accumulatedIntensities = new Dictionary<EntityId, float>();
                Dictionary<EntityId, OpticalColorMask> accumulatedColors = new Dictionary<EntityId, OpticalColorMask>();

                for (int emitterIndex = 0;
                     emitterIndex < definition.EmitterPositions.Length;
                     emitterIndex++)
                {
                    settings.InitialIntensity = definition.EmitterInitialIntensities[emitterIndex];
                    settings.InitialColorMask = definition.EmitterColors != null &&
                                                emitterIndex < definition.EmitterColors.Length
                        ? definition.EmitterColors[emitterIndex]
                        : OpticalColorMask.White;

                    RayTraceResult result = new RayTraceResult();
                    RayTracer2D.Trace(
                        new OpticalRay2D(
                            definition.EmitterPositions[emitterIndex],
                            definition.EmitterDirections[emitterIndex]),
                        elements,
                        settings,
                        result);

                    Assert.That(
                        result.HitHazardIds,
                        Is.Empty,
                        $"{definition.LevelName} emitter {emitterIndex + 1} triggered a hazard.");

                    if (levelIndex < 3)
                    {
                        int expectedReflections = definition.MirrorPositions.Length /
                                                  definition.EmitterPositions.Length;
                        Assert.That(result.TerminationReason, Is.EqualTo(RayTerminationReason.ReceiverHit));
                        Assert.That(result.ReflectionCount, Is.EqualTo(expectedReflections));
                        Assert.That(result.Segments.Count, Is.EqualTo(expectedReflections + 1));
                    }

                    foreach (KeyValuePair<EntityId, float> kv in result.HitReceiverIntensities)
                    {
                        accumulatedIntensities[kv.Key] = accumulatedIntensities.TryGetValue(kv.Key, out float prev)
                            ? prev + kv.Value
                            : kv.Value;
                    }

                    foreach (KeyValuePair<EntityId, OpticalColorMask> kv in result.HitReceiverColors)
                    {
                        accumulatedColors[kv.Key] = accumulatedColors.TryGetValue(kv.Key, out OpticalColorMask prevMask)
                            ? prevMask | kv.Value
                            : kv.Value;
                    }
                }

                for (int recIndex = 0; recIndex < receiverIds.Count; recIndex++)
                {
                    EntityId recId = receiverIds[recIndex];
                    Assert.That(
                        accumulatedIntensities.TryGetValue(recId, out float totalI),
                        Is.True,
                        $"{definition.LevelName} receiver {recIndex + 1} was missed.");
                    Assert.That(
                        totalI,
                        Is.GreaterThanOrEqualTo(definition.ReceiverThresholds[recIndex]),
                        $"{definition.LevelName} receiver {recIndex + 1} was below threshold.");

                    OpticalColorMask req = requiredColors[recIndex];
                    if (req != OpticalColorMask.None)
                    {
                        Assert.That(
                            accumulatedColors.TryGetValue(recId, out OpticalColorMask gotColor) &&
                            (gotColor & req) == req,
                            Is.True,
                            $"{definition.LevelName} receiver {recIndex + 1} missing required color {req}.");
                    }
                }
            }
        }

        [Test]
        public void Trace_BeamSplitterSplitsIntoReflectedAndTransmittedBranches()
        {
            EntityId recRefl = TestId(20);
            EntityId recTrans = TestId(21);
            List<OpticalElement2D> elements = new List<OpticalElement2D>
            {
                OpticalElement2D.BeamSplitter(
                    TestId(10),
                    SegmentAt(new Vector2(2f, 0f), 2.5f, 45f),
                    0.5f,
                    0.48f),
                OpticalElement2D.Receiver(recRefl, new Circle2D(new Vector2(2f, 3f), 0.4f)),
                OpticalElement2D.Receiver(recTrans, new Circle2D(new Vector2(5f, 0f), 0.4f))
            };

            RayTraceSettings settings = RayTraceSettings.Default;
            settings.DistanceAttenuation = 0f;
            RayTraceResult result = new RayTraceResult();

            RayTracer2D.Trace(new OpticalRay2D(Vector2.zero, Vector2.right), elements, settings, result);

            Assert.That(result.SplitCount, Is.EqualTo(1));
            Assert.That(result.HitReceiverIds, Does.Contain(recRefl));
            Assert.That(result.HitReceiverIds, Does.Contain(recTrans));
            Assert.That(result.HitReceiverIntensities[recRefl], Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(result.HitReceiverIntensities[recTrans], Is.EqualTo(0.48f).Within(1e-4f));
        }

        [Test]
        public void Trace_PrismDispersesWhiteLightIntoDistinctRgbRays()
        {
            Prism2D prism = new Prism2D(new Vector2(-4.5f, 3.4f), 1.7f, 78f, 1.28f, 1.44f, 1.58f, 0.94f);
            List<OpticalElement2D> elements = new List<OpticalElement2D>
            {
                OpticalElement2D.CreatePrism(TestId(50), prism)
            };

            RayTraceSettings settings = RayTraceSettings.Default;
            settings.InitialIntensity = 2.4f;
            settings.DistanceAttenuation = 0f;
            settings.InitialColorMask = OpticalColorMask.White;
            RayTraceResult result = new RayTraceResult();

            RayTracer2D.Trace(
                new OpticalRay2D(new Vector2(-7.5f, 3.6f), Vector2.right),
                elements,
                settings,
                result);

            Assert.That(result.RefractionCount, Is.GreaterThanOrEqualTo(6));
            bool hasRed = false;
            bool hasGreen = false;
            bool hasBlue = false;
            for (int i = 0; i < result.Segments.Count; i++)
            {
                if (result.Segments[i].ColorMask == OpticalColorMask.Red) hasRed = true;
                if (result.Segments[i].ColorMask == OpticalColorMask.Green) hasGreen = true;
                if (result.Segments[i].ColorMask == OpticalColorMask.Blue) hasBlue = true;
            }

            Assert.That(hasRed && hasGreen && hasBlue, Is.True);
        }

        [Test]
        public void Trace_PortalTeleportsRayAcrossAbsorberWall()
        {
            EntityId recId = TestId(99);
            List<OpticalElement2D> elements = new List<OpticalElement2D>
            {
                OpticalElement2D.Absorber(TestId(1), SegmentAt(new Vector2(0f, 0f), 10f, 90f)),
                OpticalElement2D.Portal(
                    TestId(2),
                    SegmentAt(new Vector2(-2f, 0f), 2f, 90f),
                    SegmentAt(new Vector2(2f, 2f), 2f, 90f),
                    0.95f),
                OpticalElement2D.Receiver(recId, new Circle2D(new Vector2(5f, 2f), 0.4f))
            };

            RayTraceSettings settings = RayTraceSettings.Default;
            settings.DistanceAttenuation = 0f;
            RayTraceResult result = new RayTraceResult();

            RayTracer2D.Trace(new OpticalRay2D(new Vector2(-5f, 0f), Vector2.right), elements, settings, result);

            Assert.That(result.TerminationReason, Is.EqualTo(RayTerminationReason.ReceiverHit));
            Assert.That(result.HitReceiverIds, Does.Contain(recId));
            Assert.That(result.HitReceiverIntensities[recId], Is.EqualTo(0.95f).Within(1e-4f));
        }

        [Test]
        public void LightReceiver_RequiresMatchingColorMaskToLightUp()
        {
            GameObject go = new GameObject("Color Receiver Test");
            try
            {
                LightReceiver rec = go.AddComponent<LightReceiver>();
                rec.Configure("Magenta", 0.5f, 0.5f, OpticalColorMask.Magenta);

                rec.BeginTraceFrame();
                rec.RegisterHit(0.8f, OpticalColorMask.Red);
                rec.CommitTraceFrame();
                Assert.That(rec.IsLit, Is.False);

                rec.BeginTraceFrame();
                rec.RegisterHit(0.4f, OpticalColorMask.Red);
                rec.RegisterHit(0.4f, OpticalColorMask.Blue);
                rec.CommitTraceFrame();
                Assert.That(rec.IsLit, Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Trace_AppliesDistanceAttenuationAndMirrorReflectivity()
        {
            EntityId receiverId = TestId(20);
            List<OpticalElement2D> elements = new List<OpticalElement2D>
            {
                OpticalElement2D.Mirror(
                    TestId(10),
                    new Segment2D(new Vector2(1f, -1f), new Vector2(3f, 1f)),
                    0.5f),
                OpticalElement2D.Receiver(
                    receiverId,
                    new Circle2D(new Vector2(2f, 3f), 0.25f))
            };
            RayTraceSettings settings = RayTraceSettings.Default;
            settings.InitialIntensity = 0.8f;
            settings.DistanceAttenuation = 0.1f;
            settings.MinIntensity = 0f;
            settings.MaxPathLength = 10f;
            RayTraceResult result = new RayTraceResult();

            RayTracer2D.Trace(
                new OpticalRay2D(Vector2.zero, Vector2.right),
                elements,
                settings,
                result);

            Assert.That(result.TerminationReason, Is.EqualTo(RayTerminationReason.ReceiverHit));
            Assert.That(result.Segments.Count, Is.EqualTo(2));

            float expectedFirstEnd = 0.8f * Mathf.Exp(-0.1f * 2f);
            float secondLength = Vector2.Distance(
                result.Segments[1].Start,
                result.Segments[1].End);
            float expectedSecondStart = expectedFirstEnd * 0.5f;
            float expectedReceiver = expectedSecondStart * Mathf.Exp(-0.1f * secondLength);

            Assert.That(result.Segments[0].StartIntensity, Is.EqualTo(0.8f).Within(1e-5f));
            Assert.That(result.Segments[0].EndIntensity, Is.EqualTo(expectedFirstEnd).Within(1e-5f));
            Assert.That(result.Segments[1].StartIntensity, Is.EqualTo(expectedSecondStart).Within(1e-5f));
            Assert.That(
                result.HitReceiverIntensities[receiverId],
                Is.EqualTo(expectedReceiver).Within(1e-5f));
        }

        [Test]
        public void Trace_StopsWhenMirrorConsumesRemainingIntensity()
        {
            List<OpticalElement2D> elements = new List<OpticalElement2D>
            {
                OpticalElement2D.Mirror(
                    TestId(1),
                    new Segment2D(new Vector2(1f, -1f), new Vector2(1f, 1f)),
                    0f),
                OpticalElement2D.Receiver(
                    TestId(2),
                    new Circle2D(new Vector2(-2f, 0f), 0.5f))
            };
            RayTraceSettings settings = RayTraceSettings.Default;
            settings.DistanceAttenuation = 0f;
            settings.MinIntensity = 0.01f;
            RayTraceResult result = new RayTraceResult();

            RayTracer2D.Trace(
                new OpticalRay2D(Vector2.zero, Vector2.right),
                elements,
                settings,
                result);

            Assert.That(result.TerminationReason, Is.EqualTo(RayTerminationReason.IntensityDepleted));
            Assert.That(result.ReflectionCount, Is.EqualTo(1));
            Assert.That(result.Segments.Count, Is.EqualTo(1));
            Assert.That(result.HitReceiverIds, Is.Empty);
        }

        [Test]
        public void Trace_DoesNotImmediatelyRehitMirrorAfterReflection()
        {
            List<OpticalElement2D> elements = new List<OpticalElement2D>
            {
                OpticalElement2D.Mirror(
                    TestId(1),
                    new Segment2D(new Vector2(1f, -1f), new Vector2(1f, 1f)))
            };
            RayTraceResult result = new RayTraceResult();
            RayTraceSettings settings = RayTraceSettings.Default;
            settings.MaxPathLength = 5f;

            RayTracer2D.Trace(
                new OpticalRay2D(Vector2.zero, Vector2.right),
                elements,
                settings,
                result);

            Assert.That(result.ReflectionCount, Is.EqualTo(1));
            Assert.That(result.Segments.Count, Is.EqualTo(2));
            Assert.That(result.TerminationReason, Is.EqualTo(RayTerminationReason.Escaped));
        }

        [Test]
        public void Trace_OriginBiasDoesNotConsumeVisiblePathBudgetOrIntensity()
        {
            List<OpticalElement2D> elements = new List<OpticalElement2D>
            {
                OpticalElement2D.Mirror(
                    TestId(1),
                    new Segment2D(new Vector2(-1f, 1f), new Vector2(5f, 1f)))
            };
            RayTraceResult result = new RayTraceResult();
            RayTraceSettings settings = RayTraceSettings.Default;
            settings.MaxPathLength = 5f;
            settings.OriginBias = 0.1f;

            RayTracer2D.Trace(
                new OpticalRay2D(Vector2.zero, new Vector2(1f, 1f)),
                elements,
                settings,
                result);

            float visibleLength = 0f;
            for (int index = 0; index < result.Segments.Count; index++)
            {
                BeamSegment2D segment = result.Segments[index];
                visibleLength += Vector2.Distance(segment.Start, segment.End);
            }

            Assert.That(result.ReflectionCount, Is.EqualTo(1));
            Assert.That(result.Segments.Count, Is.EqualTo(2));
            Assert.That(visibleLength, Is.EqualTo(5f).Within(1e-4f));
            float expectedEndIntensity = Mathf.Exp(
                -settings.DistanceAttenuation * settings.MaxPathLength);
            Assert.That(
                result.Segments[1].EndIntensity,
                Is.EqualTo(expectedEndIntensity).Within(1e-5f));
        }

        [Test]
        public void Bootstrap_CanBuildAndSwitchEveryCampaignLevel()
        {
            GameObject root = new GameObject("LightMaze Bootstrap Smoke Test");
            try
            {
                LightMazeBootstrap bootstrap = root.AddComponent<LightMazeBootstrap>();
                bootstrap.BuildDemo();
                int levelCount = DemoLevelDefinition.CreateCampaign().Length;

                for (int levelIndex = 0; levelIndex < levelCount; levelIndex++)
                {
                    bootstrap.RequestLevel(levelIndex);

                    Assert.That(bootstrap.CurrentLevelIndex, Is.EqualTo(levelIndex));
                    int generatedRootCount = 0;
                    Transform generatedRoot = null;
                    foreach (Transform child in root.transform)
                    {
                        if (child.name != "[LightMaze] Generated Demo")
                        {
                            continue;
                        }

                        generatedRootCount++;
                        generatedRoot = child;
                    }

                    Assert.That(generatedRootCount, Is.EqualTo(1));
                    Assert.That(generatedRoot, Is.Not.Null);
                    Assert.That(generatedRoot.Find("Optical Propagation"), Is.Not.Null);
                    Assert.That(generatedRoot.Find("Receiver Goal"), Is.Not.Null);
                    Assert.That(generatedRoot.Find("Demo HUD"), Is.Not.Null);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static EntityId TestId(ulong value)
        {
            return EntityId.FromULong(value);
        }

        private static Segment2D SegmentAt(Vector2 center, float length, float tangentAngleDegrees)
        {
            float radians = tangentAngleDegrees * Mathf.Deg2Rad;
            Vector2 tangent = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
            Vector2 half = tangent * (length * 0.5f);
            return new Segment2D(center - half, center + half);
        }
    }
}
