Shader "Vesper/Ink Front"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Size ("Scale", Vector) = (1,1,0,0)
        _Elapsed ("Clock", Float) = 0
        _Solar ("Eclipse", Float) = 0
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
            CBUFFER_START(UnityPerMaterial)
            float4 _Size;
            float _Elapsed, _Solar;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float2 pos : TEXCOORD0; };
            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS);
                o.pos = positionOS.xy*_Size.xy - _Size.zw;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Elapsed;
                float x = i.pos.x;
                float scroll = x + t*2;
                float swell = .12*sin(2*scroll) + .063*sin(5*x-2*t);
                float detail = sin(14*x+4*t+sin(6*scroll));
                float d = i.pos.y-swell-.035*detail;
                float wake = .5+.28*sin(7*x+4*d-5*t)+.22*sin(20*scroll-18*d);
                float crest = 1-smoothstep(.0,.074,abs(d));
                float echo = exp2(-38*abs(d+.27+.12*sin(x*7+t*6)));
                float heat = exp2(-abs(d)*(1.95+wake*2));
                float body = 1-smoothstep(-.02,.05,d);
                float3 ink = lerp(float3(.06,.023,.18),float3(.14,.008,.093),_Solar);
                float3 color = lerp(float3(.38,.12,1),float3(1,.055,.23),_Solar);
                float3 core = lerp(float3(.55,.98,1),float3(1,.82,.29),_Solar);
                float3 light = color * heat*(.68+.46*wake) + core*(crest + .55*echo);
                // Scattered droplets travel out of the illuminated rim.
                float index = floor(x*5);
                float seed = frac(sin(index*135.4)*7317.14);
                float v = frac(t*(.6+seed)+seed*49);
                float2 fleck = float2(frac(5*x)-seed,d-v*(1+seed)*.95);
                float spark = saturate(1-length(fleck*float2(7,19)))*(1-v);
                light += core*spark;
                return half4(ink*body + light, saturate(body*.91 + heat*.52 + spark));
            }
            ENDHLSL
        }
    }
}
