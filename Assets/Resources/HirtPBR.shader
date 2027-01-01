Shader "Hirt/PBR"
{
    Properties
    {
        _Color ("Renk", Color) = (1,1,1,1)
        _EmissionColor ("Isima", Color) = (0,0,0,0)
        _Wet ("Islaklik", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0

        fixed4 _Color, _EmissionColor;
        half _Wet;
        struct Input { float3 worldPos; float3 worldNormal; INTERNAL_DATA };

        float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
        float noise(float2 p)
        {
            float2 i = floor(p), f = frac(p);
            f = f * f * (3 - 2 * f);
            return lerp(lerp(hash(i), hash(i + float2(1,0)), f.x),
                        lerp(hash(i + float2(0,1)), hash(i + 1), f.x), f.y);
        }
        float height(float2 p) { return noise(p * 2) * 0.6 + noise(p * 9) * 0.3 + noise(p * 31) * 0.1; }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            o.Normal = float3(0,0,1);
            float3 n = abs(WorldNormalVector(IN, o.Normal));
            float2 uv = n.y > 0.5 ? IN.worldPos.xz : (n.x > 0.5 ? IN.worldPos.zy : IN.worldPos.xy);

            float h = height(uv);
            float dx = height(uv + float2(0.02, 0)) - h;
            float dy = height(uv + float2(0, 0.02)) - h;
            o.Normal = normalize(float3(-dx * 3, -dy * 3, 1));

            float puddle = _Wet * n.y * smoothstep(0.52, 0.68, noise(uv * 0.23));
            o.Albedo = _Color.rgb * (0.7 + h * 0.6) * (1 - puddle * 0.5);
            o.Smoothness = lerp(0.15 + h * 0.25, 0.95, puddle);
            o.Metallic = puddle * 0.25;
            o.Normal = normalize(lerp(o.Normal, float3(0,0,1), puddle));
            o.Emission = _EmissionColor.rgb * 1.6;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
