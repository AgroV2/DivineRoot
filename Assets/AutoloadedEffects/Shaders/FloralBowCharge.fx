float Charge;
float Time;

float Spark(float2 p, float2 direction)
{
    float along = dot(p, direction);
    float across = abs(dot(p, float2(-direction.y, direction.x)));
    float taper = saturate(1.0 - along);
    return (1.0 - smoothstep(0.0, 0.11 * taper + 0.015, across))
        * smoothstep(0.05, 0.34, along) * (1.0 - smoothstep(0.34, 0.78, along));
}

float4 ChargePixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float charge = saturate(Charge);
    float buildup = smoothstep(0.12, 1.0, charge);
    float full = smoothstep(0.80, 1.0, charge);
    float breath = lerp(1.0, 0.95 + 0.05 * sin(Time * 5.0), full);

    float2 p = uv * 2.0 - 1.0;
    float2 q = floor(p * 13.0 + 0.5) / 13.0;
    float radius = lerp(0.56, 1.0, buildup);
    p /= radius;
    q /= radius;

    float halo = 1.0 - smoothstep(0.02, 0.86, length(p));
    halo *= halo;
    float core = 1.0 - smoothstep(0.035, 0.19, length(q));
    float rays = max(Spark(q, float2(-1.0, 0.0)),
                     Spark(q, float2(0.49, -0.872)));
    rays = max(rays, Spark(q, float2(0.63, 0.777)) * 0.72);
    rays = max(rays, Spark(q, float2(-0.71, -0.704)) * 0.48);

    float3 rose = float3(0.85, 0.14, 0.46) * halo * 0.52;
    float3 pink = float3(1.0, 0.34, 0.62) * rays * full * 0.57;
    float3 center = float3(1.0, 0.72, 0.86) * core * 0.83;
    return float4((rose + pink + center) * buildup * breath * tint.rgb, 0.0);
}

technique Technique1
{
    pass AutoloadPass
    {
        PixelShader = compile ps_3_0 ChargePixel();
    }
}
