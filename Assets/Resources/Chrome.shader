Shader "Wing Riot/Chrome strike"
{
    Properties { [PerRendererData] _MainTex ("Ink", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            struct Vertex { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Vertex Vert(float3 p : POSITION, float2 uv : TEXCOORD0)
            {
                Vertex o;
                o.pos = TransformObjectToHClip(p);
                o.uv = uv;
                return o;
            }
            half4 Frag(Vertex i) : SV_Target
            {
                half4 ink = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                ink.rgb = lerp(ink.rgb, half3(.6,.86,1), .55 + .35 * saturate(ink.r + ink.b));
                return ink;
            }
            ENDHLSL
        }
    }
}
