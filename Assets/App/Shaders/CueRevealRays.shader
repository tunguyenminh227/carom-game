// Nền của màn mở cơ (CueRevealScreen.cs): nền tối theo bậc và chùm sáng toả tròn sau lưng cây cơ.
// Phủ kín hình, vẽ trước mọi thứ. Tia lấy từ ảnh nhiễu (ngang là góc, dọc là thời gian) nên nhẹ cho điện thoại.
Shader "Carom/Cue Reveal Rays"
{
    Properties
    {
        [NoScaleOffset] _Noise ("Nhiễu tia (R rộng, G vừa, B mảnh)", 2D) = "gray" {}
        _Color ("Màu tia", Color) = (1, 0.8, 0.4, 1)
        _Backdrop ("Màu nền", Color) = (0.16, 0.1, 0.03, 1)
        _Center ("Tâm (0..1)", Vector) = (0.5, 0.6, 0, 0)
        _Lens ("Nửa khung hình ở cách 1 m (script đặt)", Vector) = (1, 0.5, 0, 0)
        _Level ("Độ sáng tia", Float) = 0
        _Reach ("Tia đã lan tới (theo chiều cao màn)", Float) = 0
        _Core ("Lõi trắng", Float) = 0
        _Glow ("Quầng nền", Float) = 0
        _Clock ("Giây", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                float4 _Color, _Backdrop, _Center, _Lens;
                float _Level, _Reach, _Core, _Glow, _Clock;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                // Đỉnh ở -1..1, đặt trước camera 5 m rồi chiếu, để không phải lo hình bị lật trên từng API.
                float2 p = v.positionOS.xy;
                // Không đọc _m00, _m11 của UNITY_MATRIX_P: Vulkan trên Android xoay sẵn ma trận theo màn hình nên hai số đó bằng 0.
                float3 view = float3(p * _Lens.xy, -1.0) * 5.0;
                o.positionCS = mul(UNITY_MATRIX_P, float4(view, 1.0));
                o.uv = p * 0.5 + 0.5;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 d = (i.uv - _Center.xy) * float2(aspect, 1.0);
                float r = length(d);
                float a = atan2(d.y, d.x) * 0.15915494;
                float wide = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, float2(a, _Clock * 0.044), 0).r;
                float mid = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, float2(a, _Clock * 0.062), 0).g;
                float fine = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, float2(a, _Clock * 0.088 + r * 0.05), 0).b;
                float ray = pow(saturate(wide * 0.45 + mid * 0.5 + fine * 0.3 - 0.12), 2.6) * 2.1;
                float front = 1.0 - smoothstep(_Reach * 0.55, _Reach + 0.001, r);
                float glow = exp(-r * r * 44.0) * 1.15 + exp(-r * 5.0) * 0.55;
                float b = _Level * (ray * exp(-r * 1.15) * front * (1.0 - exp(-r * 9.0)) + glow * _Core);

                // Tính theo màu hiển thị (sRGB) cho đúng bản mẫu đã duyệt, cuối cùng mới đổi sang linear.
                float3 color = LinearToSRGB(_Color.rgb);
                float2 v = (i.uv - float2(0.5, 0.62)) * float2(1.0, 1.0);
                float3 back = lerp(LinearToSRGB(_Backdrop.rgb), float3(0.039, 0.027, 0.027), saturate(length(v) / 0.78));
                back += color * _Glow * saturate(1.0 - r / (0.55 * aspect));
                float3 light = lerp(color, float3(1.0, 0.985, 0.95), saturate(glow * 1.5 * _Core + b * 0.16)) * b;
                float3 c = saturate(back + min(light, 1.0));
                // Hạt mịn để nền tối không bị vệt.
                c += (frac(52.9829189 * frac(dot(i.positionCS.xy, float2(0.06711056, 0.00583715)))) - 0.5) / 255.0;
                return float4(SRGBToLinear(max(c, 0.0)), 1.0);
            }
            ENDHLSL
        }
    }
}
