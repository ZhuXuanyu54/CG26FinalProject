Shader "LightMaze/OpticGlass"
{
    Properties
    {
        _BaseColor ("Glass Tint", Color) = (0.35, 0.85, 1.0, 0.26)
        _RimColor ("Fresnel Rim Color", Color) = (0.75, 0.96, 1.0, 1.0)
        _RimPower ("Fresnel Power", Float) = 2.6
        _RimBoost ("Rim Boost", Float) = 1.45
    }
    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
            };

            fixed4 _BaseColor;
            fixed4 _RimColor;
            float _RimPower;
            float _RimBoost;

            v2f vert(appdata v)
            {
                v2f o;
                float4 wp = mul(unity_ObjectToWorld, v.vertex);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = wp.xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 N = normalize(i.worldNormal);
                float3 V = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
                float ndv = abs(dot(N, V));
                float fresnel = pow(saturate(1.0 - ndv), _RimPower);

                // Subtle spectral dispersion tint along crystal edges
                float3 irid = 0.5 + 0.5 * cos(6.28318 * (fresnel * 1.1 + float3(0.0, 0.33, 0.67)));
                float3 L = normalize(float3(0.45, 0.85, -0.35));
                float3 H = normalize(L + V);
                float spec = pow(max(0.0, abs(dot(N, H))), 48.0) * 1.1;

                float3 rgb = _BaseColor.rgb * (0.65 + 0.35 * ndv) +
                             lerp(_RimColor.rgb, irid, 0.28) * fresnel * _RimBoost +
                             float3(1.0, 1.0, 1.0) * spec;

                float alpha = saturate(_BaseColor.a + fresnel * 0.58 + spec * 0.35);
                return fixed4(rgb, alpha);
            }
            ENDCG
        }
    }
    Fallback "Standard"
}
