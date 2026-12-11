namespace ArcNull.Audio;

public sealed class TrackStepNote
{
    public int Step { get; init; }
    public int MidiNote { get; init; }
    public int LengthSteps { get; init; }
    public InstrumentVoice Voice { get; init; }
    public float Gain { get; init; } = 0.35f;
    public float Pan { get; init; } // -1..1
}

public sealed class MusicTrackDefinition
{
    public int Index { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Mood { get; init; } = string.Empty;
    public int Bpm { get; init; } = 96;
    public int TotalSteps { get; init; } = 64; // 4 bars of 16th notes
    public DrumPiece[] Drums { get; init; } = new DrumPiece[64];
    public List<TrackStepNote> Notes { get; } = new();
}

public static class MusicTrackDefinitions
{
    public static IReadOnlyList<MusicTrackDefinition> CreateAllTracks()
    {
        return new List<MusicTrackDefinition>
        {
            BuildTrack01_RainOverPrecinct9(),
            BuildTrack02_WardlineProtocol(),
            BuildTrack03_SignalInTheGlass(),
            BuildTrack04_SaltwaterAndIron(),
            BuildTrack05_RunicUndercurrent(),
            BuildTrack06_InterrogationLamp(),
            BuildTrack07_EmberWingPursuit(),
            BuildTrack08_DawnStatic()
        };
    }

    private static MusicTrackDefinition BuildTrack01_RainOverPrecinct9()
    {
        var t = new MusicTrackDefinition
        {
            Index = 0,
            Title = "01. Rain Over Precinct 9",
            Mood = "Noir Rhodes & Rain Pulse",
            Bpm = 90
        };

        // Soft noir beat
        for (int s = 0; s < 64; s++)
        {
            if (s % 16 == 0 || s % 16 == 10) t.Drums[s] = DrumPiece.Kick;
            else if (s % 16 == 8) t.Drums[s] = DrumPiece.Snare;
            else if (s % 2 == 0) t.Drums[s] = DrumPiece.ClosedHat;
        }

        // Dm9 -> Bbmaj7 -> Gm7 -> A7sus4
        int[] bass = { 38, 38, 34, 34, 43, 43, 45, 45 };
        for (int i = 0; i < 8; i++)
        {
            t.Notes.Add(new TrackStepNote { Step = i * 8, MidiNote = bass[i], LengthSteps = 6, Voice = InstrumentVoice.SynthBass, Gain = 0.42f });
            t.Notes.Add(new TrackStepNote { Step = i * 8, MidiNote = bass[i] + 24, LengthSteps = 8, Voice = InstrumentVoice.AmbientPad, Gain = 0.20f, Pan = -0.25f });
        }

        // Electric Piano noir chords & sparse melody
        int[] epSteps = { 0, 6, 16, 22, 32, 38, 48, 54 };
        int[] epNotes = { 62, 65, 62, 69, 67, 65, 64, 61 };
        for (int i = 0; i < epSteps.Length; i++)
        {
            t.Notes.Add(new TrackStepNote { Step = epSteps[i], MidiNote = epNotes[i], LengthSteps = 5, Voice = InstrumentVoice.ElectricPiano, Gain = 0.34f, Pan = 0.25f });
            t.Notes.Add(new TrackStepNote { Step = epSteps[i], MidiNote = epNotes[i] + 7, LengthSteps = 5, Voice = InstrumentVoice.ElectricPiano, Gain = 0.22f, Pan = -0.2f });
        }

        return t;
    }

    private static MusicTrackDefinition BuildTrack02_WardlineProtocol()
    {
        var t = new MusicTrackDefinition
        {
            Index = 1,
            Title = "02. Wardline Protocol",
            Mood = "Anti-Magic Perimeter Tension",
            Bpm = 104
        };

        for (int s = 0; s < 64; s++)
        {
            if (s % 8 == 0) t.Drums[s] = DrumPiece.Kick;
            else if (s % 16 == 12) t.Drums[s] = DrumPiece.Snare;
            else if (s % 4 == 2) t.Drums[s] = DrumPiece.ClosedHat;
        }

        // F#m driving pulse
        int[] roots = { 42, 42, 40, 40, 38, 38, 41, 41 };
        for (int i = 0; i < 8; i++)
        {
            int st = i * 8;
            t.Notes.Add(new TrackStepNote { Step = st, MidiNote = roots[i], LengthSteps = 3, Voice = InstrumentVoice.SynthBass, Gain = 0.45f });
            t.Notes.Add(new TrackStepNote { Step = st + 4, MidiNote = roots[i] + 12, LengthSteps = 2, Voice = InstrumentVoice.SynthBass, Gain = 0.30f });
        }

        // Arcane Chimes marking ward pulses
        int[] chimeNotes = { 73, 76, 78, 76, 74, 73, 71, 73 };
        for (int i = 0; i < 8; i++)
        {
            t.Notes.Add(new TrackStepNote { Step = i * 8 + 2, MidiNote = chimeNotes[i], LengthSteps = 5, Voice = InstrumentVoice.ArcaneChime, Gain = 0.26f, Pan = (i % 2 == 0 ? 0.4f : -0.4f) });
        }
        return t;
    }

    private static MusicTrackDefinition BuildTrack03_SignalInTheGlass()
    {
        var t = new MusicTrackDefinition
        {
            Index = 2,
            Title = "03. Signal In The Glass",
            Mood = "Digital Trace & Hologram Link",
            Bpm = 112
        };

        for (int s = 0; s < 64; s++)
        {
            if (s % 16 == 0 || s % 16 == 6) t.Drums[s] = DrumPiece.Kick;
            else if (s % 16 == 4 || s % 16 == 12) t.Drums[s] = DrumPiece.Snare;
            else if (s % 2 == 1) t.Drums[s] = DrumPiece.ClosedHat;
        }

        // Am -> F -> G -> Em arpeggios
        int[] arp = { 69, 72, 76, 79, 65, 69, 72, 76, 67, 71, 74, 79, 64, 67, 71, 74 };
        for (int i = 0; i < 16; i++)
        {
            int step = i * 4;
            t.Notes.Add(new TrackStepNote { Step = step, MidiNote = arp[i], LengthSteps = 3, Voice = InstrumentVoice.ElectricPiano, Gain = 0.32f, Pan = ((i % 2) * 0.5f) - 0.25f });
            if (i % 4 == 0)
            {
                t.Notes.Add(new TrackStepNote { Step = step, MidiNote = arp[i] - 24, LengthSteps = 12, Voice = InstrumentVoice.SynthBass, Gain = 0.42f });
            }
        }
        return t;
    }

    private static MusicTrackDefinition BuildTrack04_SaltwaterAndIron()
    {
        var t = new MusicTrackDefinition
        {
            Index = 3,
            Title = "04. Saltwater & Iron",
            Mood = "Harbor Dock & Giant Shadow",
            Bpm = 84
        };

        for (int s = 0; s < 64; s++)
        {
            if (s % 16 == 0 || s % 16 == 14) t.Drums[s] = DrumPiece.Kick;
            else if (s % 16 == 8) t.Drums[s] = DrumPiece.Snare;
            else if (s % 8 == 4) t.Drums[s] = DrumPiece.OpenHat;
        }

        // Heavy C minor brass & sub bass
        t.Notes.Add(new TrackStepNote { Step = 0, MidiNote = 36, LengthSteps = 14, Voice = InstrumentVoice.SynthBass, Gain = 0.50f });
        t.Notes.Add(new TrackStepNote { Step = 16, MidiNote = 39, LengthSteps = 14, Voice = InstrumentVoice.SynthBass, Gain = 0.48f });
        t.Notes.Add(new TrackStepNote { Step = 32, MidiNote = 32, LengthSteps = 14, Voice = InstrumentVoice.SynthBass, Gain = 0.50f });
        t.Notes.Add(new TrackStepNote { Step = 48, MidiNote = 31, LengthSteps = 14, Voice = InstrumentVoice.SynthBass, Gain = 0.48f });

        t.Notes.Add(new TrackStepNote { Step = 0, MidiNote = 60, LengthSteps = 12, Voice = InstrumentVoice.SynthBrass, Gain = 0.24f, Pan = -0.3f });
        t.Notes.Add(new TrackStepNote { Step = 16, MidiNote = 63, LengthSteps = 12, Voice = InstrumentVoice.SynthBrass, Gain = 0.24f, Pan = 0.3f });
        t.Notes.Add(new TrackStepNote { Step = 32, MidiNote = 56, LengthSteps = 12, Voice = InstrumentVoice.AmbientPad, Gain = 0.28f });
        t.Notes.Add(new TrackStepNote { Step = 48, MidiNote = 55, LengthSteps = 12, Voice = InstrumentVoice.SynthBrass, Gain = 0.24f });
        return t;
    }

    private static MusicTrackDefinition BuildTrack05_RunicUndercurrent()
    {
        var t = new MusicTrackDefinition
        {
            Index = 4,
            Title = "05. Runic Undercurrent",
            Mood = "Occult Alley & E Dorian Mystery",
            Bpm = 100
        };

        for (int s = 0; s < 64; s++)
        {
            if (s % 16 == 0) t.Drums[s] = DrumPiece.Kick;
            else if (s % 16 == 10) t.Drums[s] = DrumPiece.Snare;
            else if (s % 4 == 0) t.Drums[s] = DrumPiece.ClosedHat;
        }

        int[] dorian = { 64, 67, 71, 73, 76, 73, 71, 67 };
        for (int i = 0; i < 8; i++)
        {
            t.Notes.Add(new TrackStepNote { Step = i * 8, MidiNote = dorian[i], LengthSteps = 6, Voice = InstrumentVoice.ArcaneChime, Gain = 0.30f, Pan = MathF.Sin(i) * 0.4f });
            if (i % 2 == 0)
            {
                t.Notes.Add(new TrackStepNote { Step = i * 8, MidiNote = 40, LengthSteps = 14, Voice = InstrumentVoice.AmbientPad, Gain = 0.28f });
                t.Notes.Add(new TrackStepNote { Step = i * 8, MidiNote = 40, LengthSteps = 6, Voice = InstrumentVoice.SynthBass, Gain = 0.38f });
            }
        }
        return t;
    }

    private static MusicTrackDefinition BuildTrack06_InterrogationLamp()
    {
        var t = new MusicTrackDefinition
        {
            Index = 5,
            Title = "06. Interrogation Lamp",
            Mood = "Cross-Examination & Staccato Doubt",
            Bpm = 118
        };

        for (int s = 0; s < 64; s++)
        {
            if (s % 8 == 0 || s % 16 == 6) t.Drums[s] = DrumPiece.Kick;
            else if (s % 8 == 4) t.Drums[s] = DrumPiece.Snare;
            else if (s % 2 == 0) t.Drums[s] = DrumPiece.ClosedHat;
        }

        // G minor tight pulse
        int[] bassSeq = { 43, 43, 46, 43, 41, 41, 45, 43 };
        for (int i = 0; i < 8; i++)
        {
            int st = i * 8;
            t.Notes.Add(new TrackStepNote { Step = st, MidiNote = bassSeq[i], LengthSteps = 3, Voice = InstrumentVoice.SynthBass, Gain = 0.45f });
            t.Notes.Add(new TrackStepNote { Step = st + 4, MidiNote = bassSeq[i], LengthSteps = 2, Voice = InstrumentVoice.SynthBass, Gain = 0.36f });
            t.Notes.Add(new TrackStepNote { Step = st + 2, MidiNote = bassSeq[i] + 24, LengthSteps = 3, Voice = InstrumentVoice.LeadSynth, Gain = 0.22f, Pan = 0.2f });
        }
        return t;
    }

    private static MusicTrackDefinition BuildTrack07_EmberWingPursuit()
    {
        var t = new MusicTrackDefinition
        {
            Index = 6,
            Title = "07. Ember Wing Pursuit",
            Mood = "High-Stakes Skyline Confrontation",
            Bpm = 128
        };

        for (int s = 0; s < 64; s++)
        {
            if (s % 4 == 0) t.Drums[s] = DrumPiece.Kick;
            if (s % 8 == 4) t.Drums[s] = DrumPiece.Snare;
            else if (s % 4 == 2) t.Drums[s] = DrumPiece.OpenHat;
        }

        // C#m driving bassline + brass stabs
        int[] roots = { 37, 37, 40, 42, 37, 37, 44, 42 };
        for (int i = 0; i < 8; i++)
        {
            int st = i * 8;
            t.Notes.Add(new TrackStepNote { Step = st, MidiNote = roots[i], LengthSteps = 2, Voice = InstrumentVoice.SynthBass, Gain = 0.48f });
            t.Notes.Add(new TrackStepNote { Step = st + 2, MidiNote = roots[i], LengthSteps = 2, Voice = InstrumentVoice.SynthBass, Gain = 0.38f });
            t.Notes.Add(new TrackStepNote { Step = st + 4, MidiNote = roots[i] + 12, LengthSteps = 2, Voice = InstrumentVoice.SynthBass, Gain = 0.40f });
            t.Notes.Add(new TrackStepNote { Step = st + 6, MidiNote = roots[i], LengthSteps = 2, Voice = InstrumentVoice.SynthBass, Gain = 0.38f });

            if (i % 2 == 0)
            {
                t.Notes.Add(new TrackStepNote { Step = st, MidiNote = roots[i] + 24, LengthSteps = 5, Voice = InstrumentVoice.SynthBrass, Gain = 0.28f });
            }
            t.Notes.Add(new TrackStepNote { Step = st + 2, MidiNote = roots[i] + 31, LengthSteps = 4, Voice = InstrumentVoice.LeadSynth, Gain = 0.24f, Pan = -0.25f });
        }
        return t;
    }

    private static MusicTrackDefinition BuildTrack08_DawnStatic()
    {
        var t = new MusicTrackDefinition
        {
            Index = 7,
            Title = "08. Dawn Static",
            Mood = "Case Closed / Reflective Nocturne",
            Bpm = 80
        };

        for (int s = 0; s < 64; s++)
        {
            if (s % 16 == 0) t.Drums[s] = DrumPiece.Kick;
            else if (s % 16 == 8) t.Drums[s] = DrumPiece.ClosedHat;
        }

        int[] padChords = { 53, 60, 64, 57, 60, 64, 55, 59, 62, 53, 57, 60 };
        for (int bar = 0; bar < 4; bar++)
        {
            int st = bar * 16;
            for (int n = 0; n < 3; n++)
            {
                t.Notes.Add(new TrackStepNote { Step = st, MidiNote = padChords[bar * 3 + n], LengthSteps = 14, Voice = InstrumentVoice.AmbientPad, Gain = 0.22f });
            }
            t.Notes.Add(new TrackStepNote { Step = st + 4, MidiNote = padChords[bar * 3 + 2] + 12, LengthSteps = 6, Voice = InstrumentVoice.ElectricPiano, Gain = 0.28f, Pan = 0.3f });
            t.Notes.Add(new TrackStepNote { Step = st + 10, MidiNote = padChords[bar * 3 + 1] + 12, LengthSteps = 5, Voice = InstrumentVoice.ArcaneChime, Gain = 0.20f, Pan = -0.3f });
        }
        return t;
    }
}
