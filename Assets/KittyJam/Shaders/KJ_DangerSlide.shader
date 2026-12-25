Shader "KittyJam/DangerSlide"
{
    Properties
    {
        [MainTexture] _MainTex ("Texture", 2D) = "white" {}
        _DangerColor ("Danger Color", Color) = (0.93,0.26,0.21,1)
        _Speed ("Speed", Float) = 0
        _Danger ("Danger", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Base"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _DangerColor;
                float _Speed;
                float _Danger;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionHCS : SV_POSITION; float2 uv : TEXCOORD0; float mask : TEXCOORD1; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv + float2(frac(_Time.y * _Speed), 0.0);
                OUT.mask = IN.color.r;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                return half4(lerp(_DangerColor.rgb, tex.rgb, tex.a), max(tex.a, IN.mask * _Danger * _DangerColor.a));
            }
            ENDHLSL
        }
    }
}
