Shader "Custom/Blur"
{
    Properties
    {
        _BlurSize ("Blur Size", Range(0, 10)) = 3
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        // Pass 0: 수평 블러
        Pass
        {
            Name "BlurH"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _BlurSize;

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float texelX = _BlurSize / _ScreenParams.x;

                half4 col = 0;
                col += SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, uv + float2(-2, 0) * texelX) * 0.0625;
                col += SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, uv + float2(-1, 0) * texelX) * 0.25;
                col += SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, uv)                          * 0.375;
                col += SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, uv + float2( 1, 0) * texelX) * 0.25;
                col += SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, uv + float2( 2, 0) * texelX) * 0.0625;
                return col;
            }
            ENDHLSL
        }

        // Pass 1: 수직 블러
        Pass
        {
            Name "BlurV"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _BlurSize;

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float texelY = _BlurSize / _ScreenParams.y;

                half4 col = 0;
                col += SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, uv + float2(0, -2) * texelY) * 0.0625;
                col += SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, uv + float2(0, -1) * texelY) * 0.25;
                col += SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, uv)                          * 0.375;
                col += SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, uv + float2(0,  1) * texelY) * 0.25;
                col += SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, uv + float2(0,  2) * texelY) * 0.0625;
                return col;
            }
            ENDHLSL
        }
    }
}