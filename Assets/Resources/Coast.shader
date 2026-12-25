Shader "Wing Riot/Storm sea"
{
    Properties
    {
        [PerRendererData] _MainTex ("Shore", 2D) = "white" {}
        [HideInInspector] _ShoreRelief ("District banks", 2D) = "black" {}
        [HideInInspector] _ShoreView ("Camera, scroll, visibility", Vector) = (0,0,0,0)
        _Tide ("Time, scroll, shoals, storm", Vector) = (0,0,0,0)
        [HideInInspector] _Awakening ("Broken seals", Float) = 0
        [HideInInspector] _Chapter ("Chapter", Float) = 0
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
            #pragma multi_compile_local _ SHORE EMERGE BREAKERS CLOUDS CANAL CANAL_CLOUDS COURT_FLOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Impact.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_ShoreRelief);
            SAMPLER(sampler_ShoreRelief);
            CBUFFER_START(UnityPerMaterial)
                float4 _ShoreView;
                float4 _Tide;
                float _Awakening;
                float _Chapter;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD3;
                #if defined(EMERGE) || defined(BREAKERS)
                    float2 surface : TEXCOORD1;
                #endif
            };

            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.uv = uv;
                o.world = TransformObjectToWorld(position).xy;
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

            // The same 4x4 atlas drives the raised roofs and the water's contact with the quays.
            // Adjacent tiles overlap by 360 world units. Outside each plate the shore falls away.
            float2 Bank(float2 bank, float tile)
            {
                float2 uv = float2(.5 + bank.x/1280, (bank.y - tile*800 + 40)/1160);
                float2 grid = float2(tile-4*floor(tile/4),floor(tile/4));
                float mask = smoothstep(0,.014,min(uv.y,1-uv.y)) * step(0,tile) * step(tile,15);
                return SAMPLE_TEXTURE2D(_ShoreRelief,sampler_ShoreRelief,
                    (grid+clamp(uv,.002,.998))*.25).gb * mask;
            }

            half3 FarRiver(float2 bank, float t)
            {
                float tile = floor((bank.y+40)/800);
                float2 shore = max(Bank(bank,tile),Bank(bank,tile-1))*_ShoreView.w;
                float coast = 1-smoothstep(1810,2460,bank.y);
                float2 view = _ShoreView.xy;
                // Slow submerged shelves, broad current and a finer skin of moving ripples.
                float2 bed = bank - float2(.62*view.x,.57*_ShoreView.z+.62*view.y);
                float shoal = .7*Noise(bed*.011)+.3*Noise(bed*.025);
                float2 p = bank - .21*view;
                float2 flow = p + float2(0,35*t);
                float swell = Noise(flow*float2(.012,.009));
                float eddy = Noise((flow+float2(t*4,t*17))*float2(.018,.025)+swell);
                p.x += 20*(swell-.5)+9*(eddy-.5);
                p.y += 12*swell + 6*eddy + 1.8*sin(.043*p.x + .6*t);
                float2 wave = float2(p.x,p.y+51*t);
                float roll = Noise(wave*float2(.013,.063)+eddy);
                float chop = Noise((wave+float2(-t*7,t*13))*float2(.031,.118)+roll);
                float peak = .61*roll + .39*chop;
                float crest = smoothstep(.59,.64,peak);
                float bevel = crest*(1-smoothstep(.64,.7,peak));
                float light = smoothstep(.4,.76,shoal*.6 + swell*.4);
                half3 deep = lerp(half3(24,39,63),half3(14,49,66),coast);
                half3 jade = lerp(half3(42,103,115),half3(32,123,127),coast);
                half3 water = lerp(deep,jade,.13 + .36*light + .31*eddy + .19*crest);
                water += half3(20,32,32)*bevel*smoothstep(.4,.61,chop);
                // A broken peach reflection follows the horizon, independent of the current.
                float x = bed.x+60*sin(bed.y*.005)+136*(chop-.5)+92*(roll-.5);
                float sun = (1-smoothstep(0,135,abs(x)))*smoothstep(.4,.73,peak);
                water += half3(141,81,56)*sun*sun;
                water += half3(51,55,55)*smoothstep(.75,.83,peak);
                float edge = shore.x + .079*(chop-.5);
                water *= 1-.38*shore.y-.23*smoothstep(.62,1,edge);
                float foam = smoothstep(.918,.992,edge) + .57*smoothstep(.82,.97,edge)*bevel;
                water += half3(82,124,114)*foam*(.35+.65*eddy);
                return SRGBToLinear(saturate(water/255));
            }

            // The conveyor moves under the bridges even while the camera holds at the press or smith.
            half3 ForgeRace(float x, float y, float t)
            {
                float2 belt = float2(saturate(x/288+.5),frac((y+t*74)/800));
                half3 links = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,belt).rgb;
                // The chain vanishes into the dry tunnel and runs beneath the two outfall rollers.
                if (y >= 5600 && y < 8000)
                    return links * (.11 + .89*smoothstep(76,152,8000-y)) * (.34 + .66*smoothstep(20,95,y-5600));
                if (y >= 10400) return links * (.34 + .66*smoothstep(20,95,y-10400));

                // Broad ink planes with a thin crest. Water scrolls more slowly than the upper rail.
                float2 p = float2(x - .23*_Tide.z, y - .52*_Tide.y + t*53);
                float bend = Noise(p*float2(.012,.021)+float2(t*.1,0));
                p.y += 23*bend + 11*sin(.021*p.x + .011*p.y);
                float current = Noise(p*float2(.014,.078) + bend);
                float ripple = Noise(p*float2(.029,.19) + current);
                float v = .64*current + .21*bend + .15*ripple;
                half3 water = lerp(half3(16,32,51),half3(26,51,73),smoothstep(.39,.43,v));
                water = lerp(water,half3(45,72,99),smoothstep(.57,.59,v));
                water += half3(33,41,49)*smoothstep(.69,.72,v);
                water *= 1 - .48*smoothstep(96,147,abs(x));
                // Tie the current to the fixed sill, independently of the moving wave texture.
                float outlet = (y < 5600 ? 5600 : 10400) - y - 78;
                bool atIntake = y >= 8000 && y < 8200;
                float dist = atIntake ? y-8030 : outlet;
                if (dist < 104)
                {
                    float jet = 1 - smoothstep(37,63,abs(abs(x)-58));
                    float strength = atIntake ? .62 : jet;
                    float wash = 1 - smoothstep(2,88,dist);
                    float spray = Noise(float2(x*.08,dist*.15 + t*3) + bend);
                    float foam = 1 - smoothstep(1,12,abs(dist-6+13*(spray-.5)));
                    water *= .55 + .45*smoothstep(0,57,dist);
                    water += half3(78,139,161)*strength*(wash*spray + .68*foam);
                }
                return SRGBToLinear(water/255);
            }

            // Blender's red channel follows the two aqueduct arms, green covers the drops,
            // blue marks pools and cyan picks out the thin fountain jets.
            half4 Spillways(float2 uv, float t)
            {
                half3 mask = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).rgb;
                half opacity = max(mask.r,max(mask.g,mask.b));
                clip(opacity-.08);
                float2 p = uv*float2(1280,1160);
                float fromLip = abs(p.x-640);
                float2 flow = mask.r > mask.g ? float2(p.y,fromLip+96*t) : p+float2(0,244*t);
                float eddy = Noise(flow*float2(.054,.017));
                flow.x += 5*(eddy-.5);
                float strands = Noise(flow*float2(.18,.026));
                float lace = Noise(flow*float2(.096,.074)+eddy);
                float filaments = Noise(flow*float2(.36,.061)+strands);
                float light = .36*strands+.28*eddy+.16*lace+.2*filaments;
                light = .6*light+.22*smoothstep(.34,.42,light)+.18*smoothstep(.57,.63,light);
                half3 color = lerp(half3(27,72,88),half3(123,186,198),light);
                color += half3(33,39,43)*mask.g*filaments;
                color += half3(103,94,81)*smoothstep(.54,.8,light);
                if (mask.b > .1)
                {
                    float swirl = Noise(p*.117 + float2(sin(t*3),3*t));
                    half3 pool = lerp(half3(46,99,117),half3(153,203,203),swirl);
                    color = lerp(color,pool + mask.g*67,mask.b);
                }
                return half4(SRGBToLinear(color/255),opacity*.91);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = ImpactUV(input.uv, input.world);
                float t = _Tide.x;
                // Midnight violet, storm purple and lavender from the campaign color key.
                half3 midnight = SRGBToLinear(half3(31,24,54)/255);
                half3 purple = SRGBToLinear(half3(101,84,127)/255);
                half3 lavender = SRGBToLinear(half3(185,166,216)/255);
                #if defined(COURT_FLOW)
                    return Spillways(uv,t);
                #elif defined(CANAL)
                    // Blackwater moves below the quays. Bridge shadows stay locked to the crossing.
                    float x = (uv.x-.5)*1280;
                    float y = uv.y*800 + _Tide.y;
                    if (_Tide.w > 1.5) return half4(ForgeRace(x,y,t),1);
                    if (_Tide.w > .5) return half4(FarRiver(float2(x,y),t),1);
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
                    if (_Chapter == 5)
                    {
                        light = lerp(half3(.35,.18,.24), half3(.89,.56,.49), smoothstep(.57,.86,density));
                        float wisp = smoothstep(.45,.79,density)*edge;
                        cloud = .63*cloud+.19*wisp;
                        alpha = cloud + shadow*(1-cloud);
                    }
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
