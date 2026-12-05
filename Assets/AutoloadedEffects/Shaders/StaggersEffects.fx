float Style;
float Progress;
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
    float2 p = uv * 2.0 - 1.0;
    float3 effect;
    if (Style < 0.5)
        effect = Dash(uv);
    else if (Style < 1.5)
        effect = Slam(p);
    else if (Style < 2.5)
        effect = Pierce(p);
    else
        effect = Mark(p);
    float borderDistance = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
    float border = smoothstep(0.015, 0.055, borderDistance);
    return float4(saturate(effect * Strength) * tint.rgb * border, 0.0);
}

technique Technique1
{
    pass AutoloadPass
    {
        PixelShader = compile ps_3_0 EffectPixel();
    }
}
