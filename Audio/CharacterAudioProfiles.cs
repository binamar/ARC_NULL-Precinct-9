using ArcNull.Graphics;

namespace ArcNull.Audio;

public enum CharacterSfxKind
{
    KaelPistolDraw = 0,
    KaelCyberScan = 1,
    BitHoloBuzz = 2,
    LyraTaserCrackle = 3,
    BramHeavyStep = 4,
    BramCharmHum = 5,
    FenrisRuneCast = 6,
    IgnisWingFlare = 7,
    VexHaloEmp = 8
}

public readonly record struct MotifNote(
    float DelaySec,
    int MidiNote,
    float DurationSec,
    InstrumentVoice Voice,
    float Gain,
    float Pan);

public static class CharacterAudioProfiles
{
    private const float TwoPi = MathF.PI * 2f;

    public static float GetVoiceBlipDuration(CharacterId id) => id switch
    {
        CharacterId.Bram => 0.062f,
        CharacterId.Bit => 0.048f,
        CharacterId.Vex => 0.056f,
        _ => 0.046f
    };

    public static float SampleVoiceBlip(CharacterId id, float t)
    {
        switch (id)
        {
            case CharacterId.KaelVance:
            {
                // Crisp low-mid detective triangle + subtle cyber harmonic ping
                float f = 310f - t * 650f;
                float tri = 2f * MathF.Abs(2f * ((f * t) - MathF.Floor(f * t + 0.5f))) - 1f;
                float cyber = MathF.Sin(TwoPi * 1240f * t) * MathF.Exp(-t * 95f) * 0.25f;
                return (tri * 0.65f + cyber) * MathF.Exp(-t * 58f) * 0.34f;
            }
            case CharacterId.Bit:
            {
                // Playful dual-step digital FM chirp
                float stepFreq = t < 0.022f ? 780f : 980f;
                float mod = MathF.Sin(TwoPi * 390f * t) * 0.55f;
                float wave = MathF.Sin(TwoPi * stepFreq * t + mod);
                return wave * MathF.Exp(-t * 48f) * 0.28f;
            }
            case CharacterId.OfficerLyra:
            {
                // Sharp tactical high-mid sine-pulse
                float f = 610f + MathF.Sin(TwoPi * 35f * t) * 18f;
                float s = MathF.Sin(TwoPi * f * t);
                float over = MathF.Sin(TwoPi * f * 2f * t) * 0.22f;
                return (s * 0.8f + over) * MathF.Exp(-t * 62f) * 0.28f;
            }
            case CharacterId.Bram:
            {
                // Deep warm chesty sub-bass thump with filtered saw overtone
                float f = 148f - t * 280f;
                float sub = MathF.Sin(TwoPi * f * t);
                float body = MathF.Sin(TwoPi * (f * 2f) * t) * 0.32f;
                return (sub * 0.78f + body) * MathF.Exp(-t * 42f) * 0.42f;
            }
            case CharacterId.Fenris:
            {
                // Gritty formant-modulated pulse
                float f = 255f + MathF.Sin(TwoPi * 68f * t) * 28f;
                float p = ((f * t) % 1f) < 0.36f ? 0.75f : -0.75f;
                float body = MathF.Sin(TwoPi * f * t);
                return (body * 0.55f + p * 0.45f) * MathF.Exp(-t * 56f) * 0.30f;
            }
            case CharacterId.Ignis:
            {
                // Bright warm brass-like flame overtone blip
                float f = 430f + t * 520f;
                float a = MathF.Sin(TwoPi * f * t);
                float b = MathF.Sin(TwoPi * f * 1.5f * t) * 0.42f;
                return (a * 0.68f + b) * MathF.Exp(-t * 52f) * 0.30f;
            }
            case CharacterId.Vex:
            {
                // Silky metallic gold-wire bell blip
                float f = 510f;
                float fm = MathF.Sin(TwoPi * f * 2.756f * t) * MathF.Exp(-t * 50f) * 0.9f;
                return MathF.Sin(TwoPi * f * t + fm) * MathF.Exp(-t * 44f) * 0.29f;
            }
            default:
                return MathF.Sin(TwoPi * 520f * t) * MathF.Exp(-t * 60f) * 0.25f;
        }
    }

    public static void GetCharacterSfxSpec(CharacterSfxKind kind, out float durationSec, out Func<float, uint, float> sampler)
    {
        switch (kind)
        {
            case CharacterSfxKind.KaelPistolDraw:
                durationSec = 0.32f;
                sampler = (t, noiseSeed) =>
                {
                    // Mechanical slide click-clack + servo lock chirp
                    float slideA = t < 0.09f ? MathF.Sin(TwoPi * (900f - t * 3200f) * t) * MathF.Exp(-t * 42f) : 0f;
                    float slideB = (t >= 0.09f && t < 0.19f)
                        ? MathF.Sin(TwoPi * (1450f - (t - 0.09f) * 3800f) * (t - 0.09f)) * MathF.Exp(-(t - 0.09f) * 45f)
                        : 0f;
                    float lockBeep = t >= 0.18f
                        ? MathF.Sin(TwoPi * 1760f * (t - 0.18f)) * MathF.Exp(-(t - 0.18f) * 26f) * 0.42f
                        : 0f;
                    return (slideA * 0.65f + slideB * 0.7f + lockBeep) * 0.65f;
                };
                break;

            case CharacterSfxKind.KaelCyberScan:
                durationSec = 0.42f;
                sampler = (t, _) =>
                {
                    float sweepFreq = 580f + t * 2400f;
                    float sweep = MathF.Sin(TwoPi * sweepFreq * t) * MathF.Exp(-t * 6.5f) * 0.42f;
                    float pingA = (t >= 0.16f && t < 0.27f) ? MathF.Sin(TwoPi * 1320f * t) * MathF.Exp(-(t - 0.16f) * 28f) * 0.45f : 0f;
                    float pingB = t >= 0.27f ? MathF.Sin(TwoPi * 1980f * t) * MathF.Exp(-(t - 0.27f) * 24f) * 0.50f : 0f;
                    return (sweep + pingA + pingB) * 0.65f;
                };
                break;

            case CharacterSfxKind.BitHoloBuzz:
                durationSec = 0.36f;
                sampler = (t, noiseSeed) =>
                {
                    float n = DeterministicNoise(noiseSeed, t);
                    float carrier = MathF.Sin(TwoPi * (t < 0.12f ? 660f : (t < 0.22f ? 990f : 1320f)) * t);
                    float mod = MathF.Sin(TwoPi * 52f * t);
                    float shimmer = carrier * (0.65f + 0.35f * mod) * MathF.Exp(-t * 7.5f);
                    float staticHiss = n * MathF.Exp(-t * 16f) * 0.16f;
                    return (shimmer * 0.65f + staticHiss) * 0.62f;
                };
                break;

            case CharacterSfxKind.LyraTaserCrackle:
                durationSec = 0.38f;
                sampler = (t, noiseSeed) =>
                {
                    float n = DeterministicNoise(noiseSeed, t);
                    float pulseGate = MathF.Sin(TwoPi * 38f * t) > -0.15f ? 1f : 0.25f;
                    float arc = MathF.Sin(TwoPi * (320f + MathF.Sin(TwoPi * 88f * t) * 190f) * t);
                    float snap = (arc * 0.55f + n * 0.55f) * pulseGate * MathF.Exp(-t * 7.2f);
                    return snap * 0.68f;
                };
                break;

            case CharacterSfxKind.BramHeavyStep:
                durationSec = 0.34f;
                sampler = (t, noiseSeed) =>
                {
                    float n = DeterministicNoise(noiseSeed, t);
                    float f = 42f + 135f * MathF.Exp(-t * 24f);
                    float thud = MathF.Sin(TwoPi * f * t) * MathF.Exp(-t * 9.5f);
                    float grit = n * MathF.Exp(-t * 22f) * 0.25f;
                    return (thud * 0.88f + grit) * 0.78f;
                };
                break;

            case CharacterSfxKind.BramCharmHum:
                durationSec = 0.52f;
                sampler = (t, _) =>
                {
                    float att = MathF.Min(1f, t / 0.06f);
                    float env = att * MathF.Exp(-t * 3.8f);
                    float root = MathF.Sin(TwoPi * 196f * t);
                    float fifth = MathF.Sin(TwoPi * 293.66f * t) * 0.55f;
                    float quartz = MathF.Sin(TwoPi * 587.33f * t) * 0.28f * MathF.Exp(-t * 5.2f);
                    return (root * 0.62f + fifth + quartz) * env * 0.58f;
                };
                break;

            case CharacterSfxKind.FenrisRuneCast:
                durationSec = 0.48f;
                sampler = (t, _) =>
                {
                    float chime1 = MathF.Sin(TwoPi * 587.33f * t + MathF.Sin(TwoPi * 1618f * t) * MathF.Exp(-t * 8f));
                    float chime2 = t > 0.08f
                        ? MathF.Sin(TwoPi * 880f * (t - 0.08f) + MathF.Sin(TwoPi * 2425f * (t - 0.08f)) * MathF.Exp(-(t - 0.08f) * 7f))
                        : 0f;
                    float growlSub = MathF.Sin(TwoPi * 110f * t) * MathF.Exp(-t * 9f) * 0.45f;
                    return (chime1 * 0.4f * MathF.Exp(-t * 6.5f) + chime2 * 0.45f * MathF.Exp(-t * 5.5f) + growlSub) * 0.62f;
                };
                break;

            case CharacterSfxKind.IgnisWingFlare:
                durationSec = 0.44f;
                sampler = (t, noiseSeed) =>
                {
                    float n = DeterministicNoise(noiseSeed, t);
                    float whooshEnv = MathF.Sin(MathF.Min(1f, t / 0.14f) * MathF.PI * 0.5f) * MathF.Exp(-t * 5.5f);
                    float flame = n * whooshEnv * 0.65f;
                    float brass = MathF.Sin(TwoPi * (220f + t * 240f) * t) * MathF.Exp(-t * 7f) * 0.35f;
                    return (flame + brass) * 0.68f;
                };
                break;

            case CharacterSfxKind.VexHaloEmp:
            default:
                durationSec = 0.50f;
                sampler = (t, _) =>
                {
                    float bell = MathF.Sin(TwoPi * (880f - t * 520f) * t + MathF.Sin(TwoPi * 2420f * t) * MathF.Exp(-t * 9f));
                    float subDrop = MathF.Sin(TwoPi * (180f - t * 220f) * t) * MathF.Exp(-t * 6.5f);
                    return (bell * 0.52f * MathF.Exp(-t * 5.8f) + subDrop * 0.48f) * 0.62f;
                };
                break;
        }
    }

    public static IReadOnlyList<MotifNote> GetSpotlightMotif(CharacterId id) => id switch
    {
        // Kael Vance: Cool D-minor detective Rhodes + cyan chime cadence
        CharacterId.KaelVance => new MotifNote[]
        {
            new(0.00f, 50, 0.28f, InstrumentVoice.ElectricPiano, 0.34f, -0.25f),
            new(0.14f, 57, 0.26f, InstrumentVoice.ElectricPiano, 0.32f, 0.15f),
            new(0.28f, 62, 0.34f, InstrumentVoice.ElectricPiano, 0.36f, -0.1f),
            new(0.46f, 65, 0.30f, InstrumentVoice.ArcaneChime,   0.26f, 0.3f),
            new(0.64f, 64, 0.45f, InstrumentVoice.ElectricPiano, 0.34f, 0.0f)
        },

        // Bit: Bright ascending digital chiptune arpeggio
        CharacterId.Bit => new MotifNote[]
        {
            new(0.00f, 69, 0.12f, InstrumentVoice.LeadSynth,   0.26f, -0.35f),
            new(0.09f, 72, 0.12f, InstrumentVoice.LeadSynth,   0.26f, -0.15f),
            new(0.18f, 76, 0.12f, InstrumentVoice.LeadSynth,   0.28f, 0.15f),
            new(0.27f, 79, 0.16f, InstrumentVoice.ArcaneChime, 0.28f, 0.35f),
            new(0.40f, 84, 0.36f, InstrumentVoice.ArcaneChime, 0.30f, 0.0f)
        },

        // Officer Lyra: Crisp Precinct brass & ward chime discipline
        CharacterId.OfficerLyra => new MotifNote[]
        {
            new(0.00f, 54, 0.22f, InstrumentVoice.SynthBrass,  0.26f, 0.25f),
            new(0.16f, 61, 0.22f, InstrumentVoice.SynthBrass,  0.28f, 0.25f),
            new(0.32f, 66, 0.28f, InstrumentVoice.ArcaneChime, 0.28f, -0.2f),
            new(0.50f, 64, 0.20f, InstrumentVoice.LeadSynth,   0.22f, 0.2f),
            new(0.66f, 66, 0.46f, InstrumentVoice.SynthBrass,  0.28f, 0.0f)
        },

        // Bram: Heavy C-minor sub-bass & warm Giant brass chord
        CharacterId.Bram => new MotifNote[]
        {
            new(0.00f, 36, 0.55f, InstrumentVoice.SynthBass,   0.46f, 0.0f),
            new(0.00f, 48, 0.48f, InstrumentVoice.SynthBrass,  0.28f, -0.25f),
            new(0.26f, 43, 0.34f, InstrumentVoice.SynthBrass,  0.28f, 0.25f),
            new(0.52f, 51, 0.40f, InstrumentVoice.SynthBrass,  0.26f, -0.15f),
            new(0.78f, 48, 0.60f, InstrumentVoice.AmbientPad,  0.26f, 0.0f)
        },

        // Fenris: Haunting E-Dorian arcane chime & wolf-pack low pad
        CharacterId.Fenris => new MotifNote[]
        {
            new(0.00f, 40, 0.70f, InstrumentVoice.AmbientPad,  0.28f, 0.0f),
            new(0.08f, 64, 0.28f, InstrumentVoice.ArcaneChime, 0.28f, -0.35f),
            new(0.26f, 67, 0.28f, InstrumentVoice.ArcaneChime, 0.28f, 0.35f),
            new(0.44f, 73, 0.30f, InstrumentVoice.ArcaneChime, 0.30f, -0.2f),
            new(0.64f, 71, 0.52f, InstrumentVoice.ArcaneChime, 0.32f, 0.2f)
        },

        // Ignis: Fierce C#m ember brass stab & lead ascent
        CharacterId.Ignis => new MotifNote[]
        {
            new(0.00f, 37, 0.32f, InstrumentVoice.SynthBass,   0.44f, 0.0f),
            new(0.00f, 61, 0.30f, InstrumentVoice.SynthBrass,  0.30f, -0.3f),
            new(0.16f, 64, 0.20f, InstrumentVoice.LeadSynth,   0.26f, 0.25f),
            new(0.30f, 68, 0.24f, InstrumentVoice.LeadSynth,   0.28f, -0.2f),
            new(0.46f, 73, 0.48f, InstrumentVoice.SynthBrass,  0.30f, 0.0f)
        },

        // Vex: Descending fallen-angel gold bell cadence
        _ => new MotifNote[]
        {
            new(0.00f, 74, 0.32f, InstrumentVoice.ArcaneChime, 0.30f, 0.35f),
            new(0.18f, 71, 0.32f, InstrumentVoice.ArcaneChime, 0.28f, -0.35f),
            new(0.36f, 68, 0.34f, InstrumentVoice.ArcaneChime, 0.28f, 0.2f),
            new(0.54f, 64, 0.58f, InstrumentVoice.AmbientPad,  0.28f, 0.0f),
            new(0.56f, 62, 0.56f, InstrumentVoice.ArcaneChime, 0.26f, -0.2f)
        }
    };

    private static float DeterministicNoise(uint seed, float t)
    {
        uint x = seed ^ (uint)(t * 44100f) * 747796405u;
        x = ((x >> 16) ^ x) * 277803737u;
        x = (x >> 22) ^ x;
        return ((x & 0xFFFFu) / 32768f) - 1f;
    }
}
