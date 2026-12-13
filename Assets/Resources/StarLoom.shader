Shader "Vesper/Star Loom"
{
    Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} }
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
            CBUFFER_START(UnityPerMaterial)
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
                return half4(light,opacity);
            }
            ENDHLSL
        }
    }
}
