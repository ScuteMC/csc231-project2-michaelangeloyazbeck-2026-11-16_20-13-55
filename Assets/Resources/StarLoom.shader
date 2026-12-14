Shader "Vesper/Star Loom"
{
    Properties
    {
        _Ascent ("Ascent", 2D) = "black" {}
        _Arena ("Arena", 2D) = "black" {}
        _Vista ("World", 2D) = "black" {}
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            TEXTURE2D(_Arena);
            SAMPLER(sampler_Arena);
            TEXTURE2D(_Ascent);
            SAMPLER(sampler_Ascent);
            TEXTURE2D(_Vista);
            SAMPLER(sampler_Vista);
            CBUFFER_START(UnityPerMaterial)
            float _District, _Focus, _Route;
            float4 _Sky;
            float4 _Sun;
            float4 _Silk;
            float4 _Pulse;
            CBUFFER_END

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = o.positionCS.xy / o.positionCS.w;
                o.uv.y *= _ProjectionParams.x;
                o.uv = o.uv * .5 + .5;
                return o;
            }

            float silkHash(float n) { return frac(sin(n * 123.47) * 4375.83); }
            float silkLine(float d, float w) { return saturate(1 - abs(d)/max(w, .0001)); }
            float2 turn(float2 p,float a)
            {
                float s = sin(a), c = cos(a);
                return float2(p.x*c-p.y*s,p.x*s+p.y*c);
            }

            half4 Frag(Varyings v) : SV_Target
            {
                float t = _Sky.x;
                float2 uv = v.uv;
                float aspect = _ScreenParams.x/_ScreenParams.y;
                float2 p = (uv - _Sun.xy) * float2(aspect,1);
                float3 tint = _Silk.rgb;
                float3 amber = float3(1,.51,.13);
                float3 whiteGold = float3(1,.91,.61);
                float3 light = 0;
                float opacity = 0;
                // Fine folds over the skyline, in different dyes for the three districts.
                float x = (uv.x-.5)*aspect + _Sky.z;
                float curtain = smoothstep(.28,.65,uv.y);
                [unroll] for (int j=0;j<3;j++)
                {
                    float f = x*4.4 + j*1.16 + t*.17;
                    float d = uv.y - (.68 + .071*sin(f) + .065*sin(1.71*f+t*.18) + j*.048);
                    float fold = .69 + .19*sin(53*f) + .12*cos(19*f-t);
                    float glow = exp2(-abs(d)*12)*smoothstep(-.022,.024,d)*fold;
                    light += lerp(tint,float3(.54,.29,1),j*.38)*curtain*(.19*glow+.105*silkLine(d,.004));
                }
                // Fine falling threads and glints.
                float2 cell = float2(x*37,uv.y*7);
                float seed = silkHash(floor(cell.x));
                cell.y -= t*(.06+seed*.18) + seed*91;
                float2 star = abs(frac(cell)-.5);
                float flicker = pow(saturate(sin(seed*76+t*1.6)),6);
                light += tint*silkLine(star.x,.056)*silkLine(star.y,.11)*flicker*curtain;
                float a = atan2(p.y,p.x+.000001);
                float r = length(p);
                float radius = _Sun.z;
                float edge = r-radius;
                float eclipse = saturate(_Sun.w);
                float dawn = _Sky.w;
                float3 fire = lerp(lerp(tint,amber,.55+.38*sin(a*3+t*.31)),whiteGold,dawn);
                if (r < radius*3.2)
                {
                    float corona = .6+.24*sin(a*11+t*.83)+.16*sin(a*23-t*.71);
                    float rays = .58+.26*sin(a*65+t*.8)+.16*cos(a*109-t*.91);
                    float haze = exp2(-abs(edge)*(24-11*corona)) * (.4+.6*rays);
                    float ring = silkLine(edge,.0032) + .42*silkLine(edge,.009);
                    float2 orbit = turn(p,.23+.12*sin(t*.24));
                    float arc = length(orbit*float2(1,3.65));
                    float ticks = pow(saturate(cos(a*72+t*.56)),14);
                    float bands = .48*silkLine(arc-radius*1.9,.0035)
                        + .39*silkLine(r-radius*1.43,.0017)
                        + .38*silkLine(r-radius*1.52,.008)*ticks
                        + .27*silkLine(r-radius*1.56,.0013);
                    float inside = 1-smoothstep(-.002,0,edge);
                    opacity = inside*eclipse;
                    float3 disc = lerp(float3(.026,.016,.075) + tint*.065*pow(saturate(r/radius),4),whiteGold,dawn);
                    light = light*(1-opacity) + eclipse*(disc*inside + fire*haze*.61 +
                        whiteGold*ring + bands*lerp(fire,whiteGold,.52));
                    float2 glint = p - radius*float2(cos(t*.22),sin(t*.22));
                    light += eclipse*whiteGold*exp2(-length(glint*float2(1,8))*42);
                }
                // A pulse travels through the sky at each seal break.
                float w = _Pulse.x;
                float rr = length((uv-_Pulse.yz)*float2(aspect,1));
                float pulse = silkLine(rr-w*1.25,.018+w*.042)*(1-w)*(1-w);
                light += pulse*lerp(tint,whiteGold,_Pulse.w)*.82;
                light += dawn*amber*exp2(-abs(uv.y-.43)*4.8)*.66;
                if (_District > .5)
                {
                    // Two separate camera tracks pan inside the painted margins. No repeated edges.
                    float scale = .78;
                    float2 cover = min(float2(1,1),float2(aspect/1.77778,1.77778/aspect))*scale;
                    float2 source = (uv-.5)*cover + .5;
                    source.y += clamp(_Sky.y*.003-.045,-.08,.10);
                    float2 pathA = source + float2(.21*saturate(_Route*1.95)-.105,0);
                    float2 pathB = source + float2(.21*saturate((_Route-.38)*1.65)-.105,0);
                    float3 first = SAMPLE_TEXTURE2D(_Vista,sampler_Vista,pathA).rgb;
                    float3 ascent = SAMPLE_TEXTURE2D(_Ascent,sampler_Ascent,pathB).rgb;
                    float3 world = lerp(first,ascent,smoothstep(.38,.49,_Route));
                    float2 palace = (uv-.5)*cover*1.19+.5;
                    float3 shrine = SAMPLE_TEXTURE2D(_Arena,sampler_Arena,palace).rgb;
                    world = lerp(world,shrine,_Focus);
                    float vignette = saturate(1.07 - dot(uv-.5,uv-.5)*.92);
                    float mist = smoothstep(.19,.94,uv.y);
                    world *= vignette*lerp(.29,.80,mist);
                    if (_District < 1.5)
                    {
                        // Travelling caustics, suspended dust and droplets beneath the Archive's brasswork.
                        float pool = sin(uv.y*56+t*1.7+sin(uv.x*38+t)*2);
                        float ripple = sin(uv.x*53 + sin(uv.y*25+t) + pool);
                        float shafts = saturate(.35 + .4*sin(x*19-uv.y*6+t*.24)+.28*sin(x*39-uv.y*12));
                        world += tint*(.042*shafts + .037*pow(saturate(ripple*pool),3)*(1-mist));
                        light *= .39;
                    }
                    else light *= .83;
                    return half4(world*(1-opacity)+light,1);
                }
                // Long west-to-east track slowly reveals the first clock and distant aqueduct.
                float2 reach = (uv-.5)*min(float2(1,1),float2(aspect/1.77778,1.77778/aspect))*.76;
                reach += float2(.39+.22*_Route,.46+.003*clamp(_Sky.y,0,30));
                float3 city = SAMPLE_TEXTURE2D(_Vista,sampler_Vista,reach).rgb;
                float depth = smoothstep(.14,.8,uv.y);
                float fog = sin(uv.y*21+sin(x*4-t*.16))*.014+.021;
                city = city*(.31+.48*depth) + tint*fog*(1-depth);
                return half4(city*(1-opacity)+light*.85,1);
            }
            ENDHLSL
        }
    }
}
