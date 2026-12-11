using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using SkiaSharp;

namespace ArcNull.Graphics;

public enum BackgroundSceneId
{
    PrecinctHarborGate = 0,
    GiantHospitalPier = 1,
    InterrogationZero = 2
}

public sealed class BackgroundRenderer : IDisposable
{
    private readonly Dictionary<BackgroundSceneId, Texture2D> _cachedScenes = new();
    private Texture2D? _rainStreakTex;
    private RenderTarget2D? _sceneTarget;
    private RenderTarget2D? _barrierTarget;

    private Effect? _postProcessEffect;
    private Effect? _barrierEffect;

    private readonly RainParticle[] _rainDrops = new RainParticle[90];
    private float _time;

    public bool UsingRenderTargetFallback { get; private set; }
    public bool UsingShaderFallback { get; private set; }
    public bool UsingSceneFallback { get; private set; }

    public float BarrierStrength { get; set; } = 0.85f;
    public float BarrierXNormalized { get; set; } = 0.68f;
    public float BarrierAlert { get; set; }
    public float FlashAmount { get; set; }

    private struct RainParticle
    {
        public float X;
        public float Y;
        public float Speed;
        public float Length;
        public float Alpha;
    }

    public void Load(GraphicsDevice gd, ContentManager content)
    {
        try
        {
            _sceneTarget = new RenderTarget2D(gd, Core.ViewportScaler.VirtualWidth, Core.ViewportScaler.VirtualHeight);
            _barrierTarget = new RenderTarget2D(gd, Core.ViewportScaler.VirtualWidth, Core.ViewportScaler.VirtualHeight);
        }
        catch (Exception ex)
        {
            // TEMP FALLBACK: Direct backbuffer rendering without offscreen RenderTarget2D if GL FBO creation fails.
            Core.CrashDiagnostics.RecordSubsystemError("RenderTarget2D", ex);
            _sceneTarget?.Dispose();
            _barrierTarget?.Dispose();
            _sceneTarget = null;
            _barrierTarget = null;
            UsingRenderTargetFallback = true;
        }

        try
        {
            _postProcessEffect = content.Load<Effect>("Shaders/ScenePostProcess");
        }
        catch (Exception ex)
        {
            // TEMP FALLBACK: Skip ScenePostProcess shader if device GLES rejects compiled effect.
            Core.CrashDiagnostics.RecordSubsystemError("Shader:ScenePostProcess", ex);
            _postProcessEffect = null;
            UsingShaderFallback = true;
        }

        try
        {
            _barrierEffect = content.Load<Effect>("Shaders/BarrierShimmer");
        }
        catch (Exception ex)
        {
            // TEMP FALLBACK: Skip BarrierShimmer shader if device GLES rejects compiled effect.
            Core.CrashDiagnostics.RecordSubsystemError("Shader:BarrierShimmer", ex);
            _barrierEffect = null;
            UsingShaderFallback = true;
        }

        LoadSceneSafe(gd, BackgroundSceneId.PrecinctHarborGate, RenderHarborGateScene, new Color(12, 22, 42), new Color(6, 12, 24));
        LoadSceneSafe(gd, BackgroundSceneId.GiantHospitalPier, RenderGiantHospitalScene, new Color(18, 34, 52), new Color(8, 16, 28));
        LoadSceneSafe(gd, BackgroundSceneId.InterrogationZero, RenderInterrogationScene, new Color(16, 20, 32), new Color(8, 10, 18));

        try
        {
            _rainStreakTex = BuildRainDropTexture(gd);
        }
        catch (Exception ex)
        {
            // TEMP FALLBACK: 1x1 cyan rain texture if SkiaSharp rain streak texture fails.
            Core.CrashDiagnostics.RecordSubsystemError("RainTexture", ex);
            _rainStreakTex = SkiaTextureFactory.CreateSolidPixel(gd);
        }

        var rng = new Random(90210);
        for (int i = 0; i < _rainDrops.Length; i++)
        {
            _rainDrops[i] = new RainParticle
            {
                X = rng.Next(0, Core.ViewportScaler.VirtualWidth),
                Y = rng.Next(0, Core.ViewportScaler.VirtualHeight),
                Speed = 980f + rng.NextSingle() * 620f,
                Length = 34f + rng.NextSingle() * 38f,
                Alpha = 0.16f + rng.NextSingle() * 0.25f
            };
        }
    }

    private void LoadSceneSafe(GraphicsDevice gd, BackgroundSceneId id, Func<GraphicsDevice, Texture2D> builder, Color topColor, Color bottomColor)
    {
        try
        {
            _cachedScenes[id] = builder(gd);
        }
        catch (Exception ex)
        {
            // TEMP FALLBACK: Pure-C# gradient backdrop if SkiaSharp background painting fails.
            Core.CrashDiagnostics.RecordSubsystemError($"Scene:{id}", ex);
            UsingSceneFallback = true;
            _cachedScenes[id] = BuildFallbackGradientScene(gd, topColor, bottomColor);
        }
    }

    private static Texture2D BuildFallbackGradientScene(GraphicsDevice gd, Color topColor, Color bottomColor)
    {
        const int w = 64;
        const int h = 64;
        Color[] data = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            Color row = Color.Lerp(topColor, bottomColor, y / (float)(h - 1));
            for (int x = 0; x < w; x++)
            {
                data[y * w + x] = row;
            }
        }
        var tex = new Texture2D(gd, w, h, false, SurfaceFormat.Color);
        tex.SetData(data);
        return tex;
    }

    public void Update(float dt)
    {
        _time += dt;
        FlashAmount = MathF.Max(0f, FlashAmount - dt * 2.8f);

        for (int i = 0; i < _rainDrops.Length; i++)
        {
            ref RainParticle drop = ref _rainDrops[i];
            drop.Y += drop.Speed * dt;
            drop.X -= drop.Speed * 0.18f * dt;
            if (drop.Y > Core.ViewportScaler.VirtualHeight + 60f)
            {
                drop.Y = -60f;
                drop.X = (drop.X + Core.ViewportScaler.VirtualWidth + 240f) % Core.ViewportScaler.VirtualWidth;
            }
        }
    }

    public bool HasRenderTarget => _sceneTarget != null;

    public void BeginSceneCapture(GraphicsDevice gd)
    {
        if (_sceneTarget != null)
        {
            gd.SetRenderTarget(_sceneTarget);
        }
        gd.Clear(new Color(8, 12, 22));
    }

    public void DrawBackgroundLayer(SpriteBatch spriteBatch, BackgroundSceneId sceneId, Vector2 cameraShakeOffset)
    {
        if (_cachedScenes.TryGetValue(sceneId, out Texture2D? tex))
        {
            spriteBatch.Draw(
                tex,
                new Rectangle((int)cameraShakeOffset.X, (int)cameraShakeOffset.Y, Core.ViewportScaler.VirtualWidth, Core.ViewportScaler.VirtualHeight),
                Color.White);
        }

        if (_rainStreakTex != null && sceneId != BackgroundSceneId.InterrogationZero)
        {
            for (int i = 0; i < _rainDrops.Length; i++)
            {
                ref readonly RainParticle d = ref _rainDrops[i];
                spriteBatch.Draw(
                    _rainStreakTex,
                    new Rectangle((int)(d.X + cameraShakeOffset.X), (int)(d.Y + cameraShakeOffset.Y), 3, (int)d.Length),
                    null,
                    Color.Cyan * d.Alpha,
                    0.18f,
                    Vector2.Zero,
                    SpriteEffects.None,
                    0f);
            }
        }
    }

    public void ApplyBarrierPassIfActive(GraphicsDevice gd, SpriteBatch spriteBatch)
    {
        if (_sceneTarget == null || _barrierTarget == null || _barrierEffect == null || BarrierStrength <= 0.01f)
            return;

        try
        {
            gd.SetRenderTarget(_barrierTarget);
            gd.Clear(Color.Transparent);

            _barrierEffect.Parameters["Time"]?.SetValue(_time);
            _barrierEffect.Parameters["BarrierStrength"]?.SetValue(BarrierStrength);
            _barrierEffect.Parameters["BarrierX"]?.SetValue(BarrierXNormalized);
            _barrierEffect.Parameters["PulseFreq"]?.SetValue(5.5f);

            spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Opaque, effect: _barrierEffect);
            spriteBatch.Draw(_sceneTarget, Vector2.Zero, Color.White);
            spriteBatch.End();

            (_sceneTarget, _barrierTarget) = (_barrierTarget, _sceneTarget);
        }
        catch (Exception ex)
        {
            Core.CrashDiagnostics.RecordSubsystemError("BarrierPass", ex);
            _barrierEffect = null;
            UsingShaderFallback = true;
        }
    }

    public void CompositeToScreen(GraphicsDevice gd, SpriteBatch spriteBatch, Core.ViewportScaler scaler, bool isOutdoorRain)
    {
        gd.SetRenderTarget(null);
        if (_sceneTarget == null) return;

        gd.Clear(Color.Black);

        if (_postProcessEffect != null)
        {
            try
            {
                _postProcessEffect.Parameters["Time"]?.SetValue(_time);
                _postProcessEffect.Parameters["BloomIntensity"]?.SetValue(0.32f);
                _postProcessEffect.Parameters["RainTint"]?.SetValue(isOutdoorRain ? 1.0f : 0.25f);
                _postProcessEffect.Parameters["FlashAmount"]?.SetValue(FlashAmount);
                _postProcessEffect.Parameters["BarrierAlert"]?.SetValue(BarrierAlert);
                _postProcessEffect.Parameters["Resolution"]?.SetValue(new Vector2(Core.ViewportScaler.VirtualWidth, Core.ViewportScaler.VirtualHeight));

                spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.LinearClamp, null, null, _postProcessEffect);
                spriteBatch.Draw(_sceneTarget, scaler.DestinationRect, Color.White);
                spriteBatch.End();
                return;
            }
            catch (Exception ex)
            {
                Core.CrashDiagnostics.RecordSubsystemError("PostProcessPass", ex);
                _postProcessEffect = null;
                UsingShaderFallback = true;
            }
        }

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.LinearClamp);
        spriteBatch.Draw(_sceneTarget, scaler.DestinationRect, Color.White);
        spriteBatch.End();
    }

    private static Texture2D BuildRainDropTexture(GraphicsDevice gd)
    {
        using var bmp = SkiaTextureFactory.CreatePremulBitmap(4, 32);
        using var canvas = new SKCanvas(bmp);
        using var paint = new SKPaint
        {
            Shader = SKShader.CreateLinearGradient(
                new SKPoint(2, 0),
                new SKPoint(2, 32),
                new[] { SKColors.Transparent, new SKColor(180, 245, 255, 210), SKColors.Transparent },
                null,
                SKShaderTileMode.Clamp),
            IsAntialias = true
        };
        canvas.DrawRect(0, 0, 4, 32, paint);
        canvas.Flush();
        return SkiaTextureFactory.CreateTextureFromBitmap(gd, bmp);
    }

    private static Texture2D RenderHarborGateScene(GraphicsDevice gd)
    {
        const int w = Core.ViewportScaler.VirtualWidth;
        const int h = Core.ViewportScaler.VirtualHeight;

        using var bmp = SkiaTextureFactory.CreatePremulBitmap(w, h);
        using var canvas = new SKCanvas(bmp);

        // Sky gradient
        using (var skyPaint = new SKPaint
        {
            Shader = SKShader.CreateLinearGradient(
                new SKPoint(0, 0),
                new SKPoint(0, 680),
                new[] { new SKColor(9, 14, 28), new SKColor(18, 32, 54), new SKColor(28, 46, 68) },
                null,
                SKShaderTileMode.Clamp)
        })
        {
            canvas.DrawRect(0, 0, w, h, skyPaint);
        }

        // Distant cel-shaded megablocks & arcane spire silhouettes
        var bldgDark = new SKColor(13, 21, 36);
        var bldgMid = new SKColor(20, 31, 52);
        SkiaTextureFactory.DrawCelPoly(canvas, new[] { new SKPoint(0, 680), new SKPoint(0, 180), new SKPoint(240, 140), new SKPoint(290, 680) }, bldgMid, bldgDark, 3f);
        SkiaTextureFactory.DrawCelPoly(canvas, new[] { new SKPoint(260, 680), new SKPoint(280, 90), new SKPoint(520, 60), new SKPoint(560, 680) }, bldgDark, new SKColor(8, 13, 24), 3f);
        SkiaTextureFactory.DrawCelPoly(canvas, new[] { new SKPoint(720, 680), new SKPoint(740, 160), new SKPoint(1040, 120), new SKPoint(1080, 680) }, bldgMid, bldgDark, 3f);
        SkiaTextureFactory.DrawCelPoly(canvas, new[] { new SKPoint(1380, 680), new SKPoint(1410, 70), new SKPoint(1920, 110), new SKPoint(1920, 680) }, bldgDark, new SKColor(8, 13, 24), 3f);

        // Integrated architectural skyline windows (subtle background depth)
        using var winCyan = SkiaTextureFactory.CreateFillPaint(new SKColor(0, 195, 230, 62));
        using var winAmber = SkiaTextureFactory.CreateFillPaint(new SKColor(255, 165, 68, 56));
        for (int wy = 140; wy < 560; wy += 48)
        {
            for (int wx = 310; wx < 500; wx += 44)
            {
                if (((wx + wy) / 7) % 3 != 0)
                    canvas.DrawRect(wx, wy, 20, 12, winCyan);
            }
            for (int wx = 1450; wx < 1850; wx += 52)
            {
                if (((wx * 3 + wy) / 11) % 3 != 0)
                    canvas.DrawRect(wx, wy, 22, 12, winAmber);
            }
        }

        // Mounted architectural precinct signage (integrated onto tower facades, not empty floating pills)
        using var signType = SKTypeface.FromFamilyName("sans-serif", SKFontStyleWeight.Bold, SKFontStyleWidth.Condensed, SKFontStyleSlant.Upright);
        using var signFont = new SKFont(signType ?? SKTypeface.Default, 22f);
        using var signCyanText = SkiaTextureFactory.CreateFillPaint(new SKColor(120, 240, 255, 190));
        using var signAmberText = SkiaTextureFactory.CreateFillPaint(new SKColor(255, 196, 110, 185));

        // Left tower vertical bracket sign
        using var strutPaint = SkiaTextureFactory.CreateInkPaint(3f, new SKColor(28, 42, 66));
        canvas.DrawLine(250, 232, 278, 232, strutPaint);
        canvas.DrawLine(250, 268, 278, 268, strutPaint);
        SkiaTextureFactory.DrawCelRoundedRect(canvas, new SKRect(104, 218, 254, 274), 4, 4, new SKColor(10, 26, 44, 215), new SKColor(0, 190, 225, 175), 2.5f);
        canvas.DrawText("WARD 04", 122, 254, SKTextAlign.Left, signFont, signCyanText);

        // Right tower mounted dock sign
        canvas.DrawLine(1760, 185, 1805, 185, strutPaint);
        canvas.DrawLine(1760, 225, 1805, 225, strutPaint);
        SkiaTextureFactory.DrawCelRoundedRect(canvas, new SKRect(1600, 172, 1764, 228), 4, 4, new SKColor(38, 18, 16, 215), new SKColor(235, 148, 52, 175), 2.5f);
        canvas.DrawText("PIER 09", 1624, 208, SKTextAlign.Left, signFont, signAmberText);

        // Wet harbor street asphalt
        using (var groundPaint = new SKPaint
        {
            Shader = SKShader.CreateLinearGradient(
                new SKPoint(0, 670),
                new SKPoint(0, h),
                new[] { new SKColor(18, 26, 40), new SKColor(10, 14, 24) },
                null,
                SKShaderTileMode.Clamp)
        })
        {
            canvas.DrawRect(0, 670, w, h - 670, groundPaint);
        }

        // Neon puddle reflections on asphalt
        using var cyanRef = SkiaTextureFactory.CreateFillPaint(new SKColor(0, 220, 255, 42));
        using var amberRef = SkiaTextureFactory.CreateFillPaint(new SKColor(255, 160, 56, 38));
        canvas.DrawOval(420, 790, 230, 34, cyanRef);
        canvas.DrawOval(1320, 820, 280, 42, amberRef);

        // Precinct 9 Anti-Magic Ward Pylon on right-center (at X ~ 0.68 * 1920 = 1305)
        SkiaTextureFactory.DrawCelPoly(canvas, new[]
        {
            new SKPoint(1268, 725),
            new SKPoint(1284, 255),
            new SKPoint(1326, 255),
            new SKPoint(1342, 725)
        }, new SKColor(46, 58, 78), new SKColor(24, 32, 48), 4f);

        using var wardCore = SkiaTextureFactory.CreateFillPaint(new SKColor(0, 235, 255));
        canvas.DrawRect(1298, 275, 14, 410, wardCore);

        canvas.Flush();
        return SkiaTextureFactory.CreateTextureFromBitmap(gd, bmp);
    }

    private static Texture2D RenderGiantHospitalScene(GraphicsDevice gd)
    {
        const int w = Core.ViewportScaler.VirtualWidth;
        const int h = Core.ViewportScaler.VirtualHeight;

        using var bmp = SkiaTextureFactory.CreatePremulBitmap(w, h);
        using var canvas = new SKCanvas(bmp);

        using (var sky = new SKPaint
        {
            Shader = SKShader.CreateLinearGradient(
                new SKPoint(0, 0),
                new SKPoint(0, 720),
                new[] { new SKColor(14, 22, 36), new SKColor(28, 48, 66), new SKColor(44, 68, 86) },
                null,
                SKShaderTileMode.Clamp)
        })
        {
            canvas.DrawRect(0, 0, w, h, sky);
        }

        // Oversized Giant Hospital facade with massive double-height doors
        SkiaTextureFactory.DrawCelPoly(canvas, new[]
        {
            new SKPoint(180, 710),
            new SKPoint(220, 110),
            new SKPoint(1700, 110),
            new SKPoint(1740, 710)
        }, new SKColor(26, 38, 54), new SKColor(15, 22, 34), 4f);

        // Tall medical cross rune emblem
        using var medGreen = SkiaTextureFactory.CreateFillPaint(new SKColor(76, 238, 178));
        canvas.DrawRect(932, 165, 56, 150, medGreen);
        canvas.DrawRect(885, 212, 150, 56, medGreen);

        // Wet pier decking
        using var pier = SkiaTextureFactory.CreateFillPaint(new SKColor(16, 22, 34));
        canvas.DrawRect(0, 705, w, h - 705, pier);

        canvas.Flush();
        return SkiaTextureFactory.CreateTextureFromBitmap(gd, bmp);
    }

    private static Texture2D RenderInterrogationScene(GraphicsDevice gd)
    {
        const int w = Core.ViewportScaler.VirtualWidth;
        const int h = Core.ViewportScaler.VirtualHeight;

        using var bmp = SkiaTextureFactory.CreatePremulBitmap(w, h);
        using var canvas = new SKCanvas(bmp);

        canvas.Clear(new SKColor(12, 16, 26));

        // Spotlight cone over steel interrogation table
        using var cone = SkiaTextureFactory.CreateFillPaint(new SKColor(210, 240, 255, 28));
        using var path = new SKPath();
        path.AddPoly(new[]
        {
            new SKPoint(860, 0),
            new SKPoint(1060, 0),
            new SKPoint(1520, 880),
            new SKPoint(400, 880)
        });
        canvas.DrawPath(path, cone);

        // Two-way mirror frame
        SkiaTextureFactory.DrawCelRoundedRect(canvas, new SKRect(260, 140, 1660, 620), 6, 6, new SKColor(18, 28, 42), new SKColor(48, 66, 92), 4f);

        // Steel table foreground
        SkiaTextureFactory.DrawCelPoly(canvas, new[]
        {
            new SKPoint(220, 1080),
            new SKPoint(420, 720),
            new SKPoint(1500, 720),
            new SKPoint(1700, 1080)
        }, new SKColor(34, 44, 58), new SKColor(20, 26, 36), 4f);

        canvas.Flush();
        return SkiaTextureFactory.CreateTextureFromBitmap(gd, bmp);
    }

    public void Dispose()
    {
        foreach (Texture2D tex in _cachedScenes.Values)
        {
            tex.Dispose();
        }
        _cachedScenes.Clear();
        _rainStreakTex?.Dispose();
        _sceneTarget?.Dispose();
        _barrierTarget?.Dispose();
    }
}
