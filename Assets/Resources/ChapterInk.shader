Shader "Wing Riot/Chapter ink"
{
    Properties
    {
        [PerRendererData] _MainTex ("Illustration", 2D) = "white" {}
        _Chapter ("Chapter", Float) = 1
        _Card ("Comic", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _Chapter, _Card;
            CBUFFER_END
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
            };
            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0, half4 tint : COLOR)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.uv = uv;
                o.tint = tint;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,input.uv);
                half3 rgb = LinearToSRGB(tex.rgb);
                // sRGB inks from CAMPAIGN.md. Keep the darkest brush lines and brightest paper.
                half3 dark = half3(23,26,34), mid = half3(65,76,96), high = half3(232,163,74);
                if (_Chapter == 2) { dark = half3(51,32,33); mid = half3(164,86,61); high = half3(232,209,167); }
                if (_Chapter == 3) { dark = half3(16,43,42); mid = half3(66,118,106); high = half3(178,154,92); }
                if (_Chapter == 4) { dark = half3(31,24,54); mid = half3(101,84,127); high = half3(185,166,216); }
                if (_Chapter == 5) { dark = half3(85,54,71); mid = half3(201,131,134); high = half3(243,184,135); }
                half l = dot(rgb,half3(.29,.56,.15));
                half3 ink = lerp(dark,mid,saturate((l-.13)/.30));
                ink = lerp(ink,high,saturate((l-.43)/.38)) / 255;
                ink *= saturate(l/.13);
                ink = lerp(ink,1,saturate((l-.81)/.19));
                half blend = .84;
                if (_Chapter == 1) blend = .43 * (1-smoothstep(.08,.24,rgb.r-rgb.b));
                if (_Card > .5)
                {
                    // Preserve the rider's flame-red hair and complexion.
                    half red = smoothstep(.18,.42,rgb.r-max(rgb.b,rgb.g));
                    if (_Chapter==4 && input.uv.x>.27 && input.uv.x<.65) red = max(red,smoothstep(.11,.31,rgb.r-rgb.b));
                    blend = lerp(.83,.12,red);
                }
                if (_Chapter == 5)
                {
                    blend = _Card > .5 ? .12 : .28;
                    // Preserve copper patina and pick out the fine edges of the relief in dusk ink.
                    if (_Card < .5)
                    {
                        blend *= 1 - .7 * smoothstep(.03,.21,rgb.g-rgb.r);
                        rgb *= 1 - .23 * smoothstep(.09,.52,fwidth(l));
                    }
                }
                return half4(SRGBToLinear(lerp(rgb,ink,blend)),tex.a)*input.tint;
            }
            ENDHLSL
        }
    }
}
