// Ice around a bubble: clear shell, white rim, a few cracks and a snow cap. Flat square like the bubble itself.
Shader "Bubble3D/Ice"
{
    Properties { _BaseColor ("Tint", Color) = (0.62,0.88,1,1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-20" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            struct A { float4 p : POSITION; };
            struct V { float4 p : SV_POSITION; float2 q : TEXCOORD0; };
            V vert (A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.q = i.p.xy; return o; }
            half crack (float2 q, float2 a, float2 b, float w) { float2 d = b - a; float t = saturate(dot(q - a, d) / dot(d, d)); return 1 - smoothstep(w * 0.4, w, length(q - a - d * t) + w * 0.5 * t); }
            half4 frag (V i) : SV_Target
            {
                float2 q = i.q; float r = length(q), px = max(fwidth(r), 0.001);
                half k = crack(q, float2(0.1, -0.1), float2(0.62, 0.12), 0.07); k = max(k, crack(q, float2(0.1, -0.1), float2(-0.28, -0.62), 0.07)); k = max(k, crack(q, float2(0.1, -0.1), float2(0.42, -0.6), 0.06)); k = max(k, crack(q, float2(0.1, -0.1), float2(-0.52, -0.02), 0.06));
                half rim = smoothstep(0.7, 0.98, r), snow = smoothstep(0.0, 0.06, q.y - 0.42 - 0.09 * sin(q.x * 11 + 1) - 0.05 * sin(q.x * 23));
                half3 c = lerp(_BaseColor.rgb, 1, max(rim * 0.6, k)); half a = 0.34 + 0.5 * rim + 0.5 * k;
                half3 sc = lerp(half3(0.55, 0.78, 1), 1, saturate(0.25 + q.y)); c = lerp(c, sc, snow); a = lerp(a, 0.98, snow);
                half hl = 1 - smoothstep(0.6, 1.1, length((q - float2(-0.6, 0.08)) / float2(0.09, 0.2))); c = lerp(c, 1, hl); a = max(a, hl * 0.9);
                return half4(c, saturate(a) * saturate((1 - r) / px + 0.5));
            }
            ENDHLSL
        }
    }
}
