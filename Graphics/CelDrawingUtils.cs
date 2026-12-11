using SkiaSharp;

namespace ArcNull.Graphics;

public static class CelDrawingUtils
{
    public static SKColor Lighten(SKColor c, float amount)
    {
        byte r = (byte)Math.Clamp(c.Red + (255 - c.Red) * amount, 0, 255);
        byte g = (byte)Math.Clamp(c.Green + (255 - c.Green) * amount, 0, 255);
        byte b = (byte)Math.Clamp(c.Blue + (255 - c.Blue) * amount, 0, 255);
        return new SKColor(r, g, b, c.Alpha);
    }

    public static SKColor Darken(SKColor c, float amount)
    {
        byte r = (byte)Math.Clamp(c.Red * (1f - amount), 0, 255);
        byte g = (byte)Math.Clamp(c.Green * (1f - amount), 0, 255);
        byte b = (byte)Math.Clamp(c.Blue * (1f - amount), 0, 255);
        return new SKColor(r, g, b, c.Alpha);
    }

    public static void FillCelShadedPath(
        SKCanvas canvas,
        SKPath path,
        SKColor baseColor,
        SKColor shadowColor,
        SKColor rimColor,
        float inkWidth = 4.6f,
        float shadowShiftX = 12f,
        float shadowShiftY = 7f,
        bool addRim = true,
        bool addNoirCoreShadow = true)
    {
        SKRect bounds = path.Bounds;

        // 1. Directional lit gradient tone
        using var gradPaint = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Fill,
            Shader = SKShader.CreateLinearGradient(
                new SKPoint(bounds.Left, bounds.Top),
                new SKPoint(bounds.Right, bounds.Bottom),
                new[] { Lighten(baseColor, 0.10f), baseColor },
                null,
                SKShaderTileMode.Clamp)
        };
        canvas.DrawPath(path, gradPaint);

        // 2. Hard-edged cel shadow clipped inside path
        canvas.Save();
        canvas.ClipPath(path);
        using (var shadowPaint = SkiaTextureFactory.CreateFillPaint(shadowColor))
        {
            canvas.DrawRect(bounds.Left - 24f, bounds.Top - 24f, bounds.Width + 48f, bounds.Height + 48f, shadowPaint);
        }
        canvas.Translate(-shadowShiftX, -shadowShiftY);
        canvas.DrawPath(path, gradPaint);

        // 3. Optional deep graphic-novel noir core shadow wedge along bottom-right edge
        if (addNoirCoreShadow)
        {
            using var coreShadow = SkiaTextureFactory.CreateFillPaint(Darken(shadowColor, 0.38f).WithAlpha(135));
            canvas.Translate(shadowShiftX * 2.1f, shadowShiftY * 1.9f);
            canvas.DrawRect(bounds.Left + bounds.Width * 0.55f, bounds.Top - 10f, bounds.Width * 0.65f, bounds.Height + 30f, coreShadow);
        }
        canvas.Restore();

        // 4. Crisp neon directional rim highlight on lit left-top edge
        if (addRim)
        {
            canvas.Save();
            canvas.ClipPath(path);
            using var rimPaint = new SKPaint
            {
                Color = rimColor.WithAlpha(145),
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 4.5f
            };
            canvas.Translate(3.0f, 2.0f);
            canvas.DrawPath(path, rimPaint);
            canvas.Restore();
        }

        // 5. Bold graphic-novel silhouette ink contour
        if (inkWidth > 0f)
        {
            using var ink = SkiaTextureFactory.CreateInkPaint(inkWidth, new SKColor(8, 11, 20));
            canvas.DrawPath(path, ink);
        }
    }

    public static void DrawConnectedLimb(
        SKCanvas canvas,
        SKPoint shoulder,
        SKPoint elbow,
        SKPoint wrist,
        float upperR,
        float elbowR,
        float wristR,
        SKColor upperFill,
        SKColor upperShadow,
        SKColor forearmFill,
        SKColor forearmShadow,
        SKColor rimColor,
        bool isCyberForearm = false,
        bool hasGiantRuneCuff = false,
        bool isTacticalSleeve = false)
    {
        // Compute joint vectors and perpendicular normals
        SKPoint dir1 = Normalize(new SKPoint(elbow.X - shoulder.X, elbow.Y - shoulder.Y));
        SKPoint dir2 = Normalize(new SKPoint(wrist.X - elbow.X, wrist.Y - elbow.Y));
        SKPoint n1 = new(-dir1.Y, dir1.X);
        SKPoint n2 = new(-dir2.Y, dir2.X);
        SKPoint nMid = Normalize(new SKPoint(n1.X + n2.X, n1.Y + n2.Y));
        if (MathF.Abs(nMid.X) < 0.001f && MathF.Abs(nMid.Y) < 0.001f) nMid = n1;

        SKPoint sOut = new(shoulder.X + n1.X * upperR, shoulder.Y + n1.Y * upperR);
        SKPoint sIn = new(shoulder.X - n1.X * upperR, shoulder.Y - n1.Y * upperR);
        SKPoint eOut = new(elbow.X + nMid.X * elbowR, elbow.Y + nMid.Y * elbowR);
        SKPoint eIn = new(elbow.X - nMid.X * elbowR, elbow.Y - nMid.Y * elbowR);
        SKPoint wOut = new(wrist.X + n2.X * wristR, wrist.Y + n2.Y * wristR);
        SKPoint wIn = new(wrist.X - n2.X * wristR, wrist.Y - n2.Y * wristR);

        // Full continuous connected sleeve/arm path from Shoulder -> Elbow -> Wrist
        using var fullArm = new SKPath();
        fullArm.MoveTo(sOut);
        fullArm.QuadTo(
            (sOut.X + eOut.X) * 0.5f + n1.X * 4f,
            (sOut.Y + eOut.Y) * 0.5f + n1.Y * 4f,
            eOut.X,
            eOut.Y);
        fullArm.QuadTo(
            (eOut.X + wOut.X) * 0.5f + n2.X * 2f,
            (eOut.Y + wOut.Y) * 0.5f + n2.Y * 2f,
            wOut.X,
            wOut.Y);
        fullArm.LineTo(wIn);
        fullArm.QuadTo(
            (wIn.X + eIn.X) * 0.5f - n2.X * 2f,
            (wIn.Y + eIn.Y) * 0.5f - n2.Y * 2f,
            eIn.X,
            eIn.Y);
        fullArm.QuadTo(
            (eIn.X + sIn.X) * 0.5f - n1.X * 3f,
            (eIn.Y + sIn.Y) * 0.5f - n1.Y * 3f,
            sIn.X,
            sIn.Y);
        fullArm.Close();

        if (isCyberForearm)
        {
            // Rolled trench sleeve on upper arm + exposed articulated titanium forearm
            FillCelShadedPath(canvas, fullArm, forearmFill, forearmShadow, rimColor, 4.4f, 8f, 5f);

            using var upperSleeve = new SKPath();
            upperSleeve.MoveTo(sOut);
            upperSleeve.LineTo(eOut.X + dir2.X * 14f, eOut.Y + dir2.Y * 14f);
            upperSleeve.LineTo(eIn.X + dir2.X * 14f, eIn.Y + dir2.Y * 14f);
            upperSleeve.LineTo(sIn);
            upperSleeve.Close();
            FillCelShadedPath(canvas, upperSleeve, upperFill, upperShadow, rimColor, 4.2f, 9f, 5f);

            // Cybernetic forearm seam & glowing cyan piston dot
            using var seam = SkiaTextureFactory.CreateInkPaint(2.2f, new SKColor(18, 26, 38));
            canvas.DrawLine(elbow.X, elbow.Y, wrist.X, wrist.Y, seam);
            using var glowDot = SkiaTextureFactory.CreateFillPaint(rimColor);
            canvas.DrawCircle(elbow.X + dir2.X * 18f, elbow.Y + dir2.Y * 18f, 4.2f, glowDot);
            using var seamRim = SkiaTextureFactory.CreateInkPaint(2.2f, rimColor);
            canvas.DrawLine(
                (elbow.X + wrist.X) * 0.5f + n2.X * (wristR * 0.6f),
                (elbow.Y + wrist.Y) * 0.5f + n2.Y * (wristR * 0.6f),
                (elbow.X + wrist.X) * 0.5f - n2.X * (wristR * 0.6f),
                (elbow.Y + wrist.Y) * 0.5f - n2.Y * (wristR * 0.6f),
                seamRim);
        }
        else
        {
            FillCelShadedPath(canvas, fullArm, upperFill, upperShadow, rimColor, 4.4f, 9f, 5f);
        }

        // Crisp elbow fabric crease fold lines
        using var crease = SkiaTextureFactory.CreateInkPaint(2.4f, new SKColor(12, 16, 26, 185));
        canvas.DrawLine(
            elbow.X - nMid.X * (elbowR * 0.45f),
            elbow.Y - nMid.Y * (elbowR * 0.45f),
            elbow.X + nMid.X * (elbowR * 0.25f),
            elbow.Y + nMid.Y * (elbowR * 0.25f),
            crease);

        // Wrist cuff / Bram Giant Hospital rune band / Tactical sleeve cuff
        SKPoint cuffCenter = new(wrist.X - dir2.X * 10f, wrist.Y - dir2.Y * 10f);
        float cuffAngleDeg = MathF.Atan2(dir2.Y, dir2.X) * 180f / MathF.PI;
        canvas.Save();
        canvas.Translate(cuffCenter.X, cuffCenter.Y);
        canvas.RotateDegrees(cuffAngleDeg);

        if (hasGiantRuneCuff)
        {
            using var band = new SKPath();
            band.AddRoundRect(new SKRect(-12f, -wristR - 3f, 10f, wristR + 3f), 4f, 4f);
            FillCelShadedPath(canvas, band, new SKColor(58, 44, 38), new SKColor(28, 20, 18), rimColor, 3.0f, 3f, 2f, addNoirCoreShadow: false);

            using var rune = SkiaTextureFactory.CreateInkPaint(2.4f, new SKColor(255, 168, 68));
            canvas.DrawLine(-4f, -wristR + 2f, 2f, wristR - 2f, rune);
            canvas.DrawLine(2f, -wristR + 3f, -4f, wristR - 3f, rune);
        }
        else if (isTacticalSleeve)
        {
            using var band = new SKPath();
            band.AddRoundRect(new SKRect(-9f, -wristR - 2f, 8f, wristR + 2f), 3f, 3f);
            FillCelShadedPath(canvas, band, forearmFill, forearmShadow, rimColor, 2.8f, 3f, 2f, addNoirCoreShadow: false);
        }
        canvas.Restore();
    }

    public static void DrawAttachedHand(
        SKCanvas canvas,
        SKPoint wrist,
        float angleDeg,
        HandPoseStyle style,
        SKColor fill,
        SKColor shadow,
        SKColor rimColor,
        bool isMechanical,
        bool hasClaws,
        bool hasFingerlessGlove,
        float scale = 1f)
    {
        canvas.Save();
        canvas.Translate(wrist.X, wrist.Y);
        canvas.RotateDegrees(angleDeg);
        canvas.Scale(scale);

        SKColor palmCol = hasFingerlessGlove ? new SKColor(34, 40, 56) : fill;
        SKColor palmShad = hasFingerlessGlove ? new SKColor(18, 22, 32) : shadow;

        // Overlap wrist cleanly with palm base so zero gap is possible
        using var palm = new SKPath();
        palm.AddRoundRect(new SKRect(-15f, -24f, 15f, 10f), 6f, 6f);
        FillCelShadedPath(canvas, palm, palmCol, palmShad, rimColor, 3.2f, 4f, 3f, addNoirCoreShadow: false);

        if (style == HandPoseStyle.Fist || style == HandPoseStyle.GripWeapon)
        {
            // Curled knuckles + locked thumb
            for (int f = 0; f < 4; f++)
            {
                float fx = -13f + f * 7.2f;
                using var kn = new SKPath();
                kn.AddRoundRect(new SKRect(fx, -33f, fx + 6.5f, -19f), 3f, 3f);
                FillCelShadedPath(canvas, kn, fill, shadow, rimColor, 2.4f, 2f, 2f, addRim: false, addNoirCoreShadow: false);
            }
            using var thumb = new SKPath();
            thumb.AddRoundRect(new SKRect(6f, -20f, 21f, -10f), 4f, 4f);
            FillCelShadedPath(canvas, thumb, fill, shadow, rimColor, 2.4f, 2f, 2f, addRim: false, addNoirCoreShadow: false);
        }
        else if (style == HandPoseStyle.PinchThink)
        {
            // Two extended expressive fingers + curled ring/pinky
            for (int f = 0; f < 2; f++)
            {
                float fx = -12f + f * 7.8f;
                using var finger = new SKPath();
                finger.AddRoundRect(new SKRect(fx, -44f, fx + 6.8f, -18f), 3f, 3f);
                FillCelShadedPath(canvas, finger, fill, shadow, rimColor, 2.4f, 2f, 2f, addRim: false, addNoirCoreShadow: false);
            }
            for (int f = 2; f < 4; f++)
            {
                float fx = -12f + f * 7.8f;
                using var curled = new SKPath();
                curled.AddRoundRect(new SKRect(fx, -31f, fx + 6.8f, -18f), 3f, 3f);
                FillCelShadedPath(canvas, curled, fill, shadow, rimColor, 2.2f, 2f, 2f, addRim: false, addNoirCoreShadow: false);
            }
            using var thumb = new SKPath();
            thumb.AddRoundRect(new SKRect(11f, -24f, 24f, -13f), 4f, 4f);
            FillCelShadedPath(canvas, thumb, fill, shadow, rimColor, 2.4f, 2f, 2f, addRim: false, addNoirCoreShadow: false);
        }
        else
        {
            // OpenSplayed / Relaxed / ClawSpell: 4 distinct articulated fingers + thumb
            float spreadFan = style == HandPoseStyle.OpenSplayed || style == HandPoseStyle.ClawSpell ? 4.5f : 1.2f;
            float fingerLen = style == HandPoseStyle.Relaxed ? 20f : 24f;
            for (int f = 0; f < 4; f++)
            {
                float fx = -13f + f * 7.5f;
                float tiltF = (f - 1.5f) * spreadFan;
                canvas.Save();
                canvas.Translate(fx + 3.4f, -20f);
                canvas.RotateDegrees(tiltF);

                using var finger = new SKPath();
                finger.AddRoundRect(new SKRect(-3.4f, -fingerLen, 3.4f, 2f), 3f, 3f);
                FillCelShadedPath(canvas, finger, fill, shadow, rimColor, 2.3f, 2f, 2f, addRim: false, addNoirCoreShadow: false);

                if (hasClaws)
                {
                    using var claw = new SKPath();
                    claw.MoveTo(-2.8f, -fingerLen + 1f);
                    claw.LineTo(0f, -fingerLen - 8f);
                    claw.LineTo(2.8f, -fingerLen + 1f);
                    claw.Close();
                    using var clawPaint = SkiaTextureFactory.CreateFillPaint(new SKColor(224, 218, 232));
                    using var clawInk = SkiaTextureFactory.CreateInkPaint(1.8f);
                    canvas.DrawPath(claw, clawPaint);
                    canvas.DrawPath(claw, clawInk);
                }
                canvas.Restore();
            }

            using var thumb = new SKPath();
            thumb.AddRoundRect(new SKRect(11f, -18f, 25f, -8f), 4f, 4f);
            FillCelShadedPath(canvas, thumb, fill, shadow, rimColor, 2.4f, 2f, 2f, addRim: false, addNoirCoreShadow: false);
        }

        if (isMechanical)
        {
            using var seam = SkiaTextureFactory.CreateInkPaint(2.0f, new SKColor(18, 24, 34));
            canvas.DrawLine(-11f, -8f, 11f, -8f, seam);
            using var node = SkiaTextureFactory.CreateFillPaint(rimColor);
            canvas.DrawCircle(0f, -4f, 3.8f, node);
        }

        canvas.Restore();
    }

    public static SKPath CreateSculptedHeadPath(float width, float height, bool ruggedJaw)
    {
        float hw = width * 0.5f;
        float hh = height * 0.5f;
        float cheekX = ruggedJaw ? hw * 0.96f : hw * 0.89f;
        float jawX = ruggedJaw ? hw * 0.80f : hw * 0.60f;
        float chinW = ruggedJaw ? hw * 0.26f : hw * 0.13f;

        var path = new SKPath();
        path.MoveTo(0f, -hh);
        path.CubicTo(hw * 0.74f, -hh, hw, -hh * 0.50f, hw * 0.98f, -hh * 0.04f);
        path.LineTo(cheekX, hh * 0.24f);
        path.CubicTo(cheekX * 0.96f, hh * 0.52f, jawX, hh * 0.74f, chinW, hh * 0.97f);
        path.QuadTo(0f, hh * 1.03f, -chinW, hh * 0.97f);
        path.CubicTo(-jawX, hh * 0.74f, -cheekX * 0.96f, hh * 0.52f, -cheekX, hh * 0.24f);
        path.LineTo(-hw * 0.98f, -hh * 0.04f);
        path.CubicTo(-hw, -hh * 0.50f, -hw * 0.74f, -hh, 0f, -hh);
        path.Close();
        return path;
    }

    public static void DrawNoirFaceShadows(SKCanvas canvas, SKPath headPath, float headW, float headH, SKColor skinShadow)
    {
        // Angular graphic-novel cheek/temple cel shadow + under-brow shadow
        canvas.Save();
        canvas.ClipPath(headPath);

        using var cheekShadow = SkiaTextureFactory.CreateFillPaint(skinShadow.WithAlpha(165));
        using var wedge = new SKPath();
        float hw = headW * 0.5f;
        float hh = headH * 0.5f;
        wedge.MoveTo(hw * 0.28f, -hh * 0.45f);
        wedge.LineTo(hw * 1.05f, -hh * 0.45f);
        wedge.LineTo(hw * 1.05f, hh * 1.05f);
        wedge.LineTo(hw * 0.12f, hh * 1.05f);
        wedge.LineTo(hw * 0.52f, hh * 0.34f);
        wedge.LineTo(hw * 0.62f, 2f);
        wedge.Close();
        canvas.DrawPath(wedge, cheekShadow);

        // Subtle left-cheekbone angular ink accent
        using var boneShade = SkiaTextureFactory.CreateFillPaint(skinShadow.WithAlpha(95));
        using var leftWedge = new SKPath();
        leftWedge.MoveTo(-hw, hh * 0.16f);
        leftWedge.LineTo(-hw * 0.48f, hh * 0.38f);
        leftWedge.LineTo(-hw * 0.26f, hh * 0.98f);
        leftWedge.LineTo(-hw, hh * 0.98f);
        leftWedge.Close();
        canvas.DrawPath(leftWedge, boneShade);

        canvas.Restore();
    }

    public static void DrawNoirGraphicFace(
        SKCanvas canvas,
        CharacterPose pose,
        SKColor irisColor,
        SKColor skinShadow,
        SKColor browColor,
        bool hasCyberRightEye,
        bool isSlitPupil,
        bool isDigitalGlow,
        SKColor accentColor,
        bool isLupineSnout = false)
    {
        // 1. Sharp angular nose bridge + hard cel shadow wedge (graphic novel ink style)
        using var noseInk = SkiaTextureFactory.CreateInkPaint(2.8f, new SKColor(18, 16, 24));
        using var noseShade = SkiaTextureFactory.CreateFillPaint(skinShadow.WithAlpha(195));
        using (var ns = new SKPath())
        {
            ns.MoveTo(2f, -16f);
            ns.LineTo(9f, 22f);
            ns.LineTo(-2f, 26f);
            ns.LineTo(-4f, 18f);
            ns.Close();
            canvas.DrawPath(ns, noseShade);
        }
        canvas.DrawLine(-1f, -12f, -3f, 21f, noseInk);
        canvas.DrawLine(-3f, 21f, 5f, 24f, noseInk);

        if (isLupineSnout)
        {
            // Distinct sharp lupine dark nose pad for Fenris
            using var wolfNose = new SKPath();
            wolfNose.MoveTo(-7f, 17f);
            wolfNose.LineTo(7f, 17f);
            wolfNose.LineTo(0f, 26f);
            wolfNose.Close();
            using var wnPaint = SkiaTextureFactory.CreateFillPaint(new SKColor(22, 18, 28));
            canvas.DrawPath(wolfNose, wnPaint);
        }

        // 2. Sculpted Sharp Graphic-Novel Eyes (NO googly white circles)
        float eyeY = -14f;
        float eyeDist = 29f;
        DrawSculptedNoirEye(canvas, -eyeDist, eyeY, isRightSide: false, pose, irisColor, isCyber: false, isSlitPupil, isDigitalGlow, accentColor);
        DrawSculptedNoirEye(canvas, eyeDist, eyeY, isRightSide: true, pose, irisColor, isCyber: hasCyberRightEye, isSlitPupil, isDigitalGlow, accentColor);

        // 3. Tapered Heavy Polygon Eyebrows
        DrawTaperedBrows(canvas, eyeDist, eyeY, pose, browColor);

        // 4. Sculpted Noir Mouths + Hard Lower Lip Shadow Wedge (ZERO 'O' mouths)
        DrawNoirMouth(canvas, pose, skinShadow);
    }

    private static void DrawSculptedNoirEye(
        SKCanvas canvas,
        float cx,
        float cy,
        bool isRightSide,
        CharacterPose pose,
        SKColor irisColor,
        bool isCyber,
        bool isSlitPupil,
        bool isDigitalGlow,
        SKColor accentColor)
    {
        // Narrower, sharp graphic-novel aperture so iris is cleanly clipped top & bottom by lids
        float halfW = 19f;
        float halfH = pose switch
        {
            CharacterPose.Surprised => 8.2f,
            CharacterPose.Serious or CharacterPose.Action => 5.4f,
            CharacterPose.Smirk => isRightSide ? 5.8f : 6.8f,
            _ => 6.6f
        };

        float innerDrop = (pose == CharacterPose.Serious || pose == CharacterPose.Action) ? 4.2f : 1.8f;
        float outerLift = pose == CharacterPose.Surprised ? 2.5f : 3.2f;

        float xIn = isRightSide ? cx - halfW : cx + halfW;
        float xOut = isRightSide ? cx + halfW : cx - halfW;

        // Sharp angular eye polygon / Bézier slit
        using var eyeAperture = new SKPath();
        eyeAperture.MoveTo(xIn, cy + innerDrop);
        eyeAperture.LineTo(cx, cy - halfH);
        eyeAperture.LineTo(xOut, cy - outerLift);
        eyeAperture.QuadTo(cx, cy + halfH * 1.15f, xIn, cy + innerDrop);
        eyeAperture.Close();

        if (isCyber)
        {
            // Integrated mechanical ocular visor lens
            using var darkHousing = SkiaTextureFactory.CreateFillPaint(new SKColor(10, 16, 26));
            canvas.DrawPath(eyeAperture, darkHousing);

            canvas.Save();
            canvas.ClipPath(eyeAperture);
            using var reticle = SkiaTextureFactory.CreateInkPaint(2.6f, accentColor);
            canvas.DrawCircle(cx, cy, 7.2f, reticle);
            using var core = SkiaTextureFactory.CreateFillPaint(SKColors.White);
            canvas.DrawCircle(cx, cy, 2.8f, core);
            canvas.Restore();
        }
        else
        {
            using var sclera = SkiaTextureFactory.CreateFillPaint(isDigitalGlow ? new SKColor(212, 250, 244) : new SKColor(240, 244, 250));
            canvas.DrawPath(eyeAperture, sclera);

            canvas.Save();
            canvas.ClipPath(eyeAperture);

            // Deep upper eyelid cast shadow covering top 42% of sclera
            using (var lidShadow = SkiaTextureFactory.CreateFillPaint(new SKColor(115, 130, 160, 130)))
            {
                canvas.DrawRect(cx - halfW - 4f, cy - halfH - 4f, halfW * 2f + 8f, halfH * 0.92f + 4f, lidShadow);
            }

            float lookShift = pose == CharacterPose.Thinking ? -3.4f : 0.4f;
            // Iris radius intentionally >= halfH so lids clip top & bottom cleanly!
            float irisR = pose == CharacterPose.Surprised ? 7.6f : 8.8f;

            using var irisGrad = new SKPaint
            {
                IsAntialias = true,
                Style = SKPaintStyle.Fill,
                Shader = SKShader.CreateLinearGradient(
                    new SKPoint(cx + lookShift, cy - irisR),
                    new SKPoint(cx + lookShift, cy + irisR),
                    new[] { Darken(irisColor, 0.48f), irisColor, Lighten(irisColor, 0.32f) },
                    null,
                    SKShaderTileMode.Clamp)
            };
            canvas.DrawCircle(cx + lookShift, cy + 0.5f, irisR, irisGrad);

            using var irisRim = SkiaTextureFactory.CreateInkPaint(1.5f, Darken(irisColor, 0.55f));
            canvas.DrawCircle(cx + lookShift, cy + 0.5f, irisR, irisRim);

            using var pupil = SkiaTextureFactory.CreateFillPaint(new SKColor(8, 12, 20));
            if (isSlitPupil)
            {
                canvas.DrawOval(cx + lookShift, cy + 0.5f, 2.2f, irisR * 0.85f, pupil);
            }
            else
            {
                canvas.DrawCircle(cx + lookShift, cy + 0.5f, irisR * 0.46f, pupil);
            }

            // Crisp twin catchlights
            using var spec = SkiaTextureFactory.CreateFillPaint(SKColors.White);
            canvas.DrawCircle(cx + lookShift - 3.2f, cy - 2.6f, 2.3f, spec);
            canvas.DrawCircle(cx + lookShift + 2.6f, cy + 2.2f, 1.2f, spec);

            canvas.Restore();
        }

        // Bold winged upper lash line + delicate upper eyelid fold
        float flareX = isRightSide ? 6f : -6f;
        using var lashInk = SkiaTextureFactory.CreateInkPaint(5.4f, new SKColor(8, 11, 20));
        using var upperLash = new SKPath();
        upperLash.MoveTo(xIn, cy + innerDrop);
        upperLash.LineTo(cx, cy - halfH);
        upperLash.LineTo(xOut + flareX, cy - outerLift - 2.5f);
        canvas.DrawPath(upperLash, lashInk);

        using var creaseInk = SkiaTextureFactory.CreateInkPaint(1.8f, new SKColor(28, 30, 44, 165));
        canvas.DrawLine(cx - halfW * 0.55f, cy - halfH - 5f, cx + halfW * 0.55f, cy - halfH - 5f, creaseInk);

        using var lowerRim = SkiaTextureFactory.CreateInkPaint(2.2f, new SKColor(24, 28, 42, 210));
        using var lower = new SKPath();
        lower.MoveTo(xIn + (isRightSide ? 4f : -4f), cy + innerDrop + 1f);
        lower.QuadTo(cx, cy + halfH * 1.15f, xOut - (isRightSide ? 3f : -3f), cy - outerLift + 3f);
        canvas.DrawPath(lower, lowerRim);
    }

    private static void DrawTaperedBrows(SKCanvas canvas, float eyeDist, float eyeY, CharacterPose pose, SKColor browColor)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            float bxIn = side * (eyeDist - 16f);
            float bxOut = side * (eyeDist + 20f);
            float byIn, byOut;

            switch (pose)
            {
                case CharacterPose.Serious:
                case CharacterPose.Action:
                    byIn = eyeY - 11f;
                    byOut = eyeY - 24f;
                    break;
                case CharacterPose.Smirk:
                    byIn = side > 0 ? eyeY - 24f : eyeY - 17f;
                    byOut = side > 0 ? eyeY - 21f : eyeY - 20f;
                    break;
                case CharacterPose.Surprised:
                    byIn = eyeY - 27f;
                    byOut = eyeY - 24f;
                    break;
                case CharacterPose.Thinking:
                    byIn = side > 0 ? eyeY - 16f : eyeY - 22f;
                    byOut = side > 0 ? eyeY - 19f : eyeY - 18f;
                    break;
                default:
                    byIn = eyeY - 18f;
                    byOut = eyeY - 21f;
                    break;
            }

            using var brow = new SKPath();
            brow.MoveTo(bxIn, byIn - 3.4f);
            brow.LineTo((bxIn + bxOut) * 0.5f, (byIn + byOut) * 0.5f - 4.6f);
            brow.LineTo(bxOut, byOut);
            brow.LineTo((bxIn + bxOut) * 0.5f, (byIn + byOut) * 0.5f + 0.8f);
            brow.LineTo(bxIn, byIn + 2.8f);
            brow.Close();

            using var fill = SkiaTextureFactory.CreateFillPaint(browColor);
            using var ink = SkiaTextureFactory.CreateInkPaint(1.6f, new SKColor(8, 11, 20));
            canvas.DrawPath(brow, fill);
            canvas.DrawPath(brow, ink);
        }
    }

    private static void DrawNoirMouth(SKCanvas canvas, CharacterPose pose, SKColor skinShadow)
    {
        using var lipShadow = SkiaTextureFactory.CreateFillPaint(skinShadow.WithAlpha(185));
        using var mouthInk = SkiaTextureFactory.CreateInkPaint(3.2f, new SKColor(22, 16, 22));

        // Crisp angular lower-lip shadow wedge
        using var wedge = new SKPath();
        wedge.MoveTo(-9f, 49f);
        wedge.LineTo(9f, 49f);
        wedge.LineTo(0f, 55f);
        wedge.Close();
        canvas.DrawPath(wedge, lipShadow);

        switch (pose)
        {
            case CharacterPose.Smirk:
                using (var m = new SKPath())
                {
                    m.MoveTo(-13f, 44f);
                    m.QuadTo(6f, 46f, 20f, 35f);
                    canvas.DrawPath(m, mouthInk);
                    canvas.DrawLine(17f, 34f, 22f, 37f, mouthInk);
                }
                break;

            case CharacterPose.Surprised:
                // Sharp tense parted grimace (slanted narrow angular gap — NO 'O' circle!)
                using (var tense = new SKPath())
                {
                    tense.MoveTo(-13f, 43f);
                    tense.LineTo(0f, 40f);
                    tense.LineTo(14f, 43f);
                    tense.LineTo(10f, 49f);
                    tense.LineTo(-10f, 49f);
                    tense.Close();
                    using var cavity = SkiaTextureFactory.CreateFillPaint(new SKColor(48, 20, 28));
                    canvas.DrawPath(tense, cavity);
                    using var teeth = SkiaTextureFactory.CreateFillPaint(new SKColor(232, 238, 245));
                    canvas.DrawRect(-9f, 41f, 18f, 3f, teeth);
                    canvas.DrawPath(tense, mouthInk);
                }
                break;

            case CharacterPose.Action:
                // Fierce bared-teeth grit
                using (var grit = new SKPath())
                {
                    grit.MoveTo(-16f, 41f);
                    grit.LineTo(16f, 39f);
                    grit.LineTo(14f, 49f);
                    grit.LineTo(-14f, 49f);
                    grit.Close();
                    using var teeth = SkiaTextureFactory.CreateFillPaint(new SKColor(236, 240, 246));
                    canvas.DrawPath(grit, teeth);
                    canvas.DrawPath(grit, mouthInk);
                    canvas.DrawLine(-14f, 45f, 14f, 44f, mouthInk);
                }
                break;

            case CharacterPose.Thinking:
                canvas.DrawLine(-10f, 44f, 9f, 42f, mouthInk);
                break;

            case CharacterPose.Serious:
                canvas.DrawLine(-14f, 44f, 14f, 43f, mouthInk);
                break;

            default:
                using (var neutral = new SKPath())
                {
                    neutral.MoveTo(-13f, 43f);
                    neutral.QuadTo(0f, 46f, 13f, 42f);
                    canvas.DrawPath(neutral, mouthInk);
                }
                break;
        }
    }

    public static void DrawCyberPistol(SKCanvas canvas, float gripX, float gripY, SKColor accent)
    {
        canvas.Save();
        canvas.Translate(gripX, gripY);
        canvas.RotateDegrees(-6f);

        // Tactical grip
        using (var grip = new SKPath())
        {
            grip.MoveTo(-16f, 2f);
            grip.LineTo(6f, 2f);
            grip.LineTo(-2f, 46f);
            grip.LineTo(-24f, 44f);
            grip.Close();
            FillCelShadedPath(canvas, grip, new SKColor(38, 44, 58), new SKColor(18, 22, 32), accent, 3.2f, 4f, 3f);
        }

        // Trigger guard
        using var guard = SkiaTextureFactory.CreateInkPaint(3.2f, new SKColor(14, 18, 28));
        canvas.DrawLine(6f, 10f, 22f, 24f, guard);
        canvas.DrawLine(22f, 24f, 2f, 24f, guard);

        // Heavy-frame slide & compensated muzzle
        using (var slide = new SKPath())
        {
            slide.MoveTo(-26f, -18f);
            slide.LineTo(86f, -18f);
            slide.LineTo(92f, -6f);
            slide.LineTo(84f, 11f);
            slide.LineTo(-22f, 11f);
            slide.Close();
            FillCelShadedPath(canvas, slide, new SKColor(82, 96, 118), new SKColor(34, 42, 58), accent, 3.6f, 5f, 3f);
        }

        // Cyan rail & muzzle dot
        using var glow = SkiaTextureFactory.CreateFillPaint(accent);
        canvas.DrawRoundRect(new SKRect(14f, -3f, 72f, 3f), 2f, 2f, glow);
        canvas.DrawCircle(82f, -15f, 4.2f, glow);
        canvas.Restore();
    }

    public static void DrawArcTaserBaton(SKCanvas canvas, float handX, float handY, SKColor arcColor)
    {
        canvas.Save();
        canvas.Translate(handX, handY);
        canvas.RotateDegrees(-36f);

        using (var handle = new SKPath())
        {
            handle.AddRoundRect(new SKRect(-10f, -18f, 10f, 40f), 4f, 4f);
            FillCelShadedPath(canvas, handle, new SKColor(34, 42, 60), new SKColor(16, 20, 32), arcColor, 3.2f, 4f, 2f);
        }

        using (var shaft = new SKPath())
        {
            shaft.AddRoundRect(new SKRect(-7.5f, -128f, 7.5f, -16f), 3f, 3f);
            FillCelShadedPath(canvas, shaft, new SKColor(78, 92, 118), new SKColor(32, 40, 56), arcColor, 3.2f, 4f, 2f);
        }

        // Capacitor rings
        using var capGlow = SkiaTextureFactory.CreateFillPaint(arcColor);
        canvas.DrawRect(-9f, -52f, 18f, 5f, capGlow);
        canvas.DrawRect(-9f, -92f, 18f, 5f, capGlow);

        // Twin prong emitters + intense jagged cyan lightning arcs
        using var metal = SkiaTextureFactory.CreateFillPaint(new SKColor(218, 232, 248));
        canvas.DrawRect(-10f, -146f, 5f, 20f, metal);
        canvas.DrawRect(5f, -146f, 5f, 20f, metal);

        using var glowHalo = SkiaTextureFactory.CreateFillPaint(arcColor.WithAlpha(110));
        canvas.DrawCircle(0f, -144f, 34f, glowHalo);

        using var arcPaint = SkiaTextureFactory.CreateInkPaint(4.2f, arcColor);
        using var arcCore = SkiaTextureFactory.CreateInkPaint(1.8f, SKColors.White);
        using var bolt = new SKPath();
        bolt.MoveTo(-14f, -142f);
        bolt.LineTo(8f, -162f);
        bolt.LineTo(-10f, -172f);
        bolt.LineTo(16f, -190f);
        canvas.DrawPath(bolt, arcPaint);
        canvas.DrawPath(bolt, arcCore);

        using var bolt2 = new SKPath();
        bolt2.MoveTo(10f, -140f);
        bolt2.LineTo(24f, -156f);
        bolt2.LineTo(14f, -168f);
        canvas.DrawPath(bolt2, arcPaint);
        canvas.DrawPath(bolt2, arcCore);

        canvas.Restore();
    }

    public static void DrawShrinkingCharm(SKCanvas canvas, float cx, float cy)
    {
        using var cord = SkiaTextureFactory.CreateInkPaint(5f, new SKColor(58, 38, 30));
        canvas.DrawLine(cx - 52f, cy - 72f, cx, cy, cord);
        canvas.DrawLine(cx + 52f, cy - 72f, cx, cy, cord);

        using var glow = SkiaTextureFactory.CreateFillPaint(new SKColor(255, 148, 64, 90));
        canvas.DrawCircle(cx, cy, 38f, glow);

        using (var bezel = new SKPath())
        {
            bezel.AddCircle(cx, cy, 24f);
            FillCelShadedPath(canvas, bezel, new SKColor(218, 162, 74), new SKColor(118, 72, 26), new SKColor(255, 224, 148), 3.4f, 5f, 3f);
        }

        using var gem = new SKPath();
        gem.MoveTo(cx, cy - 15f);
        gem.LineTo(cx + 12f, cy);
        gem.LineTo(cx, cy + 15f);
        gem.LineTo(cx - 12f, cy);
        gem.Close();
        FillCelShadedPath(canvas, gem, new SKColor(255, 178, 78), new SKColor(198, 78, 32), SKColors.White, 2.2f, 3f, 2f);
    }

    public static void DrawArcaneSigilCircle(SKCanvas canvas, float cx, float cy, float radius, SKColor color)
    {
        using var halo = SkiaTextureFactory.CreateFillPaint(color.WithAlpha(52));
        canvas.DrawCircle(cx, cy, radius * 1.18f, halo);

        using var outer = SkiaTextureFactory.CreateInkPaint(3.6f, color);
        using var inner = SkiaTextureFactory.CreateInkPaint(2.0f, SKColors.White.WithAlpha(220));
        canvas.DrawCircle(cx, cy, radius, outer);
        canvas.DrawCircle(cx, cy, radius * 0.72f, inner);

        for (int t = 0; t < 2; t++)
        {
            using var tri = new SKPath();
            float baseAng = t * MathF.PI / 3f;
            for (int v = 0; v < 3; v++)
            {
                float a = baseAng + v * (2f * MathF.PI / 3f);
                float px = cx + MathF.Cos(a) * radius * 0.92f;
                float py = cy + MathF.Sin(a) * radius * 0.92f;
                if (v == 0) tri.MoveTo(px, py);
                else tri.LineTo(px, py);
            }
            tri.Close();
            canvas.DrawPath(tri, outer);
        }
    }

    public static void DrawHoloDataCube(SKCanvas canvas, float cx, float cy, SKColor accent)
    {
        using var glow = SkiaTextureFactory.CreateFillPaint(accent.WithAlpha(78));
        canvas.DrawCircle(cx, cy, 46f, glow);

        using var line = SkiaTextureFactory.CreateInkPaint(3.2f, accent);
        using var core = SkiaTextureFactory.CreateInkPaint(1.5f, SKColors.White);
        canvas.DrawRect(cx - 24f, cy - 24f, 44f, 44f, line);
        canvas.DrawRect(cx - 10f, cy - 38f, 44f, 44f, line);
        canvas.DrawLine(cx - 24f, cy - 24f, cx - 10f, cy - 38f, core);
        canvas.DrawLine(cx + 20f, cy - 24f, cx + 34f, cy - 38f, core);
        canvas.DrawLine(cx + 20f, cy + 20f, cx + 34f, cy + 6f, core);
        canvas.DrawLine(cx - 24f, cy + 20f, cx - 10f, cy + 6f, core);
    }

    public static void DrawMooringHook(SKCanvas canvas, float hx, float hy, SKColor accent)
    {
        using var hook = new SKPath();
        hook.MoveTo(hx - 8f, hy + 20f);
        hook.LineTo(hx + 10f, hy - 94f);
        hook.CubicTo(hx + 16f, hy - 142f, hx + 68f, hy - 138f, hx + 56f, hy - 98f);
        hook.LineTo(hx + 38f, hy - 102f);
        hook.CubicTo(hx + 42f, hy - 118f, hx + 24f, hy - 116f, hx + 22f, hy - 90f);
        hook.LineTo(hx + 8f, hy + 22f);
        hook.Close();
        FillCelShadedPath(canvas, hook, new SKColor(136, 146, 162), new SKColor(58, 66, 80), accent, 3.6f, 5f, 3f);
    }

    public static void DrawEmberFlame(SKCanvas canvas, float cx, float cy)
    {
        using var outerFlame = new SKPath();
        outerFlame.MoveTo(cx, cy + 6f);
        outerFlame.CubicTo(cx - 34f, cy - 42f, cx - 18f, cy - 96f, cx + 12f, cy - 132f);
        outerFlame.CubicTo(cx + 42f, cy - 90f, cx + 44f, cy - 38f, cx, cy + 6f);
        outerFlame.Close();
        FillCelShadedPath(canvas, outerFlame, new SKColor(255, 118, 42), new SKColor(204, 44, 28), new SKColor(255, 240, 140), 2.8f, 4f, 3f);

        using var inner = new SKPath();
        inner.MoveTo(cx + 2f, cy - 2f);
        inner.CubicTo(cx - 14f, cy - 32f, cx - 4f, cy - 64f, cx + 10f, cy - 86f);
        inner.CubicTo(cx + 22f, cy - 58f, cx + 20f, cy - 28f, cx + 2f, cy - 2f);
        inner.Close();
        using var corePaint = SkiaTextureFactory.CreateFillPaint(new SKColor(255, 232, 130));
        canvas.DrawPath(inner, corePaint);
    }

    public static void DrawEmpWardLance(SKCanvas canvas, float hx, float hy, SKColor gold)
    {
        using var lance = new SKPath();
        lance.MoveTo(hx - 10f, hy + 52f);
        lance.LineTo(hx + 4f, hy - 160f);
        lance.LineTo(hx + 18f, hy + 52f);
        lance.Close();
        FillCelShadedPath(canvas, lance, new SKColor(28, 24, 38), new SKColor(12, 10, 18), gold, 3.2f, 4f, 3f);

        using var ring = SkiaTextureFactory.CreateInkPaint(2.8f, gold);
        canvas.DrawOval(hx + 4f, hy - 74f, 22f, 9f, ring);
    }

    private static SKPoint Normalize(SKPoint v)
    {
        float len = MathF.Sqrt(v.X * v.X + v.Y * v.Y);
        return len < 0.0001f ? new SKPoint(0f, 1f) : new SKPoint(v.X / len, v.Y / len);
    }
}
