float Time;
float Strength;
float3 Accent;
float3 Highlight;

float SoftBand(float distanceFromCenter, float width, float softness)
{
    return 1.0 - smoothstep(width, width + softness, abs(distanceFromCenter));
}

float3 Dash(float2 uv)
{
    float x = uv.x;
    float y = uv.y * 2.0 - 1.0;
    float tip = 1.0 - smoothstep(0.80, 0.99, x);
    float taper = smoothstep(0.02, 0.56, x) * tip;
    float flow = sin(x * 31.0 - Time * 27.0);
    float bend = 0.07 * sin(x * 12.0 - Time * 11.0) * (1.0 - x);
    float ribbon = SoftBand(y - bend, taper * 0.12, taper * 0.21 + 0.01);
    float ribs = SoftBand(abs(y) - taper * (0.29 + flow * 0.06), 0.024, 0.10);
    float ember = pow(saturate(0.5 + 0.5 * sin(x * 68.0 - Time * 34.0 + abs(y) * 14.0)), 6.0);
    float halo = SoftBand(y, taper * 0.17, taper * 0.61 + 0.012);
    return (Accent * (0.36 * halo + 0.58 * ribbon + 0.46 * ribs * (0.38 + ember))
        + Highlight * ribbon * ribbon * (0.24 + 0.37 * x)) * taper;
}

float4 EffectPixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float borderDistance = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
    float border = smoothstep(0.015, 0.055, borderDistance);
    return float4(saturate(Dash(uv) * Strength) * tint.rgb * border, 0.0);
}

technique Technique1
{
    pass AutoloadPass
    {
        PixelShader = compile ps_3_0 EffectPixel();
    }
}
