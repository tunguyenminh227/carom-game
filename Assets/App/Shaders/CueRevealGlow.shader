// Ánh sáng ở hộp cơ (CueRevealScreen.cs): luồng sáng hắt lên khi mở nắp và vệt sáng lọt qua khe.
// Cộng sáng lên hình phía sau, vẽ bằng công thức. _Seam = 1: sáng ở giữa, mờ hai mép (khe hộp).
Shader "Carom/Cue Reveal Glow"
{
    Properties
    {
        _Color ("Màu", Color) = (1, 0.8, 0.4, 1)
        _Level ("Độ sáng", Range(0, 1)) = 0
        [Toggle] _Seam ("Khe hộp", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Level, _Seam;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float side = sin(saturate(i.uv.x) * 3.14159);
                float beam = pow(max(side, 0.0), 1.3) * pow(saturate(1.0 - i.uv.y), 2.2);
                float y = i.uv.y * 2.0 - 1.0;
                float seam = exp(-y * y * 5.0) * (1.0 - y * y) * saturate(side * 12.0);
                return half4(_Color.rgb * (lerp(beam, seam, _Seam) * _Level), 0.0);
            }
            ENDHLSL
        }
    }
}
