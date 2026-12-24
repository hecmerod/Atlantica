Shader "Atlantica/RitualCircle"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 0.5)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
        }

        Pass
        {
            Name "RitualCircle"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define RUNE_COUNT 16.0
            #define OUTER_RADIUS 0.95
            #define OUTER_HALF_WIDTH 0.025
            #define STAR_RADIUS 0.76
            #define RUNE_RADIUS 0.85

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 circle : TEXCOORD0; // xy: position in -1..1, z: object normal y
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.circle = float3(input.positionOS.xz * 2.0, input.normalOS.y);
                return output;
            }

            float Stroke(float d, float halfWidth, float aa)
            {
                return 1.0 - smoothstep(halfWidth - aa, halfWidth + aa, abs(d));
            }

            float SegmentDistance(float2 p, float2 a, float2 b)
            {
                float2 ab = b - a;
                float t = saturate(dot(p - a, ab) / dot(ab, ab));
                return length(p - a - ab * t);
            }

            // One stave and two crossing strokes per sector, varied by the sector index.
            float Runes(float2 p, float r, float aa)
            {
                float sector = atan2(p.y, p.x) / TWO_PI * RUNE_COUNT;
                float index = floor(sector) + RUNE_COUNT * 0.5;
                float2 q = float2(
                    (frac(sector) - 0.5) * TWO_PI * RUNE_RADIUS / RUNE_COUNT,
                    r - RUNE_RADIUS);

                float side = fmod(index, 2.0) < 0.5 ? 1.0 : -1.0;
                float upper = lerp(0.0, 0.045, frac(index * 0.37));
                float lower = lerp(-0.045, 0.0, frac(index * 0.618));
                float stave = 0.03 * side * step(0.25, frac(index * 0.29));

                float d = SegmentDistance(q, float2(stave, -0.045), float2(stave, 0.045));
                d = min(d, SegmentDistance(q, float2(-0.04 * side, 0.045), float2(0.04 * side, upper - 0.02)));
                d = min(d, SegmentDistance(q, float2(0.04 * side, lower + 0.02), float2(-0.04 * side, lower)));
                return Stroke(d, 0.008, aa);
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.circle.xy;
                float aa = length(fwidth(p)) * 0.7;
                clip(input.circle.z - 0.5);

                float r = length(p);

                float lines = Stroke(r - OUTER_RADIUS, OUTER_HALF_WIDTH, aa);
                lines = max(lines, Stroke(r - STAR_RADIUS, 0.015, aa));
                lines = max(lines, Runes(p, r, aa));
                // Eight-pointed star: a square and the same square turned 45 degrees.
                float2 q = abs(p);
                lines = max(lines, Stroke(max(q.x, q.y) - STAR_RADIUS * 0.7071, 0.015, aa));
                lines = max(lines, Stroke((q.x + q.y - STAR_RADIUS) * 0.7071, 0.015, aa));
                lines = max(lines, Stroke(r - 0.30, 0.013, aa));
                lines = max(lines, Stroke(r - 0.10, 0.013, aa));

                float translucent = step(_Color.a, 0.999);
                float alpha = lines * lerp(1.0, _Color.a, translucent);
                return float4(_Color.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
