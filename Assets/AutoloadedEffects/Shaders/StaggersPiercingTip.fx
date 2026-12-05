float Progress;
float Strength;
float3 Accent;
float3 Highlight;

float SoftBand(float distanceFromCenter, float width, float softness)
{
    return 1.0 - smoothstep(width, width + softness, abs(distanceFromCenter));
}

float3 Pierce(float2 p)
{
    float advance = lerp(-0.49, 0.54, Progress);
    float grow = smoothstep(0.0, 0.36, Progress);
    float x = (p.x - advance) / lerp(0.27, 0.44, grow);
    float y = abs(p.y);
    float blade = max(0.0, min((x + 0.91) * 0.38, (1.0 - x) * 0.23)) * lerp(0.55, 1.2, grow);
    float silhouette = (1.0 - smoothstep(blade - 0.012, blade + 0.018, y)) * smoothstep(-0.92, -0.73, x) * (1.0 - smoothstep(0.93, 1.0, x));
    float bevel = SoftBand(y - blade * 0.84, 0.010, 0.023) * silhouette;
    float spine = SoftBand(p.y, 0.011, 0.034) * silhouette;
    float barb = SoftBand(y - (0.13 - 0.33 * (x + 0.3)), 0.012, 0.035)
        * smoothstep(-0.75, -0.6, x) * (1.0 - smoothstep(-0.3, -0.15, x));
    float flare = SoftBand(p.y, 0.016, 0.08) * SoftBand(p.x - advance, 0.14, 0.34);
    return Accent * (0.68 * silhouette + 0.5 * barb + 0.38 * flare)
        + Highlight * (0.78 * bevel + 0.94 * spine + 0.20 * flare);
}

float4 EffectPixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float borderDistance = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
    float border = smoothstep(0.015, 0.055, borderDistance);
    return float4(saturate(Pierce(uv * 2.0 - 1.0) * Strength) * tint.rgb * border, 0.0);
}

technique Technique1
{
    pass AutoloadPass
    {
        PixelShader = compile ps_3_0 EffectPixel();
    }
}
