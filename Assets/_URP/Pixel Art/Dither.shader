Shader "Hidden/URP/Dither" {
    SubShader {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        ENDHLSL

        // Pass 0 – Ordered dither
        Pass {
            Name "Dither"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float  _Spread;
            int    _RedColorCount, _GreenColorCount, _BlueColorCount, _BayerLevel;
            float4 _TexSize; // (width, height, 1/width, 1/height)

            static const int bayer2[4] = {
                0, 2,
                3, 1
            };
            static const int bayer4[16] = {
                 0,  8,  2, 10,
                12,  4, 14,  6,
                 3, 11,  1,  9,
                15,  7, 13,  5
            };
            static const int bayer8[64] = {
                 0, 32,  8, 40,  2, 34, 10, 42,
                48, 16, 56, 24, 50, 18, 58, 26,
                12, 44,  4, 36, 14, 46,  6, 38,
                60, 28, 52, 20, 62, 30, 54, 22,
                 3, 35, 11, 43,  1, 33,  9, 41,
                51, 19, 59, 27, 49, 17, 57, 25,
                15, 47,  7, 39, 13, 45,  5, 37,
                63, 31, 55, 23, 61, 29, 53, 21
            };

            float GetBayer2(int x, int y) {
                return float(bayer2[(x % 2) + (y % 2) * 2]) * (1.0 / 4.0) - 0.5;
            }
            float GetBayer4(int x, int y) {
                return float(bayer4[(x % 4) + (y % 4) * 4]) * (1.0 / 16.0) - 0.5;
            }
            float GetBayer8(int x, int y) {
                return float(bayer8[(x % 8) + (y % 8) * 8]) * (1.0 / 64.0) - 0.5;
            }

            half4 Frag(Varyings input) : SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;

                half4 col = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv);

                int px = (int)(uv.x * _TexSize.x);
                int py = (int)(uv.y * _TexSize.y);

                float bayerValues[3] = { 0, 0, 0 };
                bayerValues[0] = GetBayer2(px, py);
                bayerValues[1] = GetBayer4(px, py);
                bayerValues[2] = GetBayer8(px, py);

                float4 output = float4(col.rgb, 1) + _Spread * bayerValues[_BayerLevel];

                output.r = floor((_RedColorCount   - 1.0) * output.r + 0.5) / (_RedColorCount   - 1.0);
                output.g = floor((_GreenColorCount - 1.0) * output.g + 0.5) / (_GreenColorCount - 1.0);
                output.b = floor((_BlueColorCount  - 1.0) * output.b + 0.5) / (_BlueColorCount  - 1.0);

                return half4(output.rgb, 1);
            }
            ENDHLSL
        }

        // Pass 1 – Plain point-filter blit (used for downsampling and final stretch)
        Pass {
            Name "PointBlit"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, input.texcoord);
            }
            ENDHLSL
        }
    }
}
