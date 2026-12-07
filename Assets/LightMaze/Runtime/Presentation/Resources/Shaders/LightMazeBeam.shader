Shader "LightMaze/Beam"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _IntensityBoost ("Intensity Boost", Float) = 1.65
    }
    SubShader
    {
        Tags
        {
            "Queue" = "Transparent+10"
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

            float _IntensityBoost;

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
                float d = abs(i.uv.y * 2.0 - 1.0);
                float inten = max(0.0, i.color.a);

                float core = exp(-d * d * 36.0) * 2.4;
                float plasma = exp(-d * d * 8.2) * 1.45;
                float aura = pow(saturate(1.0 - d), 2.6) * 0.45;

                float wave = 0.90 + 0.16 * sin(i.uv.x * 3.6 - _Time.y * 9.5);
                float shimmer = 0.94 + 0.08 * sin(i.uv.x * 11.0 + _Time.y * 16.0);

                float3 baseCol = max(i.color.rgb, 0.0);
                float3 coreCol = lerp(baseCol, float3(1.0, 1.0, 1.0), 0.72);

                float energyScale = inten * (0.65 + 0.65 * inten) * _IntensityBoost;
                float3 rgb = (baseCol * (plasma + aura) * wave * shimmer + coreCol * core) * energyScale;

                return fixed4(rgb, 1.0);
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
