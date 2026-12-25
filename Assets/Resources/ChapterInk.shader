Shader "Wing Riot/Chapter ink"
{
    Properties
    {
        [PerRendererData] _MainTex ("Illustration", 2D) = "white" {}
        _Chapter ("Chapter", Float) = 1
        _Card ("Comic", Float) = 0
        _Clock ("Forge time", Float) = 0
        [HideInInspector] _Dawn ("Flight toward the sun", Float) = -1
        [HideInInspector] _Falls ("Roost waterfalls", Float) = 0
        [HideInInspector] _ShoreRelief ("District heights", 2D) = "black" {}
        [HideInInspector] _ShoreView ("Camera, scroll, visibility", Vector) = (0,0,0,0)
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
            #include "Impact.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_ShoreRelief);
            SAMPLER(sampler_ShoreRelief);
            CBUFFER_START(UnityPerMaterial)
                float4 _ShoreView;
                float _Chapter, _Card, _Clock, _Falls, _Dawn;
            CBUFFER_END
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD3;
                half4 tint : COLOR;
                float3 district : TEXCOORD1;
            };
            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0, half4 tint : COLOR)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.uv = uv;
                o.world = TransformObjectToWorld(position).xy;
                o.tint = tint;
                // The estate pivot is 140 units above the district centre. Derive its
                // atlas cell from the world position so batched sprites share a material.
                float y = TransformObjectToWorld(position).y;
                float row = round((y - (uv.y - .5)*1160 - 140 + _ShoreView.z)/800);
                o.district = float3(row - 4*floor(row/4),floor(row/4),y);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = ImpactUV(input.uv, input.world);
                if (_Dawn >= 0)
                {
                    // Sample each plane at a constant scale. Blend only across the haze
                    // and the two banks of cloud, keeping the peak silhouettes rigid.
                    float2 horizon = float2(.5,.486);
                    float2 local = uv - horizon;
                    float2 sk = horizon + local * .665;
                    float2 peaks = horizon + local / (1 + _Dawn * .115);
                    float2 spans = horizon + local / (1 + _Dawn * .54);
                    float2 cloud = float2(.5,.24) + (uv - float2(.5,.24)) / (1 + _Dawn * .9);
                    half4 sky = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,sk);
                    half4 land = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,peaks);
                    half4 bridges = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,spans);
                    half4 puffs = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,cloud);
                    land = lerp(land,sky,smoothstep(.034,.078,local.y));
                    land = lerp(land,bridges,1-smoothstep(.291,.357,spans.y));
                    return lerp(land,puffs,1-smoothstep(.067,.142,spans.y)) * input.tint;
                }
                if (_Chapter == 5 && _Card < .5)
                {
                    float2 edge = min(uv,1-uv);
                    float height = SAMPLE_TEXTURE2D(_ShoreRelief,sampler_ShoreRelief,(input.district.xy+uv)*.25).r;
                    // Keep the central towpath and the outside seams stationary.
                    height *= smoothstep(255,335,abs(uv.x-.5)*1280) * smoothstep(0,.05,min(edge.x,edge.y));
                    float2 shift = .52*_ShoreView.xy - float2(0,input.district.z*.047);
                    uv += shift * height / float2(1280,1160);
                }
                half4 tex = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
                half3 rgb = LinearToSRGB(tex.rgb);
                // sRGB inks from CAMPAIGN.md. Keep the darkest brush lines and brightest paper.
                half3 dark = half3(23,26,34), mid = half3(65,76,96), high = half3(232,163,74);
                if (_Chapter == 2) { dark = half3(51,32,33); mid = half3(164,86,61); high = half3(232,209,167); }
                if (_Chapter == 3) { dark = half3(16,43,42); mid = half3(66,118,106); high = half3(178,154,92); }
                if (_Chapter == 4) { dark = half3(31,24,54); mid = half3(101,84,127); high = half3(185,166,216); }
                if (_Chapter == 5) { dark = half3(85,54,71); mid = half3(201,131,134); high = half3(243,184,135); }
                if (_Chapter == 6) { dark = half3(37,24,20); mid = half3(143,53,31); high = half3(255,120,30); }
                if (_Chapter == 7) { dark = half3(27,38,30); mid = half3(82,99,68); high = half3(201,189,145); }
                if (_Chapter == 8) { dark = half3(20,17,34); mid = half3(92,85,111); high = half3(235,220,185); }
                if (_Chapter == 10) { dark = half3(16,21,44); mid = half3(41,60,104); high = half3(216,223,235); }
                if (_Chapter == 9) { dark = half3(33,18,31); mid = half3(130,30,65); high = half3(167,168,185); }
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
                if (_Chapter == 7)
                {
                    blend = _Card > .5 ? .09 : .38;
                    if (_Card < .5) rgb *= 1 - .21 * smoothstep(.08,.45,fwidth(l));
                }
                if (_Chapter == 10)
                {
                    blend = _Card > .5 ? .08 : .26;
                    if (_Card < .5)
                    {
                        half ice = smoothstep(.38,.73,rgb.g) * smoothstep(.06,.22,rgb.b-rgb.r);
                        half glint = pow(.5+.5*cos(input.uv.y*28 + _Clock*3 + sin(input.uv.x*31)), 7);
                        rgb = rgb * .82 + half3(.13,.32,.43) * ice * glint;
                        if (_Falls > .5)
                        {
                            // Blend overlapping waterfall tiles and streak only the falling water.
                            tex.a *= smoothstep(0,.18,uv.y);
                            half falls = sin(uv.y * 81 + _Clock * 6 + sin(uv.x * 387));
                            rgb += ice * (.11 + .11 * falls);
                        }
                    }
                }
                if (_Chapter == 9)
                {
                    half lamp = smoothstep(.31,.63,rgb.r - rgb.g);
                    blend = _Card > .5 ? .08 : .29 * (1-lamp);
                    if (_Card < .5) rgb *= .78 + lamp * (.27 + .09*cos(_Clock*4));
                }
                if (_Chapter == 8)
                {
                    // Pulses move through the green inlay. Preserve the ivory and black glass paint.
                    half circuit = smoothstep(.13,.31,rgb.g - max(rgb.r,rgb.b));
                    half pulse = pow(.5 + .5*cos(input.uv.y*25 - _Clock*3), 6);
                    blend = _Card > .5 ? .11 : .24 * (1-circuit);
                    if (_Card < .5)
                    {
                        rgb *= .77 - .17 * smoothstep(.08,.48,fwidth(l));
                        rgb += half3(.16,.32,.02)*pulse*circuit;
                    }
                }
                if (_Chapter == 6)
                {
                    blend = .12;
                    if (_Card < .5)
                    {
                        // Keep cooler iron around the quench canal. Scroll the liquid down its cast channels.
                        float2 p = input.uv * float2(1280,1120);
                        float y = p.y + _Clock * 86;
                        float eddy = sin(y*.036 + p.x*.143) + cos(p.x*.041 - y*.079);
                        float roll = sin(p.x*.20 + eddy) + sin(y*.125 + sin(p.x*.31)*2 + eddy);
                        float streak = sin(y*.47 + roll*2 + p.x*.07);
                        half molten = smoothstep(.8,.97,rgb.r) * (1-smoothstep(.32,.52,rgb.b));
                        half heat = saturate(.46 + .21*roll + .18*streak);
                        half3 fire = lerp(half3(.75,.14,.035),half3(1,.55,.09),heat);
                        fire += smoothstep(.78,.96,heat)*half3(.14,.32,.35);
                        // Trace the shadow side of the modeled relief, leaving the hot metal luminous.
                        float2 stepUV = float2(.001,.0012);
                        half4 rim = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,input.uv+stepUV);
                        half value = dot(LinearToSRGB(rim.rgb),half3(.29,.56,.15));
                        half edge = max(abs(rim.a-tex.a),smoothstep(.09,.33,value-l));
                        rgb *= 1 - .54*edge;
                        float rail = 1 - smoothstep(54,96,abs(abs(p.x-640)-224));
                        rgb = lerp(rgb,fire,.68*molten) * (.96 - .12*rail);
                        blend = .07 * (1-smoothstep(.02,.15,rgb.g-rgb.r));
                    }
                }
                return half4(SRGBToLinear(lerp(rgb,ink,blend)),tex.a)*input.tint;
            }
            ENDHLSL
        }
    }
}
