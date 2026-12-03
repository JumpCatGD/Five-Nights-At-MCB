Shader "Hidden/FNAM/CameraStatic"
{
    Properties
    {
        _Burst ("Interference", Range(0, 1)) = 0
        _Transition ("Camera Transition", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float _Burst;
                float _Transition;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            float Hash(float2 p)
            {
                float3 seed = frac(float3(p.x, p.y, p.x) * 0.1031);
                seed += dot(seed, seed.yzx + 33.33);
                return frac((seed.x + seed.y) * seed.z);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float cycleTime = frac(_Time.y * 0.25) * 4.0;
                float frame = floor(cycleTime * 24.0);
                float scanlineIndex = floor(uv.y * 240.0);
                float grain = Hash(floor(uv * float2(420.0, 240.0)) + frame * float2(17.0, 31.0));
                float scan = 1.0 - smoothstep(0.0, 0.45, frac(uv.y * 240.0));
                float drift = floor(uv.y * 33.0 - cycleTime * 5.0);
                float streak = step(0.91, Hash(float2(drift, floor(cycleTime * 12.0))));
                float flicker = Hash(float2(scanlineIndex, frame));
                float band = streak * (0.45 + flicker * 0.55);
                float alpha = (0.01 + _Burst * 0.075) * grain
                    + (0.006 + _Burst * 0.025) * scan
                    + (0.018 + _Burst * 0.065) * band;
                float shade = grain > 0.48 ? 0.85 : 0.02;
                return half4(shade, shade, shade, saturate(lerp(alpha, 1.0, _Transition)));
            }
            ENDHLSL
        }
    }
}
