namespace ArcNull.Audio;

public enum InstrumentVoice
{
    SynthBass = 0,
    ElectricPiano = 1,
    AmbientPad = 2,
    LeadSynth = 3,
    ArcaneChime = 4,
    SynthBrass = 5
}

public enum DrumPiece
{
    None = 0,
    Kick = 1,
    Snare = 2,
    ClosedHat = 3,
    OpenHat = 4
}

public static class SynthVoices
{
    private const float TwoPi = MathF.PI * 2f;

    public static float MidiToFreq(int midiNote)
    {
        return 440f * MathF.Pow(2f, (midiNote - 69) / 12f);
    }

    public static float SampleVoice(InstrumentVoice voice, float phase, float ageSec, float durationSec, float freq)
    {
        if (ageSec < 0f || ageSec > durationSec + 0.15f) return 0f;

        float env = ComputeAdsr(ageSec, durationSec, voice);
        if (env <= 0.0001f) return 0f;

        switch (voice)
        {
            case InstrumentVoice.SynthBass:
            {
                float sub = MathF.Sin(phase * TwoPi);
                float saw = 2f * (phase - MathF.Floor(phase + 0.5f));
                float filterCut = MathF.Exp(-ageSec * 7.5f);
                return (sub * 0.62f + saw * 0.38f * filterCut) * env;
            }
            case InstrumentVoice.ElectricPiano:
            {
                // Warm Rhodes-style FM tine + fundamental body
                float mod = MathF.Sin(phase * TwoPi * 7f) * MathF.Exp(-ageSec * 14f) * 0.85f;
                float body = MathF.Sin(phase * TwoPi + mod);
                float overtone = MathF.Sin(phase * TwoPi * 2f) * 0.22f * MathF.Exp(-ageSec * 5f);
                return (body * 0.78f + overtone) * env;
            }
            case InstrumentVoice.AmbientPad:
            {
                float s1 = MathF.Sin(phase * TwoPi);
                float s2 = MathF.Sin(phase * 1.0045f * TwoPi + 0.7f);
                float s3 = MathF.Sin(phase * 0.9955f * TwoPi + 1.4f);
                return (s1 + s2 * 0.7f + s3 * 0.7f) * 0.38f * env;
            }
            case InstrumentVoice.LeadSynth:
            {
                float tri = 2f * MathF.Abs(2f * (phase - MathF.Floor(phase + 0.5f))) - 1f;
                float pulse = (phase % 1f) < 0.32f ? 0.6f : -0.6f;
                return (tri * 0.6f + pulse * 0.4f) * env;
            }
            case InstrumentVoice.ArcaneChime:
            {
                // Glass/rune bell harmonics
                float fm = MathF.Sin(phase * TwoPi * 2.756f) * MathF.Exp(-ageSec * 9f) * 1.15f;
                float bell = MathF.Sin(phase * TwoPi + fm);
                float shimmer = MathF.Sin(phase * TwoPi * 4.02f) * 0.25f * MathF.Exp(-ageSec * 6f);
                return (bell * 0.75f + shimmer) * env;
            }
            case InstrumentVoice.SynthBrass:
            {
                float sawA = 2f * (phase - MathF.Floor(phase + 0.5f));
                float sawB = 2f * ((phase * 1.006f) - MathF.Floor(phase * 1.006f + 0.5f));
                float swell = MathF.Min(1f, ageSec / 0.08f);
                return (sawA + sawB) * 0.42f * swell * env;
            }
            default:
                return 0f;
        }
    }

    public static float SampleDrum(DrumPiece piece, float ageSec, ref uint rngState)
    {
        if (piece == DrumPiece.None || ageSec < 0f) return 0f;

        switch (piece)
        {
            case DrumPiece.Kick:
            {
                if (ageSec > 0.24f) return 0f;
                float pitch = 46f + 125f * MathF.Exp(-ageSec * 28f);
                float amp = MathF.Exp(-ageSec * 12f);
                return MathF.Sin(TwoPi * pitch * ageSec) * amp * 0.95f;
            }
            case DrumPiece.Snare:
            {
                if (ageSec > 0.18f) return 0f;
                float noise = NextNoise(ref rngState);
                float body = MathF.Sin(TwoPi * 175f * ageSec) * MathF.Exp(-ageSec * 24f);
                float snap = noise * MathF.Exp(-ageSec * 19f);
                return (body * 0.35f + snap * 0.65f) * 0.72f;
            }
            case DrumPiece.ClosedHat:
            {
                if (ageSec > 0.055f) return 0f;
                float noise = NextNoise(ref rngState);
                return noise * MathF.Exp(-ageSec * 65f) * 0.28f;
            }
            case DrumPiece.OpenHat:
            {
                if (ageSec > 0.22f) return 0f;
                float noise = NextNoise(ref rngState);
                return noise * MathF.Exp(-ageSec * 14f) * 0.32f;
            }
            default:
                return 0f;
        }
    }

    public static float NextNoise(ref uint state)
    {
        state = state * 1664525u + 1013904223u;
        return ((state >> 16) / 32768f) - 1f;
    }

    private static float ComputeAdsr(float age, float dur, InstrumentVoice voice)
    {
        float attack = voice switch
        {
            InstrumentVoice.AmbientPad => 0.18f,
            InstrumentVoice.SynthBrass => 0.06f,
            _ => 0.008f
        };

        float release = voice switch
        {
            InstrumentVoice.AmbientPad => 0.22f,
            InstrumentVoice.ArcaneChime => 0.28f,
            InstrumentVoice.ElectricPiano => 0.14f,
            _ => 0.06f
        };

        if (age < attack)
        {
            return age / attack;
        }
        if (age > dur)
        {
            float rem = 1f - ((age - dur) / release);
            return MathF.Max(0f, rem);
        }

        float decayRate = voice switch
        {
            InstrumentVoice.ArcaneChime => 2.8f,
            InstrumentVoice.ElectricPiano => 2.1f,
            InstrumentVoice.SynthBass => 1.5f,
            _ => 0.5f
        };
        return MathF.Max(0.35f, MathF.Exp(-(age - attack) * decayRate));
    }
}
