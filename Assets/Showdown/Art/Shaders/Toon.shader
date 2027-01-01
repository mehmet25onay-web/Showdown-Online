// Çizgi film boyası: iki düz ton, aralarında keskin sınır. Işık yönü kameraya göre durur, bu yüzden
// karakter nereye dönerse dönsün elle boyanmış gibi okunur. Kontur modelin içindedir (Tools/Art/toon.py).
// Köşe rengi girintileri taşır: 1 açık, 0 tamamen kapalı. Değerler Tools/Art/look.json'dan gelir.
Shader "Showdown/Toon"
{
    Properties
    {
        [MainColor] _BaseColor("Renk", Color) = (1, 1, 1, 1)
        _ShadeColor("Gölge rengi", Color) = (0.5, 0.5, 0.6, 1)
        _Level("Parlaklık", Float) = 1.2
        _Edge("Gölge sınırı", Range(-1, 1)) = 0.12
        _Soft("Sınır yumuşaklığı", Range(0.001, 0.5)) = 0.02
        _Crease("Girinti gölgesi", Range(0, 2)) = 1.1
        _Sun("Güneşin payı", Range(0, 2)) = 0.45
        _FromView("Kameraya göre ışık (sağ, yukarı, kameraya doğru)", Vector) = (-0.5, 0.55, 0.55, 0)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "IgnoreProjector" = "True"
            "UniversalMaterialType" = "Unlit"
            "RenderPipeline" = "UniversalPipeline"
        }
        LOD 100
        Cull Back
        ZWrite On

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _ShadeColor;
            float4 _FromView;
            half _Level;
            half _Edge;
            half _Soft;
            half _Crease;
            half _Sun;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
        };
        ENDHLSL

        Pass
        {
            Name "Toon"
            Tags { "LightMode" = "UniversalForwardOnly" }

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ToonVertex
            #pragma fragment ToonFragment

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                half open : TEXCOORD1;
            };

            Varyings ToonVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.open = input.color.r;
                return output;
            }

            half4 ToonFragment(Varyings input) : SV_Target
            {
                float3 fromView = UNITY_MATRIX_V[0].xyz * _FromView.x + UNITY_MATRIX_V[1].xyz * _FromView.y + UNITY_MATRIX_V[2].xyz * _FromView.z;
                float3 light = normalize(_MainLightPosition.xyz * _Sun + fromView);
                float tone = dot(normalize(input.normalWS), light) - (1 - input.open) * _Crease;
                float lit = smoothstep(_Edge - _Soft, _Edge + _Soft, tone);
                return half4(lerp(_ShadeColor.rgb, _BaseColor.rgb, lit) * _Level, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            float4 ShadowVertex(Attributes input) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 toLight = normalize(_LightPosition - positionWS);
                #else
                    float3 toLight = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, toLight)));
            }

            half4 ShadowFragment() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment

            float4 DepthVertex(Attributes input) : SV_POSITION
            {
                return TransformObjectToHClip(input.positionOS.xyz);
            }

            half DepthFragment(float4 positionCS : SV_POSITION) : SV_Target
            {
                return positionCS.z;
            }
            ENDHLSL
        }

        // Ortam gölgesi (SSAO) komşu yüzeylerde doğru çıksın diye.
        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode" = "DepthNormalsOnly" }

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex NormalsVertex
            #pragma fragment NormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings NormalsVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 NormalsFragment(Varyings input) : SV_Target
            {
                float3 normalWS = normalize(input.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 oct = saturate(PackNormalOctQuadEncode(normalWS) * 0.5 + 0.5);
                    return half4(PackFloat2To888(oct), 0);
                #else
                    return half4(normalWS, 0);
                #endif
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Unlit"
}
