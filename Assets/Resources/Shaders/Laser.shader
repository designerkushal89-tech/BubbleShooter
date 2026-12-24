// Parts of the aiming laser. The picture says how white a point is (red) and how solid (alpha); the colour comes from the mesh.
Shader "Bubble3D/Laser"
{
    Properties { _MainTex ("Parts", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-45" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
            CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; float2 u : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; float2 u : TEXCOORD0; };
            V vert (A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.c = i.c; o.u = i.u; return o; }
            half4 frag (V i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.u); half a = t.a * i.c.a;
                return half4(lerp(i.c.rgb, 1, t.r) * a, a * 0.94); // a little extra light
            }
            ENDHLSL
        }
    }
}
