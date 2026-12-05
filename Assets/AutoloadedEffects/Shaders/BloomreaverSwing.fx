float Time;
float Strength;
float Sweep;
float Direction;

float4 BloomArc(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 radial = uv * 2.0 - 1.0;
    float radius = length(radial);
    float angle = atan2(radial.y, radial.x) * -Direction;
    float travel = saturate(angle / max(Sweep, 0.01));
    float envelope = smoothstep(-0.15, 0.12, angle) * (1.0 - smoothstep(Sweep * 0.44, Sweep, angle));
    float edge = 0.82 - 0.15 * travel + 0.013 * sin(angle * 16.0 - Time * 24.0);
    float rim = 1.0 - smoothstep(0.009, 0.037, abs(radius - edge));
    float body = 1.0 - smoothstep(0.039, 0.15, abs(radius - edge + 0.055));
    float vein = 1.0 - smoothstep(0.009, 0.03, abs(radius - edge + 0.125 + 0.035 * sin(angle * 14.0)));
    float glints = pow(saturate(sin(angle * 26.0 + radius * 43.0 - Time * 18.0)), 5.0);
    float3 magenta = float3(0.76, 0.11, 0.42);
    float3 peach = float3(1.0, 0.79, 0.66);
    float3 leaf = float3(0.53, 0.72, 0.16);
    float3 light = magenta * body * 0.48 + peach * rim * (0.55 + 0.45 * glints) + leaf * vein * 0.46;
    return float4(saturate(light * envelope * Strength * tint.rgb), 0.0);
}

technique Technique1
{
    pass AutoloadPass
    {
        PixelShader = compile ps_3_0 BloomArc();
    }
}
