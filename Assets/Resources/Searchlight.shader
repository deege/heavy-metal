Shader "Wing Riot/Searchlight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Source ("Source blend", Float) = 1
        [HideInInspector] _Bridge ("Bridge silhouette", 2D) = "black" {}
        [HideInInspector] _Chain ("Chain silhouette", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend [_Source] One
        ColorMask RGB

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local_fragment _ COMBAT_LIGHT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Bridge);
            SAMPLER(sampler_Bridge);
            TEXTURE2D(_Chain);
            SAMPLER(sampler_Chain);
            CBUFFER_START(UnityPerMaterial)
                float4 _Lamp; // xy position, z enables ravine bridges, w selects surface lighting
                float4 _Casters[5]; // xy center, zw local right divided by width
                float _Source;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : TEXCOORD1;
                float2 receiver : TEXCOORD2;
            };

            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position);
                output.uv = uv;
                output.color = color * unity_SpriteColor;
                output.receiver = TransformObjectToWorld(position).xy + float2(0, 400);
                return output;
            }

            float2 LocalPoint(float2 receiver, float4 caster)
            {
                float2 delta = receiver - caster.xy;
                return float2(dot(delta, caster.zw), dot(delta, float2(-caster.w, caster.z)));
            }

            half Deck(float2 receiver, float4 caster)
            {
                if (!any(caster.zw)) return 0;
                float2 uv = LocalPoint(receiver, caster) * float2(1, 1180.0 / 312.0) + 0.5;
                if (any(abs(uv - 0.5) > 0.5)) return 0;
                return SAMPLE_TEXTURE2D_LOD(_Bridge, sampler_Bridge, uv, 0).a;
            }

            half Links(float2 receiver, float4 caster)
            {
                if (!any(caster.zw)) return 0;
                float2 uv = LocalPoint(receiver, caster);
                if (abs(uv.x) > 0.5) return 0;
                uv = float2(uv.x + 0.5, frac(uv.y / 9.6 + 0.5));
                return SAMPLE_TEXTURE2D_LOD(_Chain, sampler_Chain, uv, 0).a;
            }

            // Sample the raised deck and chain planes along a ray toward the lamp.
            half Blockers(float2 receiver, float2 ray, half deck)
            {
                half blocked = 0;
                if (_Lamp.z > 0)
                {
                    float2 hit = receiver + ray * 0.16;
                    blocked = max(Deck(hit, _Casters[0]), Deck(hit, _Casters[1])) * (1 - deck);
                }
                float2 chainHit = receiver + ray * lerp(0.20, 0.048, deck);
                return max(blocked, Links(chainHit, _Casters[2]));
            }

            half Visibility(float2 receiver)
            {
                // Project down the tilted scene. Four points on the lens soften distant shadows.
                float2 ray = _Lamp.xy - receiver + float2(0, 255);
                half deck = _Lamp.z > 0 ? max(Deck(receiver, _Casters[0]), Deck(receiver, _Casters[1])) : 0;
                half shadow = 0.25 * (Blockers(receiver, ray + float2(6, 2), deck)
                                    + Blockers(receiver, ray + float2(-2, 6), deck)
                                    + Blockers(receiver, ray + float2(-6, -2), deck)
                                    + Blockers(receiver, ray + float2(2, -6), deck));
                // The links catch the light above the deck and cannot shade themselves.
                shadow *= 1 - Links(receiver, _Casters[2]);
                float2 edgeHit = receiver + ray * 0.33;
                half edges = max(Links(edgeHit, _Casters[3]), Links(edgeHit, _Casters[4]));
                return (1 - shadow) * (1 - edges);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                #if defined(COMBAT_LIGHT)
                // DstColor preserves the ink and surface texture. Iron catches a brighter,
                // wider highlight than the masonry beneath gaps in the railings and links.
                float falloff = 1 - length(input.uv * 2 - 1);
                if (falloff <= 0) return 0;
                half deck = max(Deck(input.receiver, _Casters[0]), Deck(input.receiver, _Casters[1]));
                half chain = max(Links(input.receiver, _Casters[2]),
                    max(Links(input.receiver, _Casters[3]), Links(input.receiver, _Casters[4])));
                float gain = falloff * (6 * falloff + max(10 * deck, 22 * chain));
                return half4(input.color.rgb * (input.color.a * gain), 0);
                #else
                float distanceFromLamp = 1 - input.uv.y;
                float radius = abs(input.uv.x * 2 - 1) / max(distanceFromLamp, 0.001);
                // The outermost shots lie at 1 / 1.2, halfway through the penumbra.
                float cone = (1 - smoothstep(0.6667, 1, radius)) * (1 - 0.45 * radius * radius);
                float decay = 1 + distanceFromLamp * 3.6;
                float light = cone * (1 - smoothstep(0.82, 1, distanceFromLamp)) / (decay * decay);
                half3 tint = lerp(half3(1, 0.67, 0.34), half3(1, 0.39, 0.09), smoothstep(0, 0.45, distanceFromLamp));
                light *= input.color.a;
                // The additive haze remains visible in shadow. The surface material uses
                // DstColor to illuminate the painted surfaces without washing out the ink.
                if (_Lamp.w == 0) return half4(tint * light * 0.29, 0);
                if (light <= 0) return 0;
                float gain = light * 60 / (1 + 3.5 * light);
                return half4(tint * gain * Visibility(input.receiver), 0);
                #endif
            }
            ENDHLSL
        }
    }
}
