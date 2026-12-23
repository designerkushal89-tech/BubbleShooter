// Glossy candy bubble drawn on a flat square: bright rim, dark ring inside it, light from below, window highlight.
// The edge is soft in the shader itself, so bubbles are smooth without multisampling. Very cheap on phones.
Shader "Bubble3D/Gloss"
{
    Properties { _BaseColor ("Color", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-25" "RenderPipeline"="UniversalPipeline" }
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
            half4 frag (V i) : SV_Target
            {
                float2 q = i.q; float r = length(q), px = max(fwidth(r), 0.001);
                half3 c = _BaseColor.rgb, deep = c * c * 0.55 + c * 0.2;
                half low = smoothstep(-0.75, 0.95, dot(q, float2(0.22, -0.95)));
                half3 col = lerp(deep, c, 0.35 + 0.65 * low);                                   // darker above, lighter below
                float2 g = (q - float2(0.12, -0.38)) / float2(0.7, 0.5);
                col += (c * 0.45 + 0.05) * saturate(1 - dot(g, g));                             // light that passes through
                col = lerp(col, deep * 0.8, smoothstep(0.62, 0.86, r) * (0.75 - 0.45 * low));   // dark ring
                half3 rim = c * 0.8 + 0.2 + 0.12 * low;
                col = lerp(col, rim, smoothstep(0.85, 0.91, r));                                // bright rim
                col *= 1 - 0.45 * smoothstep(0.955, 1.0, r);
                float2 h = q - float2(-0.36, 0.54); h = float2(h.x * 0.85 + h.y * 0.53, h.y * 0.85 - h.x * 0.53) / float2(0.3, 0.155);
                col = lerp(col, 1, (1 - smoothstep(0.7, 1.05, length(h))) * (0.72 + 0.25 * h.y));  // window
                return half4(col, saturate((1 - r) / px + 0.5) * _BaseColor.a);
            }
            ENDHLSL
        }
    }
}
