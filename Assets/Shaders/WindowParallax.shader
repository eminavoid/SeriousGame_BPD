Shader "Apartment/WindowParallax"
{
    Properties
    {
        _MainTex("Video", 2D) = "black" {}
        _Depth("Parallax", Range(0, 0.35)) = 0.12
        _Tint("Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "Window"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Tint;
                float _Depth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.positionOS = input.positionOS.xyz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 camOS = TransformWorldToObject(_WorldSpaceCameraPos);
                float3 viewOS = camOS - input.positionOS;
                float2 shift = viewOS.xy / max(abs(viewOS.z), 0.25) * _Depth;
                float2 uv = input.uv + shift;
                uv = clamp(uv, 0.02, 0.98);
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                return half4(color.rgb * _Tint.rgb, 1);
            }
            ENDHLSL
        }
    }
}
