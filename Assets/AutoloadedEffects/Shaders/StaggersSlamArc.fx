float Progress;
float Time;
float Strength;
float3 Accent;
float3 Highlight;

float SoftBand(float distanceFromCenter, float width, float softness)
{
    return 1.0 - smoothstep(width, width + softness, abs(distanceFromCenter));
}

float3 Slam(float2 p)
{
    float angle = atan2(p.y, p.x);
    float span = max(0.06, Progress);
    float sweep = smoothstep(-span, -span * 0.65, angle) * (1.0 - smoothstep(span * 0.86, span, angle));
    float travel = saturate((angle + span) / (span * 2.0));
    float radius = length(p);
    float edge = 0.82 + 0.011 * sin(angle * 14.0 - Time * 22.0);
    float flow = 0.65 + 0.35 * sin(angle * 23.0 + radius * 29.0 - Time * 20.0);
    float fill = SoftBand(radius - edge + 0.07, 0.055 + travel * 0.034, 0.067);
    float rim = SoftBand(radius - edge, 0.009, 0.022);
    float filigree = SoftBand(radius - edge + 0.14 + 0.026 * sin(angle * 15.0 + Time * 15.0), 0.014, 0.022);
    return (Accent * (0.77 * fill * flow + 0.40 * filigree) + Highlight * (0.95 * rim + 0.19 * fill))
        * sweep * (0.28 + travel * 0.72);
}

float4 EffectPixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float borderDistance = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
    float border = smoothstep(0.015, 0.055, borderDistance);
    return float4(saturate(Slam(uv * 2.0 - 1.0) * Strength) * tint.rgb * border, 0.0);
}

technique Technique1
{
    pass AutoloadPass
    {
        PixelShader = compile ps_3_0 EffectPixel();
    }
}
