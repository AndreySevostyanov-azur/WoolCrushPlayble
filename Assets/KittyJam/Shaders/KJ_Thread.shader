Shader "KittyJam/Thread"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Thread", 2D) = "white" {}
        [NoScaleOffset] _ColorAtlas ("Color Atlas", 2D) = "white" {}
        _ColorOffset ("Color Offset", Float) = 0
        _ColorCount ("Color Count", Float) = 9
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Base"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_ColorAtlas);
            SAMPLER(sampler_ColorAtlas);
            CBUFFER_START(UnityPerMaterial)
                float _ColorOffset;
                float _ColorCount;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionHCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float4 thread = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                float2 atlasUV = float2((_ColorOffset + 0.5) / max(_ColorCount, 0.0001), clamp(thread.r * 0.68, 0.02, 0.98));
                return half4(SAMPLE_TEXTURE2D(_ColorAtlas, sampler_ColorAtlas, atlasUV).rgb, thread.a);
            }
            ENDHLSL
        }
    }
}
