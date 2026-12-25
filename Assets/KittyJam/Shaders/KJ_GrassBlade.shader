Shader "KittyJam/GrassBlade"
{
    Properties
    {
        [MainTexture] _BaseMap ("Texture", 2D) = "white" {}
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.5
        _BottomColor ("Bottom Color", Color) = (0.66,0.85,0.2,1)
        _TopColor ("Top Color", Color) = (0.85,0.95,0.45,1)
        _GradientColor ("Gradient Color", Color) = (0.35,0.55,0.12,1)
        _GradientStrength ("Gradient Strength", Range(0,1)) = 0.5
        _GradientZStart ("Gradient Z Start", Float) = 18
        _GradientZEnd ("Gradient Z End", Float) = 2
        _WindStrength ("Wind Strength", Float) = 0.05
        _WindSpeed ("Wind Speed", Float) = 1.5
        _WindWaveLength ("Wind Wave Length", Float) = 4
        _BladeHeight ("Blade Height", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Base"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float3 ToLinear(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
            float3 ToGamma(float3 c) { return max(1.055 * pow(max(c, 0.0), 0.416666667) - 0.055, 0.0); }

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _Cutoff;
                float4 _BottomColor;
                float4 _TopColor;
                float4 _GradientColor;
                float _GradientStrength;
                float _GradientZStart;
                float _GradientZEnd;
                float _WindStrength;
                float _WindSpeed;
                float _WindWaveLength;
                float _BladeHeight;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float2 originXZ : TEXCOORD1; float2 height : TEXCOORD2; };
            struct Varyings { float4 positionHCS : SV_POSITION; float2 uv : TEXCOORD0; float2 heightAndGradient : TEXCOORD1; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float height = saturate(IN.height.x / max(_BladeHeight, 0.0001));
                float3 originWS = float3(IN.originXZ.x, 0.0, IN.originXZ.y);
                float phase = originWS.x * 6.2831853 / max(_WindWaveLength, 0.0001) - _Time.y * _WindSpeed;
                float sway = sin(phase) + 0.3 * sin(phase * 2.7 + originWS.x);
                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz) + float3(sway * _WindStrength * height * height, 0.0, 0.0);
                OUT.positionHCS = TransformWorldToHClip(positionWS);
                OUT.uv = IN.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                float gradient = saturate((originWS.z - _GradientZStart) / (_GradientZEnd - _GradientZStart));
                OUT.heightAndGradient = float2(height, gradient * gradient * (3.0 - 2.0 * gradient) * _GradientStrength);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).a - _Cutoff);
                float3 blade = lerp(ToLinear(_BottomColor.rgb), ToLinear(_TopColor.rgb), IN.heightAndGradient.x);
                return half4(ToGamma(lerp(blade, ToLinear(_GradientColor.rgb), IN.heightAndGradient.y)), 1.0);
            }
            ENDHLSL
        }
    }
}
