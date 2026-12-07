Shader "Hidden/LightMaze/GlassPanel"
{
    // Frosted glass HUD panel drawn through Graphics.DrawTexture in OnGUI.
    // _MainTex = blurred, tone-mapped scene backdrop (CameraBloomPostProcess.GlassBackdrop).
    // The quad is expanded by _Margin pixels on every side to leave room for the soft drop shadow.
    Properties
    {
        _MainTex ("Backdrop", 2D) = "black" {}
    }

    SubShader
    {
        Tags { "Queue" = "Overlay" "RenderType" = "Transparent" }
        ZTest Always
        ZWrite Off
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _ScreenUV;     // xy = backdrop uv of inner rect bottom-left, zw = uv size of inner rect
            float4 _RectPx;       // xy = inner rect size in pixels, z = corner radius, w = margin (shadow) in pixels
            float4 _Tint;         // rgb tint colour, a = tint strength over backdrop
            float4 _BorderColor;  // rgb, a = opacity
            float4 _Params;       // x = border width px, y = top sheen, z = shadow opacity, w = backdrop available (0/1)
            float4 _GlowColor;    // rgb inner glow along the border, a = strength

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float RoundedBoxSdf(float2 p, float2 halfSize, float radius)
            {
                float2 q = abs(p) - (halfSize - radius);
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - radius;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 size = _RectPx.xy;
                float radius = min(_RectPx.z, min(size.x, size.y) * 0.5);
                float margin = _RectPx.w;

                // Pixel position inside the inner rect (origin bottom-left, y up).
                float2 p = i.uv * (size + 2.0 * margin) - margin;
                float d = RoundedBoxSdf(p - size * 0.5, size * 0.5, radius);

                float inside = saturate(0.5 - d);
                float2 local = saturate(p / max(size, 1.0));
                float topT = local.y; // 1 at top edge

                // Frosted backdrop
                float2 suv = _ScreenUV.xy + local * _ScreenUV.zw;
                float3 backdrop = tex2D(_MainTex, suv).rgb * _Params.w;
                float3 col = lerp(backdrop, _Tint.rgb, _Tint.a);

                // Soft vertical sheen: brighter top, slightly deeper bottom
                col += _Params.y * (pow(topT, 3.0) * 0.10 + 0.015);
                col *= lerp(0.92, 1.0, topT);

                // Inner glow hugging the rim
                float rimGlow = exp(-max(-d, 0.0) / max(radius * 0.9, 4.0));
                col += _GlowColor.rgb * _GlowColor.a * rimGlow * inside;

                // Hairline border, brighter along the top
                float bw = max(_Params.x, 0.5);
                float ring = saturate(1.0 - abs(d + bw * 0.5) / (bw * 0.5 + 0.6));
                float borderA = _BorderColor.a * lerp(0.45, 1.0, topT);
                col = lerp(col, _BorderColor.rgb, ring * borderA);

                // Specular top highlight line just inside the edge
                float topLine = saturate(1.0 - abs(p.y - (size.y - 1.5)) / 1.0) * step(0.0, -d);
                col += topLine * _Params.y * 0.25;

                float panelAlpha = inside;

                // Drop shadow outside the shape
                float shadow = (1.0 - smoothstep(0.0, max(margin, 1.0), d + 2.0)) * _Params.z * (1.0 - inside);
                // Shadow offset feel: fade top shadow a bit
                shadow *= lerp(1.0, 0.55, saturate((p.y - size.y) / max(margin, 1.0)));

                float alpha = max(panelAlpha, shadow);
                float3 outCol = lerp(float3(0.0, 0.0, 0.0), col, panelAlpha / max(alpha, 1e-4));
                return fixed4(outCol, alpha);
            }
            ENDCG
        }
    }
}
