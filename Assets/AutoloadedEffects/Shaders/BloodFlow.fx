float globalTime;
float flowPhase;
float edgeRoughness;
float coreHeat;
matrix uWorldViewProjection;

struct VSInput
{
    float4 Position : POSITION0;
    float4 Color : COLOR0;
    float3 TextureCoordinates : TEXCOORD0;
};
struct VSOutput
{
    float4 Position : SV_POSITION;
    float4 Color : COLOR0;
    float2 UV : TEXCOORD0;
};
VSOutput BloodVertex(VSInput input)
{
    VSOutput output = (VSOutput)0;
    output.Position = mul(input.Position, uWorldViewProjection);
    output.Position.z = 0;
    output.Color = input.Color;
    output.UV = input.TextureCoordinates.xy;
    output.UV.y = (output.UV.y - 0.5) / max(input.TextureCoordinates.z, 0.001) + 0.5;
    return output;
}
float Hash(float2 p)
{
    return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
}
float Noise(float2 p)
{
    float2 cell = floor(p);
    float2 t = frac(p);
    t = t * t * (3.0 - 2.0 * t);
    return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), t.x),
                lerp(Hash(cell + float2(0, 1)), Hash(cell + 1.0), t.x), t.y);
}
float4 BloodPixel(VSOutput input) : COLOR0
{
    float2 uv = input.UV;
    float time = globalTime * 3.4 + flowPhase;
    float large = Noise(float2(uv.x * 17.0 - time, uv.y * 4.0 + flowPhase));
    float fine = Noise(float2(uv.x * 59.0 + time * 1.8, uv.y * 13.0));
    float warp = sin(uv.x * 24.0 - time * 2.0) * 0.085 +
                 (large - 0.5) * 0.24;
    float across = abs((uv.y - 0.5 + warp) * 2.0);
    float ragged = (large * 0.65 + fine * 0.35 - 0.45) * edgeRoughness;
    float edge = 1.0 - across - ragged;
    float coverage = smoothstep(0.0, 0.22, edge);
    float core = pow(saturate(1.0 - across), 3.0);
    float veins = 0.5 + 0.5 * sin(uv.x * 43.0 - time * 3.0 +
                                uv.y * 19.0 + large * 7.0);
    float wet = 0.44 + large * 0.47 + veins * veins * 0.28 + core * 0.4;
    float3 blood = input.Color.rgb * wet;
    blood += float3(1.0, 0.2, 0.16) * core * coreHeat * (0.5 + fine * 0.5) *
             input.Color.a;
    float alpha = input.Color.a * coverage;
    return float4(blood * coverage, alpha);
}
technique BloodTechnique
{
    pass AutoloadPass
    {
        VertexShader = compile vs_3_0 BloodVertex();
        PixelShader = compile ps_3_0 BloodPixel();
    }
}
