Shader "ArkNoNights/VFX/ActionSlash"
{
    Properties
    {
        [HDR] _Edge ("Edge", Color) = (1.6, 2.3, 2.5, 1)
        [HDR] _Trail ("Trail", Color) = (0.05, 0.48, 1.1, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Edge, _Trail;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position);
                output.uv = uv;
                output.color = color;
                // 弧面位于 XZ 平面，动画的 Y 缩放控制亮度
                output.color.a *= length(TransformObjectToWorldDir(float3(0, 1, 0), false));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float edge = abs(uv.y - 0.79);
                float tips = smoothstep(0, 0.32, uv.x) * smoothstep(0, 0.075, 1 - uv.x);
                float core = exp2(-edge * 38);
                float glow = exp2(-edge * 6) + 0.24 * exp2(-abs(uv.y - 0.52 + 0.21 * uv.x) * 55);
                half3 color = _Edge.rgb * core + _Trail.rgb * glow;
                return half4(color * tips * input.color.a * smoothstep(0, 0.19, 1 - uv.y), 0);
            }
            ENDHLSL
        }
    }
}