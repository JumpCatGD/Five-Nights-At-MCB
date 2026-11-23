Shader "Hidden/FNAM/CameraSpotlight"
{
    Properties
    {
        _Darkness ("Darkness", Range(0, 1)) = 0.55
        _BeamRadius ("Beam Radius", Range(0, 1)) = 0.25
        _BeamSoftness ("Beam Softness", Range(0, 1)) = 0.2
        _BeamOn ("Beam On", Float) = 0
        _OfficeBeam ("Office Beam", Float) = 0
        _BeamCenter ("Beam Center", Vector) = (0.5, 0.5, 0, 0)
        _OfficeBeamSize ("Office Beam Size", Vector) = (0.12, 0.26, 0, 0)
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
                float _Darkness;
                float _BeamRadius;
                float _BeamSoftness;
                float _BeamOn;
                float _OfficeBeam;
                float4 _BeamCenter;
                float4 _OfficeBeamSize;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // A fixed horizontal band: the light spans the full camera width.
                float distanceToBeam = abs(input.uv.y - 0.5);
                float outsideCameraBeam = smoothstep(
                    _BeamRadius,
                    _BeamRadius + _BeamSoftness,
                    distanceToBeam);
                float2 doorOffset = (input.uv - _BeamCenter.xy) / max(_OfficeBeamSize.xy, float2(0.001, 0.001));
                float outsideDoorBeam = smoothstep(1.0, 1.0 + _BeamSoftness, length(doorOffset));
                float outsideBeam = lerp(outsideCameraBeam, outsideDoorBeam, _OfficeBeam);
                float alpha = _Darkness * lerp(1.0, outsideBeam, _BeamOn);
                return half4(0, 0, 0, alpha);
            }
            ENDHLSL
        }
    }
}
