Shader "KittyJam/GradientRemap"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Texture", 2D) = "white" {}
        _ColorCount ("Color Count", Float) = 1
        _ColorOffset ("Color Offset", Float) = 0
        _LocalBoundsCenter ("Local Bounds Center", Vector) = (0,0,0,0)
        _LocalBoundsExtents ("Local Bounds Extents", Vector) = (0.5,0.5,0.5,1)
        _LightDirection ("Light Direction (View Space)", Vector) = (0,1,0,1)
        _OcclusionBalance ("Occlusion Balance", Vector) = (0,1,0,0)
        _LightPower ("Light Alpha", Range(0,1)) = 1
        _GradPower ("Gradient Power", Float) = 1
        _NormalizeShading ("Normalize Shading", Float) = 0
        _ShadingRemap ("Shading Remap", Vector) = (0,1,0,0)
        [Toggle] _UseSecondUV ("Color from UV1", Float) = 0
        _cutout ("Cutout", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Base"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float _ColorCount;
                float _ColorOffset;
                float4 _LocalBoundsCenter;
                float4 _LocalBoundsExtents;
                float4 _LightDirection;
                float4 _OcclusionBalance;
                float _LightPower;
                float _GradPower;
                float _NormalizeShading;
                float4 _ShadingRemap;
                float _UseSecondUV;
                float _cutout;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
                float3 normal : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float height01 : TEXCOORD3;
            };

            float NormalizedHeight(float3 positionOS)
            {
                float3 worldYAxis = float3(UNITY_MATRIX_M[1][0], UNITY_MATRIX_M[1][1], UNITY_MATRIX_M[1][2]);
                float halfHeight = max(dot(abs(worldYAxis), _LocalBoundsExtents.xyz), 0.00005);
                float relativeHeight = dot(worldYAxis, positionOS - _LocalBoundsCenter.xyz);
                return saturate(relativeHeight / (2.0 * halfHeight) + 0.5);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(OUT.positionWS);
                float2 uv = lerp(IN.uv, IN.uv1, step(0.5, _UseSecondUV));
                OUT.uv = float2(uv.x + _ColorOffset / max(_ColorCount, 0.0001), uv.y);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normal);
                OUT.height01 = NormalizedHeight(IN.positionOS.xyz);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                clip(lerp(1.0, _cutout - IN.uv.y, step(0.5, _UseSecondUV)));

                float3 normalWS = normalize(IN.normalWS);
                float3 normalVS = normalize(mul((float3x3)UNITY_MATRIX_V, normalWS));
                float3 viewDirWS = unity_OrthoParams.w > 0.5
                    ? normalize(float3(UNITY_MATRIX_V[2][0], UNITY_MATRIX_V[2][1], UNITY_MATRIX_V[2][2]))
                    : normalize(_WorldSpaceCameraPos - IN.positionWS);

                float light = clamp(dot(normalVS, _LightDirection.xyz), _OcclusionBalance.x, _OcclusionBalance.y);
                float shading = light * saturate(dot(normalWS, viewDirWS)) * IN.height01;

                float minShading = min(_OcclusionBalance.x, 0.0);
                float maxShading = 1.0 + max(_OcclusionBalance.y, 0.0);
                float shading01 = (shading - minShading) / max(maxShading - minShading, 0.0001);
                float remapped = saturate((shading01 - _ShadingRemap.x) / max(_ShadingRemap.y - _ShadingRemap.x, 0.0001));
                float gradient = lerp(shading * _GradPower, remapped, step(0.5, _NormalizeShading));

                float2 texUV = float2(IN.uv.x, (gradient * 0.9 + 0.03) * _LightPower);
                return half4(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, texUV).rgb, 1.0);
            }
            ENDHLSL
        }
    }
}
