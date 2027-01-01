// Çizgi film boyası: iki düz ton, aralarında keskin sınır. Kontur modelin içindedir (Tools/Art/toon.py).
// Karakterlerde ışık yönü kameraya göre durur, böylece nereye dönerlerse dönsünler elle boyanmış gibi okunur.
// Dünyada ışık sabittir (_FromView = 0) ve cisimlerin gölgesi düşer (_Receive = 1).
// Köşe rengi girintileri taşır: 1 açık, 0 tamamen kapalı. Değerler Tools/Art/look.json'dan gelir.
Shader "Showdown/Toon"
{
    Properties
    {
        [MainColor] _BaseColor("Renk", Color) = (1, 1, 1, 1)
        _ShadeColor("Gölge rengi", Color) = (0.5, 0.5, 0.6, 1)
        [MainTexture] _BaseMap("Çizim", 2D) = "white" {}
        _Level("Parlaklık", Float) = 1.2
        _Edge("Gölge sınırı", Range(-1, 1)) = 0.12
        _Soft("Sınır yumuşaklığı", Range(0.001, 0.5)) = 0.02
        _Crease("Girinti gölgesi", Range(0, 2)) = 1.1
        _Sun("Güneşin payı", Range(0, 2)) = 0.45
        _FromView("Kameraya göre ışık (sağ, yukarı, kameraya doğru)", Vector) = (-0.5, 0.55, 0.55, 0)
        _Receive("Üstüne düşen gölge", Range(0, 1)) = 0
        [Toggle(_ALPHATEST_ON)] _AlphaClip("Saydam yerleri kes", Float) = 0
        _Cutoff("Kesme eşiği", Range(0, 1)) = 0.5
        [HideInInspector] _SrcBlend("", Float) = 1
        [HideInInspector] _DstBlend("", Float) = 0
        [HideInInspector] _ZWrite("", Float) = 1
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

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _ShadeColor;
            float4 _FromView;
            float4 _BaseMap_ST;
            half _Level;
            half _Edge;
            half _Soft;
            half _Crease;
            half _Sun;
            half _Receive;
            half _Cutoff;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
            float2 uv : TEXCOORD0;
        };

        half4 Drawing(float2 uv)
        {
            half4 drawing = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
            #if defined(_ALPHATEST_ON)
                clip(drawing.a - _Cutoff);
            #endif
            return drawing;
        }
        ENDHLSL

        Pass
        {
            Name "Toon"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ToonVertex
            #pragma fragment ToonFragment
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                half open : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float3 positionWS : TEXCOORD3;
            };

            Varyings ToonVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.open = input.color.r;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 ToonFragment(Varyings input) : SV_Target
            {
                half4 drawing = Drawing(input.uv);
                float3 fromView = UNITY_MATRIX_V[0].xyz * _FromView.x + UNITY_MATRIX_V[1].xyz * _FromView.y + UNITY_MATRIX_V[2].xyz * _FromView.z;
                float3 light = normalize(_MainLightPosition.xyz * _Sun + fromView);
                float tone = dot(normalize(input.normalWS), light) - (1 - input.open) * _Crease;
                float lit = smoothstep(_Edge - _Soft, _Edge + _Soft, tone);
                // Düşen gölgenin yumuşak kenarı da keskinleştirilir.
                half shadow = MainLightShadow(TransformWorldToShadowCoord(input.positionWS), input.positionWS, half4(1, 1, 1, 1), _MainLightOcclusionProbes);
                lit *= lerp(1, smoothstep(0.4, 0.6, shadow), _Receive);
                return half4(lerp(_ShadeColor.rgb, _BaseColor.rgb, lit) * drawing.rgb * _Level, drawing.a * _BaseColor.a);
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

            #pragma shader_feature_local_fragment _ALPHATEST_ON

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings DepthVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half DepthFragment(Varyings input) : SV_Target
            {
                Drawing(input.uv);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode" = "DepthNormalsOnly" }

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex NormalsVertex
            #pragma fragment NormalsFragment
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            Varyings NormalsVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 NormalsFragment(Varyings input) : SV_Target
            {
                Drawing(input.uv);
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
