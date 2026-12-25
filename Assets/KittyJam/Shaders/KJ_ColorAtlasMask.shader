Shader "KittyJam/ColorAtlasMask"
{
    Properties
    {
        [MainTexture] _MainTex ("Mask", 2D) = "white" {}
        _ColorAtlas ("Color Atlas", 2D) = "white" {}
        _ColorCount ("Color Count", Float) = 9
        _ColorOffset ("Color Offset", Float) = 0
        _MaskToRow ("Mask drives atlas row", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 10
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Name "Base"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha [_DstBlend]
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_ColorAtlas);
            SAMPLER(sampler_ColorAtlas);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _ColorCount;
                float _ColorOffset;
                float _MaskToRow;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionHCS : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float mask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv).r;
                float2 atlasUV = float2((_ColorOffset + 0.5) / max(_ColorCount, 0.0001), lerp(0.98, mask, _MaskToRow));
                half3 color = SAMPLE_TEXTURE2D(_ColorAtlas, sampler_ColorAtlas, atlasUV).rgb;
                return half4(color, mask * IN.color.a);
            }
            ENDHLSL
        }
    }
}
