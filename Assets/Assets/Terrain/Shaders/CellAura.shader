Shader "Atlantica/CellAura"
{
    Properties
    {
        _Color ("Color", Color) = (0.22, 0.48, 0.28, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+1"
            "RenderType" = "Transparent"
        }

        Pass
        {
            Name "CellAura"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 particle : TEXCOORD0; // xy: position in -1..1, z: particle alpha
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.particle = float3(input.uv * 2.0 - 1.0, input.color.a);
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                // Soft falloff to the quad edge with a brighter core.
                float falloff = saturate(1.0 - dot(input.particle.xy, input.particle.xy));
                float shape = falloff * falloff * lerp(0.6, 1.0, pow(falloff, 4.0));
                return float4(_Color.rgb, shape * input.particle.z * _Color.a);
            }
            ENDHLSL
        }
    }
}
