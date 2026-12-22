// Ánh lóe của viên đá ở đuôi cơ (CueGemGlint.cs): ngôi sao 4 cánh cộng sáng, luôn quay về camera.
// Vẽ bằng công thức, không cần ảnh. Ghi cả alpha để hiện được trong RenderTexture nền trong suốt.
Shader "Carom/Cue Gem Glint"
{
    Properties
    {
        [HDR] _Color ("Màu", Color) = (1, 1, 1, 1)
        _Intensity ("Độ sáng", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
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
                half4 _Color;
                half _Intensity;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 p : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.p = v.uv * 2.0 - 1.0;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 a = abs(i.p);
                float r = length(i.p);
                float edge = saturate(1.0 - r);
                float core = exp(-r * r * 90.0);
                // Hai tia mảnh, thuôn dần ra đầu.
                float rays = exp(-a.y * 34.0) * saturate(1.0 - a.x) + exp(-a.x * 34.0) * saturate(1.0 - a.y);
                float halo = exp(-r * r * 14.0) * 0.18;
                float white = saturate(core * 1.4 + rays * rays * 0.35);
                // Lóe yếu hoặc đứng yên thì tia rút trước, chấm sáng ở giữa còn lại.
                float k = core * 1.3 * sqrt(_Intensity) + (rays * 0.8 + halo) * edge * _Intensity;
                half3 c = lerp(_Color.rgb, half3(1, 1, 1), white) * k;
                return half4(c, saturate(k));
            }
            ENDHLSL
        }
    }
}
