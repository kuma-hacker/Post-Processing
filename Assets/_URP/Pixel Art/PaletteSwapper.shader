Shader "Hidden/URP/PaletteSwapper" {
    Properties {
        _ColorPalette ("Color Palette", 2D) = "white" {}
    }

    SubShader {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always

        Pass {
            Name "PaletteSwap"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            // _BlitTexture / sampler_PointClamp declared by Blit.hlsl
            TEXTURE2D(_ColorPalette);
            float4 _ColorPalette_TexelSize; // (1/w, 1/h, w, h)  auto-set by Unity
            int _Invert;

            half4 Frag(Varyings input) : SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                /* Assumes source is grayscale and quantized (same contract as Built-In). */
                float gray = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, input.texcoord).r;
                float x = _Invert == 1 ? 1.0 - gray : gray;

                float firstX  = floor(_ColorPalette_TexelSize.z * x) / _ColorPalette_TexelSize.z;
                float secondX = ceil (_ColorPalette_TexelSize.z * x) / _ColorPalette_TexelSize.z;

                half4 firstColor  = SAMPLE_TEXTURE2D(_ColorPalette, sampler_PointClamp, float2(firstX,  0.5));
                half4 secondColor = SAMPLE_TEXTURE2D(_ColorPalette, sampler_PointClamp, float2(secondX, 0.5));

                return lerp(firstColor, secondColor, frac(_ColorPalette_TexelSize.z * x));
            }
            ENDHLSL
        }
    }
}
