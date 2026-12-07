using System;
using UnityEngine;

namespace LightMaze.Optics
{
    [Flags]
    public enum OpticalColorMask
    {
        None = 0,
        Red = 1 << 0,
        Green = 1 << 1,
        Blue = 1 << 2,
        Yellow = Red | Green,
        Cyan = Green | Blue,
        Magenta = Red | Blue,
        White = Red | Green | Blue
    }

    public static class OpticalColorUtility
    {
        public static Color ToDisplayColor(OpticalColorMask mask, Color fallbackWhite)
        {
            switch (mask)
            {
                case OpticalColorMask.None:
                    return Color.clear;
                case OpticalColorMask.Red:
                    return new Color(1.0f, 0.20f, 0.24f, 1f);
                case OpticalColorMask.Green:
                    return new Color(0.18f, 1.0f, 0.42f, 1f);
                case OpticalColorMask.Blue:
                    return new Color(0.22f, 0.58f, 1.0f, 1f);
                case OpticalColorMask.Yellow:
                    return new Color(1.0f, 0.85f, 0.18f, 1f);
                case OpticalColorMask.Cyan:
                    return new Color(0.15f, 0.95f, 1.0f, 1f);
                case OpticalColorMask.Magenta:
                    return new Color(1.0f, 0.25f, 0.88f, 1f);
                case OpticalColorMask.White:
                    return fallbackWhite;
                default:
                    return fallbackWhite;
            }
        }

        public static int CountPrimaryChannels(OpticalColorMask mask)
        {
            int count = 0;
            if ((mask & OpticalColorMask.Red) != 0) count++;
            if ((mask & OpticalColorMask.Green) != 0) count++;
            if ((mask & OpticalColorMask.Blue) != 0) count++;
            return count;
        }

        public static string FormatChineseName(OpticalColorMask mask)
        {
            switch (mask)
            {
                case OpticalColorMask.None:
                    return "任意光";
                case OpticalColorMask.Red:
                    return "红光";
                case OpticalColorMask.Green:
                    return "绿光";
                case OpticalColorMask.Blue:
                    return "蓝光";
                case OpticalColorMask.Yellow:
                    return "黄光(红+绿)";
                case OpticalColorMask.Cyan:
                    return "青光(绿+蓝)";
                case OpticalColorMask.Magenta:
                    return "品红(红+蓝)";
                case OpticalColorMask.White:
                    return "白光";
                default:
                    return "复色光";
            }
        }
    }

    public readonly struct OpticalRay2D
    {
        public Vector2 Origin { get; }
        public Vector2 Direction { get; }

        public OpticalRay2D(Vector2 origin, Vector2 direction)
        {
            if (direction.sqrMagnitude < 1e-12f)
            {
                throw new ArgumentException("Ray direction must be non-zero.", nameof(direction));
            }

            Origin = origin;
            Direction = direction.normalized;
        }

        public Vector2 GetPoint(float distance)
        {
            return Origin + Direction * distance;
        }
    }

    public readonly struct Segment2D
    {
        public Vector2 A { get; }
        public Vector2 B { get; }

        public Segment2D(Vector2 a, Vector2 b)
        {
            A = a;
            B = b;
        }

        public Vector2 Delta => B - A;
        public float Length => Delta.magnitude;
    }

    public readonly struct Circle2D
    {
        public Vector2 Center { get; }
        public float Radius { get; }

        public Circle2D(Vector2 center, float radius)
        {
            Center = center;
            Radius = Mathf.Max(0f, radius);
        }
    }

    public readonly struct Prism2D
    {
        public Vector2 Center { get; }
        public float Radius { get; }
        public float AngleDegrees { get; }
        public Vector2 V0 { get; }
        public Vector2 V1 { get; }
        public Vector2 V2 { get; }
        public float IorRed { get; }
        public float IorGreen { get; }
        public float IorBlue { get; }
        public float Transmittance { get; }

        public Prism2D(
            Vector2 center,
            float radius,
            float angleDegrees,
            float iorRed = 1.28f,
            float iorGreen = 1.44f,
            float iorBlue = 1.58f,
            float transmittance = 0.94f)
        {
            Center = center;
            Radius = Mathf.Max(0.1f, radius);
            AngleDegrees = angleDegrees;
            IorRed = Mathf.Max(1.01f, iorRed);
            IorGreen = Mathf.Max(1.01f, iorGreen);
            IorBlue = Mathf.Max(1.01f, iorBlue);
            Transmittance = Mathf.Clamp01(transmittance);

            float r0 = angleDegrees * Mathf.Deg2Rad;
            float r1 = (angleDegrees + 120f) * Mathf.Deg2Rad;
            float r2 = (angleDegrees + 240f) * Mathf.Deg2Rad;

            V0 = center + new Vector2(Mathf.Cos(r0), Mathf.Sin(r0)) * Radius;
            V1 = center + new Vector2(Mathf.Cos(r1), Mathf.Sin(r1)) * Radius;
            V2 = center + new Vector2(Mathf.Cos(r2), Mathf.Sin(r2)) * Radius;
        }

        public Segment2D GetEdge(int index)
        {
            switch (index)
            {
                case 0:
                    return new Segment2D(V0, V1);
                case 1:
                    return new Segment2D(V1, V2);
                default:
                    return new Segment2D(V2, V0);
            }
        }

        public float GetIor(OpticalColorMask channel)
        {
            if (channel == OpticalColorMask.Red)
            {
                return IorRed;
            }

            if (channel == OpticalColorMask.Blue)
            {
                return IorBlue;
            }

            return IorGreen;
        }
    }

    public enum OpticalElementKind
    {
        Mirror,
        Receiver,
        Absorber,
        BeamSplitter,
        Prism,
        FresnelMirror,
        Portal,
        ColorFilter,
        Hazard
    }

    public readonly struct OpticalElement2D
    {
        public EntityId Id { get; }
        public OpticalElementKind Kind { get; }
        public Segment2D Segment { get; }
        public Circle2D Circle { get; }
        public float Reflectivity { get; }
        public float Transmissivity { get; }
        public float FresnelR0 { get; }
        public Prism2D Prism { get; }
        public Segment2D ExitSegment { get; }
        public OpticalColorMask ColorMask { get; }

        private OpticalElement2D(
            EntityId id,
            OpticalElementKind kind,
            Segment2D segment,
            Circle2D circle,
            float reflectivity,
            float transmissivity = 0f,
            float fresnelR0 = 0.08f,
            Prism2D prism = default,
            Segment2D exitSegment = default,
            OpticalColorMask colorMask = OpticalColorMask.White)
        {
            Id = id;
            Kind = kind;
            Segment = segment;
            Circle = circle;
            Reflectivity = Mathf.Clamp01(reflectivity);
            Transmissivity = Mathf.Clamp01(transmissivity);
            FresnelR0 = Mathf.Clamp01(fresnelR0);
            Prism = prism;
            ExitSegment = exitSegment;
            ColorMask = colorMask;
        }

        public static OpticalElement2D Mirror(EntityId id, Segment2D segment)
        {
            return Mirror(id, segment, 1f);
        }

        public static OpticalElement2D Mirror(EntityId id, Segment2D segment, float reflectivity)
        {
            return new OpticalElement2D(
                id,
                OpticalElementKind.Mirror,
                segment,
                default,
                reflectivity);
        }

        public static OpticalElement2D Receiver(EntityId id, Circle2D circle)
        {
            return Receiver(id, circle, OpticalColorMask.None);
        }

        public static OpticalElement2D Receiver(
            EntityId id,
            Circle2D circle,
            OpticalColorMask requiredColor)
        {
            return new OpticalElement2D(
                id,
                OpticalElementKind.Receiver,
                default,
                circle,
                0f,
                0f,
                0f,
                default,
                default,
                requiredColor);
        }

        public static OpticalElement2D Absorber(EntityId id, Segment2D segment)
        {
            return new OpticalElement2D(id, OpticalElementKind.Absorber, segment, default, 0f);
        }

        public static OpticalElement2D BeamSplitter(
            EntityId id,
            Segment2D segment,
            float reflectivity,
            float transmissivity)
        {
            return new OpticalElement2D(
                id,
                OpticalElementKind.BeamSplitter,
                segment,
                default,
                reflectivity,
                transmissivity);
        }

        public static OpticalElement2D FresnelMirror(
            EntityId id,
            Segment2D segment,
            float r0,
            float maxReflectivity = 0.98f)
        {
            return new OpticalElement2D(
                id,
                OpticalElementKind.FresnelMirror,
                segment,
                default,
                maxReflectivity,
                0f,
                r0);
        }

        public static OpticalElement2D CreatePrism(EntityId id, Prism2D prism)
        {
            return new OpticalElement2D(
                id,
                OpticalElementKind.Prism,
                default,
                default,
                0f,
                prism.Transmittance,
                0f,
                prism);
        }

        public static OpticalElement2D PrismElement(EntityId id, Prism2D prism)
        {
            return CreatePrism(id, prism);
        }

        public static OpticalElement2D Portal(
            EntityId id,
            Segment2D entrySegment,
            Segment2D exitSegment,
            float efficiency = 0.95f)
        {
            return new OpticalElement2D(
                id,
                OpticalElementKind.Portal,
                entrySegment,
                default,
                efficiency,
                efficiency,
                0f,
                default,
                exitSegment);
        }

        public static OpticalElement2D ColorFilter(
            EntityId id,
            Segment2D segment,
            OpticalColorMask passMask,
            float transmissivity = 0.92f)
        {
            return new OpticalElement2D(
                id,
                OpticalElementKind.ColorFilter,
                segment,
                default,
                0f,
                transmissivity,
                0f,
                default,
                default,
                passMask);
        }

        public static OpticalElement2D Hazard(EntityId id, Circle2D circle)
        {
            return new OpticalElement2D(id, OpticalElementKind.Hazard, default, circle, 0f);
        }
    }

    public readonly struct OpticalHit2D
    {
        public EntityId ElementId { get; }
        public OpticalElementKind Kind { get; }
        public Vector2 Point { get; }
        public Vector2 Normal { get; }
        public float Distance { get; }
        public float Reflectivity { get; }
        public OpticalElement2D Element { get; }
        public float SegmentParameter { get; }

        public OpticalHit2D(
            EntityId elementId,
            OpticalElementKind kind,
            Vector2 point,
            Vector2 normal,
            float distance,
            float reflectivity)
            : this(elementId, kind, point, normal, distance, reflectivity, default, 0.5f)
        {
        }

        public OpticalHit2D(
            EntityId elementId,
            OpticalElementKind kind,
            Vector2 point,
            Vector2 normal,
            float distance,
            float reflectivity,
            OpticalElement2D element,
            float segmentParameter)
        {
            ElementId = elementId;
            Kind = kind;
            Point = point;
            Normal = normal;
            Distance = distance;
            Reflectivity = Mathf.Clamp01(reflectivity);
            Element = element;
            SegmentParameter = Mathf.Clamp01(segmentParameter);
        }
    }

    public readonly struct BeamSegment2D
    {
        public Vector2 Start { get; }
        public Vector2 End { get; }
        public int ReflectionIndex { get; }
        public EntityId EndElementId { get; }
        public float StartIntensity { get; }
        public float EndIntensity { get; }
        public OpticalColorMask ColorMask { get; }

        public BeamSegment2D(Vector2 start, Vector2 end, int reflectionIndex, EntityId endElementId)
            : this(start, end, reflectionIndex, endElementId, 1f, 1f, OpticalColorMask.White)
        {
        }

        public BeamSegment2D(
            Vector2 start,
            Vector2 end,
            int reflectionIndex,
            EntityId endElementId,
            float startIntensity,
            float endIntensity)
            : this(start, end, reflectionIndex, endElementId, startIntensity, endIntensity, OpticalColorMask.White)
        {
        }

        public BeamSegment2D(
            Vector2 start,
            Vector2 end,
            int reflectionIndex,
            EntityId endElementId,
            float startIntensity,
            float endIntensity,
            OpticalColorMask colorMask)
        {
            Start = start;
            End = end;
            ReflectionIndex = reflectionIndex;
            EndElementId = endElementId;
            StartIntensity = Mathf.Max(0f, startIntensity);
            EndIntensity = Mathf.Max(0f, endIntensity);
            ColorMask = colorMask == OpticalColorMask.None ? OpticalColorMask.White : colorMask;
        }
    }

    public readonly struct BeamHotspot2D
    {
        public Vector2 Position { get; }
        public Vector2 Normal { get; }
        public float Intensity { get; }
        public OpticalColorMask ColorMask { get; }
        public OpticalElementKind Kind { get; }
        public bool IsTotalInternalReflection { get; }

        public BeamHotspot2D(
            Vector2 position,
            Vector2 normal,
            float intensity,
            OpticalColorMask colorMask,
            OpticalElementKind kind,
            bool isTotalInternalReflection = false)
        {
            Position = position;
            Normal = normal;
            Intensity = Mathf.Max(0f, intensity);
            ColorMask = colorMask == OpticalColorMask.None ? OpticalColorMask.White : colorMask;
            Kind = kind;
            IsTotalInternalReflection = isTotalInternalReflection;
        }
    }
}
