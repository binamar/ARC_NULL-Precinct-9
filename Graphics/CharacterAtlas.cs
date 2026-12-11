using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SkiaSharp;

namespace ArcNull.Graphics;

public sealed class CharacterAtlas : IDisposable
{
    public const int Columns = 3;
    public const int Rows = 2;
    public const int CellWidth = 512;
    public const int CellHeight = 680;

    public CharacterId Id { get; }
    public string DisplayName { get; }
    public Color ThemeColor { get; }
    public Texture2D AtlasTexture { get; }

    public CharacterAtlas(CharacterId id, string displayName, Color themeColor, Texture2D atlasTexture)
    {
        Id = id;
        DisplayName = displayName;
        ThemeColor = themeColor;
        AtlasTexture = atlasTexture;
    }

    public Rectangle GetSourceRect(CharacterPose pose)
    {
        int index = (int)pose;
        int col = index % Columns;
        int row = index / Columns;
        return new Rectangle(col * CellWidth, row * CellHeight, CellWidth, CellHeight);
    }

    public void Dispose()
    {
        AtlasTexture.Dispose();
    }
}

public sealed class CharacterMotionState
{
    public CharacterId? Character { get; set; }
    public CharacterPose Pose { get; set; } = CharacterPose.Idle;
    public bool Visible { get; set; }
    public bool IsSpeaking { get; set; }
    public float Alpha { get; set; }
    public float TargetAlpha { get; set; }
    public float BreathPhase { get; set; }
    public float OffsetX { get; set; }
    public float OffsetY { get; set; }
    public float TargetOffsetX { get; set; }
    public float ScaleBoost { get; set; } = 1f;
    public float TargetScaleBoost { get; set; } = 1f;
    public float ShakeTimer { get; set; }
    public float ShakeIntensity { get; set; }
    public float RecoilOffset { get; set; }

    public void TriggerCue(MotionCue cue, StageSlot slot)
    {
        switch (cue)
        {
            case MotionCue.LeanIn:
                TargetScaleBoost = 1.07f;
                TargetOffsetX = slot == StageSlot.Left ? 28f : (slot == StageSlot.Right ? -28f : 0f);
                break;
            case MotionCue.Recoil:
                RecoilOffset = slot == StageSlot.Left ? -34f : 34f;
                ShakeTimer = 0.28f;
                ShakeIntensity = 9f;
                TargetScaleBoost = 0.98f;
                break;
            case MotionCue.Shock:
                ShakeTimer = 0.36f;
                ShakeIntensity = 13f;
                RecoilOffset = -12f;
                TargetScaleBoost = 1.03f;
                break;
            case MotionCue.EnterSlide:
                OffsetX = slot == StageSlot.Left ? -180f : 180f;
                TargetOffsetX = 0f;
                TargetScaleBoost = 1.0f;
                break;
            default:
                TargetScaleBoost = 1.0f;
                TargetOffsetX = 0f;
                break;
        }
    }

    public void Update(float dt, float speedMult = 1f)
    {
        BreathPhase += dt * 2.1f * speedMult;
        Alpha = MathHelper.Lerp(Alpha, TargetAlpha, MathF.Min(1f, dt * 10f));
        OffsetX = MathHelper.Lerp(OffsetX, TargetOffsetX, MathF.Min(1f, dt * 9f));
        ScaleBoost = MathHelper.Lerp(ScaleBoost, TargetScaleBoost, MathF.Min(1f, dt * 8f));
        RecoilOffset = MathHelper.Lerp(RecoilOffset, 0f, MathF.Min(1f, dt * 11f));

        if (ShakeTimer > 0f)
        {
            ShakeTimer = MathF.Max(0f, ShakeTimer - dt);
        }
    }
}

public sealed class CharacterAtlasManager : IDisposable
{
    private readonly Dictionary<CharacterId, CharacterAtlas> _atlases = new();
    public bool UsingFallbackSprites { get; private set; }

    public void LoadPrologueCast(GraphicsDevice graphicsDevice)
    {
        UsingFallbackSprites = false;
        LoadOne(graphicsDevice, CharacterId.KaelVance, "Kael Vance", new Color(0, 224, 255));
        LoadOne(graphicsDevice, CharacterId.Bit, "Bit // Holo-Link", new Color(80, 255, 196));
        LoadOne(graphicsDevice, CharacterId.OfficerLyra, "Officer Lyra", new Color(255, 178, 56));
        LoadOne(graphicsDevice, CharacterId.Bram, "Bram (Dock 4)", new Color(235, 118, 86));
        LoadOne(graphicsDevice, CharacterId.Fenris, "Fenris", new Color(172, 128, 255));
        LoadOne(graphicsDevice, CharacterId.Ignis, "Ignis", new Color(255, 92, 68));
        LoadOne(graphicsDevice, CharacterId.Vex, "Vex", new Color(214, 188, 112));
    }

    private void LoadOne(GraphicsDevice gd, CharacterId id, string name, Color themeColor)
    {
        try
        {
            _atlases[id] = BuildAtlas(gd, id, name, themeColor);
        }
        catch (Exception ex)
        {
            Core.CrashDiagnostics.RecordSubsystemError($"CharacterAtlas:{id}", ex);
            UsingFallbackSprites = true;
            _atlases[id] = BuildFallbackAtlas(gd, id, name, themeColor);
        }
    }

    public CharacterAtlas Get(CharacterId id)
    {
        if (_atlases.TryGetValue(id, out CharacterAtlas? atlas))
            return atlas;
        return _atlases.Values.First();
    }

    // TEMP FALLBACK: Pure-C# geometric cel-card spritesheet used only if SkiaSharp pose generation fails.
    // Replaces SkiaSharp character pose drawing so stage slots still render colored silhouettes per pose.
    private static CharacterAtlas BuildFallbackAtlas(GraphicsDevice gd, CharacterId id, string name, Color themeColor)
    {
        int width = CharacterAtlas.Columns * CharacterAtlas.CellWidth;
        int height = CharacterAtlas.Rows * CharacterAtlas.CellHeight;
        Color[] pixels = new Color[width * height];

        for (int p = 0; p < 6; p++)
        {
            int col = p % CharacterAtlas.Columns;
            int row = p / CharacterAtlas.Columns;
            int baseX = col * CharacterAtlas.CellWidth;
            int baseY = row * CharacterAtlas.CellHeight;

            Color bodyFill = Color.Lerp(new Color(22, 30, 48), themeColor, 0.25f + p * 0.06f);
            for (int y = 90; y < CharacterAtlas.CellHeight - 20; y++)
            {
                for (int x = 130; x < CharacterAtlas.CellWidth - 130; x++)
                {
                    bool isBorder = x < 136 || x >= CharacterAtlas.CellWidth - 136 || y < 96 || y >= CharacterAtlas.CellHeight - 26;
                    bool isHead = y >= 110 && y <= 230 && x >= 190 && x <= 322;
                    Color c = isBorder ? themeColor : (isHead ? Color.Lerp(bodyFill, Color.White, 0.22f) : bodyFill);
                    pixels[(baseY + y) * width + (baseX + x)] = c;
                }
            }
        }

        var tex = new Texture2D(gd, width, height, false, SurfaceFormat.Color);
        tex.SetData(pixels);
        return new CharacterAtlas(id, name, themeColor, tex);
    }

    private static CharacterAtlas BuildAtlas(GraphicsDevice gd, CharacterId id, string name, Color themeColor)
    {
        int width = CharacterAtlas.Columns * CharacterAtlas.CellWidth;
        int height = CharacterAtlas.Rows * CharacterAtlas.CellHeight;

        using var bitmap = SkiaTextureFactory.CreatePremulBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);

        for (int p = 0; p < 6; p++)
        {
            var pose = (CharacterPose)p;
            int col = p % CharacterAtlas.Columns;
            int row = p / CharacterAtlas.Columns;

            canvas.Save();
            canvas.Translate(col * CharacterAtlas.CellWidth, row * CharacterAtlas.CellHeight);
            canvas.ClipRect(new SKRect(0, 0, CharacterAtlas.CellWidth, CharacterAtlas.CellHeight));

            DrawCelCharacterPose(canvas, id, pose);

            canvas.Restore();
        }

        canvas.Flush();
        Texture2D tex = SkiaTextureFactory.CreateTextureFromBitmap(gd, bitmap);
        return new CharacterAtlas(id, name, themeColor, tex);
    }

    private static void DrawCelCharacterPose(SKCanvas canvas, CharacterId id, CharacterPose pose)
    {
        // Unified cel-shaded character silhouette & dynamic pose rigging
        // Each pose alters torso tilt, shoulder rotation, arm/hand gesture, expression, and signature gear.
        float cx = CharacterAtlas.CellWidth * 0.5f;
        float baseY = CharacterAtlas.CellHeight - 10f;

        float leanX = pose switch
        {
            CharacterPose.Serious => 8f,
            CharacterPose.Smirk => -6f,
            CharacterPose.Surprised => -12f,
            CharacterPose.Thinking => -5f,
            CharacterPose.Action => 18f,
            _ => 0f
        };

        float headTilt = pose switch
        {
            CharacterPose.Smirk => -5f,
            CharacterPose.Thinking => 7f,
            CharacterPose.Surprised => -3f,
            CharacterPose.Action => -4f,
            _ => 0f
        };

        bool isBram = id == CharacterId.Bram;
        bool isBit = id == CharacterId.Bit;
        bool isLyra = id == CharacterId.OfficerLyra;
        bool isKael = id == CharacterId.KaelVance;

        float shoulderW = isBram ? 132f : (isLyra ? 82f : 96f);
        float torsoH = isBram ? 305f : 285f;
        float headR = isBram ? 66f : 56f;
        float headY = baseY - torsoH - headR - 14f + (pose == CharacterPose.Surprised ? -10f : 0f);

        // Palette per archetype
        (SKColor coat, SKColor coatShadow, SKColor accent, SKColor skin, SKColor skinShadow, SKColor hair) = id switch
        {
            CharacterId.KaelVance => (
                new SKColor(28, 38, 56), new SKColor(15, 21, 34),
                new SKColor(0, 224, 255),
                new SKColor(214, 184, 162), new SKColor(168, 134, 114),
                new SKColor(34, 42, 58)),
            CharacterId.Bit => (
                new SKColor(20, 74, 88, 225), new SKColor(12, 42, 56, 225),
                new SKColor(90, 255, 206),
                new SKColor(155, 246, 238, 235), new SKColor(82, 198, 198, 235),
                new SKColor(28, 226, 200)),
            CharacterId.OfficerLyra => (
                new SKColor(32, 44, 72), new SKColor(18, 26, 46),
                new SKColor(255, 178, 56),
                new SKColor(232, 214, 198), new SKColor(186, 164, 148),
                new SKColor(218, 232, 246)),
            CharacterId.Bram => (
                new SKColor(72, 52, 44), new SKColor(46, 32, 26),
                new SKColor(255, 126, 72),
                new SKColor(196, 152, 128), new SKColor(148, 108, 88),
                new SKColor(68, 52, 44)),
            CharacterId.Fenris => (
                new SKColor(44, 34, 64), new SKColor(26, 19, 40),
                new SKColor(172, 128, 255),
                new SKColor(140, 132, 146), new SKColor(96, 88, 104),
                new SKColor(78, 72, 92)),
            CharacterId.Ignis => (
                new SKColor(58, 24, 28), new SKColor(34, 14, 18),
                new SKColor(255, 92, 68),
                new SKColor(206, 142, 122), new SKColor(154, 96, 80),
                new SKColor(42, 20, 24)),
            _ => (
                new SKColor(42, 36, 48), new SKColor(24, 20, 30),
                new SKColor(214, 188, 112),
                new SKColor(216, 198, 194), new SKColor(166, 148, 144),
                new SKColor(28, 26, 36))
        };

        // Optional holographic aura for Bit
        if (isBit)
        {
            using var holoGlow = SkiaTextureFactory.CreateFillPaint(new SKColor(0, 240, 210, 32));
            canvas.DrawOval(cx, baseY - 290f, 165f, 290f, holoGlow);
        }

        // Dragon wings behind Ignis or fallen wings behind Vex
        if (id == CharacterId.Ignis || id == CharacterId.Vex)
        {
            SKColor wingCol = id == CharacterId.Ignis ? new SKColor(92, 26, 28) : new SKColor(48, 44, 62);
            SKColor wingShad = new SKColor(22, 14, 22);
            SkiaTextureFactory.DrawCelPoly(canvas, new[]
            {
                new SKPoint(cx - 25f, baseY - torsoH + 40f),
                new SKPoint(cx - 210f, baseY - torsoH - 95f),
                new SKPoint(cx - 170f, baseY - 120f),
                new SKPoint(cx - 45f, baseY - 170f)
            }, wingCol, wingShad, 3.5f);
            SkiaTextureFactory.DrawCelPoly(canvas, new[]
            {
                new SKPoint(cx + 25f, baseY - torsoH + 40f),
                new SKPoint(cx + 210f, baseY - torsoH - 95f),
                new SKPoint(cx + 170f, baseY - 120f),
                new SKPoint(cx + 45f, baseY - 170f)
            }, wingCol, wingShad, 3.5f);
        }

        // Back-arm (for dynamic poses)
        if (pose == CharacterPose.Thinking)
        {
            // Raised arm reaching toward chin/neck
            SkiaTextureFactory.DrawCelPoly(canvas, new[]
            {
                new SKPoint(cx - shoulderW + 8f, baseY - torsoH + 26f),
                new SKPoint(cx - shoulderW - 36f, baseY - 140f),
                new SKPoint(cx - 22f, headY + headR + 18f),
                new SKPoint(cx - 4f, headY + headR + 36f),
                new SKPoint(cx - shoulderW + 6f, baseY - 170f)
            }, isKael ? new SKColor(98, 114, 134) : coat, coatShadow, 3.5f);
        }
        else if (pose == CharacterPose.Action)
        {
            // Extended action arm
            SkiaTextureFactory.DrawCelPoly(canvas, new[]
            {
                new SKPoint(cx + shoulderW - 14f + leanX, baseY - torsoH + 34f),
                new SKPoint(cx + shoulderW + 108f + leanX, baseY - torsoH + 10f),
                new SKPoint(cx + shoulderW + 104f + leanX, baseY - torsoH + 48f),
                new SKPoint(cx + shoulderW - 10f + leanX, baseY - torsoH + 78f)
            }, isKael ? new SKColor(120, 138, 158) : coat, coatShadow, 3.5f);
        }

        // Torso & Trenchcoat / Tactical Armor
        SkiaTextureFactory.DrawCelPoly(canvas, new[]
        {
            new SKPoint(cx - shoulderW + leanX, baseY - torsoH + 18f),
            new SKPoint(cx + shoulderW + leanX, baseY - torsoH + 18f),
            new SKPoint(cx + shoulderW + 24f, baseY + 10f),
            new SKPoint(cx - shoulderW - 24f, baseY + 10f)
        }, coat, coatShadow, 4.2f, 12f, 8f);

        // Inner shirt / armor plate
        SkiaTextureFactory.DrawCelPoly(canvas, new[]
        {
            new SKPoint(cx - 38f + leanX, baseY - torsoH + 20f),
            new SKPoint(cx + 38f + leanX, baseY - torsoH + 20f),
            new SKPoint(cx + 28f, baseY + 10f),
            new SKPoint(cx - 28f, baseY + 10f)
        }, new SKColor(18, 24, 36), new SKColor(10, 14, 22), 3f);

        // Signature Collar / Harness / Shrinking Charm Talismans
        if (isKael)
        {
            // High collar + glowing cybernetic neck conduits
            SkiaTextureFactory.DrawCelPoly(canvas, new[]
            {
                new SKPoint(cx - 64f + leanX, baseY - torsoH - 22f),
                new SKPoint(cx - 34f + leanX, baseY - torsoH + 42f),
                new SKPoint(cx + 34f + leanX, baseY - torsoH + 42f),
                new SKPoint(cx + 64f + leanX, baseY - torsoH - 22f),
                new SKPoint(cx + 42f + leanX, baseY - torsoH + 6f),
                new SKPoint(cx - 42f + leanX, baseY - torsoH + 6f)
            }, new SKColor(38, 52, 74), coatShadow, 3.5f);

            using var cyberLine = SkiaTextureFactory.CreateInkPaint(3f, accent);
            canvas.DrawLine(cx - 18f + leanX, baseY - torsoH + 44f, cx - 18f, baseY - 95f, cyberLine);
            canvas.DrawLine(cx + 18f + leanX, baseY - torsoH + 44f, cx + 18f, baseY - 95f, cyberLine);
        }
        else if (isLyra)
        {
            // Tactical precinct chest badge + amber shoulder harness
            using var strap = SkiaTextureFactory.CreateInkPaint(9f, accent);
            canvas.DrawLine(cx - 56f + leanX, baseY - torsoH + 26f, cx + 48f, baseY - 90f, strap);
            SkiaTextureFactory.DrawCelRoundedRect(canvas, new SKRect(cx + 26f + leanX, baseY - torsoH + 66f, cx + 56f + leanX, baseY - torsoH + 92f), 5f, 5f, accent, new SKColor(12, 16, 28), 2.5f);
        }
        else if (isBram)
        {
            // Giant's Hospital brass shrinking-charm collar/pendant + oversized dock vest rivets
            using var charmGlow = SkiaTextureFactory.CreateFillPaint(new SKColor(255, 136, 68, 70));
            canvas.DrawCircle(cx + leanX, baseY - torsoH + 68f, 28f, charmGlow);
            SkiaTextureFactory.DrawCelPoly(canvas, new[]
            {
                new SKPoint(cx + leanX, baseY - torsoH + 42f),
                new SKPoint(cx + 20f + leanX, baseY - torsoH + 68f),
                new SKPoint(cx + leanX, baseY - torsoH + 94f),
                new SKPoint(cx - 20f + leanX, baseY - torsoH + 68f)
            }, accent, new SKColor(150, 56, 28), 3f);
        }
        else if (isBit)
        {
            // Glitch-wire tie + pixel matrix chest nodes
            using var nodePaint = SkiaTextureFactory.CreateFillPaint(accent);
            canvas.DrawRect(cx - 10f + leanX, baseY - torsoH + 42f, 20f, 90f, nodePaint);
        }

        // Neck
        SkiaTextureFactory.DrawCelRoundedRect(
            canvas,
            new SKRect(cx - 22f + leanX * 0.7f, headY + headR - 12f, cx + 22f + leanX * 0.7f, baseY - torsoH + 28f),
            8f, 8f, skinShadow, new SKColor(12, 16, 28), 3f);

        // Head + Facial Expression
        canvas.Save();
        canvas.Translate(cx + leanX, headY);
        canvas.RotateDegrees(headTilt);

        // Elf pointed ears for Lyra, wolf ears for Fenris, horns for Ignis
        if (isLyra)
        {
            SkiaTextureFactory.DrawCelPoly(canvas, new[]
            {
                new SKPoint(-headR + 6f, -6f),
                new SKPoint(-headR - 46f, -26f),
                new SKPoint(-headR + 8f, 16f)
            }, skin, skinShadow, 3f);
            SkiaTextureFactory.DrawCelPoly(canvas, new[]
            {
                new SKPoint(headR - 6f, -6f),
                new SKPoint(headR + 46f, -26f),
                new SKPoint(headR - 8f, 16f)
            }, skin, skinShadow, 3f);
        }
        else if (id == CharacterId.Fenris)
        {
            SkiaTextureFactory.DrawCelPoly(canvas, new[]
            {
                new SKPoint(-44f, -headR + 12f),
                new SKPoint(-56f, -headR - 46f),
                new SKPoint(-16f, -headR + 4f)
            }, hair, coatShadow, 3f);
            SkiaTextureFactory.DrawCelPoly(canvas, new[]
            {
                new SKPoint(44f, -headR + 12f),
                new SKPoint(56f, -headR - 46f),
                new SKPoint(16f, -headR + 4f)
            }, hair, coatShadow, 3f);
        }
        else if (id == CharacterId.Ignis)
        {
            SkiaTextureFactory.DrawCelPoly(canvas, new[]
            {
                new SKPoint(-36f, -headR + 6f),
                new SKPoint(-64f, -headR - 48f),
                new SKPoint(-18f, -headR - 2f)
            }, new SKColor(52, 22, 26), coatShadow, 3f);
            SkiaTextureFactory.DrawCelPoly(canvas, new[]
            {
                new SKPoint(36f, -headR + 6f),
                new SKPoint(64f, -headR - 48f),
                new SKPoint(18f, -headR - 2f)
            }, new SKColor(52, 22, 26), coatShadow, 3f);
        }

        // Head shape (angular cel jaw)
        SkiaTextureFactory.DrawCelPoly(canvas, new[]
        {
            new SKPoint(-headR, -headR * 0.45f),
            new SKPoint(-headR * 0.72f, -headR),
            new SKPoint(headR * 0.72f, -headR),
            new SKPoint(headR, -headR * 0.45f),
            new SKPoint(headR * 0.82f, headR * 0.58f),
            new SKPoint(0f, headR + 10f),
            new SKPoint(-headR * 0.82f, headR * 0.58f)
        }, skin, skinShadow, 4f, 8f, 6f);

        // Kael's visible cybernetic cheek/temple plate + ocular lens
        if (isKael)
        {
            SkiaTextureFactory.DrawCelPoly(canvas, new[]
            {
                new SKPoint(12f, -22f),
                new SKPoint(headR - 2f, -26f),
                new SKPoint(headR * 0.84f, 44f),
                new SKPoint(16f, 34f)
            }, new SKColor(112, 130, 152), new SKColor(64, 78, 96), 3f);
        }

        // Bram's giant scar across brow & jaw
        if (isBram)
        {
            using var scarPaint = SkiaTextureFactory.CreateInkPaint(3.5f, new SKColor(126, 68, 56));
            canvas.DrawLine(-34f, -34f, -8f, 22f, scarPaint);
        }

        // Hair silhouette
        SkiaTextureFactory.DrawCelPoly(canvas, new[]
        {
            new SKPoint(-headR - 6f, -14f),
            new SKPoint(-headR + 8f, -headR - 22f),
            new SKPoint(0f, -headR - 30f),
            new SKPoint(headR - 6f, -headR - 18f),
            new SKPoint(headR + 8f, -8f),
            new SKPoint(headR * 0.52f, -28f),
            new SKPoint(0f, -18f),
            new SKPoint(-headR * 0.45f, -34f)
        }, hair, new SKColor(14, 18, 28), 3.8f);

        // Eyes & Brows driven by pose
        DrawPoseExpression(canvas, pose, isKael, isBit, accent);

        canvas.Restore();

        // Foreground Props & Pose Hands
        DrawPosePropsAndHands(canvas, id, pose, cx, baseY, torsoH, headY, headR, shoulderW, leanX, accent, skin, skinShadow);

        // Bit horizontal hologram scanlines
        if (isBit)
        {
            using var scanPaint = SkiaTextureFactory.CreateFillPaint(new SKColor(160, 255, 240, 48));
            for (int sy = 24; sy < CharacterAtlas.CellHeight; sy += 12)
            {
                canvas.DrawRect(40, sy, CharacterAtlas.CellWidth - 80, 2f, scanPaint);
            }
        }
    }

    private static void DrawPoseExpression(SKCanvas canvas, CharacterPose pose, bool isKael, bool isBit, SKColor accent)
    {
        float eyeY = -6f;
        float eyeSep = 22f;

        using var eyeWhite = SkiaTextureFactory.CreateFillPaint(SKColors.White);
        using var irisPaint = SkiaTextureFactory.CreateFillPaint(isBit ? accent : new SKColor(42, 58, 84));
        using var cyberIris = SkiaTextureFactory.CreateFillPaint(accent);
        using var browPaint = SkiaTextureFactory.CreateInkPaint(4.2f, new SKColor(16, 20, 30));
        using var mouthPaint = SkiaTextureFactory.CreateInkPaint(3.5f, new SKColor(28, 22, 26));

        float eyeH = pose == CharacterPose.Surprised ? 14f : (pose == CharacterPose.Serious || pose == CharacterPose.Action ? 8f : 10f);

        // Left eye
        canvas.DrawOval(-eyeSep, eyeY, 12f, eyeH, eyeWhite);
        canvas.DrawCircle(-eyeSep + (pose == CharacterPose.Thinking ? -3f : 1f), eyeY, 5.5f, irisPaint);

        // Right eye (cybernetic optic for Kael)
        if (isKael)
        {
            using var cyberSocket = SkiaTextureFactory.CreateFillPaint(new SKColor(14, 24, 36));
            canvas.DrawOval(eyeSep, eyeY, 13f, eyeH, cyberSocket);
            canvas.DrawCircle(eyeSep, eyeY, 6.5f, cyberIris);
        }
        else
        {
            canvas.DrawOval(eyeSep, eyeY, 12f, eyeH, eyeWhite);
            canvas.DrawCircle(eyeSep + (pose == CharacterPose.Thinking ? -3f : 1f), eyeY, 5.5f, irisPaint);
        }

        // Eyebrows
        switch (pose)
        {
            case CharacterPose.Serious:
            case CharacterPose.Action:
                canvas.DrawLine(-eyeSep - 13f, eyeY - 19f, -eyeSep + 10f, eyeY - 12f, browPaint);
                canvas.DrawLine(eyeSep - 10f, eyeY - 12f, eyeSep + 13f, eyeY - 19f, browPaint);
                break;
            case CharacterPose.Smirk:
                canvas.DrawLine(-eyeSep - 12f, eyeY - 17f, -eyeSep + 10f, eyeY - 16f, browPaint);
                canvas.DrawLine(eyeSep - 10f, eyeY - 21f, eyeSep + 13f, eyeY - 15f, browPaint);
                break;
            case CharacterPose.Surprised:
                canvas.DrawLine(-eyeSep - 12f, eyeY - 24f, -eyeSep + 10f, eyeY - 26f, browPaint);
                canvas.DrawLine(eyeSep - 10f, eyeY - 26f, eyeSep + 12f, eyeY - 24f, browPaint);
                break;
            case CharacterPose.Thinking:
                canvas.DrawLine(-eyeSep - 12f, eyeY - 16f, -eyeSep + 10f, eyeY - 20f, browPaint);
                canvas.DrawLine(eyeSep - 10f, eyeY - 15f, eyeSep + 12f, eyeY - 16f, browPaint);
                break;
            default:
                canvas.DrawLine(-eyeSep - 12f, eyeY - 16f, -eyeSep + 10f, eyeY - 16f, browPaint);
                canvas.DrawLine(eyeSep - 10f, eyeY - 16f, eyeSep + 12f, eyeY - 16f, browPaint);
                break;
        }

        // Mouth
        switch (pose)
        {
            case CharacterPose.Smirk:
                canvas.DrawLine(-12f, 29f, 4f, 28f, mouthPaint);
                canvas.DrawLine(4f, 28f, 18f, 21f, mouthPaint);
                break;
            case CharacterPose.Surprised:
                using (var openMouth = SkiaTextureFactory.CreateFillPaint(new SKColor(48, 22, 28)))
                {
                    canvas.DrawOval(0f, 30f, 9f, 11f, openMouth);
                }
                break;
            case CharacterPose.Action:
                canvas.DrawLine(-15f, 28f, 15f, 28f, mouthPaint);
                canvas.DrawLine(-10f, 33f, 10f, 33f, mouthPaint);
                break;
            case CharacterPose.Thinking:
                canvas.DrawLine(-10f, 30f, 8f, 27f, mouthPaint);
                break;
            default:
                canvas.DrawLine(-14f, 28f, 14f, 28f, mouthPaint);
                break;
        }
    }

    private static void DrawPosePropsAndHands(
        SKCanvas canvas,
        CharacterId id,
        CharacterPose pose,
        float cx,
        float baseY,
        float torsoH,
        float headY,
        float headR,
        float shoulderW,
        float leanX,
        SKColor accent,
        SKColor skin,
        SKColor skinShadow)
    {
        if (pose == CharacterPose.Thinking)
        {
            // Hand on chin / back of neck
            SkiaTextureFactory.DrawCelRoundedRect(
                canvas,
                new SKRect(cx - 26f, headY + headR + 4f, cx + 10f, headY + headR + 34f),
                10f, 10f,
                id == CharacterId.KaelVance ? new SKColor(126, 146, 166) : skin,
                new SKColor(14, 18, 28),
                3f);
            return;
        }

        if (pose == CharacterPose.Action)
        {
            float px = cx + shoulderW + 84f + leanX;
            float py = baseY - torsoH + 22f;

            if (id == CharacterId.KaelVance)
            {
                // Heavy cyberpunk service pistol
                SkiaTextureFactory.DrawCelPoly(canvas, new[]
                {
                    new SKPoint(px - 22f, py - 10f),
                    new SKPoint(px + 54f, py - 10f),
                    new SKPoint(px + 50f, py + 12f),
                    new SKPoint(px + 4f, py + 12f),
                    new SKPoint(px - 6f, py + 34f),
                    new SKPoint(px - 24f, py + 34f)
                }, new SKColor(68, 82, 104), new SKColor(32, 42, 56), 3f);
                using var muzzleGlow = SkiaTextureFactory.CreateFillPaint(accent);
                canvas.DrawCircle(px + 52f, py, 6f, muzzleGlow);
            }
            else if (id == CharacterId.OfficerLyra)
            {
                // Arc-taser shock baton with crackling electric tip
                SkiaTextureFactory.DrawCelPoly(canvas, new[]
                {
                    new SKPoint(px - 8f, py + 24f),
                    new SKPoint(px + 38f, py - 76f),
                    new SKPoint(px + 52f, py - 68f),
                    new SKPoint(px + 6f, py + 32f)
                }, new SKColor(52, 62, 82), new SKColor(24, 30, 44), 3f);
                using var arcPaint = SkiaTextureFactory.CreateInkPaint(3.5f, new SKColor(90, 238, 255));
                canvas.DrawLine(px + 42f, py - 74f, px + 58f, py - 98f, arcPaint);
                canvas.DrawLine(px + 58f, py - 98f, px + 36f, py - 112f, arcPaint);
            }
            else if (id == CharacterId.Bit)
            {
                // Holographic data-cube projection
                using var cubeStroke = SkiaTextureFactory.CreateInkPaint(3f, accent);
                canvas.DrawRect(px - 18f, py - 24f, 38f, 38f, cubeStroke);
                canvas.DrawRect(px - 8f, py - 34f, 38f, 38f, cubeStroke);
            }
            else
            {
                // Raised fist / runic flare
                using var flare = SkiaTextureFactory.CreateFillPaint(accent);
                canvas.DrawCircle(px + 12f, py - 6f, 22f, flare);
                SkiaTextureFactory.DrawCelRoundedRect(
                    canvas,
                    new SKRect(px - 14f, py - 18f, px + 24f, py + 18f),
                    9f, 9f, skin, new SKColor(14, 18, 28), 3f);
            }
        }
        else if (pose == CharacterPose.Surprised)
        {
            // Raised defensive palms
            SkiaTextureFactory.DrawCelRoundedRect(
                canvas,
                new SKRect(cx - shoulderW - 22f, baseY - torsoH + 74f, cx - shoulderW + 14f, baseY - torsoH + 114f),
                9f, 9f, skin, new SKColor(14, 18, 28), 3f);
            SkiaTextureFactory.DrawCelRoundedRect(
                canvas,
                new SKRect(cx + shoulderW - 14f, baseY - torsoH + 74f, cx + shoulderW + 22f, baseY - torsoH + 114f),
                9f, 9f, skinShadow, new SKColor(14, 18, 28), 3f);
        }
    }

    public void Dispose()
    {
        foreach (CharacterAtlas atlas in _atlases.Values)
        {
            atlas.Dispose();
        }
        _atlases.Clear();
    }
}
