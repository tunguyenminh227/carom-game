// Vẽ lại texture thân cơ theo mã pattern (CuePattern.cs), dùng với Graphics.Blit một lần lúc hiện cây.
// Vân khép kín theo v (quanh thân) nên xoay, uốn theo v không lộ mép; theo u (dọc thân) thì lật gương.
Shader "Hidden/Carom/Cue Pattern Bake"
{
    Properties
    {
        _MainTex ("Texture gốc", 2D) = "white" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Slide; // dịch dọc, dịch vòng, chiều vòng (1 hoặc -1), phần chiều dài được đổi vân
            float4 _Warp;  // uốn dọc, uốn vòng, pha 1, pha 2
            float4 _Tone;  // góc màu (radian), sáng, ấm, bật đổi màu

            float2 PatternUv(float2 uv)
            {
                if (uv.x > _Slide.w) return uv; // vòng kim loại và ống đuôi giữ nguyên
                const float tau = 6.2831853;
                float x = uv.x / _Slide.w;
                float along = x + _Slide.x + _Warp.x * (sin(tau * (uv.y + _Warp.z)) + 0.5 * sin(tau * (2.0 * uv.y + _Warp.w)));
                float around = uv.y * _Slide.z + _Slide.y + _Warp.y * sin(tau * (x * 1.5 + _Warp.w));
                along = abs(frac(along * 0.5) * 2.0 - 1.0);
                return float2(clamp(along, 0.004, 0.996) * _Slide.w, frac(around));
            }

            float4 frag(v2f_img i) : SV_Target
            {
                float4 c = tex2Dlod(_MainTex, float4(PatternUv(i.uv), 0, 0)); // không lấy mip: đạo hàm nhảy ở chỗ lật gương
                if (_Tone.w > 0.5)
                {
                    float s, k;
                    sincos(_Tone.x, s, k);
                    const float3 grey = 0.57735;
                    c.rgb = c.rgb * k + cross(grey, c.rgb) * s + grey * dot(grey, c.rgb) * (1.0 - k);
                    c.rgb = max(c.rgb * _Tone.y * float3(1.0 + _Tone.z, 1.0, 1.0 - _Tone.z), 0.0);
                }
                return c;
            }
            ENDHLSL
        }
    }
}
