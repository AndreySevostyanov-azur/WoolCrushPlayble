Shader "KittyJam/Conveyor"
{
    Properties
    {
        [MainTexture] _MainTex ("Texture", 2D) = "white" {}
        _Light_Direction ("Light Direction", Vector) = (-0.4,0.8,-0.5,0)
        _Shadow_Tint ("Shadow Tint", Color) = (0.85,0.66,0.77,0)
        _Light_Tint ("Light Tint", Color) = (1,1,1,0)
        _Shadow_Intencity ("Shadow Intensity", Float) = 0.65
        _Light_Intencity ("Light Intensity", Float) = 1.15
        _Metall_Light_Direction ("Metal Light Direction", Vector) = (-0.2,1,0.5,0)
        _Specular_Color ("Specular Color", Color) = (1,1,1,0)
        _Specular_Intensity ("Specular Edge", Float) = 0.75
        _Smoothness ("Smoothness", Float) = 0.6
        _Metallic ("Metallic", Float) = 0
        _Fresnel_Color ("Fresnel Color", Color) = (0.92,0.86,0.73,1)
        _Fresnel_Power ("Fresnel Power", Float) = 2
        _Fresnel_Intensity ("Fresnel Intensity", Float) = 0.15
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

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Light_Direction;
                float4 _Shadow_Tint;
                float4 _Light_Tint;
                float _Shadow_Intencity;
                float _Light_Intencity;
                float4 _Metall_Light_Direction;
                float4 _Specular_Color;
                float _Specular_Intensity;
                float _Smoothness;
                float _Metallic;
                float4 _Fresnel_Color;
                float _Fresnel_Power;
                float _Fresnel_Intensity;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionHCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 viewWS : TEXCOORD2; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(positionWS);
                OUT.uv = IN.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normal);
                OUT.viewWS = GetWorldSpaceViewDir(positionWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 normalWS = normalize(IN.normalWS);
                float3 base = ToLinear(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv).rgb);
                float light = lerp(_Shadow_Intencity, _Light_Intencity, saturate(dot(normalWS, normalize(_Light_Direction.xyz))));
                float3 color = lerp(base * ToLinear(_Shadow_Tint.rgb), base * ToLinear(_Light_Tint.rgb), light);
                float highlight = dot(normalWS, _Metall_Light_Direction.xyz) * 0.5 + 0.5;
                float specular = saturate((highlight - _Specular_Intensity) / max(_Smoothness, 0.0001));
                specular = specular * specular * (3.0 - 2.0 * specular) * _Metallic;
                float rim = pow(max(1.0 - saturate(dot(normalWS, normalize(IN.viewWS))), 0.0001), _Fresnel_Power) * _Fresnel_Intensity;
                return half4(ToGamma(lerp(color, ToLinear(_Specular_Color.rgb), specular) + ToLinear(_Fresnel_Color.rgb) * rim), 1.0);
            }
            ENDHLSL
        }
    }
}
