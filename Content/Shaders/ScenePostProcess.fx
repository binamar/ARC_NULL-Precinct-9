#if OPENGL
    #define VS_SHADERMODEL vs_3_0
    #define PS_SHADERMODEL ps_3_0
#else
    #define VS_SHADERMODEL vs_4_0
    #define PS_SHADERMODEL ps_4_0
#endif

sampler TextureSampler : register(s0);

float Time;
float BloomIntensity;
float RainTint;
float FlashAmount;
float BarrierAlert;
float2 Resolution;

struct VertexShaderOutput
{
    float4 Color : COLOR0;
    float2 TexCoord : TEXCOORD0;
};

float4 MainPS(VertexShaderOutput input) : COLOR0
{
    float2 uv = input.TexCoord;
    float4 baseCol = tex2D(TextureSampler, uv) * input.Color;

    // 4-tap subtle cel-bloom around neon cyan/amber highlights
    float2 texel = float2(2.0 / max(Resolution.x, 1.0), 2.0 / max(Resolution.y, 1.0));
    float4 blur = 0.25 * (
        tex2D(TextureSampler, uv + float2(texel.x, 0.0)) +
        tex2D(TextureSampler, uv - float2(texel.x, 0.0)) +
        tex2D(TextureSampler, uv + float2(0.0, texel.y)) +
        tex2D(TextureSampler, uv - float2(0.0, texel.y))
    );

    float lum = dot(blur.rgb, float3(0.299, 0.587, 0.114));
    float bloomMask = smoothstep(0.55, 0.95, lum);
    float3 col = baseCol.rgb + blur.rgb * bloomMask * BloomIntensity;

    // Unified noir slate/cyan atmospheric color grade
    float3 noirTint = float3(0.92, 0.98, 1.06);
    col = lerp(col, col * noirTint, RainTint * 0.45);

    // Subtle scanline grit & anti-magic perimeter tint
    float scan = sin(uv.y * 540.0 + Time * 2.5) * 0.012;
    col += scan;

    // Soft noir vignette framing the 16:9 cinema viewport
    float2 centered = uv - 0.5;
    float distSq = dot(centered, centered);
    float vignette = saturate(1.0 - distSq * 0.62);
    col *= lerp(0.68, 1.0, vignette);

    // Optional barrier alert rim pulse
    float edgeGlow = smoothstep(0.20, 0.52, length(centered)) * BarrierAlert;
    col += float3(0.0, 0.65, 0.95) * edgeGlow * (0.45 + 0.35 * sin(Time * 6.0));

    // Impact / taser / gunshot flash
    col = lerp(col, float3(0.88, 0.96, 1.0), saturate(FlashAmount));

    return float4(saturate(col), baseCol.a);
}

technique ScenePostProcess
{
    pass P0
    {
        PixelShader = compile PS_SHADERMODEL MainPS();
    }
}
