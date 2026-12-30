Shader "Hidden/VoidTools/GrayscaleView"
{
    Properties { _MainTex ("Source", 2D) = "white" {} }
    // No SRP includes: this shader also imports in projects with no SRP packages.
    CGINCLUDE
    #include "UnityCG.cginc"
    float _VoidGrayscaleGamma;
    float4 Grayscale(float4 color)
    {
        float3 rgb = color.rgb;
        if (_VoidGrayscaleGamma > 0.5)
            rgb = lerp(rgb / 12.92, pow(max((rgb + 0.055) / 1.055, 0.0), 2.4), step(0.04045, rgb));
        float value = dot(rgb, float3(0.2126, 0.7152, 0.0722));
        if (_VoidGrayscaleGamma > 0.5)
            value = value <= 0.0031308 ? value * 12.92 : 1.055 * pow(max(value, 0.0), 1.0 / 2.4) - 0.055;
        return float4(value.xxx, color.a);
    }
    ENDCG

    SubShader
    {
        ZWrite Off ZTest Always Cull Off Blend Off
        Pass
        {
            Name "BuiltIn"
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Fragment
            sampler2D _MainTex;
            float4 Fragment(v2f_img input) : SV_Target { return Grayscale(tex2D(_MainTex, input.uv)); }
            ENDCG
        }
        Pass
        {
            Name "SRP"
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_local _ VOIDTOOLS_TEXTURE_ARRAY
            #if defined(VOIDTOOLS_TEXTURE_ARRAY)
                UNITY_DECLARE_TEX2DARRAY(_BlitTexture);
            #else
                sampler2D _BlitTexture;
            #endif
            float4 _BlitScaleBias;
            int _BlitTexArraySlice;
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vertex(uint id : SV_VertexID)
            {
                Varyings output;
                float2 uv = float2((id << 1) & 2, id & 2);
                output.position = float4(uv * 2.0 - 1.0, 0.0, 1.0);
                #if UNITY_UV_STARTS_AT_TOP
                    uv.y = 1.0 - uv.y;
                #endif
                output.uv = uv * _BlitScaleBias.xy + _BlitScaleBias.zw;
                return output;
            }
            float4 Fragment(Varyings input) : SV_Target
            {
                #if defined(VOIDTOOLS_TEXTURE_ARRAY)
                    float4 color = UNITY_SAMPLE_TEX2DARRAY(_BlitTexture, float3(input.uv, max(_BlitTexArraySlice, 0)));
                #else
                    float4 color = tex2D(_BlitTexture, input.uv);
                #endif
                return Grayscale(color);
            }
            ENDCG
        }
    }
    Fallback Off
}
