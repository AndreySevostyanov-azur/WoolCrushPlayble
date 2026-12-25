Shader "KittyJam/Border"
{
    Properties
    {
        _Bot ("Bot (Edge, Offset, Softness, Light)", Vector) = (0.4, 0.05, 0.15, 0.66)
        _BotColor ("Bottom Color", Color) = (0.76, 0.46, 0.21, 1)
        _BotOcclusion ("Bottom Occlusion", Color) = (0.59, 0.37, 0.26, 1)
        _Side_Color ("Side Color", Color) = (0.31, 0.53, 0.08, 1)
        _Top_Color ("Top Color", Color) = (0.66, 0.85, 0.2, 1)
        _Gradient_Color ("Gradient Color", Color) = (0.14, 0.61, 0, 1)
        _Gradient_Strength ("Gradient Strength", Float) = 0.423
        _Gradient_Z_Start ("Gradient Z Start", Float) = 18
        _Gradient_Z_End ("Gradient Z End", Float) = 1.4
        _Light_Direction ("Light Direction", Vector) = (-0.4, 0.8, -0.5, 0)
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

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float3 ToLinear(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
            float3 ToGamma(float3 c) { return max(1.055 * pow(max(c, 0.0), 0.416666667) - 0.055, 0.0); }

            CBUFFER_START(UnityPerMaterial)
                float4 _Bot;
                float4 _BotColor;
                float4 _BotOcclusion;
                float4 _Side_Color;
                float4 _Top_Color;
                float4 _Gradient_Color;
                float _Gradient_Strength;
                float _Gradient_Z_Start;
                float _Gradient_Z_End;
                float4 _Light_Direction;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normal : NORMAL; };
            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float2 heightAndDepth : TEXCOORD1;
            };

            float Smooth(float from, float to, float value)
            {
                float range = to - from;
                float t = saturate((value - from) / (abs(range) < 0.0001 ? 0.0001 : range));
                return t * t * (3.0 - 2.0 * t);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(positionWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normal);
                OUT.heightAndDepth = float2(IN.positionOS.y, positionWS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float height = IN.heightAndDepth.x;
                float light = saturate(dot(normalize(IN.normalWS), normalize(_Light_Direction.xyz)));
                float lowEdge = _Bot.x - _Bot.y;
                float bottomMask = Smooth(lowEdge, lowEdge - _Bot.z, height) * Smooth(0.0, 1.0 - saturate(_Bot.w), light);
                float3 bottom = lerp(ToLinear(_BotOcclusion.rgb), ToLinear(_BotColor.rgb), bottomMask);
                float gradient = Smooth(_Gradient_Z_Start, _Gradient_Z_End, IN.heightAndDepth.y) * _Gradient_Strength;
                float3 top = lerp(ToLinear(_Top_Color.rgb), ToLinear(_Gradient_Color.rgb), gradient);
                float3 upper = lerp(ToLinear(_Side_Color.rgb), top, light * Smooth(_Bot.x, _Bot.x + _Bot.z, height));
                return half4(ToGamma(lerp(bottom, upper, step(_Bot.x, height))), 1.0);
            }
            ENDHLSL
        }
    }
}
