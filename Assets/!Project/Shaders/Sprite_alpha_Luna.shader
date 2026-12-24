// Повторяет шейдер-граф оригинала WoolCrush Sprite_alpha (проход Sprite Unlit / UniversalForward):
//   rgb = lerp(Custom2.rgb, (1 + Custom1.x) * vertexColor.rgb, tex.r) * vertexColor.rgb
//   a   = tex.r * vertexColor.a * vertexColor.a
// Custom1.x приходит в TEXCOORD0.z, Custom2 — в TEXCOORD2 (раскладка вершинных потоков частиц).
// Luna не передаёт эти потоки, поэтому вне редактора LunaParticleCustomData включает _LunaUseConstants
// и подставляет значения слоя в _LunaCustom1X / _LunaCustom2.
Shader "Project/Sprites/Sprite_alpha_Luna"
{
    Properties
    {
        [MainTexture] _MainTex("MainTex", 2D) = "white" {}
        [MainColor] _Color("Tint", Color) = (1,1,1,1)
        _LunaUseConstants("Luna: use constants instead of custom streams", Float) = 0
        _LunaCustom1X("Luna: Custom1.x", Float) = 0
        _LunaCustom2("Luna: Custom2", Color) = (0,0,0,0)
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
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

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
                float4 _LunaCustom2;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color : COLOR;
                float4 uv0 : TEXCOORD0;
                float4 uv2 : TEXCOORD2;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv0 : TEXCOORD0;
                float4 uv2 : TEXCOORD1;
                float4 color : COLOR;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv0 = v.uv0;
                o.uv2 = v.uv2;
                o.color = v.color * _Color;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
                float mask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).r;

                float custom1X = lerp(i.uv0.z, _LunaCustom1X, _LunaUseConstants);
                float3 custom2 = lerp(i.uv2.xyz, _LunaCustom2.rgb, _LunaUseConstants);

                float4 color = float4(lerp(custom2, (1.0 + custom1X) * i.color.rgb, mask), mask * i.color.a);
                if (color.a == 0.0)
                {
                    discard;
                }

                return color * i.color;
            }
            ENDHLSL
        }
    }
}
