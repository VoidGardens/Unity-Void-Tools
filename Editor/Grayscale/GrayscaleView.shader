Shader "Hidden/VoidTools/GrayscaleView"
{
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off Blend Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment FragGrayscale
            #pragma multi_compile _ DISABLE_TEXTURE2D_X_ARRAY
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float4 FragGrayscale(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float4 color = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, input.texcoord, 0);
                // HDRP's post-process color is linear RGB. Display encoding happens later.
                // Rec.709/sRGB relative luminance, preserving neutral grays and alpha.
                float value = dot(color.rgb, float3(0.2126, 0.7152, 0.0722));
                return float4(value.xxx, color.a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
