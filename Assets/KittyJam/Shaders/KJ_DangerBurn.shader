Shader "KittyJam/DangerBurn"
{
    Properties
    {
        _MainColor ("Main Color", Color) = (1,0.39,0,1)
        _SecondColor ("Second Color", Color) = (1,0.62,0.15,1)
        _Speed ("Speed", Float) = -2
        _NoiseScale ("Noise Scale", Float) = 0.25
        _Alpha ("Alpha", Float) = 0.66
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Base"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"


            CBUFFER_START(UnityPerMaterial)
                float4 _MainColor;
                float4 _SecondColor;
                float _Speed;
                float _NoiseScale;
                float _Alpha;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionHCS : SV_POSITION; float2 uv : TEXCOORD0; };

            float2 NoiseDirection(float2 p)
            {
                p = p - 289.0 * floor(p / 289.0);
                float x = (34.0 * p.x + 1.0) * p.x;
                x = x - 289.0 * floor(x / 289.0) + p.y;
                x = (34.0 * x + 1.0) * x;
                x = x - 289.0 * floor(x / 289.0);
                x = frac(x / 41.0) * 2.0 - 1.0;
                return normalize(float2(x - floor(x + 0.5), abs(x) - 0.5));
            }

            float GradientNoise(float2 uv, float scale)
            {
                float2 p = uv * scale;
                float2 cell = floor(p);
                float2 f = frac(p);
                float d00 = dot(NoiseDirection(cell), f);
                float d01 = dot(NoiseDirection(cell + float2(0.0, 1.0)), f - float2(0.0, 1.0));
                float d10 = dot(NoiseDirection(cell + float2(1.0, 0.0)), f - float2(1.0, 0.0));
                float d11 = dot(NoiseDirection(cell + float2(1.0, 1.0)), f - float2(1.0, 1.0));
                f = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
                return lerp(lerp(d00, d01, f.y), lerp(d10, d11, f.y), f.x) + 0.5;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float lift = GradientNoise(IN.uv + float2(0.0, _Time.y * _Speed * 0.3), 3.0) * 0.5 * IN.color.r;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz + float3(0.0, lift, 0.0));
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float fade = 1.0 - IN.uv.y;
                float noise = GradientNoise(IN.uv * float2(15.0, 1.0) + float2(0.0, _Time.y * _Speed), _NoiseScale);
                float flame = max(fade * noise, smoothstep(0.74, 1.0, fade));
                float body = max(smoothstep(0.1, 0.3, flame), smoothstep(0.2, 0.6, fade));
                float core = max(smoothstep(0.3, 0.5, flame), smoothstep(0.6, 0.8, fade));
                return half4(lerp(_MainColor.rgb, _SecondColor.rgb, core), body * _Alpha);
            }
            ENDHLSL
        }
    }
}
