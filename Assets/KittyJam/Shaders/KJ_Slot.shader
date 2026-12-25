Shader "KittyJam/Slot"
{
    Properties
    {
        [MainTexture] _Texture2D ("VIP Texture", 2D) = "white" {}
        _Light_Direction ("Light Direction", Vector) = (0,0.67,0.28,0)
        _Shadow_Tint ("Shadow Tint", Color) = (0.85,0.66,0.77,0)
        _Light_Tint ("Light Tint", Color) = (1,1,1,0)
        _Shadow_Intencity ("Shadow Intensity", Float) = 1
        _vip ("VIP", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Base"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float3 ToLinear(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
            float3 ToGamma(float3 c) { return max(1.055 * pow(max(c, 0.0), 0.416666667) - 0.055, 0.0); }

            TEXTURE2D(_Texture2D);
            SAMPLER(sampler_Texture2D);
            CBUFFER_START(UnityPerMaterial)
                float4 _Light_Direction;
                float4 _Shadow_Tint;
                float4 _Light_Tint;
                float _Shadow_Intencity;
                float _vip;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionHCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normal);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float light = dot(normalize(IN.normalWS), _Light_Direction.xyz) * _Shadow_Intencity;
                float3 plain = ToGamma(lerp(ToLinear(_Shadow_Tint.rgb), ToLinear(_Light_Tint.rgb), light));
                float3 vip = SAMPLE_TEXTURE2D(_Texture2D, sampler_Texture2D, IN.uv).rgb;
                return half4(lerp(plain, vip, step(0.5, _vip)), 1.0);
            }
            ENDHLSL
        }
    }
}
