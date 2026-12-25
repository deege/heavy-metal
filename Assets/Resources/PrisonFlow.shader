Shader "Wing Riot/Prison flow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _FlowMap ("Pool / cascade / melt", 2D) = "black" {}
        _Clock ("Flight time", Float) = 0
        _Spillway ("Pipe outlets", Float) = 0
        _Aqueduct ("Horizontal trough and falls", Float) = 0
        _Smelter ("Crucibles", Float) = 0
        _Rift ("Lava channel", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Impact.hlsl"

            TEXTURE2D(_FlowMap);
            SAMPLER(sampler_FlowMap);
            CBUFFER_START(UnityPerMaterial)
                float _Clock, _Spillway, _Aqueduct, _Smelter, _Rift;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD3;
            };

            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.uv = uv;
                o.world = TransformObjectToWorld(position).xy;
                return o;
            }

            float Hash(float2 p)
            {
                float3 q = frac(float3(p.xyx) * float3(.1031, .1030, .0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Field(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x),
                            lerp(Hash(i + float2(0,1)), Hash(i + 1), f.x), f.y);
            }

            // Warp the current at two scales. A moving contour becomes a crest or a hot seam.
            float Current(float2 p, float t)
            {
                p += 1.7 * float2(Field(p * .72 + t), Field(p.yx * .86 - t));
                return .58 * Field(p) + .29 * Field(p * 2.91 - t) + .13 * Field(p * 7.1 + t);
            }

            // Plate coordinates are in 1280 x 800 pixels, y up. Mirror both banks about the aisle.
            float2 OutletOffset(float2 p)
            {
                float2 d = float2(abs(p.x - 640) - 222, p.y - 58);
                d.y -= 233 * clamp(round(d.y / 233), 0, 2);
                return d;
            }

            half3 Water(float2 p, float t)
            {
                float bank = abs(p.x - 640);
                float2 d = OutletOffset(p);
                float spray = saturate(1 - length(d * float2(.92,1.16)) / 92);
                float ripples = length(d) * .29 - t * 6;
                // Each pair of jets pushes toward the middle before joining the main current.
                float inlet = smoothstep(16, 140, bank) * (1 - smoothstep(38, 110, abs(d.y)));
                float incoming = Current((float2(bank,p.y) + float2(65,12)*t) * float2(.038,.026), t*.12);
                float downstream = Current((p + float2(0,38)*t) * float2(.020,.053), t*.12);
                float crest = lerp(downstream, incoming, inlet);
                float wave = sin(ripples + crest * 4) * spray;
                float glint = smoothstep(.65,.91,crest + wave * .19);
                float foam = smoothstep(.56,1.13,spray * .85 + crest * .49 + .15 * wave);
                return half3(.003,.032,.058) + half3(.012,.116,.149) * crest
                    + half3(.04,.32,.38) * glint + half3(.33,.64,.66) * foam;
            }

            half3 Waterfall(float2 p, float t)
            {
                float bank = abs(p.x - 640);
                float across, along;
                if (_Aqueduct > 0)
                {
                    // Projected lip positions from PrisonDistricts. Travel starts horizontally,
                    // then bends down along the parabolic sheet as the water accelerates.
                    float drop = (p.x < 640 ? 454 : 518) - p.y;
                    float u = 320 - bank + drop;
                    // Invert u = 126*s + 338*s*s for the falling part of the path.
                    float s = max(u, 0) * 2 / (126 + sqrt(126*126 + 1352*max(u, 0)));
                    across = drop - 338*s*s;
                    along = u - drop * .55;
                }
                else
                {
                    // Spillway outlets project 77 pixels inward for a 98 pixel drop.
                    float2 jet = normalize(float2(77,98));
                    float2 offset = -float2(bank, p.y);
                    across = dot(offset, float2(jet.y, -jet.x));
                    along = dot(offset, jet);
                }
                float stream = Current(float2(across * .094, (along - t * 146) * .019), t * .14);
                float streak = smoothstep(.48,.86,stream);
                return half3(.01,.135,.19) + half3(.32,.57,.58) * streak;
            }

            float2 VatOffset(float2 p)
            {
                float side = p.x < 640 ? -1 : 1;
                float2 d = p - float2(640 + side * 450, 180.5 + side * 20.36);
                // Keep space above each rim for the plume, including the highest pair.
                d.y -= 234.33 * clamp(round((d.y - 30) / 234.33), 0, 2);
                return d;
            }

            // The smelter's green mask follows the spout, then a parabolic drop into the runner.
            half3 Pour(float2 p, float t)
            {
                float inward = 450 - abs(p.x - 640);
                float fall = saturate((inward - 151.6) / 53.6);
                float across = VatOffset(p).y + 69.3 * fall * fall;
                float along = inward - .45 * across * fall;
                float bands = Current(float2((along - 138*t)*.025, across*.112), t*.25);
                float core = 1 - smoothstep(1, 15, abs(across));
                return lerp(half3(.63,.048,.004), half3(1.38,.49,.058),
                    smoothstep(.25,.92,bands + .21*core));
            }

            float2 MoltenCoordinates(float2 p, float t)
            {
                float side = p.x < 640 ? -1 : 1;
                if (_Smelter > 0)
                {
                    // Unproject the six elliptical vat rims to circles. Only their contents turn.
                    float2 local = VatOffset(p);
                    local.y /= .808;
                    if (length(local) < 93)
                    {
                        float sn, cs;
                        sincos(t * .46 * side + length(local) * .009, sn, cs);
                        return mul(float2x2(cs, -sn, sn, cs), local) + side * 160;
                    }
                }
                if (_Rift > 0)
                {
                    // The braziers rise on the piers. The river follows the bends below.
                    if (abs(p.x - 640) > 450) return p - float2(0, 55*t);
                    p.x += 105*smoothstep(0,240,p.y) - 130*smoothstep(240,540,p.y);
                }
                return p + float2(0, 24*t);
            }

            // Select the closest landing before measuring the ripple, 67 px below each lip.
            float2 PourImpact(float2 p)
            {
                return float2(abs(p.x-640) - 245, VatOffset(p + float2(0,67)).y);
            }

            half3 Melt(float2 p, float t, float heat)
            {
                float2 q = MoltenCoordinates(p, t) * float2(.018,.024);
                float crust = Current(q, t * .066);
                float seam = 1 - smoothstep(.01,.083,abs(crust - .5));
                float hot = smoothstep(.37,.73,crust);
                half3 color = lerp(half3(.037,.005,.012),half3(.71,.058,.008),hot);
                if (_Smelter > 0 && abs(p.x-640) < 290)
                {
                    float r = length(PourImpact(p) * float2(1,.83));
                    float ring = sin(.54*r - 9*t + 2*crust);
                    color += half3(1.18,.31,.028) * (1 - smoothstep(3,31,r)) * (.78 + .24*ring);
                }
                return heat * (color + half3(.59,.172,.009) * seam
                    + half3(.18,.22,.035) * smoothstep(.69,.87,crust));
            }

            // Two rising noise scales break up the silhouette as the plume expands.
            float Vapor(float2 d, float t)
            {
                float rise = saturate(d.y / 150);
                float2 q = float2(d.x, d.y - t*89);
                float curl = Field(q * .016 + float2(t*.31, 0)) - .5;
                q.x += 52 * curl;
                float clouds = Current(q * float2(.023,.017), t*.38);
                float width = 34 + 58*rise;
                float edge = abs(q.x) / width;
                float density = smoothstep(.28, .81, clouds + .25 - .6*edge*edge);
                return density * smoothstep(-19, 12, d.y) * (1 - smoothstep(26, 150, d.y));
            }

            half4 Splash(float2 d, float t)
            {
                if (abs(d.x) > 116 || d.y < -40 || d.y > 105) return 0;
                float mist = Vapor(d * float2(.65,1.5), t) * .42;
                float froth = Current(d * float2(.07,.105) - float2(t*.86,t*3.5), t*.7);
                float rim = length((d - float2(4,3)) / float2(60,22));
                float foam = smoothstep(.29,.67,froth + .47 - .75*rim);
                // Small jets launch from the impact, stretch along their velocity and fall back.
                float spray = 0;
                if (abs(d.x) < 105 && d.y > -15 && d.y < 64)
                {
                    [unroll] for (int j = 0; j < 12; j++)
                    {
                        float phase = t * (1.65 + .06*j) + j*.618;
                        float age = frac(phase);
                        float seed = Hash(float2(j, floor(phase)));
                        float reach = (seed - .42)*134;
                        float height = 16 + 37*frac(seed*7);
                        float2 center = float2(reach*(age+.19), 4*height*age*(1-age) - 9*age);
                        float2 velocity = float2(reach, 4*height*(1-2*age) - 9);
                        float2 v = d - center;
                        float tail = saturate(-dot(v, velocity) / max(dot(velocity, velocity), 1) * 24);
                        float dist = length(v + velocity * (tail/24));
                        spray += (1 - smoothstep(.35, 2.4, dist + tail)) * (1 - age*.63);
                    }
                }
                float alpha = saturate(.83*foam + spray + mist);
                return half4(lerp(half3(.29,.64,.76), half3(.85,1,1), saturate(foam+spray))*alpha, alpha);
            }

            // Short heavy drops fall back into the channel. Thin sparks cool in flight.
            half4 Spatter(float2 d, float t)
            {
                if (abs(d.x) > 48 || d.y < -11 || d.y > 54) return 0;
                half4 spray = 0;
                [unroll] for (int j = 0; j < 13; j++)
                {
                    bool spark = j >= 6;
                    float phase = t * (2.1 + .067*j) + j*.618;
                    float age = frac(phase);
                    float seed = Hash(float2(j, floor(phase)));
                    float reach = (seed - .58) * (spark ? 77 : 46);
                    float height = (spark ? 25 : 10) + frac(seed*7) * (spark ? 24 : 16);
                    float2 center = float2(reach*age, 4*height*age*(1-age) - 5*age);
                    float2 streak = float2(reach, 4*height*(1-2*age) - 5) * (spark ? .064 : .027);
                    float2 v = d - center;
                    float tail = saturate(-dot(v,streak) / max(dot(streak,streak),.01));
                    float dist = length(v + tail*streak);
                    float radius = (spark ? 1.6 : 3.65) * (1 - .46*age - .27*tail);
                    float hot = (1 - smoothstep(radius-.9,radius+.5,dist))
                        * (1 - smoothstep(spark ? .38 : .74, spark ? .79 : 1, age));
                    half3 tint = lerp(half3(1.6,.95,.33),half3(.93,.12,.003),saturate(age+.36*tail));
                    spray.rgb += hot * tint;
                    spray.a = max(spray.a, hot * (spark ? .15 : .87));
                }
                return spray;
            }

            half4 Steam(float2 p, float t, float side)
            {
                float2 d = float2(abs(p.x-640) - 292, p.y - 184); // Foundry grates
                if (_Smelter > 0) d = VatOffset(p);
                else if (_Rift > 0) d = p - (side < 0 ? float2(472,218) : float2(776,416));
                if (abs(d.x) > 130 || d.y < -26 || d.y > 160) return 0;
                t += (p.y-d.y)*.013;
                float vapor = Vapor(d + float2(27,8), t) + .82*Vapor(d - float2(24,5), t+11);
                float alpha = vapor * (_Smelter > 0 ? .41 : .22) * smoothstep(0,30,800-p.y);
                half3 tint = lerp(half3(1,.46,.22),half3(.68,.72,.81),smoothstep(0,66,d.y));
                return half4(tint*alpha, alpha);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                i.uv = ImpactUV(i.uv, i.world);
                // Downsampled coverage bleeds light onto the stone without letting the fluid cross it.
                half3 mask = SAMPLE_TEXTURE2D(_FlowMap, sampler_FlowMap, i.uv).rgb;
                half3 spill = SAMPLE_TEXTURE2D_LOD(_FlowMap, sampler_FlowMap, i.uv, 4).rgb;
                half3 haze = SAMPLE_TEXTURE2D_LOD(_FlowMap, sampler_FlowMap, i.uv, 5.5).rgb;
                half3 fringe = saturate(spill * .65 + haze * .35 - mask);
                if (_Smelter > 0) fringe.gb = half2(0,fringe.b + fringe.g);
                float heat = _Rift > 0 ? .34 : .83;
                half3 glow = half3(.012,.25,.34) * (fringe.r + fringe.g)
                    + half3(.53,.061,.006) * fringe.b * heat * (.9 + .1 * sin(_Clock*4 + i.uv.y*35));
                float2 p = i.uv * float2(1280,800);
                half3 body = 0;
                if (mask.r > 0) body += mask.r * Water(p, _Clock);
                if (mask.g > 0) body += mask.g * (_Smelter > 0 ? Pour(p, _Clock) : Waterfall(p, _Clock));
                if (mask.b > 0) body += mask.b * Melt(p, _Clock, heat);
                float side = p.x < 640 ? -1 : 1;
                float t = _Clock + side*23;
                half4 effects = 0;
                if (_Spillway > 0)
                {
                    float2 d = OutletOffset(p);
                    effects = Splash(float2(-d.x,d.y), t + (p.y-d.y)*.021);
                }
                else if (_Aqueduct > 0)
                {
                    // The right fall strikes the raised stone span. The left reaches the lower shelf.
                    float2 impact = side < 0 ? float2(416,222) : float2(878,352);
                    effects = Splash((p-impact) * float2(-side,.91) * .81, t);
                }
                else effects = Steam(p, t, side);
                if (_Smelter > 0)
                {
                    float2 d = PourImpact(p);
                    effects += Spatter(d, t + (p.y-d.y)*.031);
                }
                return effects + (1 - effects.a) * half4(glow + body, saturate(mask.r + mask.g + mask.b));
            }
            ENDHLSL
        }
    }
}
