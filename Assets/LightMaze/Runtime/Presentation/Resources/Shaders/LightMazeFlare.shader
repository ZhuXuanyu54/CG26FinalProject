Shader "LightMaze/Flare"
{
    Properties
    {
        _Boost ("Intensity Boost", Float) = 1.5
    }
    SubShader
    {
        Tags
        {
            "Queue" = "Transparent+12"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Blend One One
        ZWrite Off
        Cull Off
        Lighting Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 uv2 : TEXCOORD1;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 uv2 : TEXCOORD1;
            };

            float _Boost;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                o.uv2 = v.uv2;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0;
                float r = length(p);
                if (r > 1.0)
                {
                    discard;
                }

                float mode = i.uv2.x;
                float inten = max(0.0, i.color.a) * _Boost;
                float3 col = i.color.rgb;
                float3 outRgb = 0.0;

                if (mode < 0.5)
                {
                    // Mode 0: Optical diffraction star + core glow
                    float core = exp(-r * r * 18.0) * 1.9;
                    float halo = exp(-r * r * 4.5) * 0.65;
                    float starX = exp(-abs(p.y) * 18.0) * exp(-abs(p.x) * 2.8);
                    float starY = exp(-abs(p.x) * 18.0) * exp(-abs(p.y) * 2.8);
                    float3 hot = lerp(col, float3(1.0, 1.0, 1.0), 0.65);
                    outRgb = hot * (core + (starX + starY) * 0.75) + col * halo;
                }
                else if (mode < 1.5)
                {
                    // Mode 1: Soft radial floor glow pool
                    float falloff = pow(saturate(1.0 - r), 2.2) * exp(-r * r * 1.6);
                    outRgb = col * falloff * 0.42;
                }
                else if (mode < 2.5)
                {
                    // Mode 2: Floating Tyndall dust mote
                    float speck = exp(-r * r * 6.5);
                    outRgb = lerp(col, float3(1.0, 1.0, 1.0), 0.35) * speck * 0.85;
                }
                else
                {
                    // Mode 3: Portal energy curtain shimmer
                    float edgeFade = pow(saturate(1.0 - abs(p.x)), 1.6) * pow(saturate(1.0 - abs(p.y)), 0.7);
                    float ripple = 0.75 + 0.35 * sin(p.x * 8.0 - _Time.y * 5.0) * cos(p.y * 6.0 + _Time.y * 3.5);
                    float rim = exp(-abs(abs(p.x) - 0.88) * 14.0);
                    outRgb = col * (edgeFade * ripple * 0.9 + rim * 1.4);
                }

                return fixed4(outRgb * inten, 1.0);
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
