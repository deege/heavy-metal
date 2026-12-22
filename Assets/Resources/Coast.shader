Shader "Wing Riot/Storm sea"
{
    Properties
    {
        [PerRendererData] _MainTex ("Shore", 2D) = "white" {}
        _Tide ("Time, scroll, shoals, storm", Vector) = (0,0,0,0)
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
            #pragma multi_compile_local _ SHORE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Tide;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.uv = uv;
                return o;
            }

            float Hash(float2 p)
            {
                float3 q = frac(float3(p.xyx) * .1031);
                q += dot(q,q.yzx + 33.33);
                return frac((q.x+q.y)*q.z);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f*f*(3-2*f);
                return lerp(lerp(Hash(i), Hash(i+float2(1,0)),f.x),
                    lerp(Hash(i+float2(0,1)), Hash(i+1), f.x),f.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float t = _Tide.x;
                #if defined(SHORE)
                    half4 land = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
                    float n = Noise(uv*71 + float2(0,t*1.6));
                    float2 d = float2(.008,.012) * (.38 + n*1.45 + .25*sin(t*3));
                    float surf = max(max(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv+d).a,
                                         SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv-d).a),
                                     max(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv+float2(d.x,-d.y)).a,
                                         SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv+float2(-d.x,d.y)).a));
                    half3 foam = lerp(half3(.02,.19,.26),half3(.56,.88,.94),smoothstep(.36,.84,n));
                    return half4(lerp(foam,land.rgb * half3(.58,.71,.86),land.a),max(land.a,surf*.67));
                #else
                    float2 p = (uv-.5)*float2(1280,800);
                    float shoal = _Tide.z, storm = _Tide.w;
                    float2 v = p - float2(80*sin(t*.23),75);
                    float r = length(v);
                    float spin = storm*(1-smoothstep(190,790,r));
                    float angle = spin*(2.8-r*.003)+.12*sin(t*.75);
                    float2 q = lerp(p,mul(float2x2(cos(angle),-sin(angle),sin(angle),cos(angle)),v),spin);
                    q.y += _Tide.y + t*15;
                    float deep = Noise(q*.004);
                    float body = Noise(q*float2(.011,.019)+deep*2-t*.21);
                    float strand = Noise(q*float2(.026,.082)+body*3+float2(t*.23,0));
                    float fleck = Noise(q*.142 + strand*1.4-t*.42);
                    float curl = sin(r*.048+atan2(v.y,v.x)*5+t*2.6+body*4);
                    float crest = body*.42+strand*.43+fleck*.15+.10*spin*curl;
                    half3 trough = lerp(half3(.006,.015,.056),half3(.005,.108,.129),shoal);
                    half3 peak = lerp(half3(.035,.145,.24),half3(.014,.33,.32),shoal);
                    half3 water = lerp(trough,peak,saturate(deep*.49+crest*.94-.3));
                    water += half3(.016,.046,.058)*smoothstep(.56,.61,crest);
                    water += half3(.062,.117,.127)*smoothstep(.715,.775,crest);
                    water += half3(.125,.21,.235)*smoothstep(.813,.858,crest);
                    water += spin*half3(.038,.031,.092)*smoothstep(.3,.94,curl);
                    water *= 1-spin*.82*(1-smoothstep(20,212,r));
                    return half4(water,lerp(.65,.9,smoothstep(.53,.79,crest)));
                #endif
            }
            ENDHLSL
        }
    }
}
