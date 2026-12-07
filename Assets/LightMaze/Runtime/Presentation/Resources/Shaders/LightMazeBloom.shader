Shader "Hidden/LightMaze/Bloom"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }
    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    sampler2D _BloomTex;
    float _Threshold;
    float _SoftKnee;
    float _BloomIntensity;
    float _HazardPulse;
    float _Exposure;
    float _Sharpness;

    struct v2f
    {
        float4 pos : SV_POSITION;
        float2 uv : TEXCOORD0;
    };

    v2f vert(appdata_img v)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.uv = v.texcoord;
        return o;
    }

    float3 ToLinear(float3 c)
    {
        #ifdef UNITY_COLORSPACE_GAMMA
            return GammaToLinearSpace(max(c, 0.0));
        #else
            return max(c, 0.0);
        #endif
    }

    float3 ToDisplay(float3 c)
    {
        #ifdef UNITY_COLORSPACE_GAMMA
            return LinearToGammaSpace(max(c, 0.0));
        #else
            return max(c, 0.0);
        #endif
    }

    float3 ACESFilmic(float3 x)
    {
        const float a = 2.51;
        const float b = 0.03;
        const float c = 2.43;
        const float d = 0.59;
        const float e = 0.14;
        return saturate((x * (a * x + b)) / (x * (c * x + d) + e));
    }

    fixed4 fragPrefilter(v2f i) : SV_Target
    {
        float2 d = _MainTex_TexelSize.xy;
        float3 c0 = ToLinear(tex2D(_MainTex, i.uv + float2(-d.x, -d.y)).rgb);
        float3 c1 = ToLinear(tex2D(_MainTex, i.uv + float2( d.x, -d.y)).rgb);
        float3 c2 = ToLinear(tex2D(_MainTex, i.uv + float2(-d.x,  d.y)).rgb);
        float3 c3 = ToLinear(tex2D(_MainTex, i.uv + float2( d.x,  d.y)).rgb);
        float3 color = (c0 + c1 + c2 + c3) * 0.25;

        float br = max(color.r, max(color.g, color.b));
        float knee = _Threshold * _SoftKnee + 1e-4;
        float soft = br - _Threshold + knee;
        soft = clamp(soft, 0.0, 2.0 * knee);
        soft = soft * soft / (4.0 * knee);
        float contrib = max(soft, br - _Threshold) / max(br, 1e-4);
        return fixed4(color * max(0.0, contrib), 1.0);
    }

    fixed4 fragDownsample(v2f i) : SV_Target
    {
        float2 d = _MainTex_TexelSize.xy;
        float3 sum = tex2D(_MainTex, i.uv).rgb * 4.0;
        sum += tex2D(_MainTex, i.uv + float2(-d.x, -d.y)).rgb;
        sum += tex2D(_MainTex, i.uv + float2( d.x, -d.y)).rgb;
        sum += tex2D(_MainTex, i.uv + float2(-d.x,  d.y)).rgb;
        sum += tex2D(_MainTex, i.uv + float2( d.x,  d.y)).rgb;
        return fixed4(sum * 0.125, 1.0);
    }

    fixed4 fragUpsample(v2f i) : SV_Target
    {
        float2 d = _MainTex_TexelSize.xy * 1.0;
        float3 sum = tex2D(_MainTex, i.uv).rgb * 4.0;
        sum += tex2D(_MainTex, i.uv + float2(-d.x,  0.0)).rgb * 2.0;
        sum += tex2D(_MainTex, i.uv + float2( d.x,  0.0)).rgb * 2.0;
        sum += tex2D(_MainTex, i.uv + float2( 0.0, -d.y)).rgb * 2.0;
        sum += tex2D(_MainTex, i.uv + float2( 0.0,  d.y)).rgb * 2.0;
        sum += tex2D(_MainTex, i.uv + float2(-d.x, -d.y)).rgb;
        sum += tex2D(_MainTex, i.uv + float2( d.x, -d.y)).rgb;
        sum += tex2D(_MainTex, i.uv + float2(-d.x,  d.y)).rgb;
        sum += tex2D(_MainTex, i.uv + float2( d.x,  d.y)).rgb;
        return fixed4(sum / 16.0, 1.0);
    }

    fixed4 fragComposite(v2f i) : SV_Target
    {
        float2 t = _MainTex_TexelSize.xy;
        float3 center = ToLinear(tex2D(_MainTex, i.uv).rgb);
        float3 n = ToLinear(tex2D(_MainTex, i.uv + float2(0.0,  t.y)).rgb);
        float3 s = ToLinear(tex2D(_MainTex, i.uv + float2(0.0, -t.y)).rgb);
        float3 e = ToLinear(tex2D(_MainTex, i.uv + float2( t.x, 0.0)).rgb);
        float3 w = ToLinear(tex2D(_MainTex, i.uv + float2(-t.x, 0.0)).rgb);

        // Contrast-adaptive unsharp mask: sharpen edges, back off on high-contrast pixels to avoid halos
        float3 mn = min(center, min(min(n, s), min(e, w)));
        float3 mx = max(center, max(max(n, s), max(e, w)));
        float3 amp = saturate(min(mn, 2.0 - mx) / max(mx, 1e-4));
        float3 detail = center * 4.0 - (n + s + e + w);
        float3 scene = max(center + detail * 0.25 * _Sharpness * sqrt(amp), 0.0);

        float3 bloom = max(tex2D(_BloomTex, i.uv).rgb, 0.0);

        float3 hdr = (scene + bloom * _BloomIntensity) * _Exposure;
        float3 mapped = ACESFilmic(hdr);

        // Subtle optical laboratory vignette + hazard edge pulse
        float2 centered = i.uv - 0.5;
        float dist2 = dot(centered, centered);
        float vig = saturate(1.0 - dist2 * 0.55);
        mapped *= vig;

        if (_HazardPulse > 0.001)
        {
            float border = smoothstep(0.14, 0.48, dist2);
            mapped = lerp(mapped, float3(0.95, 0.06, 0.08), border * _HazardPulse * 0.55);
        }

        return fixed4(ToDisplay(mapped), 1.0);
    }

    // Frosted-glass backdrop: tent-upsample the heavily downsampled scene and tone-map it
    // so HUD panels can sample a soft, display-ready blur of whatever lies behind them.
    fixed4 fragGlassResolve(v2f i) : SV_Target
    {
        float2 d = _MainTex_TexelSize.xy;
        float3 sum = tex2D(_MainTex, i.uv).rgb * 4.0;
        sum += tex2D(_MainTex, i.uv + float2(-d.x,  0.0)).rgb * 2.0;
        sum += tex2D(_MainTex, i.uv + float2( d.x,  0.0)).rgb * 2.0;
        sum += tex2D(_MainTex, i.uv + float2( 0.0, -d.y)).rgb * 2.0;
        sum += tex2D(_MainTex, i.uv + float2( 0.0,  d.y)).rgb * 2.0;
        sum += tex2D(_MainTex, i.uv + float2(-d.x, -d.y)).rgb;
        sum += tex2D(_MainTex, i.uv + float2( d.x, -d.y)).rgb;
        sum += tex2D(_MainTex, i.uv + float2(-d.x,  d.y)).rgb;
        sum += tex2D(_MainTex, i.uv + float2( d.x,  d.y)).rgb;
        float3 c = ToLinear(sum / 16.0);
        return fixed4(ToDisplay(ACESFilmic(c * _Exposure)), 1.0);
    }
    ENDCG

    SubShader
    {
        ZTest Always
        Cull Off
        ZWrite Off

        Pass { CGPROGRAM #pragma vertex vert #pragma fragment fragPrefilter ENDCG }
        Pass { CGPROGRAM #pragma vertex vert #pragma fragment fragDownsample ENDCG }
        Pass
        {
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragUpsample
            ENDCG
        }
        Pass { CGPROGRAM #pragma vertex vert #pragma fragment fragComposite ENDCG }
        Pass { CGPROGRAM #pragma vertex vert #pragma fragment fragGlassResolve ENDCG }
    }
}
