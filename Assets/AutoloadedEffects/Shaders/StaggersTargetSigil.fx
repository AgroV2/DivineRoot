float Progress;
float Time;
float Strength;
float3 Accent;
float3 Highlight;

float SoftBand(float distanceFromCenter, float width, float softness)
{
    return 1.0 - smoothstep(width, width + softness, abs(distanceFromCenter));
}

float3 Mark(float2 p)
{
    float x = abs(p.x);
    float y = p.y;
    float edge = SoftBand(x * 0.83 + abs(y + 0.022) - 0.46, 0.018, 0.077);
    float horns = SoftBand(y - (0.38 - 1.36 * x), 0.020, 0.066)
        * smoothstep(0.09, 0.20, x) * (1.0 - smoothstep(0.55, 0.69, x));
    float ember = SoftBand(x, 0.030, 0.090) * SoftBand(y, 0.11, 0.24);
    float breath = 0.83 + 0.17 * sin(Time * 5.0);
    return Accent * (edge * 0.72 + horns + ember * 0.45) * breath
        + Highlight * (ember * 0.84 + edge * 0.18) * (0.64 + Progress * 0.36);
}

float4 EffectPixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float borderDistance = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
    float border = smoothstep(0.015, 0.055, borderDistance);
    return float4(saturate(Mark(uv * 2.0 - 1.0) * Strength) * tint.rgb * border, 0.0);
}

technique Technique1
{
    pass AutoloadPass
    {
        PixelShader = compile ps_3_0 EffectPixel();
    }
}
