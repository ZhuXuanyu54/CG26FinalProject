using System.Collections.Generic;
using LightMaze.Gameplay;
using LightMaze.Optics;
using UnityEngine;

namespace LightMaze.Bootstrap
{
    public readonly struct BlockerDefinition
    {
        public Vector2 Position { get; }
        public float Length { get; }
        public float TangentAngleDegrees { get; }

        public BlockerDefinition(Vector2 position, float length, float tangentAngleDegrees)
        {
            Position = position;
            Length = Mathf.Max(0.05f, length);
            TangentAngleDegrees = tangentAngleDegrees;
        }
    }

    public readonly struct MirrorPlacementSpec
    {
        public MirrorVariant Variant { get; }
        public OpticalMovementMode MovementMode { get; }
        public float Length { get; }
        public float Transmissivity { get; }
        public float FresnelR0 { get; }
        public Vector2 RailStart { get; }
        public Vector2 RailEnd { get; }
        public Vector2 SolutionPosition { get; }

        public MirrorPlacementSpec(
            MirrorVariant variant,
            OpticalMovementMode movementMode,
            float length,
            float transmissivity = 0.48f,
            float fresnelR0 = 0.12f,
            Vector2 railStart = default,
            Vector2 railEnd = default,
            Vector2 solutionPosition = default)
        {
            Variant = variant;
            MovementMode = movementMode;
            Length = length;
            Transmissivity = transmissivity;
            FresnelR0 = fresnelR0;
            RailStart = railStart;
            RailEnd = railEnd;
            SolutionPosition = solutionPosition;
        }
    }

    public readonly struct PrismDefinition
    {
        public Vector2 Position { get; }
        public float InitialAngleDegrees { get; }
        public float SolutionAngleDegrees { get; }
        public float Radius { get; }
        public float IorRed { get; }
        public float IorGreen { get; }
        public float IorBlue { get; }
        public float Transmittance { get; }
        public OpticalMovementMode MovementMode { get; }
        public Vector2 RailStart { get; }
        public Vector2 RailEnd { get; }

        public PrismDefinition(
            Vector2 position,
            float initialAngleDegrees,
            float solutionAngleDegrees,
            float radius = 1.65f,
            float iorRed = 1.28f,
            float iorGreen = 1.44f,
            float iorBlue = 1.58f,
            float transmittance = 0.94f,
            OpticalMovementMode movementMode = OpticalMovementMode.RotateOnly,
            Vector2 railStart = default,
            Vector2 railEnd = default)
        {
            Position = position;
            InitialAngleDegrees = initialAngleDegrees;
            SolutionAngleDegrees = solutionAngleDegrees;
            Radius = radius;
            IorRed = iorRed;
            IorGreen = iorGreen;
            IorBlue = iorBlue;
            Transmittance = transmittance;
            MovementMode = movementMode;
            RailStart = railStart;
            RailEnd = railEnd;
        }
    }

    public readonly struct PortalPairDefinition
    {
        public Vector2 PosA { get; }
        public float AngleA { get; }
        public Vector2 PosB { get; }
        public float AngleB { get; }
        public float Width { get; }
        public float Efficiency { get; }
        public bool MovableEndpoints { get; }

        public PortalPairDefinition(
            Vector2 posA,
            float angleA,
            Vector2 posB,
            float angleB,
            float width = 2.0f,
            float efficiency = 0.95f,
            bool movableEndpoints = false)
        {
            PosA = posA;
            AngleA = angleA;
            PosB = posB;
            AngleB = angleB;
            Width = width;
            Efficiency = efficiency;
            MovableEndpoints = movableEndpoints;
        }
    }

    public readonly struct ColorFilterDefinition
    {
        public Vector2 Position { get; }
        public float Length { get; }
        public float TangentAngleDegrees { get; }
        public OpticalColorMask PassMask { get; }
        public float Transmissivity { get; }

        public ColorFilterDefinition(
            Vector2 position,
            float length,
            float tangentAngleDegrees,
            OpticalColorMask passMask,
            float transmissivity = 0.92f)
        {
            Position = position;
            Length = length;
            TangentAngleDegrees = tangentAngleDegrees;
            PassMask = passMask;
            Transmissivity = transmissivity;
        }
    }

    public readonly struct HazardDefinition
    {
        public Vector2 Position { get; }
        public float Radius { get; }

        public HazardDefinition(Vector2 position, float radius = 0.55f)
        {
            Position = position;
            Radius = radius;
        }
    }

    public sealed class DemoLevelDefinition
    {
        public string LevelName { get; private set; }
        public string Objective { get; private set; }
        public string Hint { get; private set; }
        public Vector2 RoomHalfExtents { get; private set; }
        public float BeamHeight { get; private set; }
        public float BeamWidth { get; private set; }
        public float MirrorLength { get; private set; }
        public float ReceiverRadius { get; private set; }
        public int MaxReflections { get; private set; }
        public float MaxPathLength { get; private set; }
        public float DistanceAttenuation { get; private set; }
        public float MinimumIntensity { get; private set; }
        public Vector2[] EmitterPositions { get; private set; }
        public Vector2[] EmitterDirections { get; private set; }
        public float[] EmitterInitialIntensities { get; private set; }
        public OpticalColorMask[] EmitterColors { get; private set; }
        public Vector2[] MirrorPositions { get; private set; }
        public float[] InitialMirrorAngles { get; private set; }
        public float[] SolutionMirrorAngles { get; private set; }
        public float[] MirrorReflectivities { get; private set; }
        public MirrorPlacementSpec[] MirrorSpecs { get; private set; }
        public Vector2[] ReceiverPositions { get; private set; }
        public float[] ReceiverThresholds { get; private set; }
        public OpticalColorMask[] ReceiverRequiredColors { get; private set; }
        public BlockerDefinition[] Blockers { get; private set; }
        public PrismDefinition[] Prisms { get; private set; }
        public PortalPairDefinition[] Portals { get; private set; }
        public ColorFilterDefinition[] ColorFilters { get; private set; }
        public HazardDefinition[] Hazards { get; private set; }
        public float TwoStarTotalIntensity { get; private set; }
        public float ThreeStarTotalIntensity { get; private set; }
        public bool IsSandbox { get; private set; }

        public static DemoLevelDefinition CreateDefault()
        {
            return CreateCrossedBeamsLevel();
        }

        public static DemoLevelDefinition[] CreateCampaign()
        {
            return new[]
            {
                CreateIntroLevel(),
                CreateCrossedBeamsLevel(),
                CreateDoubleReflectionLevel(),
                CreateBeamSplitterLevel(),
                CreatePrismDispersionLevel(),
                CreateFresnelGrazingLevel(),
                CreatePortalFinaleLevel(),
                CreateSandboxLabLevel()
            };
        }

        public List<OpticalElement2D> BuildSolutionElements(
            int seedBase,
            out List<EntityId> receiverIds,
            out List<OpticalColorMask> requiredColors)
        {
            List<OpticalElement2D> elements = new List<OpticalElement2D>();
            receiverIds = new List<EntityId>();
            requiredColors = new List<OpticalColorMask>();

            for (int i = 0; i < MirrorPositions.Length; i++)
            {
                MirrorPlacementSpec spec = MirrorSpecs != null && i < MirrorSpecs.Length
                    ? MirrorSpecs[i]
                    : new MirrorPlacementSpec(MirrorVariant.Standard, OpticalMovementMode.Free, MirrorLength);

                Vector2 pos = spec.SolutionPosition != Vector2.zero || spec.MovementMode != OpticalMovementMode.Rail
                    ? (spec.MovementMode == OpticalMovementMode.Rail ? spec.SolutionPosition : MirrorPositions[i])
                    : MirrorPositions[i];
                float len = spec.Length > 0f ? spec.Length : MirrorLength;
                Segment2D seg = SegmentAt(pos, len, SolutionMirrorAngles[i]);
                EntityId id = EntityId.FromULong((ulong)(seedBase + 100 + i));

                switch (spec.Variant)
                {
                    case MirrorVariant.BeamSplitter:
                        elements.Add(OpticalElement2D.BeamSplitter(id, seg, MirrorReflectivities[i], spec.Transmissivity));
                        break;
                    case MirrorVariant.Fresnel:
                        elements.Add(OpticalElement2D.FresnelMirror(id, seg, spec.FresnelR0, MirrorReflectivities[i]));
                        break;
                    default:
                        elements.Add(OpticalElement2D.Mirror(id, seg, MirrorReflectivities[i]));
                        break;
                }
            }

            if (Prisms != null)
            {
                for (int i = 0; i < Prisms.Length; i++)
                {
                    PrismDefinition p = Prisms[i];
                    elements.Add(OpticalElement2D.CreatePrism(
                        EntityId.FromULong((ulong)(seedBase + 200 + i)),
                        new Prism2D(p.Position, p.Radius, p.SolutionAngleDegrees, p.IorRed, p.IorGreen, p.IorBlue, p.Transmittance)));
                }
            }

            if (Portals != null)
            {
                for (int i = 0; i < Portals.Length; i++)
                {
                    PortalPairDefinition pt = Portals[i];
                    Segment2D segA = SegmentAt(pt.PosA, pt.Width, pt.AngleA);
                    Segment2D segB = SegmentAt(pt.PosB, pt.Width, pt.AngleB);
                    elements.Add(OpticalElement2D.Portal(
                        EntityId.FromULong((ulong)(seedBase + 300 + i * 2)),
                        segA, segB, pt.Efficiency));
                    elements.Add(OpticalElement2D.Portal(
                        EntityId.FromULong((ulong)(seedBase + 301 + i * 2)),
                        segB, segA, pt.Efficiency));
                }
            }

            if (ColorFilters != null)
            {
                for (int i = 0; i < ColorFilters.Length; i++)
                {
                    ColorFilterDefinition f = ColorFilters[i];
                    elements.Add(OpticalElement2D.ColorFilter(
                        EntityId.FromULong((ulong)(seedBase + 400 + i)),
                        SegmentAt(f.Position, f.Length, f.TangentAngleDegrees),
                        f.PassMask,
                        f.Transmissivity));
                }
            }

            for (int i = 0; i < Blockers.Length; i++)
            {
                BlockerDefinition b = Blockers[i];
                elements.Add(OpticalElement2D.Absorber(
                    EntityId.FromULong((ulong)(seedBase + 500 + i)),
                    SegmentAt(b.Position, b.Length, b.TangentAngleDegrees)));
            }

            if (Hazards != null)
            {
                for (int i = 0; i < Hazards.Length; i++)
                {
                    HazardDefinition h = Hazards[i];
                    elements.Add(OpticalElement2D.Hazard(
                        EntityId.FromULong((ulong)(seedBase + 600 + i)),
                        new Circle2D(h.Position, h.Radius)));
                }
            }

            for (int i = 0; i < ReceiverPositions.Length; i++)
            {
                EntityId id = EntityId.FromULong((ulong)(seedBase + 700 + i));
                OpticalColorMask reqColor = ReceiverRequiredColors != null && i < ReceiverRequiredColors.Length
                    ? ReceiverRequiredColors[i]
                    : OpticalColorMask.None;
                receiverIds.Add(id);
                requiredColors.Add(reqColor);
                elements.Add(OpticalElement2D.Receiver(id, new Circle2D(ReceiverPositions[i], ReceiverRadius), reqColor));
            }

            return elements;
        }

        private static Segment2D SegmentAt(Vector2 center, float length, float tangentAngleDegrees)
        {
            float radians = tangentAngleDegrees * Mathf.Deg2Rad;
            Vector2 tangent = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
            Vector2 half = tangent * (length * 0.5f);
            return new Segment2D(center - half, center + half);
        }

        private static DemoLevelDefinition CreateIntroLevel()
        {
            return new DemoLevelDefinition
            {
                LevelName = "单镜入门",
                Objective = "旋转镀银镜将光束绕过挡板，点亮接收器。",
                Hint = "选中镜子拖拽蓝色外环即可旋转，按 H 可看辅助提示",
                RoomHalfExtents = new Vector2(9f, 7f),
                BeamHeight = 0.45f,
                BeamWidth = 0.13f,
                MirrorLength = 3f,
                ReceiverRadius = 0.52f,
                MaxReflections = 4,
                MaxPathLength = 35f,
                DistanceAttenuation = 0.02f,
                MinimumIntensity = 0.01f,
                EmitterPositions = new[] { new Vector2(-6f, 0f) },
                EmitterDirections = new[] { Vector2.right },
                EmitterInitialIntensities = new[] { 1f },
                EmitterColors = new[] { OpticalColorMask.Yellow },
                MirrorPositions = new[] { Vector2.zero },
                InitialMirrorAngles = new[] { 5f },
                SolutionMirrorAngles = new[] { 16.0027f },
                MirrorReflectivities = new[] { 0.92f },
                MirrorSpecs = new[]
                {
                    new MirrorPlacementSpec(MirrorVariant.Standard, OpticalMovementMode.Free, 3f, solutionPosition: Vector2.zero)
                },
                ReceiverPositions = new[] { new Vector2(4f, 2.5f) },
                ReceiverThresholds = new[] { 0.70f },
                ReceiverRequiredColors = new[] { OpticalColorMask.None },
                Blockers = new[]
                {
                    new BlockerDefinition(new Vector2(2f, 0f), 1.2f, 90f)
                },
                TwoStarTotalIntensity = 0.73f,
                ThreeStarTotalIntensity = 0.745f
            };
        }

        private static DemoLevelDefinition CreateCrossedBeamsLevel()
        {
            return new DemoLevelDefinition
            {
                LevelName = "双路交叉",
                Objective = "同时点亮两台接收器，开启出口能源门。",
                Hint = "镜面反射率 82%，距离衰减与反射损耗共同决定最终强度",
                RoomHalfExtents = new Vector2(9f, 7f),
                BeamHeight = 0.45f,
                BeamWidth = 0.13f,
                MirrorLength = 3f,
                ReceiverRadius = 0.52f,
                MaxReflections = 8,
                MaxPathLength = 50f,
                DistanceAttenuation = 0.03f,
                MinimumIntensity = 0.01f,
                EmitterPositions = new[]
                {
                    new Vector2(-6f, -2f),
                    new Vector2(-6f, 2f)
                },
                EmitterDirections = new[] { Vector2.right, Vector2.right },
                EmitterInitialIntensities = new[] { 1f, 1f },
                EmitterColors = new[] { OpticalColorMask.Yellow, OpticalColorMask.Cyan },
                MirrorPositions = new[]
                {
                    new Vector2(0f, -2f),
                    new Vector2(0f, 2f)
                },
                InitialMirrorAngles = new[] { 5f, -5f },
                SolutionMirrorAngles = new[] { 22.5f, -22.5f },
                MirrorReflectivities = new[] { 0.82f, 0.82f },
                MirrorSpecs = new[]
                {
                    new MirrorPlacementSpec(MirrorVariant.Standard, OpticalMovementMode.Free, 3f, solutionPosition: new Vector2(0f, -2f)),
                    new MirrorPlacementSpec(MirrorVariant.Standard, OpticalMovementMode.Free, 3f, solutionPosition: new Vector2(0f, 2f))
                },
                ReceiverPositions = new[]
                {
                    new Vector2(4f, 2f),
                    new Vector2(4f, -2f)
                },
                ReceiverThresholds = new[] { 0.54f, 0.54f },
                ReceiverRequiredColors = new[] { OpticalColorMask.None, OpticalColorMask.None },
                Blockers = new[]
                {
                    new BlockerDefinition(new Vector2(2f, -2f), 1.2f, 90f),
                    new BlockerDefinition(new Vector2(2f, 2f), 1.2f, 90f)
                },
                TwoStarTotalIntensity = 1.13f,
                ThreeStarTotalIntensity = 1.16f
            };
        }

        private static DemoLevelDefinition CreateDoubleReflectionLevel()
        {
            return new DemoLevelDefinition
            {
                LevelName = "双重反射",
                Objective = "让上下两束光各经两次反射绕过障碍，同时命中接收器。",
                Hint = "第二块镜面仅 78% 反射率；需精准对准角度使两端达标",
                RoomHalfExtents = new Vector2(9f, 7f),
                BeamHeight = 0.45f,
                BeamWidth = 0.13f,
                MirrorLength = 2.5f,
                ReceiverRadius = 0.52f,
                MaxReflections = 8,
                MaxPathLength = 50f,
                DistanceAttenuation = 0.025f,
                MinimumIntensity = 0.01f,
                EmitterPositions = new[]
                {
                    new Vector2(-7f, -3f),
                    new Vector2(-7f, 3f)
                },
                EmitterDirections = new[] { Vector2.right, Vector2.right },
                EmitterInitialIntensities = new[] { 1f, 1f },
                EmitterColors = new[] { OpticalColorMask.Yellow, OpticalColorMask.Yellow },
                MirrorPositions = new[]
                {
                    new Vector2(-3f, -3f),
                    new Vector2(0f, -1f),
                    new Vector2(-3f, 3f),
                    new Vector2(0f, 1f)
                },
                InitialMirrorAngles = new[] { 5f, 25f, -5f, -25f },
                SolutionMirrorAngles = new[] { 16.845f, 35.280f, -16.845f, -35.280f },
                MirrorReflectivities = new[] { 0.90f, 0.78f, 0.90f, 0.78f },
                MirrorSpecs = new[]
                {
                    new MirrorPlacementSpec(MirrorVariant.Standard, OpticalMovementMode.Free, 2.5f, solutionPosition: new Vector2(-3f, -3f)),
                    new MirrorPlacementSpec(MirrorVariant.Standard, OpticalMovementMode.Free, 2.5f, solutionPosition: new Vector2(0f, -1f)),
                    new MirrorPlacementSpec(MirrorVariant.Standard, OpticalMovementMode.Free, 2.5f, solutionPosition: new Vector2(-3f, 3f)),
                    new MirrorPlacementSpec(MirrorVariant.Standard, OpticalMovementMode.Free, 2.5f, solutionPosition: new Vector2(0f, 1f))
                },
                ReceiverPositions = new[]
                {
                    new Vector2(4f, 2f),
                    new Vector2(4f, -2f)
                },
                ReceiverThresholds = new[] { 0.47f, 0.47f },
                ReceiverRequiredColors = new[] { OpticalColorMask.None, OpticalColorMask.None },
                Blockers = new[]
                {
                    new BlockerDefinition(new Vector2(-1f, -3f), 1.2f, 90f),
                    new BlockerDefinition(new Vector2(-1f, 3f), 1.2f, 90f)
                },
                TwoStarTotalIntensity = 0.99f,
                ThreeStarTotalIntensity = 1.02f
            };
        }

        private static DemoLevelDefinition CreateBeamSplitterLevel()
        {
            return new DemoLevelDefinition
            {
                LevelName = "半透分束器",
                Objective = "将单束高能激光一分为二，沿滑轨反射并避开中央警报核心。",
                Hint = "青色玻璃是 50/50 分光镜（不可移动）；两面高反镜只能在蓝色导轨上滑动",
                RoomHalfExtents = new Vector2(9f, 7f),
                BeamHeight = 0.45f,
                BeamWidth = 0.13f,
                MirrorLength = 2.4f,
                ReceiverRadius = 0.52f,
                MaxReflections = 8,
                MaxPathLength = 50f,
                DistanceAttenuation = 0.02f,
                MinimumIntensity = 0.01f,
                EmitterPositions = new[] { new Vector2(-7.0f, 0f) },
                EmitterDirections = new[] { Vector2.right },
                EmitterInitialIntensities = new[] { 2.0f },
                EmitterColors = new[] { OpticalColorMask.Cyan },
                MirrorPositions = new[]
                {
                    new Vector2(-2.5f, 0f),
                    new Vector2(1.4f, 0f),
                    new Vector2(-3.6f, 3.8f)
                },
                InitialMirrorAngles = new[] { 18f, -10f, 18f },
                SolutionMirrorAngles = new[] { 45f, -27.2312f, 45f },
                MirrorReflectivities = new[] { 0.50f, 0.90f, 0.90f },
                MirrorSpecs = new[]
                {
                    new MirrorPlacementSpec(
                        MirrorVariant.BeamSplitter,
                        OpticalMovementMode.RotateOnly,
                        2.5f,
                        transmissivity: 0.48f,
                        solutionPosition: new Vector2(-2.5f, 0f)),
                    new MirrorPlacementSpec(
                        MirrorVariant.Standard,
                        OpticalMovementMode.Rail,
                        2.4f,
                        railStart: new Vector2(0.8f, 0f),
                        railEnd: new Vector2(4.5f, 0f),
                        solutionPosition: new Vector2(2.5f, 0f)),
                    new MirrorPlacementSpec(
                        MirrorVariant.Standard,
                        OpticalMovementMode.Rail,
                        2.4f,
                        railStart: new Vector2(-4.5f, 3.8f),
                        railEnd: new Vector2(0.8f, 3.8f),
                        solutionPosition: new Vector2(-2.5f, 3.8f))
                },
                ReceiverPositions = new[]
                {
                    new Vector2(5.0f, -3.5f),
                    new Vector2(4.5f, 3.8f)
                },
                ReceiverThresholds = new[] { 0.60f, 0.62f },
                ReceiverRequiredColors = new[] { OpticalColorMask.None, OpticalColorMask.None },
                Blockers = new[]
                {
                    new BlockerDefinition(new Vector2(-0.1f, 2.0f), 1.4f, 0f)
                },
                Hazards = new[]
                {
                    new HazardDefinition(new Vector2(1.6f, 1.8f), 0.62f)
                },
                TwoStarTotalIntensity = 1.26f,
                ThreeStarTotalIntensity = 1.31f
            };
        }

        private static DemoLevelDefinition CreatePrismDispersionLevel()
        {
            return new DemoLevelDefinition
            {
                LevelName = "棱镜色散混色",
                Objective = "旋转三棱镜将白光色散为 RGB 三色，绿光直射绿接收器，红+蓝合成为品红！",
                Hint = "不同波长折射率不同 (nR < nG < nB)；调整三棱镜后用两面镜子将红光与蓝光汇入右下角接收器",
                RoomHalfExtents = new Vector2(9f, 7f),
                BeamHeight = 0.45f,
                BeamWidth = 0.13f,
                MirrorLength = 2.0f,
                ReceiverRadius = 0.54f,
                MaxReflections = 8,
                MaxPathLength = 55f,
                DistanceAttenuation = 0.015f,
                MinimumIntensity = 0.01f,
                EmitterPositions = new[] { new Vector2(-7.5f, 3.6f) },
                EmitterDirections = new[] { Vector2.right },
                EmitterInitialIntensities = new[] { 2.55f },
                EmitterColors = new[] { OpticalColorMask.White },
                MirrorPositions = new[]
                {
                    new Vector2(4.17f, 0.49f),
                    new Vector2(0.77f, -1.53f)
                },
                InitialMirrorAngles = new[] { -15f, -5f },
                SolutionMirrorAngles = new[] { -43.0528f, -30.7901f },
                MirrorReflectivities = new[] { 0.92f, 0.92f },
                MirrorSpecs = new[]
                {
                    new MirrorPlacementSpec(MirrorVariant.Standard, OpticalMovementMode.RotateOnly, 2.0f, solutionPosition: new Vector2(4.17f, 0.49f)),
                    new MirrorPlacementSpec(MirrorVariant.Standard, OpticalMovementMode.RotateOnly, 2.0f, solutionPosition: new Vector2(0.77f, -1.53f))
                },
                Prisms = new[]
                {
                    new PrismDefinition(
                        new Vector2(-4.5f, 3.4f),
                        60f,
                        78f,
                        1.70f,
                        1.28f,
                        1.44f,
                        1.58f,
                        0.94f,
                        OpticalMovementMode.RotateOnly)
                },
                ReceiverPositions = new[]
                {
                    new Vector2(1.56f, -0.11f),
                    new Vector2(5.60f, -2.80f)
                },
                ReceiverThresholds = new[] { 0.52f, 0.85f },
                ReceiverRequiredColors = new[]
                {
                    OpticalColorMask.Green,
                    OpticalColorMask.Magenta
                },
                Blockers = new BlockerDefinition[0],
                TwoStarTotalIntensity = 1.62f,
                ThreeStarTotalIntensity = 1.69f
            };
        }

        private static DemoLevelDefinition CreateFresnelGrazingLevel()
        {
            return new DemoLevelDefinition
            {
                LevelName = "菲涅尔掠射",
                Objective = "利用 Schlick 菲涅尔效应，以浅角度掠射穿过禁区走廊点亮接收器。",
                Hint = "紫色菲涅尔镜面正入射损耗高达 88%，唯有大角度浅掠射才能保留足够能量！",
                RoomHalfExtents = new Vector2(9f, 7f),
                BeamHeight = 0.45f,
                BeamWidth = 0.13f,
                MirrorLength = 2.4f,
                ReceiverRadius = 0.54f,
                MaxReflections = 8,
                MaxPathLength = 55f,
                DistanceAttenuation = 0.015f,
                MinimumIntensity = 0.01f,
                EmitterPositions = new[] { new Vector2(-7.5f, -3.6f) },
                EmitterDirections = new[] { Vector2.right },
                EmitterInitialIntensities = new[] { 2.4f },
                EmitterColors = new[] { OpticalColorMask.Yellow },
                MirrorPositions = new[]
                {
                    new Vector2(-3.5f, -3.6f),
                    new Vector2(1.5f, -2.26f),
                    new Vector2(6.2f, 0.45f)
                },
                InitialMirrorAngles = new[] { 24f, 45f, -65f },
                SolutionMirrorAngles = new[] { 7.5014f, 22.4851f, -87.3039f },
                MirrorReflectivities = new[] { 0.98f, 0.98f, 0.94f },
                MirrorSpecs = new[]
                {
                    new MirrorPlacementSpec(MirrorVariant.Fresnel, OpticalMovementMode.RotateOnly, 2.4f, fresnelR0: 0.12f, solutionPosition: new Vector2(-3.5f, -3.6f)),
                    new MirrorPlacementSpec(MirrorVariant.Fresnel, OpticalMovementMode.RotateOnly, 2.4f, fresnelR0: 0.12f, solutionPosition: new Vector2(1.5f, -2.26f)),
                    new MirrorPlacementSpec(MirrorVariant.Standard, OpticalMovementMode.RotateOnly, 2.4f, solutionPosition: new Vector2(6.2f, 0.45f))
                },
                ReceiverPositions = new[] { new Vector2(-2.0f, 4.2f) },
                ReceiverThresholds = new[] { 0.40f },
                ReceiverRequiredColors = new[] { OpticalColorMask.None },
                Blockers = new[]
                {
                    new BlockerDefinition(new Vector2(-4.2f, 0.4f), 2.4f, 0f)
                },
                Hazards = new[]
                {
                    new HazardDefinition(new Vector2(1.2f, 0.3f), 0.65f)
                },
                TwoStarTotalIntensity = 0.44f,
                ThreeStarTotalIntensity = 0.465f
            };
        }

        private static DemoLevelDefinition CreatePortalFinaleLevel()
        {
            return new DemoLevelDefinition
            {
                LevelName = "非欧空间传送门",
                Objective = "把光束送入橙色传送门跨越全封闭隔离墙，再用分光镜同时点亮双接收器！",
                Hint = "西侧反射避开红色警报核心进入橙门，从东侧蓝门射出后在分光镜处一分为二",
                RoomHalfExtents = new Vector2(9f, 7f),
                BeamHeight = 0.45f,
                BeamWidth = 0.13f,
                MirrorLength = 2.4f,
                ReceiverRadius = 0.54f,
                MaxReflections = 10,
                MaxPathLength = 60f,
                DistanceAttenuation = 0.015f,
                MinimumIntensity = 0.01f,
                EmitterPositions = new[] { new Vector2(-7.0f, 2.5f) },
                EmitterDirections = new[] { Vector2.right },
                EmitterInitialIntensities = new[] { 2.4f },
                EmitterColors = new[] { OpticalColorMask.Cyan },
                MirrorPositions = new[]
                {
                    new Vector2(-2.5f, 2.5f),
                    new Vector2(-5.0f, -3.5f),
                    new Vector2(3.8f, 0.0f),
                    new Vector2(6.6f, 0.0f)
                },
                InitialMirrorAngles = new[] { -30f, -30f, 20f, -20f },
                SolutionMirrorAngles = new[] { -56.3099f, -56.3099f, 45f, -45f },
                MirrorReflectivities = new[] { 0.92f, 0.92f, 0.50f, 0.92f },
                MirrorSpecs = new[]
                {
                    new MirrorPlacementSpec(MirrorVariant.Standard, OpticalMovementMode.RotateOnly, 2.4f, solutionPosition: new Vector2(-2.5f, 2.5f)),
                    new MirrorPlacementSpec(MirrorVariant.Standard, OpticalMovementMode.RotateOnly, 2.4f, solutionPosition: new Vector2(-5.0f, -3.5f)),
                    new MirrorPlacementSpec(MirrorVariant.BeamSplitter, OpticalMovementMode.RotateOnly, 2.4f, transmissivity: 0.48f, solutionPosition: new Vector2(3.8f, 0.0f)),
                    new MirrorPlacementSpec(MirrorVariant.Standard, OpticalMovementMode.RotateOnly, 2.4f, solutionPosition: new Vector2(6.6f, 0.0f))
                },
                Portals = new[]
                {
                    new PortalPairDefinition(
                        new Vector2(-1.4f, -3.5f),
                        90f,
                        new Vector2(1.4f, 0.0f),
                        90f,
                        2.1f,
                        0.96f,
                        false)
                },
                ReceiverPositions = new[]
                {
                    new Vector2(3.8f, 4.0f),
                    new Vector2(6.6f, -4.0f)
                },
                ReceiverThresholds = new[] { 0.48f, 0.42f },
                ReceiverRequiredColors = new[] { OpticalColorMask.None, OpticalColorMask.None },
                Blockers = new[]
                {
                    // Full-height central divider separating West and East chambers
                    new BlockerDefinition(new Vector2(0.0f, 0.0f), 13.6f, 90f)
                },
                Hazards = new[]
                {
                    new HazardDefinition(new Vector2(-5.4f, 0.2f), 0.65f)
                },
                TwoStarTotalIntensity = 1.00f,
                ThreeStarTotalIntensity = 1.04f
            };
        }

        private static DemoLevelDefinition CreateSandboxLabLevel()
        {
            return new DemoLevelDefinition
            {
                LevelName = "自由光学实验室",
                Objective = "自由拖拽光源、三棱镜、分光镜、菲涅尔镜与传送门，实时验证色散、全反射与分束！",
                Hint = "可点击右侧工具栏自由增删元件、切换白/红/绿/蓝/青激光颜色",
                RoomHalfExtents = new Vector2(9f, 7f),
                BeamHeight = 0.45f,
                BeamWidth = 0.13f,
                MirrorLength = 2.4f,
                ReceiverRadius = 0.54f,
                MaxReflections = 12,
                MaxPathLength = 65f,
                DistanceAttenuation = 0.012f,
                MinimumIntensity = 0.01f,
                EmitterPositions = new[] { new Vector2(-7.2f, 2.2f) },
                EmitterDirections = new[] { Vector2.right },
                EmitterInitialIntensities = new[] { 2.5f },
                EmitterColors = new[] { OpticalColorMask.White },
                MirrorPositions = new[]
                {
                    new Vector2(1.5f, 2.2f),
                    new Vector2(3.5f, -2.0f),
                    new Vector2(-1.5f, -3.5f)
                },
                InitialMirrorAngles = new[] { 45f, -30f, 15f },
                SolutionMirrorAngles = new[] { 45f, -30f, 15f },
                MirrorReflectivities = new[] { 0.50f, 0.94f, 0.96f },
                MirrorSpecs = new[]
                {
                    new MirrorPlacementSpec(MirrorVariant.BeamSplitter, OpticalMovementMode.Free, 2.4f, transmissivity: 0.48f),
                    new MirrorPlacementSpec(MirrorVariant.Standard, OpticalMovementMode.Free, 2.4f),
                    new MirrorPlacementSpec(MirrorVariant.Fresnel, OpticalMovementMode.Free, 2.4f, fresnelR0: 0.12f)
                },
                Prisms = new[]
                {
                    new PrismDefinition(
                        new Vector2(-4.0f, 2.0f),
                        76f,
                        76f,
                        1.65f,
                        1.28f,
                        1.44f,
                        1.58f,
                        0.95f,
                        OpticalMovementMode.Free)
                },
                Portals = new[]
                {
                    new PortalPairDefinition(
                        new Vector2(-5.5f, -3.5f),
                        90f,
                        new Vector2(5.5f, 3.6f),
                        -90f,
                        2.0f,
                        0.96f,
                        true)
                },
                ReceiverPositions = new[]
                {
                    new Vector2(5.8f, 0.8f),
                    new Vector2(5.8f, -3.5f)
                },
                ReceiverThresholds = new[] { 0.40f, 0.40f },
                ReceiverRequiredColors = new[] { OpticalColorMask.None, OpticalColorMask.None },
                Blockers = new BlockerDefinition[0],
                IsSandbox = true,
                TwoStarTotalIntensity = 0.80f,
                ThreeStarTotalIntensity = 1.00f
            };
        }
    }
}
