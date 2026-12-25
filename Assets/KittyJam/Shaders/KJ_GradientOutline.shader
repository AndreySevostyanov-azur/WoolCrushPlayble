Shader "KittyJam/GradientOutline"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Texture", 2D) = "white" {}
        _ColorCount ("Color Count", Float) = 1
        _ColorOffset ("Color Offset", Float) = 0
        _OutlineBump ("Outline Bump", Float) = 0.01
        _OutlineColor ("Outline Color (A = Multiply Strength)", Color) = (1,1,1,0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+1" }
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "UniversalForward" }
            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float3 ToLinear(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
            float3 ToGamma(float3 c) { return max(1.055 * pow(max(c, 0.0), 0.416666667) - 0.055, 0.0); }

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float _ColorCount;
                float _ColorOffset;
                float _OutlineBump;
                float4 _OutlineColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : NORMAL;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 scale = float3(
                    length(float3(UNITY_MATRIX_M[0][0], UNITY_MATRIX_M[1][0], UNITY_MATRIX_M[2][0])),
                    length(float3(UNITY_MATRIX_M[0][1], UNITY_MATRIX_M[1][1], UNITY_MATRIX_M[2][1])),
                    length(float3(UNITY_MATRIX_M[0][2], UNITY_MATRIX_M[1][2], UNITY_MATRIX_M[2][2])));
                float3 bumped = IN.positionOS.xyz + IN.normal * _OutlineBump * IN.color.b / max(scale, 0.0001);
                OUT.positionHCS = TransformObjectToHClip(bumped);
                OUT.uv = float2(IN.uv.x + _ColorOffset / max(_ColorCount, 0.0001), IN.uv.y);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 color = ToLinear(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv).rgb);
                return half4(ToGamma(lerp(color, color * ToLinear(_OutlineColor.rgb), _OutlineColor.a)), 1.0);
            }
            ENDHLSL
        }
    }
}
