#if OPENGL
    #define VS_SHADERMODEL vs_3_0
    #define PS_SHADERMODEL ps_3_0
#else
    #define VS_SHADERMODEL vs_4_0
    #define PS_SHADERMODEL ps_4_0
#endif

sampler TextureSampler : register(s0);

float Time;
float BarrierStrength;
float BarrierX;
float PulseFreq;

struct VertexShaderOutput
{
    float4 Color : COLOR0;
    float2 TexCoord : TEXCOORD0;
};

float4 MainPS(VertexShaderOutput input) : COLOR0
{
    float2 uv = input.TexCoord;
    float4 src = tex2D(TextureSampler, uv);

    // Vertical anti-magic ward line centered around BarrierX (normalized 0..1)
    float dist = abs(uv.x - BarrierX);
    float fieldMask = smoothstep(0.18, 0.0, dist) * BarrierStrength;

    // Animated diamond/hex interference lattice
    float2 gridUv = float2(uv.x * 48.0, uv.y * 27.0);
    float waveA = sin(gridUv.x * 2.2 + gridUv.y * 2.2 - Time * PulseFreq);
    float waveB = sin(gridUv.x * 2.2 - gridUv.y * 2.2 + Time * (PulseFreq * 0.8));
    float lattice = smoothstep(0.72, 0.98, abs(waveA * waveB));

    // Core beam line right on the pylon threshold
    float coreBeam = smoothstep(0.012, 0.001, dist) * BarrierStrength;

    // Chromatic shimmer across the barrier plane
    float shimmerOffset = sin(uv.y * 65.0 - Time * 9.0) * 0.0025 * fieldMask;
    float rSample = tex2D(TextureSampler, float2(uv.x + shimmerOffset, uv.y)).r;
    float bSample = tex2D(TextureSampler, float2(uv.x - shimmerOffset, uv.y)).b;

    float3 refracted = float3(rSample, src.g, bSample);
    float3 barrierCol = float3(0.08, 0.88, 1.0);
    float3 hotCore = float3(0.85, 0.98, 1.0);

    float3 outCol = lerp(src.rgb, refracted, fieldMask * 0.65);
    outCol += barrierCol * lattice * fieldMask * 0.42;
    outCol += hotCore * coreBeam * 0.55;

    return float4(saturate(outCol), src.a);
}

technique BarrierShimmer
{
    pass P0
    {
        PixelShader = compile PS_SHADERMODEL MainPS();
    }
}
