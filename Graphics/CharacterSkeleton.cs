using SkiaSharp;

namespace ArcNull.Graphics;

public enum HandPoseStyle
{
    Relaxed = 0,
    Fist = 1,
    OpenSplayed = 2,
    GripWeapon = 3,
    PinchThink = 4,
    ClawSpell = 5
}

public readonly record struct SkeletonPose(
    SKPoint HeadCenter,
    float HeadTiltDeg,
    float HeadW,
    float HeadH,
    SKPoint NeckBase,
    float NeckHalfW,
    SKPoint ShoulderL,
    SKPoint ElbowL,
    SKPoint WristL,
    float HandLAngleDeg,
    HandPoseStyle HandLStyle,
    SKPoint ShoulderR,
    SKPoint ElbowR,
    SKPoint WristR,
    float HandRAngleDeg,
    HandPoseStyle HandRStyle,
    SKPoint WaistCenter,
    float TorsoLeanX,
    float ShoulderHalfW,
    float WaistHalfW,
    float HipHalfW,
    float UpperArmRadius,
    float ForearmRadius,
    float WristRadius);

public static class CharacterSkeleton
{
    public static SkeletonPose BuildPose(CharacterId id, CharacterPose pose, float cx, float baseY)
    {
        bool isBram = id == CharacterId.Bram;
        bool isLyra = id == CharacterId.OfficerLyra;
        bool isIgnis = id == CharacterId.Ignis;
        bool isKael = id == CharacterId.KaelVance;
        bool isBit = id == CharacterId.Bit;
        bool isFenris = id == CharacterId.Fenris;
        bool isVex = id == CharacterId.Vex;

        float headW = isBram ? 140f : (isLyra || isIgnis ? 120f : 124f);
        float headH = isBram ? 166f : (isLyra || isIgnis ? 148f : 154f);
        float neckHalfW = isBram ? 36f : (isLyra || isIgnis ? 26f : 28f); // ~45% of half-head / ~45% neck-to-head width ratio

        // Mandatory proportions: shoulder width 2.2x-2.6x head width (half-width = 1.1x-1.3x headW)
        float shoulderHalfW = isBram
            ? headW * 1.34f // ~188px half -> 376px full width (~2.68x headW)
            : (isLyra || isIgnis ? headW * 1.14f : headW * 1.22f); // 137..151px half (~2.28x..2.44x)

        float waistHalfW = shoulderHalfW * (isBram ? 0.80f : (isLyra || isIgnis ? 0.66f : 0.72f));
        float hipHalfW = shoulderHalfW * (isBram ? 0.98f : 0.92f);

        float upperArmR = isBram ? 31f : (isLyra || isIgnis ? 21f : 24f);
        float forearmR = isBram ? 25f : (isLyra || isIgnis ? 17f : 19f);
        float wristRad = isBram ? 17f : (isLyra || isIgnis ? 12f : 13.5f);

        float leanX = pose switch
        {
            CharacterPose.Serious => 12f,
            CharacterPose.Smirk => -10f,
            CharacterPose.Surprised => -18f,
            CharacterPose.Thinking => -8f,
            CharacterPose.Action => 24f,
            _ => 0f
        };

        float headTilt = pose switch
        {
            CharacterPose.Smirk => -6f,
            CharacterPose.Thinking => 7.5f,
            CharacterPose.Surprised => -4f,
            CharacterPose.Action => -5f,
            CharacterPose.Serious => 2f,
            _ => 0f
        };

        float shoulderDrop = pose == CharacterPose.Surprised ? -14f : (pose == CharacterPose.Action ? 8f : 0f);
        float shoulderBaseY = (isBram ? baseY - 418f : baseY - 404f) + shoulderDrop;
        float neckBaseY = shoulderBaseY - 26f;

        float headDrop = pose == CharacterPose.Surprised ? -10f : (pose == CharacterPose.Action ? 6f : 0f);
        SKPoint headCenter = new(cx + leanX * 1.08f, neckBaseY - headH * 0.5f - 28f + headDrop);
        SKPoint neckBase = new(cx + leanX * 0.75f, neckBaseY);
        SKPoint waistCenter = new(cx + leanX * 0.25f, baseY - 128f);

        // Asymmetric shoulder tilt for dynamic graphic-novel posture
        float sTiltL = pose == CharacterPose.Smirk ? 7f : (pose == CharacterPose.Action ? -6f : 0f);
        float sTiltR = pose == CharacterPose.Smirk ? -9f : (pose == CharacterPose.Action ? 10f : 0f);

        SKPoint shoulderL = new(cx - shoulderHalfW + 14f + leanX * 0.78f, shoulderBaseY + sTiltL);
        SKPoint shoulderR = new(cx + shoulderHalfW - 14f + leanX * 0.78f, shoulderBaseY + sTiltR);

        // Compute explicitly jointed arms per pose & character personality
        SKPoint elbowL, wristL, elbowR, wristR;
        float handAngleL, handAngleR;
        HandPoseStyle styleL, styleR;

        switch (pose)
        {
            case CharacterPose.Serious:
                // Left arm tense at side; right arm raised in alert guard / halt gesture
                elbowL = new SKPoint(shoulderL.X - 24f, shoulderL.Y + 148f);
                wristL = new SKPoint(shoulderL.X + 8f, shoulderL.Y + 278f);
                handAngleL = 172f;
                styleL = HandPoseStyle.Fist;

                elbowR = new SKPoint(shoulderR.X + 36f, shoulderR.Y + 126f);
                wristR = isLyra
                    ? new SKPoint(cx + 54f + leanX, shoulderR.Y + 48f)
                    : new SKPoint(cx + 68f + leanX, shoulderR.Y + 108f);
                handAngleR = isLyra ? -14f : -32f;
                styleR = isLyra ? HandPoseStyle.OpenSplayed : HandPoseStyle.Fist;
                break;

            case CharacterPose.Smirk:
                // Left hand tucked near coat pocket; right hand either on hip or gesturing coolly
                elbowL = new SKPoint(shoulderL.X - 28f, shoulderL.Y + 132f);
                wristL = new SKPoint(cx - waistHalfW - 4f, waistCenter.Y - 10f);
                handAngleL = 148f;
                styleL = HandPoseStyle.Relaxed;

                if (isLyra || isIgnis)
                {
                    elbowR = new SKPoint(shoulderR.X + 54f, shoulderR.Y + 114f);
                    wristR = new SKPoint(cx + waistHalfW + 6f, waistCenter.Y - 24f);
                    handAngleR = -132f;
                    styleR = HandPoseStyle.Relaxed;
                }
                else
                {
                    elbowR = new SKPoint(shoulderR.X + 34f, shoulderR.Y + 146f);
                    wristR = new SKPoint(shoulderR.X + 12f, shoulderR.Y + 225f);
                    handAngleR = -28f;
                    styleR = isFenris ? HandPoseStyle.ClawSpell : HandPoseStyle.Relaxed;
                }
                break;

            case CharacterPose.Surprised:
                // Sharp recoil: BOTH elbows bent tight, BOTH hands up defensively near chest/shoulders
                elbowL = new SKPoint(shoulderL.X - 42f, shoulderL.Y + 128f);
                wristL = new SKPoint(shoulderL.X - 18f, shoulderL.Y + 44f);
                handAngleL = -16f;
                styleL = HandPoseStyle.OpenSplayed;

                elbowR = new SKPoint(shoulderR.X + 42f, shoulderR.Y + 128f);
                wristR = new SKPoint(shoulderR.X + 18f, shoulderR.Y + 42f);
                handAngleR = 16f;
                styleR = HandPoseStyle.OpenSplayed;
                break;

            case CharacterPose.Thinking:
                // Left arm folded across ribs supporting right elbow; right hand physically raised to chin/neck/temple
                elbowR = new SKPoint(cx + 96f + leanX * 0.6f, shoulderR.Y + 138f);

                if (isKael || isBram)
                {
                    // Hand gripping back of neck/collar
                    wristR = new SKPoint(headCenter.X + 56f, headCenter.Y + headH * 0.44f);
                    handAngleR = -38f;
                }
                else if (isBit || isVex)
                {
                    // Fingertips resting against temple/jawline
                    wristR = new SKPoint(headCenter.X + 62f, headCenter.Y + 24f);
                    handAngleR = -22f;
                }
                else if (isIgnis)
                {
                    // Tapping curved horn / jawline
                    wristR = new SKPoint(headCenter.X + 60f, headCenter.Y - 6f);
                    handAngleR = -24f;
                }
                else
                {
                    // Lyra / Fenris: fingers resting on chin
                    wristR = new SKPoint(headCenter.X + 34f, headCenter.Y + headH * 0.46f);
                    handAngleR = -32f;
                }
                styleR = HandPoseStyle.PinchThink;

                elbowL = new SKPoint(shoulderL.X - 24f, shoulderL.Y + 148f);
                wristL = new SKPoint(elbowR.X - 22f, elbowR.Y - 8f);
                handAngleL = 62f;
                styleL = HandPoseStyle.Relaxed;
                break;

            case CharacterPose.Action:
                if (isKael)
                {
                    // Two-handed kinetic pistol grip
                    float targetX = MathF.Min(504f, shoulderR.X + 74f);
                    float targetY = shoulderR.Y + 58f;
                    elbowL = new SKPoint(cx - 28f, shoulderL.Y + 142f);
                    wristL = new SKPoint(targetX - 18f, targetY + 10f);
                    handAngleL = 62f;
                    styleL = HandPoseStyle.GripWeapon;

                    elbowR = new SKPoint(shoulderR.X + 18f, shoulderR.Y + 118f);
                    wristR = new SKPoint(targetX, targetY);
                    handAngleR = 72f;
                    styleR = HandPoseStyle.GripWeapon;
                }
                else if (isBit)
                {
                    // Both hands thrusting holographic data cube forward
                    elbowL = new SKPoint(shoulderL.X - 22f, shoulderL.Y + 132f);
                    wristL = new SKPoint(cx + 12f, shoulderL.Y + 86f);
                    handAngleL = 22f;
                    styleL = HandPoseStyle.OpenSplayed;

                    elbowR = new SKPoint(shoulderR.X + 34f, shoulderR.Y + 124f);
                    wristR = new SKPoint(cx + 102f, shoulderR.Y + 74f);
                    handAngleR = -18f;
                    styleR = HandPoseStyle.OpenSplayed;
                }
                else
                {
                    // Aggressive combat lunge: left arm braces back, right arm lunges forward with weapon/magic
                    elbowL = new SKPoint(shoulderL.X - 42f, shoulderL.Y + 118f);
                    wristL = new SKPoint(shoulderL.X - 28f, shoulderL.Y + 216f);
                    handAngleL = 165f;
                    styleL = isFenris ? HandPoseStyle.ClawSpell : HandPoseStyle.Fist;

                    float reachX = MathF.Min(548f, shoulderR.X + 94f);
                    elbowR = new SKPoint(shoulderR.X + 36f, shoulderR.Y + 112f);
                    wristR = new SKPoint(reachX, shoulderR.Y + 54f);
                    handAngleR = 54f;
                    styleR = isFenris || isIgnis ? HandPoseStyle.ClawSpell : HandPoseStyle.GripWeapon;
                }
                break;

            default: // Idle
                if (isVex)
                {
                    // Composed hands clasped cleanly in front
                    elbowL = new SKPoint(shoulderL.X - 22f, shoulderL.Y + 144f);
                    wristL = new SKPoint(cx - 24f, waistCenter.Y - 38f);
                    handAngleL = 112f;
                    styleL = HandPoseStyle.Relaxed;

                    elbowR = new SKPoint(shoulderR.X + 22f, shoulderR.Y + 144f);
                    wristR = new SKPoint(cx + 20f, waistCenter.Y - 36f);
                    handAngleR = -112f;
                    styleR = HandPoseStyle.Relaxed;
                }
                else
                {
                    elbowL = new SKPoint(shoulderL.X - 22f, shoulderL.Y + 150f);
                    wristL = new SKPoint(shoulderL.X - 6f, MathF.Min(baseY - 46f, shoulderL.Y + 292f));
                    handAngleL = 176f;
                    styleL = isFenris ? HandPoseStyle.ClawSpell : HandPoseStyle.Relaxed;

                    elbowR = new SKPoint(shoulderR.X + 26f, shoulderR.Y + 142f);
                    wristR = isLyra || isBram
                        ? new SKPoint(cx + waistHalfW + 8f, waistCenter.Y - 12f)
                        : new SKPoint(shoulderR.X + 6f, MathF.Min(baseY - 48f, shoulderR.Y + 286f));
                    handAngleR = isLyra || isBram ? -145f : -175f;
                    styleR = isFenris ? HandPoseStyle.ClawSpell : HandPoseStyle.Relaxed;
                }
                break;
        }

        return new SkeletonPose(
            headCenter,
            headTilt,
            headW,
            headH,
            neckBase,
            neckHalfW,
            shoulderL,
            elbowL,
            wristL,
            handAngleL,
            styleL,
            shoulderR,
            elbowR,
            wristR,
            handAngleR,
            styleR,
            waistCenter,
            leanX,
            shoulderHalfW,
            waistHalfW,
            hipHalfW,
            upperArmR,
            forearmR,
            wristRad);
    }
}
