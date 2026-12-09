// Повторяет шейдер-граф оригинала WoolCrush Sprite_add (проход Sprite Unlit / UniversalForward, без тинта цветом вершины):
//   rgb = vertexColor.rgb
//   a   = tex.r * vertexColor.a * (1 + Custom1.x)        Blend SrcAlpha One
// Custom1.x приходит в TEXCOORD0.z (раскладка вершинных потоков частиц).
// Luna не передаёт этот поток, поэтому вне редактора LunaParticleCustomData включает _LunaUseConstants
// и подставляет значение слоя в _LunaCustom1X.
Shader "Project/Sprites/Sprite_add_Luna"
{
    Properties
    {
        [MainTexture] _MainTex("MainTex", 2D) = "white" {}
        [MainColor] _Color("Tint", Color) = (1,1,1,1)
        _LunaUseConstants("Luna: use constants instead of custom streams", Float) = 0
        _LunaCustom1X("Luna: Custom1.x", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha One, One One

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Color;
                float _LunaUseConstants;
                float _LunaCustom1X;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color : COLOR;
                float4 uv0 : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv0 : TEXCOORD0;
                float4 color : COLOR;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv0 = v.uv0;
                o.color = v.color * _Color;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
                float mask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).r;

                float custom1X = lerp(i.uv0.z, _LunaCustom1X, _LunaUseConstants);
                float alpha = mask * i.color.a;
                alpha += alpha * custom1X;
                if (alpha == 0.0)
                {
                    discard;
                }

                return float4(i.color.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
