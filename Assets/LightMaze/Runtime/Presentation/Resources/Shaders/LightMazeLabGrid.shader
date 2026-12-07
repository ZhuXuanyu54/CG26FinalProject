Shader "LightMaze/LabGrid"
{
    Properties
    {
        _BaseColor ("Base Slate Color", Color) = (0.032, 0.048, 0.075, 1)
        _MinorGridColor ("Minor Grid Color", Color) = (0.07, 0.17, 0.25, 1)
        _MajorGridColor ("Major Grid Color", Color) = (0.14, 0.45, 0.62, 1)
        _Metallic ("Metallic", Range(0, 1)) = 0.28
        _Glossiness ("Smoothness", Range(0, 1)) = 0.66
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        struct Input
        {
            float3 worldPos;
        };

        fixed4 _BaseColor;
        fixed4 _MinorGridColor;
        fixed4 _MajorGridColor;
        half _Metallic;
        half _Glossiness;

        float GridLine(float2 coord, float thickness)
        {
            float2 grid = abs(frac(coord - 0.5) - 0.5) / max(fwidth(coord), 1e-4);
            float lineVal = min(grid.x, grid.y);
            return 1.0 - saturate(lineVal / thickness);
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 xz = IN.worldPos.xz;
            float minorLine = GridLine(xz, 1.15);
            float majorLine = GridLine(xz / 3.0, 1.45);

            float r = length(xz);
            float compass = 1.0 - saturate(abs(frac(r / 3.0) - 0.5) / max(fwidth(r / 3.0), 1e-4) * 1.5);
            float compassMask = smoothstep(7.5, 1.5, r) * compass * 0.45;

            float radialFade = saturate(1.0 - r * 0.045);

            fixed3 col = _BaseColor.rgb;
            col = lerp(col, _MinorGridColor.rgb, minorLine * 0.45 * radialFade);
            col = lerp(col, _MajorGridColor.rgb, max(majorLine * 0.72, compassMask) * radialFade);

            o.Albedo = col;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Emission = _MinorGridColor.rgb * minorLine * 0.10 * radialFade +
                         _MajorGridColor.rgb * max(majorLine * 0.26, compassMask * 0.35) * radialFade;
            o.Alpha = 1.0;
        }
        ENDCG
    }
    FallBack "Standard"
}
