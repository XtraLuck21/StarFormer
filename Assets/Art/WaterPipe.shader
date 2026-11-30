Shader "StarFormer/Water Sample Pipe"
{
    Properties
    {
        _Flow ("Signed flow speed", Float) = 1
        _Wet ("Filled pipe", Range(0,1)) = 1
        _Phase ("Continuous flow phase", Float) = 0
        _VisualTime ("Scene time", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
                float _Flow, _Wet, _Phase, _VisualTime;
            CBUFFER_END
            Varyings vert(Attributes i)
            { Varyings o; o.positionCS=TransformObjectToHClip(i.positionOS); o.uv=i.uv; return o; }
            half4 frag(Varyings i) : SV_Target
            {
                float edge = 1 - smoothstep(.27,.50,abs(i.uv.y-.5));
                float streak = smoothstep(.55,.93,sin(i.uv.x * 9 - _Phase * 9));
                float shimmer = .5 + .5 * sin(i.uv.x * 5 + _VisualTime * .8);
                float active = smoothstep(.05,.35,abs(_Flow));
                // Direction is legible in one frame as well as in motion. Reversal flips the tips.
                float direction = lerp(-1,1,step(0,_Flow));
                float along = frac((i.uv.x - _Phase) * 1.15);
                float tip = .5 + direction * (.20 - abs(i.uv.y-.5) * .80);
                float aa = max(fwidth(along),.012);
                float chevron = 1 - smoothstep(.055,.055+aa,abs(along-tip));
                chevron *= 1-smoothstep(.33,.46,abs(i.uv.y-.5));
                half3 c = lerp(half3(.035,.10,.13),half3(.025,.38,.55),_Wet);
                c += _Wet * (streak * active * half3(.05,.11,.12)
                    + shimmer * half3(.015,.035,.035));
                c = lerp(c,half3(.70,.96,1),chevron * active * _Wet);
                c += edge * .025 * _Wet;
                return half4(c,1);

            }
            ENDHLSL
        }
    }
}
