Shader "StarFormer/Water Sample Surface"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _SurfaceY ("Surface world height", Float) = 1
        _Depth ("Water depth", Float) = 1
        _Motion ("Transfer intensity", Range(0,1)) = 0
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
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Varyings { COMMON_2D_OUTPUTS half4 color : COLOR; float2 world : TEXCOORD1; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _SurfaceY, _Depth, _Motion, _VisualTime;
            CBUFFER_END
            Varyings vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                o.world = TransformObjectToWorld(input.positionOS).xy;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float t = _VisualTime;
                float below = _SurfaceY - i.world.y;
                // All ripples remain INSIDE the authored water rectangle. No collider displacement.
                float wave = .026 * sin(i.world.x * 4.1 + t * 1.1)
                           + .014 * sin(i.world.x * 7.3 - t * 1.6);
                float rim = 1 - smoothstep(.025, .075, abs(below - .065 - wave));
                float depth = saturate(below / max(_Depth, .1));
                half3 c = lerp(half3(.10,.47,.61), half3(.035,.20,.32), depth);
                float bands = sin(i.world.x * 2.3 + i.world.y * 4.6 + t * .65)
                            * sin(i.world.x * 3.7 - i.world.y * 2.1 - t * .45);
                float caustic = smoothstep(.70, .95, bands);
                c += caustic * half3(.025,.065,.075) * (1 + _Motion * .35);
                float surfaceTrail = (1 - smoothstep(.12,.42,below))
                    * smoothstep(.45,.9,sin(i.world.x * 5 - t));
                c = lerp(c,half3(.66,.91,.94),rim * .88);
                c += surfaceTrail * half3(.04,.08,.08);
                half alpha = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a * i.color.a;
                return half4(c * i.color.rgb,alpha * .94);
            }
            ENDHLSL
        }
    }
}
