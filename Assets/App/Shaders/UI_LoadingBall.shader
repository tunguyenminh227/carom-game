// Bi trên màn loading (task 60): vẽ cả quả bi trong một quad UI, không cần sprite.
// Dáng bi theo prototype ở canvas task 48, trang "Task 60": gradient tròn lệch lên trên-trái, ánh vàng
// hắt ở mép dưới-phải, chấm sáng trắng. _Roll xoay bi quanh trục đứng của màn hình (bi lăn ngang),
// _SpotAmount = 1 thì hiện 3 chấm trên mặt bi để thấy bi xoay (bi trắng), 0 là bi trơn (bi vàng).
Shader "Carom/UI/LoadingBall"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _BaseColor ("Base", Color) = (0.96, 0.95, 0.92, 1)
        _DarkColor ("Dark", Color) = (0.55, 0.53, 0.46, 1)
        _HiColor ("Highlight", Color) = (1, 1, 1, 1)
        _SpotColor ("Spot", Color) = (0.75, 0.15, 0.18, 1)
        _SpotAmount ("Spot amount", Range(0, 1)) = 1
        _Roll ("Roll (radians)", Float) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            fixed4 _BaseColor;
            fixed4 _DarkColor;
            fixed4 _HiColor;
            fixed4 _SpotColor;
            float _SpotAmount;
            float _Roll;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            // Gradient tròn hai tâm như createRadialGradient của prototype: vòng trong tâm c0, bán kính
            // r0; vòng ngoài tâm 0, bán kính r1. Trả về t trong [0, 1] (0 ở vòng trong, 1 ở mép bi).
            float ConicalT(float2 p, float2 c0, float r0, float r1)
            {
                float2 q = p - c0;
                float b = r1 - r0;
                float A = dot(c0, c0) - b * b;
                float B = 2.0 * (dot(q, c0) - r0 * b);
                float C = dot(q, q) - r0 * r0;
                float D = max(B * B - 4.0 * A * C, 0.0);
                float s = sqrt(D);
                float t1 = (-B + s) / (2.0 * A);
                float t2 = (-B - s) / (2.0 * A);
                return saturate(max(t1, t2));
            }

            float SpotMask(float3 n, float lon, float lat)
            {
                // lat dương là xuống dưới màn hình, như prototype.
                float3 s = float3(sin(lon) * cos(lat), -sin(lat), cos(lon) * cos(lat));
                return smoothstep(0.982, 0.990, dot(n, s));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0; // x sang phải, y lên trên, mép bi ở |p| = 1
                float len = length(p);
                float aa = max(fwidth(len) * 1.5, 1e-4);
                float alpha = 1.0 - smoothstep(1.0 - aa, 1.0, len);
                clip(alpha - 0.001);

                // Thân bi: sáng ở trên-trái, tối dần ra mép.
                float t = ConicalT(p, float2(-0.35, 0.40), 0.05, 1.02);
                float3 col = t < 0.3
                    ? lerp(_HiColor.rgb, _BaseColor.rgb, t / 0.3)
                    : lerp(_BaseColor.rgb, _DarkColor.rgb, (t - 0.3) / 0.7);

                // Ánh vàng hắt lên mép dưới-phải.
                float bounce = saturate(1.0 - length(p - float2(0.45, -0.70)) / 0.9);
                col = lerp(col, float3(0.941, 0.812, 0.525), 0.30 * bounce);

                // Chấm trên mặt bi, xoay theo _Roll quanh trục đứng.
                float z = sqrt(saturate(1.0 - dot(p, p)));
                float3 n = float3(p, z);
                float cr = cos(_Roll), sr = sin(_Roll);
                float3 no = float3(n.x * cr - n.z * sr, n.y, n.x * sr + n.z * cr);
                float spot = max(SpotMask(no, 0.0, -0.28), max(SpotMask(no, 3.14159, 0.32), SpotMask(no, 1.5708, 0.05)));
                spot *= saturate(z * 2.5) * _SpotAmount;
                col = lerp(col, _SpotColor.rgb, spot);

                // Chấm sáng cố định (đèn không đổi chỗ khi bi lăn).
                float ds = length(p - float2(-0.36, 0.44)) / 0.34;
                float spec = ds < 0.35 ? lerp(0.95, 0.35, ds / 0.35) : lerp(0.35, 0.0, saturate((ds - 0.35) / 0.65));
                col = lerp(col, float3(1.0, 1.0, 1.0), spec);

                return fixed4(col, alpha) * i.color;
            }
            ENDCG
        }
    }
}
