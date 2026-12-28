// Bụi sáng của màn mở cơ (CueRevealScreen.cs). Mọi hạt nằm trong một mesh, chỗ đứng tính trong vertex shader
// từ thời gian nên CPU không phải làm gì. uv0: loại, góc hoặc x, tầm bay hoặc y, cỡ. uv1: sống bao lâu hoặc
// tốc độ, pha, độ dẹt. Loại 0 bụi lơ lửng, 1 tàn lửa bay lên, 2 mảnh bắn ra từ tâm.
Shader "Carom/Cue Reveal Sparks"
{
    Properties
    {
        _Color ("Màu", Color) = (1, 0.8, 0.4, 1)
        _Pale ("Màu nhạt", Color) = (1, 1, 1, 1)
        _Center ("Tâm (0..1)", Vector) = (0.5, 0.6, 0, 0)
        _Canvas ("Cỡ khung UI", Vector) = (2400, 1080, 0, 0)
        _Lens ("Nửa khung hình ở cách 1 m (script đặt)", Vector) = (1, 0.5, 0, 0)
        _Clock ("Giây", Float) = 0
        _Burst ("Giây từ lúc bắn, âm là ẩn", Float) = -1
        _Fade ("Độ hiện", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-100" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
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
                float4 _Color, _Pale, _Center, _Canvas, _Lens;
                float _Clock, _Burst, _Fade;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float4 a : TEXCOORD0; float4 b : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 p : TEXCOORD0; half3 color : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float2 corner = v.positionOS.xy;
                float size = v.a.w, alpha, turn = 0.0, squash = 1.0;
                float2 at;
                bool pale;
                if (v.a.x > 1.5)
                {
                    float u = _Burst / v.b.x;
                    float reach = 70.0 + v.a.z * (1.0 - pow(saturate(1.0 - u), 2.4));
                    at = _Center.xy * _Canvas.xy + float2(cos(v.a.y), sin(v.a.y) * 0.8) * reach;
                    at.y -= 50.0 * u * u;
                    alpha = (u < 0.0 || u > 1.0) ? 0.0 : saturate(u * 8.0) * (1.0 - u) * (0.55 + 0.45 * sin(_Clock * 9.0 + v.b.y));
                    turn = v.a.y + _Clock * (v.b.z - 0.6) * 3.0;
                    squash = v.b.z;
                    pale = v.a.y > 3.0;
                }
                else
                {
                    float y = frac(v.a.z + _Clock * v.b.x);
                    at = float2(v.a.y * _Canvas.x + sin(_Clock * 1.3 + v.b.y) * 30.0, y * _Canvas.y);
                    alpha = _Fade * (v.a.x > 0.5 ? sin(y * 3.14159) * 0.9 : 0.25 + 0.25 * sin(_Clock * 2.0 + v.b.y));
                    pale = v.a.x > 0.5 && v.b.y > 3.0;
                }
                float s = sin(turn), c = cos(turn);
                float2 q = float2(corner.x, corner.y * squash) * size;
                at += float2(q.x * c - q.y * s, q.x * s + q.y * c);
                // Như CueRevealRays: không đọc _m00, _m11 của UNITY_MATRIX_P: Vulkan trên Android xoay sẵn ma trận theo màn hình nên hai số đó bằng 0.
                float2 ndc = at / _Canvas.xy * 2.0 - 1.0;
                float3 view = float3(ndc * _Lens.xy, -1.0) * 5.0;
                o.positionCS = alpha > 0.0 ? mul(UNITY_MATRIX_P, float4(view, 1.0)) : float4(2.0, 2.0, 2.0, 1.0);
                o.p = corner;
                o.color = (pale ? _Pale.rgb : _Color.rgb) * saturate(alpha);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half edge = saturate((1.0 - length(i.p)) * 4.0);
                return half4(i.color * edge, 0.0);
            }
            ENDHLSL
        }
    }
}
