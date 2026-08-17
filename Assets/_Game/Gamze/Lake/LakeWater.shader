Shader "RecycleGame/Lake Water"
{
    Properties
    {
        _BaseColor ("Surface Color", Color) = (0.05, 0.55, 0.72, 1)
        _DeepColor ("Deep Color", Color) = (0.01, 0.12, 0.22, 1)
        _Opacity ("Opacity", Range(0, 1)) = 0.72
        _Murky ("Murkiness", Range(0, 1)) = 0
        _Pollution ("Pollution", Range(0, 1)) = 0
        _WaveStrength ("Wave Strength", Range(0, 1)) = 0.2
        _WaveSpeed ("Wave Speed", Range(0, 3)) = 0.8
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "LakeWater"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _DeepColor;
                half _Opacity;
                half _Murky;
                half _Pollution;
                half _WaveStrength;
                half _WaveSpeed;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionOS = input.positionOS.xyz;
                float time = _Time.y * _WaveSpeed;
                float waveA = sin(positionOS.x * 0.16 + time) * 0.55;
                float waveB = sin(positionOS.z * 0.21 - time * 1.25) * 0.45;
                positionOS.y += (waveA + waveB) * _WaveStrength;

                VertexPositionInputs positionInputs = GetVertexPositionInputs(positionOS);
                output.positionHCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float time = _Time.y * _WaveSpeed;
                float wave = sin(input.positionWS.x * 0.18 + time) +
                             sin(input.positionWS.z * 0.24 - time * 1.3);
                float cells = saturate(0.5 +
                    sin(input.positionWS.x * 0.15 + time * 0.2) * 0.24 +
                    sin(input.positionWS.z * 0.19 - time * 0.16) * 0.26);

                half depthVariation = saturate(0.5 + wave * 0.12);
                half3 color = lerp(_DeepColor.rgb, _BaseColor.rgb, depthVariation);
                half3 dirtyColor = lerp(half3(0.24, 0.18, 0.07), half3(0.13, 0.12, 0.075), cells);
                color = lerp(color, dirtyColor, saturate(_Murky * (0.72 + cells * 0.28)));

                half oilySheen = pow(saturate(wave * 0.25 + 0.5), 8) * _Pollution;
                color += half3(0.11, 0.055, 0.025) * oilySheen;
                color += pow(saturate(wave * 0.25 + 0.5), 10) * 0.16 * (1 - _Murky);

                half alpha = lerp(_Opacity, 0.94, _Murky);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
