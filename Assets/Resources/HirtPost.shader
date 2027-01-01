Shader "Hidden/HirtPost"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex, _BloomTex, _CameraDepthTexture;
        float4 _MainTex_TexelSize, _SunPos, _FogColor;
        float _Rays;

        // 0: parlak yerleri ayir ve bulaniklastir
        fixed4 fragBloom(v2f_img i) : SV_Target
        {
            float3 sum = 0;
            for (int x = -2; x <= 2; x++)
                for (int y = -2; y <= 2; y++)
                {
                    float3 c = tex2D(_MainTex, i.uv + float2(x, y) * _MainTex_TexelSize.xy * 2).rgb;
                    sum += max(c - 0.85, 0);
                }
            return float4(sum / 25, 1);
        }

        // 1: sis, hacimsel isik, bloom, lens ve renk
        fixed4 fragFinal(v2f_img i) : SV_Target
        {
            float2 fromCenter = i.uv - 0.5;
            float2 ca = fromCenter * dot(fromCenter, fromCenter) * 0.012;
            float3 col = float3(tex2D(_MainTex, i.uv + ca).r, tex2D(_MainTex, i.uv).g, tex2D(_MainTex, i.uv - ca).b);

            float2 uvD = i.uv;
            float flip = 0;
            #if UNITY_UV_STARTS_AT_TOP
            if (_MainTex_TexelSize.y < 0) { uvD.y = 1 - uvD.y; flip = 1; }
            #endif

            float depth = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uvD));
            float fog = 1 - exp(-max(depth - 12, 0) * 0.012);
            col = lerp(col, _FogColor.rgb, fog * 0.75);

            if (_SunPos.z > 0 && _Rays > 0)
            {
                float2 sunUv = _SunPos.xy;
                if (flip > 0) sunUv.y = 1 - sunUv.y;
                float2 dir = (sunUv - uvD) / 24;
                float2 uv = uvD;
                float light = 0;
                for (int s = 0; s < 24; s++)
                {
                    uv += dir;
                    light += Linear01Depth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv)) > 0.99 ? 1 - s / 24.0 : 0;
                }
                float glow = saturate(1 - distance(uvD, sunUv));
                col += float3(1, 0.65, 0.35) * light / 24 * glow * 0.9;

                // lens parlamasi
                float2 ghost = 1 - sunUv;
                col += float3(0.25, 0.35, 0.6) * smoothstep(0.09, 0, distance(uvD, ghost)) * 0.25 * glow;
            }

            col += tex2D(_BloomTex, uvD).rgb * 1.8;
            col = (col * (2.51 * col + 0.03)) / (col * (2.43 * col + 0.59) + 0.14); // filmik ton
            col = lerp(dot(col, float3(0.299, 0.587, 0.114)), col, 1.15);
            col *= 1 - dot(fromCenter, fromCenter) * 0.7;
            return float4(saturate(col), 1);
        }
        ENDCG

        Pass { CGPROGRAM
               #pragma vertex vert_img
               #pragma fragment fragBloom
               #pragma target 3.0
               ENDCG }
        Pass { CGPROGRAM
               #pragma vertex vert_img
               #pragma fragment fragFinal
               #pragma target 3.0
               ENDCG }
    }
}
