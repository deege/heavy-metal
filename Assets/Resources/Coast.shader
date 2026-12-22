Shader "Wing Riot/Storm sea"
{
    Properties
    {
        [PerRendererData] _MainTex ("Shore", 2D) = "white" {}
        _Tide ("Time, scroll, shoals, storm", Vector) = (0,0,0,0)
        [HideInInspector] _Awakening ("Broken seals", Float) = 0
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
            #pragma multi_compile_local _ SHORE EMERGE BREAKERS CLOUDS CANAL CANAL_CLOUDS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Tide;
                float _Awakening;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                #if defined(EMERGE) || defined(BREAKERS)
                    float2 surface : TEXCOORD1;
                #endif
            };

            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.uv = uv;
                #if defined(EMERGE) || defined(BREAKERS)
                    o.surface = TransformObjectToWorld(position).xy - _Tide.yz;
                #endif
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

            // Broken banks of sea cloud. Larger lobes follow the wind, small wisps roll across them.
            float CanalCloud(float2 p, float t)
            {
                float billow = Noise(p);
                p = p * 2.17 + float2(.41, -.37) * billow;
                return .54 * billow + .26 * Noise(p) + .13 * Noise(p * 2.37 + t * .053)
                    + .07 * Noise(p * 6.3 - t * .11);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float t = _Tide.x;
                // Midnight violet, storm purple and lavender from the campaign color key.
                half3 midnight = SRGBToLinear(half3(31,24,54)/255);
                half3 purple = SRGBToLinear(half3(101,84,127)/255);
                half3 lavender = SRGBToLinear(half3(185,166,216)/255);
                #if defined(CANAL)
                    // Blackwater moves below the quays. Bridge shadows stay locked to the crossing.
                    float x = (uv.x-.5)*1280;
                    float y = uv.y*800 + _Tide.y;
                    float2 current = float2(x-_Tide.z*.23, uv.y*800+_Tide.y*.77+t*16);
                    float eddy = Noise(current*float2(.013,.021)+float2(.13*t,0));
                    float ripple = Noise(current*float2(.037,.28)+eddy*2.7);
                    float shimmer = ripple + .26*Noise(current*float2(.007,.094)-t*.22);
                    float nearBank = smoothstep(143,275,abs(x)+eddy*23);
                    float3 water = lerp(float3(16,43,42),float3(53,100,93),eddy*.72);
                    water += float3(42,62,58)*smoothstep(.86,1.22,shimmer);
                    water *= 1-.58*nearBank;
                    float span = frac((y-255)/790+.5)*790-395;
                    water *= .55+.45*smoothstep(115,215,abs(span+17));
                    float glint = max(0,1-abs(abs(x+21*(ripple-.5))-245)/29);
                    water += float3(128,86,31)*glint*smoothstep(.64,1.13,shimmer)*smoothstep(.12,.95,eddy);
                    return half4(SRGBToLinear(water/255),1);
                #elif defined(CANAL_CLOUDS)
                    float2 sky = uv * float2(1280,800) + _Tide.zw + float2(-t * 27, _Tide.y + t * 7);
                    float2 p = float2(sky.x, sky.y + sky.x * .28) / float2(345,215);
                    float edge = smoothstep(.08, .48, abs(uv.x - .5));
                    float density = CanalCloud(p, t);
                    float shade = CanalCloud(p + float2(-.21, .25), t);
                    float cloud = smoothstep(.51, .84, density) * (.07 + .46 * edge);
                    float shadow = smoothstep(.47, .78, shade) * (.10 + .28 * edge);
                    float alpha = cloud + shadow * (1 - cloud);
                    half3 light = lerp(half3(.13,.25,.27), half3(.50,.69,.68), smoothstep(.57,.86,density));
                    return half4(light * cloud / max(.001,alpha), alpha);
                #elif defined(CLOUDS)
                    // Low cloud passes under a faster torn shelf. Curl both layers into the eye wall.
                    float2 q = (uv-.5)*float2(1.6,1);
                    float r = length(q);
                    float eye = _Tide.w;
                    float angle = .092*t-5.2*eye*r;
                    float2 vortex = float2(cos(angle)*q.x-sin(angle)*q.y,sin(angle)*q.x+cos(angle)*q.y);
                    float2 wind = float2(.076*t,_Tide.y*.00175+.051*t);
                    float2 low = vortex*3.4 + wind;
                    float distant = CanalCloud(low,t);
                    float2 high = vortex*6.1 + wind*2.6 + (distant-.5)*1.17;
                    float detail = CanalCloud(high,-t);
                    float edge = smoothstep(.16,.77,abs(q.x)+.22*(detail-.5));
                    float bank = .68*distant+.32*detail+.21*edge;
                    float ring = sin(atan2(vortex.y,vortex.x)*4 + (detail-.5)*3.3);
                    float wall = smoothstep(.13,.4,r+.24*(distant-.5));
                    bank += eye*(.14*ring*wall-.41*(1-wall));
                    float ridge = smoothstep(.4,.76,bank);
                    half3 tint = lerp(midnight,purple,ridge);
                    float silver = smoothstep(.56,.79,bank)*smoothstep(.34,.78,detail);
                    tint = lerp(tint,lavender,.56*silver);
                    // Ink the lower rim of each cloud without introducing projectile-sized highlights.
                    tint *= .79+.21*smoothstep(.015,.07,abs(bank-.57));
                    float coverage = saturate(.28+edge*.42+.64*ridge+.43*eye);
                    return half4(tint,_Tide.z*coverage);
                #elif defined(EMERGE)
                    // A single moving waterline cuts the crown, heart and both independently posed arms.
                    float2 p = input.surface;
                    float eddy = Noise(p*.046 + float2(0,t*3));
                    float h = p.y + 12*sin(p.x*.049+t*7) + 19*(eddy-.5) + _Tide.w;
                    uv.x += .013*(eddy-.5)*(1-smoothstep(-20,28,h));
                    half4 body = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
                    body.rgb = lerp(half3(.02,.28,.43),body.rgb,smoothstep(-22,18,h));
                    body.rgb += half3(.42,.83,.92)*(1-smoothstep(0,10,abs(h)));
                    body.a *= smoothstep(-30,1,h);
                    return body;
                #elif defined(BREAKERS)
                    float2 p = input.surface;
                    float n = Noise(p*float2(.016,.062)+float2(t,-3*t));
                    float froth = Noise(p*.094+n*2-t*2);
                    float drift = Noise(p*.009+float2(-.38,t*.55));
                    float r = length(p*float2(1,2.15)) + 38*(n-.5) + 16*(froth-.5) + 72*(drift-.5);
                    // Successive crests displace a dark trough and leave broken whitecaps behind.
                    float d = r - 70 - 278*t;
                    float crest = min(abs(d),min(abs(d+108+52*drift),abs(d+278+32*t-38*drift)));
                    float swell = 1-smoothstep(3,57,crest);
                    float foam = smoothstep(.74,1.14,swell*.59+froth*.43+n*.26+drift*.35);
                    float fade = smoothstep(0,.27,t)*(1-smoothstep(1.35,3.35,t))*(1-smoothstep(500,638,r));
                    float boil = (1-smoothstep(0,110,abs(p.y)))*(1-smoothstep(185,385,abs(p.x)))
                                  *smoothstep(.31,.84,n*.65+froth*.6)*(1-smoothstep(1.18,2.05,t));
                    half3 color = lerp(half3(.01,.055,.16),half3(.03,.55,.75),swell);
                    color = lerp(color,half3(.81,.98,1),max(foam,boil));
                    return half4(color,fade*max(boil,max(foam,.62*(1-smoothstep(14,76,crest)))));
                #elif defined(SHORE)
                    half4 land = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
                    float n = Noise(uv*71 + float2(0,t*1.6));
                    float2 d = float2(.008,.012) * (.38 + n*1.45 + .25*sin(t*3));
                    float surf = max(max(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv+d).a,
                                         SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv-d).a),
                                     max(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv+float2(d.x,-d.y)).a,
                                         SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv+float2(-d.x,d.y)).a));
                    // Windblown spray breaks off the downwind side of exposed rocks and wrecks.
                    float gust = Noise(uv*32+float2(.63,1.5)*t);
                    float spray = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv+float2(.019,.032)*gust*1.8).a;
                    spray *= smoothstep(.44,.84,n*.35+gust*.77);
                    half3 foam = lerp(purple,lavender,smoothstep(.24,.82,n+.25*gust));
                    return half4(lerp(foam,land.rgb * half3(.71,.57,.93),land.a),max(land.a,max(surf*.68,spray*.73)));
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
                    half3 trough = lerp(midnight*.6,midnight*1.75,shoal);
                    half3 peak = lerp(purple,purple*1.69,shoal);
                    half3 water = lerp(trough,peak,saturate(deep*.49+crest*.94-.3));
                    // Let the abyss swallow the shoals but keep the wave tops legible.
                    water *= 1 - _Awakening * half3(.79,.88,.58);
                    water += _Awakening * half3(.046,.002,.054) * smoothstep(.54,.78,crest);
                    water += lavender*.095*smoothstep(.56,.61,crest);
                    water += lavender*.18*smoothstep(.715,.775,crest);
                    water += lavender*.34*smoothstep(.813,.858,crest);
                    water += spin*half3(.038,.031,.092)*smoothstep(.3,.94,curl);
                    water *= 1-spin*.82*(1-smoothstep(20,212,r));
                    return half4(water,lerp(.65,.9,smoothstep(.53,.79,crest)));
                #endif
            }
            ENDHLSL
        }
    }
}
