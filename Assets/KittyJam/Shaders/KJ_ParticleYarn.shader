Shader "KittyJam/ParticleYarn"
{
    Properties
    {
        [MainTexture] _MainColor ("Texture", 2D) = "white" {}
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

            TEXTURE2D(_MainColor);
            SAMPLER(sampler_MainColor);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainColor_ST;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct Varyings { float4 positionHCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 viewWS : TEXCOORD1; float4 color : COLOR; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(positionWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normal);
                OUT.viewWS = GetWorldSpaceViewDir(positionWS);
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float facing = saturate(dot(normalize(IN.normalWS), normalize(IN.viewWS)));
                return half4(ToGamma(ToLinear(IN.color.rgb) * lerp(0.55, 1.0, facing)), 1.0);
            }
            ENDHLSL
        }
    }
}
