// Cheap glossy "candy ball" look for phones: all lighting comes from the view-space normal, no scene lights.
Shader "Bubble3D/Gloss"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Color", Color) = (1,1,1,1)
        _EmissionColor ("Glow", Color) = (0,0,0,1)
        _Gloss ("Ball highlight", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _BaseColor; half4 _EmissionColor; half _Gloss;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float3 n : TEXCOORD0; float2 uv : TEXCOORD1; float3 vp : TEXCOORD2; };
            V vert (A i)
            {
                V o; float3 w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(w); o.vp = TransformWorldToView(w);
                o.n = TransformWorldToViewDir(TransformObjectToWorldNormal(i.n)); o.uv = i.uv; return o;
            }
            half4 frag (V i) : SV_Target
            {
                // basis that faces the eye, so balls look the same anywhere on screen
                float3 z = normalize(-i.vp), x = normalize(cross(float3(0,1,0), z)), y = cross(z, x), m = normalize(i.n);
                float3 n = float3(dot(m, x), dot(m, y), dot(m, z));
                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                half d = dot(n, normalize(float3(-0.35, 0.42, 0.84)));
                half3 col = lerp(c * c * 0.35, c, smoothstep(-0.15, 0.75, d));
                col += (c * 0.55 + 0.12) * pow(saturate(dot(n, normalize(float3(-0.2, 0.22, 0.95)))), 7) * 0.75;      // bright centre
                half low = smoothstep(0.62, 0.97, dot(n.xy, normalize(float2(0.45, -0.89))));                          // light from below
                col += low * lerp(half3(0.25, 0.55, 0.75), c, 0.35) * 0.75 * _Gloss;
                float2 q = n.xy - float2(-0.42, 0.62); q = float2(q.x * 0.82 + q.y * 0.57, q.y * 0.82 - q.x * 0.57);   // window highlight
                half hl = 1 - smoothstep(0.75, 1.15, length(q / float2(0.24, 0.1)));
                float2 q2 = n.xy - float2(-0.70, 0.36); hl = max(hl, 1 - smoothstep(0.7, 1.2, length(q2 / 0.05)));
                col = lerp(col, 1, hl * 0.93 * _Gloss);
                col += pow(saturate(dot(n, normalize(float3(-0.5, 0.3, 0.8)))), 26) * 0.6 * (1 - _Gloss);               // metal / facets
                col *= lerp(0.55, 1, smoothstep(0.02, 0.3, n.z));                                                      // soft dark outline
                return half4(col + _EmissionColor.rgb, 1);
            }
            ENDHLSL
        }
    }
}
