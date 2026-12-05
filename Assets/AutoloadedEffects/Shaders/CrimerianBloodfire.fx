float Phase;
float Strength;
float WakeLength;

float4 BloodfirePixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = uv * float2(104.0, 36.0) - float2(82.0, 18.0);
    float2 q = floor(p) + 0.5;
    float pulse = 0.5 + 0.5 * sin(Phase);
    float flow = sin(q.x * 0.48 - Phase * 2.0) * sin(q.y * 0.64 + Phase);
    float radius = 7.1 + pulse * pulse * 1.4;
    float bodyDistance = length(q * float2(1.0, 1.12)) + flow * 1.4;
    float body = 1.0 - smoothstep(radius - 1.5, radius + 0.9, bodyDistance);
    float heat = (1.0 - smoothstep(0.6, 8.4, length(q - float2(1.7, -1.2)) + flow))
        * (0.86 + flow * 0.14);
    float3 fire = lerp(float3(0.48, 0.021, 0.088), float3(1.0, 0.32, 0.13), heat);
    fire = lerp(fire, float3(1.0, 0.87, 0.64), heat * heat);

    float halo = 1.0 - smoothstep(3.0, 17.0, length(p));
    float rim = smoothstep(radius - 3.0, radius - 1.0, bodyDistance)
        * (1.0 - smoothstep(radius, radius + 2.5, bodyDistance));
    float glint = (1.0 - smoothstep(0.0, 1.7, abs(p.y)))
        * (1.0 - smoothstep(3.0, 18.0, abs(p.x))) * pulse * pulse;
    float3 glow = float3(0.57, 0.043, 0.094) * halo * halo * (0.68 + pulse * 0.28)
        + float3(0.95, 0.14, 0.091) * rim * (0.12 + 0.26 * pulse)
        + float3(1.0, 0.54, 0.27) * glint * 0.55;

    float behind = max(0.0, -p.x);
    float fade = (1.0 - smoothstep(0.0, max(1.0, WakeLength), behind)) * step(1.0, WakeLength) * step(p.x, 0.0);
    float bend = sin(behind * 0.16 - Phase) * (1.0 + (1.0 - fade) * 2.4);
    float spread = 1.0 + fade * 2.1;
    float strand = 1.0 - smoothstep(0.0, spread, abs(p.y - bend));
    float fringe = 1.0 - smoothstep(0.0, spread * 2.8, abs(p.y - bend * 0.72));
    float flicker = 0.70 + 0.30 * sin(behind * 0.44 + Phase * 2.0);
    float flare = 0.5 + 0.5 * sin(behind * 0.29 - Phase * 2.4);
    float tongueOffset = bend * 0.55 + sin(behind * 0.19 - Phase * 1.7) * lerp(2.0, 6.5, fade);
    float tongue = (1.0 - smoothstep(0.2, 2.9, abs(p.y - tongueOffset)))
        * smoothstep(6.0, 13.0, behind) * flare * flare;
    float3 trail = (lerp(float3(0.95, 0.12, 0.15), float3(1.0, 0.47, 0.19), fade * fade)
                    * strand * flicker * 0.71 +
                    float3(0.60, 0.032, 0.105) * fringe * fringe * 0.45 +
                    float3(1.0, 0.19, 0.067) * tongue * 0.77) * fade * (1.0 - body);

    return float4(saturate(fire * body + glow + trail), body * 0.88) * Strength * tint;
}

technique Technique1
{
    pass AutoloadPass
    {
        PixelShader = compile ps_3_0 BloodfirePixel();
    }
}
