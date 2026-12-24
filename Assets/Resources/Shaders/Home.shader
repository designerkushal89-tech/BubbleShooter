// The home picture, bent a little by its mesh, with a light band over the buttons, running water and pulsing lights.
Shader "Bubble3D/Home"
{
    Properties { _MainTex ("Picture", 2D) = "white" {} _Fx ("Band, time, lights", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off Blend Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST; float4 _Fx;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 u : TEXCOORD0; float4 k : TEXCOORD1; };
            struct V { float4 p : SV_POSITION; float2 u : TEXCOORD0; float4 k : TEXCOORD1; float2 q : TEXCOORD2; };
            V vert (A i) { V o; o.p = mul(UNITY_MATRIX_VP, float4(i.p.xyz, 1)); o.u = i.u; o.k = i.k; o.q = i.p.xy; return o; }
            half4 frag (V i) : SV_Target
            {
                half3 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.u).rgb;
                half band = saturate(1 - abs(i.k.y - _Fx.x) * 1.6) * i.k.x; c += c * band * 0.9 + band * 0.10;
                half w = sin(i.q.y * 0.085 - _Fx.y * 7 + sin(i.q.x * 0.55) * 3); c += saturate(w * 1.6 - 0.75) * 0.32 * i.k.z;
                c *= 1 + i.k.w * _Fx.z;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
