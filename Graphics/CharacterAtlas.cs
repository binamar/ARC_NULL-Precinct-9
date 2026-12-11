using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SkiaSharp;

namespace ArcNull.Graphics;

public sealed class CharacterAtlas : IDisposable
{
    public const int Columns = 3;
    public const int Rows = 2;
    public const int CellWidth = 640;
    public const int CellHeight = 768;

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
                TargetScaleBoost = 1.06f;
                TargetOffsetX = slot == StageSlot.Left ? 24f : (slot == StageSlot.Right ? -24f : 0f);
                break;
            case MotionCue.Recoil:
                RecoilOffset = slot == StageSlot.Left ? -32f : 32f;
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
                OffsetX = slot == StageSlot.Left ? -160f : 160f;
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
            for (int y = 70; y < CharacterAtlas.CellHeight - 16; y++)
            {
                for (int x = 140; x < CharacterAtlas.CellWidth - 140; x++)
                {
                    bool isBorder = x < 146 || x >= CharacterAtlas.CellWidth - 146 || y < 76 || y >= CharacterAtlas.CellHeight - 22;
                    bool isHead = y >= 90 && y <= 220 && x >= 215 && x <= 425;
                    Color c = isBorder ? themeColor : (isHead ? Color.Lerp(bodyFill, Color.White, 0.22f) : bodyFill);
                    pixels[(baseY + y) * width + (baseX + x)] = c;
                }
            }
        }

        var tex = new Texture2D(gd, width, height, false, SurfaceFormat.Color);
        tex.SetData(pixels);
        return new CharacterAtlas(id, name, themeColor, tex);
    }

    private readonly record struct CharacterPalette(
        SKColor Coat,
        SKColor CoatShadow,
        SKColor InnerShirt,
        SKColor Accent,
        SKColor Skin,
        SKColor SkinShadow,
        SKColor Hair,
        SKColor HairShadow,
        SKColor Iris);

    private static CharacterPalette GetPalette(CharacterId id) => id switch
    {
        CharacterId.KaelVance => new(
            new SKColor(34, 44, 62), new SKColor(15, 20, 32),
            new SKColor(20, 25, 36), new SKColor(0, 226, 255),
            new SKColor(220, 186, 162), new SKColor(166, 126, 108),
            new SKColor(30, 37, 52), new SKColor(13, 17, 26),
            new SKColor(58, 156, 222)),
        CharacterId.Bit => new(
            new SKColor(24, 96, 114, 240), new SKColor(11, 48, 64, 240),
            new SKColor(14, 44, 58, 240), new SKColor(88, 255, 206),
            new SKColor(162, 246, 238, 242), new SKColor(88, 192, 194, 242),
            new SKColor(24, 212, 188), new SKColor(12, 120, 116),
            new SKColor(110, 255, 224)),
        CharacterId.OfficerLyra => new(
            new SKColor(30, 44, 76), new SKColor(15, 23, 44),
            new SKColor(20, 28, 44), new SKColor(255, 178, 56),
            new SKColor(236, 214, 198), new SKColor(182, 154, 140),
            new SKColor(226, 236, 248), new SKColor(142, 162, 188),
            new SKColor(52, 194, 226)),
        CharacterId.Bram => new(
            new SKColor(84, 58, 46), new SKColor(42, 28, 22),
            new SKColor(40, 45, 56), new SKColor(255, 142, 64),
            new SKColor(202, 154, 130), new SKColor(146, 98, 78),
            new SKColor(64, 44, 38), new SKColor(32, 20, 18),
            new SKColor(182, 122, 66)),
        CharacterId.Fenris => new(
            new SKColor(66, 32, 54), new SKColor(34, 15, 28),
            new SKColor(22, 20, 34), new SKColor(182, 130, 255),
            new SKColor(182, 172, 190), new SKColor(124, 112, 134),
            new SKColor(86, 80, 104), new SKColor(42, 38, 56),
            new SKColor(246, 178, 52)),
        CharacterId.Ignis => new(
            new SKColor(84, 24, 30), new SKColor(40, 10, 14),
            new SKColor(24, 18, 24), new SKColor(255, 98, 54),
            new SKColor(218, 154, 132), new SKColor(158, 96, 80),
            new SKColor(42, 16, 22), new SKColor(20, 6, 10),
            new SKColor(255, 156, 42)),
        _ => new(
            new SKColor(36, 32, 46), new SKColor(16, 14, 24),
            new SKColor(18, 16, 24), new SKColor(224, 192, 106),
            new SKColor(224, 206, 202), new SKColor(164, 144, 142),
            new SKColor(24, 22, 32), new SKColor(10, 8, 16),
            new SKColor(242, 202, 92))
    };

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
            DrawCharacterCell(canvas, id, pose);
            canvas.Restore();
        }

        canvas.Flush();
        Texture2D tex = SkiaTextureFactory.CreateTextureFromBitmap(gd, bitmap);
        return new CharacterAtlas(id, name, themeColor, tex);
    }

    private static void DrawCharacterCell(SKCanvas canvas, CharacterId id, CharacterPose pose)
    {
        CharacterPalette pal = GetPalette(id);
        float cx = CharacterAtlas.CellWidth * 0.5f;
        float baseY = CharacterAtlas.CellHeight;

        SkeletonPose sk = CharacterSkeleton.BuildPose(id, pose, cx, baseY);

        bool isKael = id == CharacterId.KaelVance;
        bool isBit = id == CharacterId.Bit;
        bool isLyra = id == CharacterId.OfficerLyra;
        bool isBram = id == CharacterId.Bram;
        bool isFenris = id == CharacterId.Fenris;
        bool isIgnis = id == CharacterId.Ignis;
        bool isVex = id == CharacterId.Vex;

        // 0. Back Silhouette Layer: Hologram Waveform, Dragon Wings, Fallen Wings & Fractured Halo
        if (isBit)
        {
            DrawBitBackAura(canvas, sk, pal.Accent);
        }
        else if (isIgnis)
        {
            DrawDragonWings(canvas, cx + sk.TorsoLeanX * 0.7f, sk.ShoulderL.Y + 46f, pose, pal.Accent);
        }
        else if (isVex)
        {
            DrawFallenWingsAndHalo(canvas, cx + sk.TorsoLeanX * 0.7f, sk.ShoulderL.Y + 42f, sk.HeadCenter.Y - sk.HeadH * 0.62f, pose, pal.Accent);
        }

        // 1. Back Hair & Fur Ruff
        if (isLyra || isIgnis || isVex || isFenris)
        {
            DrawBackHair(canvas, sk, pal, isLyra, isFenris);
        }

        // 2. Back-Depth Connected Arms (arms hanging beside or bracing behind torso)
        DrawPoseArmsByDepth(canvas, id, pose, sk, pal, foregroundPass: false);

        // 3. Tailored Coat / Tactical Rig / Torso tied directly to sk.ShoulderL/R & sk.WaistCenter
        DrawTailoredTorso(canvas, id, sk, pal);

        // 4. Sculpted Neck & Clavicle Ink + Bold Under-Chin Cel Shadow
        DrawNeckAndCollar(canvas, id, sk, pal);

        // 5. Head, Ears/Horns, Facial Features & Multi-Layered Front Hair
        canvas.Save();
        canvas.Translate(sk.HeadCenter.X, sk.HeadCenter.Y);
        canvas.RotateDegrees(sk.HeadTiltDeg);

        DrawEarsOrHorns(canvas, id, pose, sk.HeadW, sk.HeadH, pal);

        using (SKPath headPath = CelDrawingUtils.CreateSculptedHeadPath(sk.HeadW, sk.HeadH, isBram || isKael))
        {
            CelDrawingUtils.FillCelShadedPath(canvas, headPath, pal.Skin, pal.SkinShadow, pal.Accent, 4.4f, 10f, 6f);
            CelDrawingUtils.DrawNoirFaceShadows(canvas, headPath, sk.HeadW, sk.HeadH, pal.SkinShadow);

            if (isKael)
            {
                DrawKaelCyberCheekPlate(canvas, headPath, sk.HeadW, sk.HeadH, pal.Accent);
            }
        }

        if (isBram)
        {
            DrawBramFaceScarsAndStubble(canvas, pal.SkinShadow);
        }
        else if (isIgnis)
        {
            DrawIgnisCheekScales(canvas, pal.Accent);
        }

        CelDrawingUtils.DrawNoirGraphicFace(
            canvas,
            pose,
            pal.Iris,
            pal.SkinShadow,
            CelDrawingUtils.Darken(pal.Hair, 0.35f),
            hasCyberRightEye: isKael,
            isSlitPupil: isFenris || isIgnis,
            isDigitalGlow: isBit,
            accentColor: pal.Accent,
            isLupineSnout: isFenris);

        if (isBit)
        {
            DrawBitDigitalVisorAccent(canvas, pal.Accent);
        }

        DrawFrontHairLocks(canvas, id, sk.HeadW, sk.HeadH, pal);

        canvas.Restore();

        // 6. Foreground Connected Arms, Attached Hands & Active Props
        DrawPoseArmsByDepth(canvas, id, pose, sk, pal, foregroundPass: true);
        DrawPoseActiveProps(canvas, id, pose, sk, pal);

        // 7. Hologram Scanlines & Crisp Data-Ribbon Bottom Dissolve for Bit
        if (isBit)
        {
            DrawBitHoloOverlay(canvas, pal.Accent);
        }
    }

    private static void DrawPoseArmsByDepth(
        SKCanvas canvas,
        CharacterId id,
        CharacterPose pose,
        SkeletonPose sk,
        CharacterPalette pal,
        bool foregroundPass)
    {
        bool isKael = id == CharacterId.KaelVance;
        bool isLyra = id == CharacterId.OfficerLyra;
        bool isBram = id == CharacterId.Bram;
        bool isFenris = id == CharacterId.Fenris;
        bool isVex = id == CharacterId.Vex;

        bool leftIsForeground = pose switch
        {
            CharacterPose.Surprised => true,
            CharacterPose.Thinking => true,
            CharacterPose.Action => isKael || id == CharacterId.Bit,
            CharacterPose.Idle => isVex,
            _ => false
        };

        bool rightIsForeground = pose switch
        {
            CharacterPose.Idle => isLyra || isBram || isVex,
            _ => true // Serious, Smirk, Surprised, Thinking, Action right arm always reads clearly in front
        };

        SKColor upperFill = pal.Coat;
        SKColor upperShadow = pal.CoatShadow;
        SKColor forearmFill = isKael ? new SKColor(116, 132, 154) : pal.Coat;
        SKColor forearmShadow = isKael ? new SKColor(48, 60, 78) : pal.CoatShadow;
        SKColor handFill = isKael ? new SKColor(138, 152, 174) : pal.Skin;
        SKColor handShadow = isKael ? new SKColor(64, 78, 98) : pal.SkinShadow;
        bool hasGlove = isLyra || id == CharacterId.Ignis;

        if (leftIsForeground == foregroundPass)
        {
            CelDrawingUtils.DrawConnectedLimb(
                canvas,
                sk.ShoulderL,
                sk.ElbowL,
                sk.WristL,
                sk.UpperArmRadius,
                sk.ForearmRadius,
                sk.WristRadius,
                upperFill,
                upperShadow,
                forearmFill,
                forearmShadow,
                pal.Accent,
                isCyberForearm: isKael,
                hasGiantRuneCuff: isBram,
                isTacticalSleeve: isLyra);

            CelDrawingUtils.DrawAttachedHand(
                canvas,
                sk.WristL,
                sk.HandLAngleDeg,
                sk.HandLStyle,
                handFill,
                handShadow,
                pal.Accent,
                isMechanical: isKael,
                hasClaws: isFenris,
                hasFingerlessGlove: hasGlove,
                scale: isBram ? 1.24f : 1.0f);
        }

        if (rightIsForeground == foregroundPass)
        {
            // Officer Lyra's amber capacitor coil snaking down her active right arm
            if (isLyra && (pose == CharacterPose.Action || pose == CharacterPose.Serious))
            {
                using var coil = SkiaTextureFactory.CreateInkPaint(5f, pal.Accent);
                using var cable = new SKPath();
                cable.MoveTo(sk.ShoulderR.X - 6f, sk.ShoulderR.Y + 12f);
                cable.QuadTo(sk.ElbowR.X + 22f, sk.ElbowR.Y + 16f, sk.WristR.X, sk.WristR.Y);
                canvas.DrawPath(cable, coil);
            }

            CelDrawingUtils.DrawConnectedLimb(
                canvas,
                sk.ShoulderR,
                sk.ElbowR,
                sk.WristR,
                sk.UpperArmRadius,
                sk.ForearmRadius,
                sk.WristRadius,
                upperFill,
                upperShadow,
                forearmFill,
                forearmShadow,
                pal.Accent,
                isCyberForearm: isKael,
                hasGiantRuneCuff: isBram,
                isTacticalSleeve: isLyra);

            CelDrawingUtils.DrawAttachedHand(
                canvas,
                sk.WristR,
                sk.HandRAngleDeg,
                sk.HandRStyle,
                handFill,
                handShadow,
                pal.Accent,
                isMechanical: isKael,
                hasClaws: isFenris,
                hasFingerlessGlove: hasGlove,
                scale: isBram ? 1.24f : 1.0f);
        }
    }

    private static void DrawPoseActiveProps(SKCanvas canvas, CharacterId id, CharacterPose pose, SkeletonPose sk, CharacterPalette pal)
    {
        if (pose == CharacterPose.Action)
        {
            switch (id)
            {
                case CharacterId.KaelVance:
                    CelDrawingUtils.DrawCyberPistol(canvas, sk.WristR.X + 10f, sk.WristR.Y - 12f, pal.Accent);
                    break;
                case CharacterId.OfficerLyra:
                    CelDrawingUtils.DrawArcTaserBaton(canvas, sk.WristR.X + 10f, sk.WristR.Y - 10f, new SKColor(72, 240, 255));
                    break;
                case CharacterId.Bit:
                    CelDrawingUtils.DrawHoloDataCube(canvas, (sk.WristL.X + sk.WristR.X) * 0.5f, sk.WristR.Y - 38f, pal.Accent);
                    break;
                case CharacterId.Bram:
                    CelDrawingUtils.DrawMooringHook(canvas, sk.WristR.X + 8f, sk.WristR.Y - 8f, pal.Accent);
                    break;
                case CharacterId.Fenris:
                    CelDrawingUtils.DrawArcaneSigilCircle(canvas, sk.WristR.X + 18f, sk.WristR.Y - 62f, 54f, pal.Accent);
                    break;
                case CharacterId.Ignis:
                    CelDrawingUtils.DrawEmberFlame(canvas, sk.WristR.X + 12f, sk.WristR.Y - 16f);
                    break;
                case CharacterId.Vex:
                    CelDrawingUtils.DrawEmpWardLance(canvas, sk.WristR.X + 10f, sk.WristR.Y - 12f, pal.Accent);
                    break;
            }
        }
        else if (id == CharacterId.Fenris)
        {
            // Signature knuckle rune ring hovering cleanly around active clawed hand
            SKPoint runePt = pose == CharacterPose.Thinking ? sk.WristL : sk.WristR;
            CelDrawingUtils.DrawArcaneSigilCircle(canvas, runePt.X, runePt.Y - 14f, 20f, pal.Accent);
        }
        else if (id == CharacterId.Bit && pose == CharacterPose.Thinking)
        {
            // Orbiting telemetry data rings beside Bit's temple
            using var ring = SkiaTextureFactory.CreateInkPaint(2.6f, pal.Accent);
            canvas.DrawOval(sk.HeadCenter.X - 78f, sk.HeadCenter.Y - 14f, 22f, 8f, ring);
        }
    }

    private static void DrawBitBackAura(SKCanvas canvas, SkeletonPose sk, SKColor accent)
    {
        using var holoGlow = SkiaTextureFactory.CreateFillPaint(accent.WithAlpha(34));
        canvas.DrawOval(sk.HeadCenter.X, sk.WaistCenter.Y - 120f, 210f, 340f, holoGlow);

        // Reactive geometric equalizer/waveform bars flanking Bit's shoulders
        using var barPaint = SkiaTextureFactory.CreateFillPaint(accent.WithAlpha(110));
        float[] heights = { 28f, 52f, 38f, 64f, 30f };
        for (int i = 0; i < heights.Length; i++)
        {
            float bxL = sk.ShoulderL.X - 48f - i * 16f;
            float bxR = sk.ShoulderR.X + 38f + i * 16f;
            float by = sk.ShoulderL.Y + 40f - heights[i] * 0.5f;
            canvas.DrawRect(bxL, by, 8f, heights[i], barPaint);
            canvas.DrawRect(bxR, by, 8f, heights[i], barPaint);
        }
    }

    private static void DrawBackHair(SKCanvas canvas, SkeletonPose sk, CharacterPalette pal, bool isLyra, bool isFenris)
    {
        using var back = new SKPath();
        float hx = sk.HeadCenter.X;
        float hy = sk.HeadCenter.Y;
        float hw = sk.HeadW;

        if (isFenris)
        {
            // Wild lupine cheek/neck fur ruff
            back.MoveTo(hx - hw * 0.65f, hy - 10f);
            back.LineTo(hx - hw * 0.92f, hy + 52f);
            back.LineTo(hx - hw * 0.56f, hy + 74f);
            back.LineTo(hx - hw * 0.72f, hy + 114f);
            back.LineTo(hx + hw * 0.72f, hy + 114f);
            back.LineTo(hx + hw * 0.56f, hy + 74f);
            back.LineTo(hx + hw * 0.92f, hy + 52f);
            back.LineTo(hx + hw * 0.65f, hy - 10f);
            back.Close();
        }
        else
        {
            float span = isLyra ? hw * 0.86f : hw * 0.78f;
            float drop = isLyra ? 136f : 118f;
            back.MoveTo(hx - hw * 0.56f, hy - 32f);
            back.CubicTo(hx - span, hy + 28f, hx - span * 0.94f, hy + drop * 0.7f, hx - hw * 0.40f, hy + drop);
            back.LineTo(hx + hw * 0.40f, hy + drop);
            back.CubicTo(hx + span * 0.94f, hy + drop * 0.7f, hx + span, hy + 28f, hx + hw * 0.56f, hy - 32f);
            back.Close();
        }

        CelDrawingUtils.FillCelShadedPath(canvas, back, pal.HairShadow, CelDrawingUtils.Darken(pal.HairShadow, 0.3f), pal.Accent, 4.0f, addRim: false);
    }

    private static void DrawDragonWings(SKCanvas canvas, float cx, float pivotY, CharacterPose pose, SKColor accent)
    {
        float spread = pose == CharacterPose.Action || pose == CharacterPose.Surprised ? 1.12f : (pose == CharacterPose.Serious ? 0.96f : 0.74f);
        for (int side = -1; side <= 1; side += 2)
        {
            using var mem = new SKPath();
            mem.MoveTo(cx + side * 24f, pivotY);
            mem.CubicTo(cx + side * 116f * spread, pivotY - 166f * spread, cx + side * 224f * spread, pivotY - 178f * spread, cx + side * 246f * spread, pivotY - 102f * spread);
            mem.QuadTo(cx + side * 204f * spread, pivotY - 22f, cx + side * 188f * spread, pivotY + 76f);
            mem.QuadTo(cx + side * 134f * spread, pivotY + 32f, cx + side * 92f * spread, pivotY + 86f);
            mem.QuadTo(cx + side * 54f, pivotY + 42f, cx + side * 24f, pivotY + 62f);
            mem.Close();

            CelDrawingUtils.FillCelShadedPath(canvas, mem, new SKColor(112, 26, 32), new SKColor(42, 10, 16), accent, 4.0f);

            using var strip = SkiaTextureFactory.CreateInkPaint(3.8f, accent);
            using var spar = new SKPath();
            spar.MoveTo(cx + side * 28f, pivotY + 4f);
            spar.QuadTo(cx + side * 140f * spread, pivotY - 134f * spread, cx + side * 234f * spread, pivotY - 100f * spread);
            canvas.DrawPath(spar, strip);
        }
    }

    private static void DrawFallenWingsAndHalo(SKCanvas canvas, float cx, float pivotY, float haloY, CharacterPose pose, SKColor gold)
    {
        float spread = pose == CharacterPose.Action || pose == CharacterPose.Surprised ? 1.14f : 0.84f;
        for (int side = -1; side <= 1; side += 2)
        {
            for (int tier = 0; tier < 3; tier++)
            {
                float tOff = tier * 34f;
                using var feather = new SKPath();
                feather.MoveTo(cx + side * 22f, pivotY + tOff * 0.4f);
                feather.CubicTo(
                    cx + side * (126f + tier * 24f) * spread, pivotY - (128f - tOff) * spread,
                    cx + side * (232f - tier * 16f) * spread, pivotY - (86f - tOff * 1.4f),
                    cx + side * (216f - tier * 26f) * spread, pivotY + 48f + tOff);
                feather.QuadTo(cx + side * 92f, pivotY + 56f + tOff, cx + side * 22f, pivotY + 50f + tOff * 0.4f);
                feather.Close();

                CelDrawingUtils.FillCelShadedPath(
                    canvas,
                    feather,
                    tier == 0 ? new SKColor(44, 38, 58) : new SKColor(28, 25, 40),
                    new SKColor(12, 10, 18),
                    gold,
                    3.2f);
            }
        }

        // Fractured orbiting gold-wire transceiver halo
        canvas.Save();
        canvas.Translate(cx + (pose == CharacterPose.Surprised ? 14f : 0f), haloY);
        canvas.RotateDegrees(pose == CharacterPose.Surprised ? -24f : (pose == CharacterPose.Serious ? 0f : -11f));

        using var haloGlow = SkiaTextureFactory.CreateInkPaint(8f, gold.WithAlpha(68));
        using var haloWire = SkiaTextureFactory.CreateInkPaint(3.6f, gold);
        var arcRect = new SKRect(-68f, -18f, 68f, 18f);
        canvas.DrawArc(arcRect, 15f, 140f, false, haloGlow);
        canvas.DrawArc(arcRect, 185f, 150f, false, haloGlow);
        canvas.DrawArc(arcRect, 15f, 140f, false, haloWire);
        canvas.DrawArc(arcRect, 185f, 150f, false, haloWire);

        using var nodeDot = SkiaTextureFactory.CreateFillPaint(SKColors.White);
        canvas.DrawCircle(-64f, -4f, 4f, nodeDot);
        canvas.DrawCircle(64f, 4f, 4f, nodeDot);
        canvas.Restore();
    }

    private static void DrawTailoredTorso(SKCanvas canvas, CharacterId id, SkeletonPose sk, CharacterPalette pal)
    {
        float cx = CharacterAtlas.CellWidth * 0.5f;
        float baseY = CharacterAtlas.CellHeight;
        float topY = sk.NeckBase.Y + 20f;
        float lean = sk.TorsoLeanX * 0.78f;
        float shW = sk.ShoulderHalfW;
        float wW = sk.WaistHalfW;
        float hW = sk.HipHalfW;
        float midY = sk.WaistCenter.Y - 40f;

        // 1. Tailored Coat / Tactical Jacket Silhouette connecting cleanly to ShoulderL / ShoulderR
        using (var coat = new SKPath())
        {
            coat.MoveTo(sk.NeckBase.X - sk.NeckHalfW - 14f, topY - 4f);
            coat.QuadTo(cx - shW * 0.76f + lean, topY + 2f, sk.ShoulderL.X - 18f, sk.ShoulderL.Y + 8f);
            coat.CubicTo(cx - shW + 14f, midY - 40f, cx - wW, midY + 34f, cx - hW, baseY + 12f);
            coat.LineTo(cx + hW, baseY + 12f);
            coat.CubicTo(cx + wW, midY + 34f, cx + shW - 14f, midY - 40f, sk.ShoulderR.X + 18f, sk.ShoulderR.Y + 8f);
            coat.QuadTo(cx + shW * 0.76f + lean, topY + 2f, sk.NeckBase.X + sk.NeckHalfW + 14f, topY - 4f);
            coat.Close();

            CelDrawingUtils.FillCelShadedPath(canvas, coat, pal.Coat, pal.CoatShadow, pal.Accent, 4.8f, 14f, 8f);
        }

        // 2. Inner Shirt / V-neck Tactical Vest
        using (var shirt = new SKPath())
        {
            shirt.MoveTo(sk.NeckBase.X - sk.NeckHalfW - 6f, topY + 2f);
            shirt.LineTo(sk.NeckBase.X + sk.NeckHalfW + 6f, topY + 2f);
            shirt.CubicTo(cx + 38f, midY, cx + 42f, baseY - 80f, cx + 40f, baseY + 12f);
            shirt.LineTo(cx - 40f, baseY + 12f);
            shirt.CubicTo(cx - 42f, baseY - 80f, cx - 38f, midY, sk.NeckBase.X - sk.NeckHalfW - 6f, topY + 2f);
            shirt.Close();
            CelDrawingUtils.FillCelShadedPath(canvas, shirt, pal.InnerShirt, CelDrawingUtils.Darken(pal.InnerShirt, 0.35f), pal.Accent, 3.0f, addRim: false);
        }

        // 3. Sharp Tailored Coat Lapels & Shoulder Seam Piping
        for (int side = -1; side <= 1; side += 2)
        {
            using var lapel = new SKPath();
            lapel.MoveTo(sk.NeckBase.X + side * (sk.NeckHalfW + 10f), topY);
            lapel.LineTo(sk.NeckBase.X + side * (sk.NeckHalfW + 52f), topY + 56f);
            lapel.LineTo(sk.NeckBase.X + side * (sk.NeckHalfW + 26f), topY + 86f);
            lapel.LineTo(sk.NeckBase.X + side * (sk.NeckHalfW + 40f), topY + 112f);
            lapel.LineTo(cx + side * 34f, topY + 196f);
            lapel.LineTo(sk.NeckBase.X + side * 24f, topY + 46f);
            lapel.Close();
            CelDrawingUtils.FillCelShadedPath(canvas, lapel, CelDrawingUtils.Lighten(pal.Coat, 0.10f), pal.CoatShadow, pal.Accent, 3.2f, addRim: false);
        }

        // 4. Character-Specific Torso Gear & Interior Seam Lines
        if (id == CharacterId.KaelVance)
        {
            using var pipe = SkiaTextureFactory.CreateInkPaint(3.2f, pal.Accent);
            canvas.DrawLine(cx - 58f + lean, topY + 118f, cx - 52f, baseY - 36f, pipe);
            canvas.DrawLine(cx + 58f + lean, topY + 118f, cx + 52f, baseY - 36f, pipe);

            // Shoulder holster strap
            using var holster = new SKPath();
            holster.MoveTo(sk.ShoulderL.X + 24f, topY + 12f);
            holster.LineTo(sk.ShoulderL.X + 46f, topY + 12f);
            holster.LineTo(cx - 26f, baseY - 120f);
            holster.LineTo(cx - 48f, baseY - 120f);
            holster.Close();
            CelDrawingUtils.FillCelShadedPath(canvas, holster, new SKColor(46, 52, 68), new SKColor(22, 26, 36), pal.Accent, 2.4f, addRim: false);
        }
        else if (id == CharacterId.OfficerLyra)
        {
            using var strap = new SKPath();
            strap.MoveTo(sk.ShoulderL.X + 24f, topY + 14f);
            strap.LineTo(sk.ShoulderL.X + 48f, topY + 14f);
            strap.LineTo(cx + 76f, baseY - 70f);
            strap.LineTo(cx + 52f, baseY - 70f);
            strap.Close();
            CelDrawingUtils.FillCelShadedPath(canvas, strap, pal.Accent, CelDrawingUtils.Darken(pal.Accent, 0.35f), SKColors.White, 2.8f, addRim: false);

            using var badge = new SKPath();
            badge.AddRoundRect(new SKRect(sk.NeckBase.X + 46f, topY + 68f, sk.NeckBase.X + 84f, topY + 106f), 6f, 6f);
            CelDrawingUtils.FillCelShadedPath(canvas, badge, pal.Accent, new SKColor(156, 98, 26), SKColors.White, 2.8f);
        }
        else if (id == CharacterId.Bit)
        {
            using var tie = new SKPath();
            tie.MoveTo(sk.NeckBase.X - 10f, topY + 26f);
            tie.LineTo(sk.NeckBase.X + 10f, topY + 26f);
            tie.LineTo(cx + 15f, topY + 162f);
            tie.LineTo(cx, topY + 182f);
            tie.LineTo(cx - 15f, topY + 162f);
            tie.Close();
            CelDrawingUtils.FillCelShadedPath(canvas, tie, pal.Accent, CelDrawingUtils.Darken(pal.Accent, 0.35f), SKColors.White, 2.4f);

            using var pixelDot = SkiaTextureFactory.CreateFillPaint(pal.Accent);
            canvas.DrawRect(cx - 10f, topY + 194f, 9f, 9f, pixelDot);
            canvas.DrawRect(cx + 4f, topY + 208f, 10f, 10f, pixelDot);
            canvas.DrawRect(cx - 4f, topY + 226f, 7f, 7f, pixelDot);
        }
        else if (id == CharacterId.Bram)
        {
            CelDrawingUtils.DrawShrinkingCharm(canvas, sk.NeckBase.X, topY + 104f);
        }
        else if (id == CharacterId.Vex)
        {
            using var chain = SkiaTextureFactory.CreateInkPaint(3.2f, pal.Accent);
            using var arc = new SKPath();
            arc.MoveTo(sk.NeckBase.X - 42f, topY + 34f);
            arc.QuadTo(sk.NeckBase.X, topY + 86f, sk.NeckBase.X + 42f, topY + 34f);
            canvas.DrawPath(arc, chain);
        }

        // Graphic-novel fabric fold lines across waist
        using var foldInk = SkiaTextureFactory.CreateInkPaint(2.4f, new SKColor(10, 14, 24, 175));
        canvas.DrawLine(cx - wW * 0.72f, midY + 44f, cx - wW * 0.36f, midY + 72f, foldInk);
        canvas.DrawLine(cx + wW * 0.72f, midY + 50f, cx + wW * 0.34f, midY + 82f, foldInk);
    }

    private static void DrawNeckAndCollar(SKCanvas canvas, CharacterId id, SkeletonPose sk, CharacterPalette pal)
    {
        float nx = sk.NeckBase.X;
        float topY = sk.HeadCenter.Y + sk.HeadH * 0.38f;
        float bottomY = sk.NeckBase.Y + 24f;
        float hw = sk.NeckHalfW;

        using var neck = new SKPath();
        neck.MoveTo(nx - hw, topY - 10f);
        neck.LineTo(nx + hw, topY - 10f);
        neck.QuadTo(nx + hw + 8f, bottomY, nx + hw + 18f, bottomY + 18f);
        neck.LineTo(nx - hw - 18f, bottomY + 18f);
        neck.QuadTo(nx - hw - 8f, bottomY, nx - hw, topY - 10f);
        neck.Close();
        CelDrawingUtils.FillCelShadedPath(canvas, neck, pal.Skin, pal.SkinShadow, pal.Accent, 3.6f, 8f, 12f, addRim: false);

        // Bold triangular under-chin cast shadow + collarbone clavicle ink lines
        using var chinShadow = SkiaTextureFactory.CreateFillPaint(pal.SkinShadow);
        using var tri = new SKPath();
        tri.MoveTo(nx - hw - 2f, topY - 4f);
        tri.LineTo(nx + hw + 2f, topY - 4f);
        tri.LineTo(nx, topY + 38f);
        tri.Close();
        canvas.DrawPath(tri, chinShadow);

        using var clavInk = SkiaTextureFactory.CreateInkPaint(2.4f, new SKColor(18, 18, 28, 180));
        canvas.DrawLine(nx - hw - 12f, bottomY + 6f, nx - 8f, bottomY + 16f, clavInk);
        canvas.DrawLine(nx + hw + 12f, bottomY + 6f, nx + 8f, bottomY + 16f, clavInk);

        if (id == CharacterId.KaelVance)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                using var collar = new SKPath();
                collar.MoveTo(nx + side * 62f, topY + 4f);
                collar.LineTo(nx + side * (hw + 16f), bottomY + 18f);
                collar.LineTo(nx + side * hw, bottomY + 18f);
                collar.LineTo(nx + side * 44f, topY + 16f);
                collar.Close();
                CelDrawingUtils.FillCelShadedPath(canvas, collar, pal.Coat, pal.CoatShadow, pal.Accent, 3.4f);
            }

            using var conduit = SkiaTextureFactory.CreateInkPaint(3.2f, pal.Accent);
            canvas.DrawLine(nx + 14f, topY + 8f, nx + 16f, bottomY + 12f, conduit);
        }
    }

    private static void DrawEarsOrHorns(SKCanvas canvas, CharacterId id, CharacterPose pose, float headW, float headH, CharacterPalette pal)
    {
        float hw = headW * 0.5f;

        if (id == CharacterId.OfficerLyra)
        {
            float earDroop = pose == CharacterPose.Surprised ? 14f : 0f;
            for (int side = -1; side <= 1; side += 2)
            {
                using var ear = new SKPath();
                ear.MoveTo(side * (hw - 4f), -14f);
                ear.CubicTo(side * (hw + 26f), -22f + earDroop, side * (hw + 54f), -38f + earDroop, side * (hw + 66f), -42f + earDroop);
                ear.CubicTo(side * (hw + 46f), -10f + earDroop * 0.5f, side * (hw + 22f), 10f, side * (hw - 6f), 16f);
                ear.Close();
                CelDrawingUtils.FillCelShadedPath(canvas, ear, pal.Skin, pal.SkinShadow, pal.Accent, 3.6f);
            }
            // Precinct tactical radio cuff & micro-antenna on left ear
            using var cuff = SkiaTextureFactory.CreateFillPaint(pal.Accent);
            canvas.DrawRoundRect(new SKRect(-hw - 28f, -14f, -hw - 14f, 2f), 3f, 3f, cuff);
            using var ant = SkiaTextureFactory.CreateInkPaint(2.4f, pal.Accent);
            canvas.DrawLine(-hw - 22f, -14f, -hw - 28f, -38f, ant);
        }
        else if (id == CharacterId.Fenris)
        {
            float earFlatten = pose == CharacterPose.Surprised ? 18f : 0f;
            for (int side = -1; side <= 1; side += 2)
            {
                using var ear = new SKPath();
                ear.MoveTo(side * 22f, -headH * 0.42f);
                ear.CubicTo(side * 44f, -headH * 0.72f + earFlatten, side * 64f, -headH * 0.86f + earFlatten, side * 70f, -headH * 0.88f + earFlatten);
                ear.CubicTo(side * 74f, -headH * 0.58f + earFlatten * 0.5f, side * 66f, -headH * 0.34f, side * 52f, -headH * 0.24f);
                ear.Close();
                CelDrawingUtils.FillCelShadedPath(canvas, ear, pal.Hair, pal.HairShadow, pal.Accent, 3.8f);

                using var inner = new SKPath();
                inner.MoveTo(side * 34f, -headH * 0.42f);
                inner.LineTo(side * 58f, -headH * 0.72f + earFlatten);
                inner.LineTo(side * 52f, -headH * 0.34f);
                inner.Close();
                using var innerPaint = SkiaTextureFactory.CreateFillPaint(new SKColor(156, 134, 162));
                canvas.DrawPath(inner, innerPaint);
            }
        }
        else if (id == CharacterId.Ignis)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                using var horn = new SKPath();
                horn.MoveTo(side * 28f, -headH * 0.38f);
                horn.CubicTo(side * 52f, -headH * 0.70f, side * 80f, -headH * 0.88f, side * 96f, -headH * 0.98f);
                horn.CubicTo(side * 76f, -headH * 0.66f, side * 62f, -headH * 0.48f, side * 48f, -headH * 0.28f);
                horn.Close();
                CelDrawingUtils.FillCelShadedPath(canvas, horn, new SKColor(48, 36, 44), new SKColor(18, 12, 18), pal.Accent, 3.8f);

                using var band = SkiaTextureFactory.CreateInkPaint(3.2f, pal.Accent);
                canvas.DrawLine(side * 42f, -headH * 0.54f, side * 54f, -headH * 0.48f, band);
            }
        }
        else
        {
            for (int side = -1; side <= 1; side += 2)
            {
                using var ear = new SKPath();
                ear.AddOval(new SKRect(side > 0 ? hw - 6f : -hw - 9f, -14f, side > 0 ? hw + 9f : -hw + 6f, 16f));
                CelDrawingUtils.FillCelShadedPath(canvas, ear, pal.SkinShadow, CelDrawingUtils.Darken(pal.SkinShadow, 0.2f), pal.Accent, 2.8f, addRim: false);
            }
        }
    }

    private static void DrawKaelCyberCheekPlate(SKCanvas canvas, SKPath headPath, float headW, float headH, SKColor cyan)
    {
        float hw = headW * 0.5f;
        canvas.Save();
        canvas.ClipPath(headPath);

        using var plate = new SKPath();
        plate.MoveTo(14f, -34f);
        plate.LineTo(hw * 0.65f, -38f);
        plate.LineTo(hw + 6f, -26f);
        plate.LineTo(hw + 6f, 36f);
        plate.LineTo(hw * 0.68f, 54f);
        plate.LineTo(24f, 64f);
        plate.LineTo(16f, 22f);
        plate.Close();
        CelDrawingUtils.FillCelShadedPath(canvas, plate, new SKColor(124, 140, 164), new SKColor(62, 76, 98), cyan, 3.2f, 5f, 3f);

        using var circuit = SkiaTextureFactory.CreateInkPaint(2.4f, cyan);
        canvas.DrawLine(20f, 18f, 44f, 24f, circuit);
        canvas.DrawLine(44f, 24f, 50f, 42f, circuit);
        using var hinge = SkiaTextureFactory.CreateFillPaint(new SKColor(28, 36, 52));
        canvas.DrawCircle(22f, -26f, 3f, hinge);
        canvas.DrawCircle(28f, 54f, 3f, hinge);
        canvas.Restore();
    }

    private static void DrawBramFaceScarsAndStubble(SKCanvas canvas, SKColor scarBase)
    {
        using var scar = SkiaTextureFactory.CreateInkPaint(3.2f, CelDrawingUtils.Darken(scarBase, 0.28f));
        canvas.DrawLine(-38f, -44f, -14f, 12f, scar);
        canvas.DrawLine(-34f, -26f, -20f, -22f, scar);
        canvas.DrawLine(24f, 28f, 44f, 54f, scar);

        using var stubble = SkiaTextureFactory.CreateInkPaint(1.8f, CelDrawingUtils.Darken(scarBase, 0.35f).WithAlpha(160));
        canvas.DrawLine(-24f, 56f, -20f, 62f, stubble);
        canvas.DrawLine(-10f, 60f, -8f, 66f, stubble);
        canvas.DrawLine(10f, 60f, 8f, 66f, stubble);
        canvas.DrawLine(24f, 56f, 20f, 62f, stubble);
    }

    private static void DrawIgnisCheekScales(SKCanvas canvas, SKColor accent)
    {
        using var scaleFill = SkiaTextureFactory.CreateFillPaint(new SKColor(178, 54, 48, 220));
        using var scaleGlow = SkiaTextureFactory.CreateInkPaint(1.6f, accent.WithAlpha(190));
        for (int i = 0; i < 3; i++)
        {
            float sx = -46f + i * 7f;
            float sy = 10f + i * 11f;
            using var diamond = new SKPath();
            diamond.MoveTo(sx, sy - 5f);
            diamond.LineTo(sx + 6f, sy);
            diamond.LineTo(sx, sy + 5f);
            diamond.LineTo(sx - 6f, sy);
            diamond.Close();
            canvas.DrawPath(diamond, scaleFill);
            canvas.DrawPath(diamond, scaleGlow);
        }
    }

    private static void DrawBitDigitalVisorAccent(SKCanvas canvas, SKColor accent)
    {
        using var visorBar = SkiaTextureFactory.CreateInkPaint(2.2f, accent.WithAlpha(200));
        canvas.DrawLine(-48f, -22f, -14f, -22f, visorBar);
        canvas.DrawLine(14f, -22f, 48f, -22f, visorBar);
    }

    private static void DrawFrontHairLocks(SKCanvas canvas, CharacterId id, float headW, float headH, CharacterPalette pal)
    {
        float hw = headW * 0.5f;
        float topY = -headH * 0.5f;

        using var hair = new SKPath();
        hair.MoveTo(-hw - 8f, -4f);
        hair.CubicTo(-hw - 12f, topY - 12f, -hw * 0.55f, topY - 28f, 0f, topY - 25f);
        hair.CubicTo(hw * 0.58f, topY - 28f, hw + 12f, topY - 10f, hw + 8f, -2f);

        if (id == CharacterId.KaelVance || id == CharacterId.Bit)
        {
            hair.QuadTo(hw * 0.72f, -34f, hw * 0.42f, -18f);
            hair.QuadTo(hw * 0.46f, -42f, hw * 0.14f, -14f);
            hair.QuadTo(hw * 0.08f, -44f, -hw * 0.22f, -12f);
            hair.QuadTo(-hw * 0.48f, -38f, -hw * 0.68f, -16f);
            hair.QuadTo(-hw * 0.85f, -26f, -hw - 8f, -4f);
        }
        else if (id == CharacterId.OfficerLyra || id == CharacterId.Ignis)
        {
            hair.QuadTo(hw * 0.85f, -22f, hw * 0.65f, 18f);
            hair.QuadTo(hw * 0.52f, -24f, hw * 0.12f, -22f);
            hair.QuadTo(-hw * 0.15f, -6f, -hw * 0.36f, -28f);
            hair.QuadTo(-hw * 0.64f, -2f, -hw * 0.84f, 22f);
            hair.QuadTo(-hw * 0.92f, -14f, -hw - 8f, -4f);
        }
        else
        {
            hair.QuadTo(hw * 0.78f, -30f, hw * 0.52f, -20f);
            hair.QuadTo(hw * 0.26f, -42f, 0f, -24f);
            hair.QuadTo(-hw * 0.28f, -42f, -hw * 0.55f, -20f);
            hair.QuadTo(-hw * 0.78f, -28f, -hw - 8f, -4f);
        }

        hair.Close();
        CelDrawingUtils.FillCelShadedPath(canvas, hair, pal.Hair, pal.HairShadow, pal.Accent, 4.2f, 9f, 6f);

        using var specHair = SkiaTextureFactory.CreateInkPaint(5.0f, CelDrawingUtils.Lighten(pal.Hair, 0.38f).WithAlpha(165));
        using var ribbon = new SKPath();
        ribbon.MoveTo(-hw * 0.55f, topY + 12f);
        ribbon.QuadTo(-hw * 0.2f, topY + 2f, 0f, topY + 10f);
        ribbon.QuadTo(hw * 0.25f, topY + 2f, hw * 0.52f, topY + 14f);
        canvas.DrawPath(ribbon, specHair);
    }

    private static void DrawBitHoloOverlay(SKCanvas canvas, SKColor accent)
    {
        using var scan = SkiaTextureFactory.CreateFillPaint(accent.WithAlpha(42));
        for (int y = 24; y < CharacterAtlas.CellHeight; y += 11)
        {
            canvas.DrawRect(40f, y, CharacterAtlas.CellWidth - 80f, 2f, scan);
        }

        using var fadePaint = new SKPaint
        {
            BlendMode = SKBlendMode.DstIn,
            Shader = SKShader.CreateLinearGradient(
                new SKPoint(0f, CharacterAtlas.CellHeight - 150f),
                new SKPoint(0f, CharacterAtlas.CellHeight),
                new[] { SKColors.White, SKColors.Transparent },
                null,
                SKShaderTileMode.Clamp)
        };
        canvas.DrawRect(0f, CharacterAtlas.CellHeight - 150f, CharacterAtlas.CellWidth, 150f, fadePaint);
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
