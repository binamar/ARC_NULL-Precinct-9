using ArcNull.Graphics;
using Microsoft.Xna.Framework.Audio;

namespace ArcNull.Audio;

public enum SfxKind
{
    UiClick = 0,
    DialogueBlip = 1,
    EvidenceChime = 2,
    BarrierZap = 3,
    ChoiceConfirm = 4,
    SaveChime = 5
}

public sealed class ProceduralAudioEngine : IDisposable
{
    private const int SampleRate = 44100;
    private const int SamplesPerChunk = 2048; // ~46ms stereo 16-bit PCM chunks

    private readonly IReadOnlyList<MusicTrackDefinition> _tracks;
    private DynamicSoundEffectInstance? _musicInstance;
    private readonly byte[] _pcmBuffer = new byte[SamplesPerChunk * 2 * 2];

    private readonly Dictionary<SfxKind, SoundEffect> _sfxBank = new();
    private readonly Dictionary<CharacterId, SoundEffect> _characterBlips = new();
    private readonly Dictionary<CharacterSfxKind, SoundEffect> _characterSfxBank = new();
    private readonly List<ActiveVoice> _activeVoices = new();
    private readonly List<ActiveDrum> _activeDrums = new();
    private readonly List<PendingMotifNote> _pendingMotifNotes = new();

    private double _sampleClock;
    private double _motifClock;
    private double _motifDuckRemaining;
    private int _currentStep = -1;
    private uint _rngState = 0x13579BDFu;
    private readonly object _synthLock = new();

    private bool _musicEnabled = true;
    private int _trackIndex;
    private float _musicVolume = 0.72f;
    private float _sfxVolume = 0.85f;
    private bool _disposed;

    public bool IsAudioFallbackActive { get; private set; }

    private struct PendingMotifNote
    {
        public double TriggerAtSec;
        public MotifNote Note;
    }

    private struct ActiveVoice
    {
        public InstrumentVoice Voice;
        public float Freq;
        public float Phase;
        public float Age;
        public float Duration;
        public float Gain;
        public float Pan;
    }

    private struct ActiveDrum
    {
        public DrumPiece Piece;
        public float Age;
        public float Gain;
    }

    public IReadOnlyList<MusicTrackDefinition> Tracks => _tracks;
    public int CurrentTrackIndex => _trackIndex;
    public MusicTrackDefinition CurrentTrack => _tracks[_trackIndex];
    public bool MusicEnabled
    {
        get => _musicEnabled && !IsAudioFallbackActive;
        set
        {
            _musicEnabled = value;
            if (IsAudioFallbackActive || _musicInstance == null) return;
            try
            {
                if (!_musicEnabled)
                {
                    _musicInstance.Pause();
                }
                else if (_musicInstance.State != SoundState.Playing)
                {
                    SubmitNextChunk();
                    SubmitNextChunk();
                    _musicInstance.Play();
                }
            }
            catch (Exception ex)
            {
                Core.CrashDiagnostics.RecordSubsystemError("AudioToggle", ex);
                IsAudioFallbackActive = true;
            }
        }
    }

    public float MusicVolume
    {
        get => _musicVolume;
        set => _musicVolume = Math.Clamp(value, 0f, 1f);
    }

    public float SfxVolume
    {
        get => _sfxVolume;
        set => _sfxVolume = Math.Clamp(value, 0f, 1f);
    }

    public ProceduralAudioEngine()
    {
        _tracks = MusicTrackDefinitions.CreateAllTracks();
        try
        {
            _musicInstance = new DynamicSoundEffectInstance(SampleRate, AudioChannels.Stereo);
            _musicInstance.BufferNeeded += OnBufferNeeded;
            BuildSfxBank();
        }
        catch (Exception ex)
        {
            // TEMP FALLBACK: Silent audio mode if DynamicSoundEffectInstance / OpenAL initialization fails on device.
            // Keeps the visual novel playable without audio hardware crashes.
            Core.CrashDiagnostics.RecordSubsystemError("AudioInit", ex);
            IsAudioFallbackActive = true;
            _musicInstance = null;
        }
    }

    public void StartMusic()
    {
        if (!_musicEnabled || IsAudioFallbackActive || _musicInstance == null) return;
        try
        {
            while (_musicInstance.PendingBufferCount < 3)
            {
                SubmitNextChunk();
            }
            if (_musicInstance.State != SoundState.Playing)
            {
                _musicInstance.Play();
            }
        }
        catch (Exception ex)
        {
            // TEMP FALLBACK: Disable dynamic music playback safely on OpenAL errors.
            Core.CrashDiagnostics.RecordSubsystemError("AudioStartMusic", ex);
            IsAudioFallbackActive = true;
        }
    }

    public void SelectTrack(int index)
    {
        lock (_synthLock)
        {
            int count = _tracks.Count;
            _trackIndex = ((index % count) + count) % count;
            _currentStep = -1;
            _sampleClock = 0;
            _activeVoices.Clear();
            _activeDrums.Clear();
        }
    }

    public void NextTrack() => SelectTrack(_trackIndex + 1);
    public void PrevTrack() => SelectTrack(_trackIndex - 1);

    public void PlaySfx(SfxKind kind, float pitchOffset = 0f)
    {
        if (IsAudioFallbackActive || _sfxVolume <= 0.01f) return;
        try
        {
            if (_sfxBank.TryGetValue(kind, out SoundEffect? sfx))
            {
                sfx.Play(_sfxVolume, Math.Clamp(pitchOffset, -0.5f, 0.5f), 0f);
            }
        }
        catch (Exception ex)
        {
            Core.CrashDiagnostics.RecordSubsystemError("AudioPlaySfx", ex);
            IsAudioFallbackActive = true;
        }
    }

    public void PlayCharacterBlip(CharacterId? characterId, float pitchJitter = 0f)
    {
        if (IsAudioFallbackActive || _sfxVolume <= 0.01f) return;
        try
        {
            if (characterId.HasValue && _characterBlips.TryGetValue(characterId.Value, out SoundEffect? blip))
            {
                blip.Play(_sfxVolume, Math.Clamp(pitchJitter, -0.25f, 0.25f), 0f);
            }
            else if (_sfxBank.TryGetValue(SfxKind.DialogueBlip, out SoundEffect? fallbackBlip))
            {
                fallbackBlip.Play(_sfxVolume, Math.Clamp(pitchJitter, -0.25f, 0.25f), 0f);
            }
        }
        catch (Exception ex)
        {
            Core.CrashDiagnostics.RecordSubsystemError("AudioCharacterBlip", ex);
            IsAudioFallbackActive = true;
        }
    }

    public void PlayCharacterSfx(CharacterSfxKind kind, float pitchOffset = 0f)
    {
        if (IsAudioFallbackActive || _sfxVolume <= 0.01f) return;
        try
        {
            if (_characterSfxBank.TryGetValue(kind, out SoundEffect? sfx))
            {
                sfx.Play(_sfxVolume, Math.Clamp(pitchOffset, -0.35f, 0.35f), 0f);
            }
        }
        catch (Exception ex)
        {
            Core.CrashDiagnostics.RecordSubsystemError("AudioCharacterSfx", ex);
            IsAudioFallbackActive = true;
        }
    }

    public void PlayCharacterSpotlightMotif(CharacterId id)
    {
        if (IsAudioFallbackActive || !_musicEnabled || _musicVolume <= 0.01f) return;
        try
        {
            IReadOnlyList<MotifNote> notes = CharacterAudioProfiles.GetSpotlightMotif(id);
            lock (_synthLock)
            {
                _pendingMotifNotes.Clear();
                _motifDuckRemaining = 1.45;
                for (int i = 0; i < notes.Count; i++)
                {
                    _pendingMotifNotes.Add(new PendingMotifNote
                    {
                        TriggerAtSec = _motifClock + notes[i].DelaySec,
                        Note = notes[i]
                    });
                }
            }
        }
        catch (Exception ex)
        {
            Core.CrashDiagnostics.RecordSubsystemError("AudioSpotlightMotif", ex);
        }
    }

    private void OnBufferNeeded(object? sender, EventArgs e)
    {
        if (_disposed || !_musicEnabled || IsAudioFallbackActive || _musicInstance == null) return;
        try
        {
            SubmitNextChunk();
        }
        catch (Exception ex)
        {
            Core.CrashDiagnostics.RecordSubsystemError("AudioBufferNeeded", ex);
            IsAudioFallbackActive = true;
        }
    }

    private void SubmitNextChunk()
    {
        lock (_synthLock)
        {
            MusicTrackDefinition track = _tracks[_trackIndex];
            double secondsPerStep = 60.0 / track.Bpm / 4.0;
            double dt = 1.0 / SampleRate;

            float duckGain = _motifDuckRemaining > 0.0
                ? (float)Math.Clamp(1.0 - 0.35 * Math.Min(1.0, _motifDuckRemaining * 2.5), 0.65, 1.0)
                : 1.0f;

            for (int i = 0; i < SamplesPerChunk; i++)
            {
                int stepIndex = (int)(_sampleClock / secondsPerStep) % track.TotalSteps;
                if (stepIndex != _currentStep)
                {
                    _currentStep = stepIndex;
                    TriggerStep(track, _currentStep, (float)secondsPerStep, duckGain);
                }

                for (int m = _pendingMotifNotes.Count - 1; m >= 0; m--)
                {
                    PendingMotifNote pm = _pendingMotifNotes[m];
                    if (_motifClock >= pm.TriggerAtSec)
                    {
                        _activeVoices.Add(new ActiveVoice
                        {
                            Voice = pm.Note.Voice,
                            Freq = SynthVoices.MidiToFreq(pm.Note.MidiNote),
                            Phase = 0f,
                            Age = 0f,
                            Duration = pm.Note.DurationSec,
                            Gain = pm.Note.Gain * 1.18f,
                            Pan = pm.Note.Pan
                        });
                        _pendingMotifNotes.RemoveAt(m);
                    }
                }

                float left = 0f;
                float right = 0f;

                for (int v = _activeVoices.Count - 1; v >= 0; v--)
                {
                    ActiveVoice av = _activeVoices[v];
                    float sample = SynthVoices.SampleVoice(av.Voice, av.Phase, av.Age, av.Duration, av.Freq) * av.Gain;
                    float lGain = 0.5f * (1f - av.Pan);
                    float rGain = 0.5f * (1f + av.Pan);
                    left += sample * lGain;
                    right += sample * rGain;

                    av.Phase += av.Freq * (float)dt;
                    if (av.Phase >= 1024f) av.Phase -= 1024f;
                    av.Age += (float)dt;

                    if (av.Age > av.Duration + 0.25f)
                    {
                        _activeVoices.RemoveAt(v);
                    }
                    else
                    {
                        _activeVoices[v] = av;
                    }
                }

                for (int d = _activeDrums.Count - 1; d >= 0; d--)
                {
                    ActiveDrum ad = _activeDrums[d];
                    float drumSample = SynthVoices.SampleDrum(ad.Piece, ad.Age, ref _rngState) * ad.Gain;
                    left += drumSample;
                    right += drumSample;
                    ad.Age += (float)dt;

                    if (ad.Age > 0.26f)
                    {
                        _activeDrums.RemoveAt(d);
                    }
                    else
                    {
                        _activeDrums[d] = ad;
                    }
                }

                // Soft limiter + music volume
                left = MathF.Tanh(left * 1.1f) * _musicVolume;
                right = MathF.Tanh(right * 1.1f) * _musicVolume;

                short sLeft = (short)Math.Clamp(left * 28000f, -32767f, 32767f);
                short sRight = (short)Math.Clamp(right * 28000f, -32767f, 32767f);

                int idx = i * 4;
                _pcmBuffer[idx] = (byte)(sLeft & 0xFF);
                _pcmBuffer[idx + 1] = (byte)((sLeft >> 8) & 0xFF);
                _pcmBuffer[idx + 2] = (byte)(sRight & 0xFF);
                _pcmBuffer[idx + 3] = (byte)((sRight >> 8) & 0xFF);

                _sampleClock += dt;
                _motifClock += dt;
                if (_motifDuckRemaining > 0.0) _motifDuckRemaining = Math.Max(0.0, _motifDuckRemaining - dt);
            }

            _musicInstance.SubmitBuffer(_pcmBuffer);
        }
    }

    private void TriggerStep(MusicTrackDefinition track, int step, float secondsPerStep, float duckGain)
    {
        if (step >= 0 && step < track.Drums.Length && track.Drums[step] != DrumPiece.None)
        {
            _activeDrums.Add(new ActiveDrum
            {
                Piece = track.Drums[step],
                Age = 0f,
                Gain = 0.55f * duckGain
            });
        }

        for (int i = 0; i < track.Notes.Count; i++)
        {
            TrackStepNote note = track.Notes[i];
            if (note.Step == step)
            {
                _activeVoices.Add(new ActiveVoice
                {
                    Voice = note.Voice,
                    Freq = SynthVoices.MidiToFreq(note.MidiNote),
                    Phase = 0f,
                    Age = 0f,
                    Duration = note.LengthSteps * secondsPerStep,
                    Gain = note.Gain * duckGain,
                    Pan = note.Pan
                });
            }
        }
    }

    private void BuildSfxBank()
    {
        _sfxBank[SfxKind.UiClick] = SynthesizeShortSfx(0.06f, t =>
            MathF.Sin(MathF.PI * 2f * (920f - t * 4200f) * t) * MathF.Exp(-t * 58f) * 0.45f);

        _sfxBank[SfxKind.DialogueBlip] = SynthesizeShortSfx(0.042f, t =>
            MathF.Sin(MathF.PI * 2f * 580f * t) * MathF.Exp(-t * 68f) * 0.25f);

        _sfxBank[SfxKind.EvidenceChime] = SynthesizeShortSfx(0.38f, t =>
        {
            float a = MathF.Sin(MathF.PI * 2f * 740f * t) * MathF.Exp(-t * 9f);
            float b = t > 0.08f ? MathF.Sin(MathF.PI * 2f * 1108.7f * (t - 0.08f)) * MathF.Exp(-(t - 0.08f) * 8f) : 0f;
            return (a * 0.45f + b * 0.55f) * 0.65f;
        });

        _sfxBank[SfxKind.BarrierZap] = SynthesizeShortSfx(0.28f, t =>
        {
            float mod = MathF.Sin(MathF.PI * 2f * 42f * t);
            float carrier = MathF.Sin(MathF.PI * 2f * (210f + mod * 95f) * t);
            return carrier * MathF.Exp(-t * 10f) * 0.6f;
        });

        _sfxBank[SfxKind.ChoiceConfirm] = SynthesizeShortSfx(0.18f, t =>
            (MathF.Sin(MathF.PI * 2f * 520f * t) + MathF.Sin(MathF.PI * 2f * 780f * t) * 0.6f) * MathF.Exp(-t * 18f) * 0.45f);

        _sfxBank[SfxKind.SaveChime] = SynthesizeShortSfx(0.32f, t =>
            (MathF.Sin(MathF.PI * 2f * 660f * t) * 0.5f + MathF.Sin(MathF.PI * 2f * 990f * t) * 0.5f) * MathF.Exp(-t * 11f) * 0.55f);

        foreach (CharacterId id in Enum.GetValues<CharacterId>())
        {
            CharacterId captured = id;
            float dur = CharacterAudioProfiles.GetVoiceBlipDuration(captured);
            _characterBlips[captured] = SynthesizeShortSfx(dur, t => CharacterAudioProfiles.SampleVoiceBlip(captured, t));
        }

        uint sfxIndex = 1u;
        foreach (CharacterSfxKind kind in Enum.GetValues<CharacterSfxKind>())
        {
            CharacterAudioProfiles.GetCharacterSfxSpec(kind, out float dur, out var sampler);
            uint seed = 0x9E3779B9u * sfxIndex++;
            _characterSfxBank[kind] = SynthesizeShortSfx(dur, t => sampler(t, seed));
        }
    }

    private static SoundEffect SynthesizeShortSfx(float durationSec, Func<float, float> sampler)
    {
        int sampleCount = Math.Max(128, (int)(SampleRate * durationSec));
        byte[] buffer = new byte[sampleCount * 2]; // Mono 16-bit PCM

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / SampleRate;
            float val = Math.Clamp(sampler(t), -1f, 1f);
            short pcm = (short)(val * 30000f);
            buffer[i * 2] = (byte)(pcm & 0xFF);
            buffer[i * 2 + 1] = (byte)((pcm >> 8) & 0xFF);
        }

        return new SoundEffect(buffer, SampleRate, AudioChannels.Mono);
    }

    public void Dispose()
    {
        _disposed = true;
        if (_musicInstance != null)
        {
            _musicInstance.BufferNeeded -= OnBufferNeeded;
            try
            {
                _musicInstance.Stop();
            }
            catch
            {
                // Ignore OpenAL stop exceptions during teardown
            }
            _musicInstance.Dispose();
            _musicInstance = null;
        }

        foreach (SoundEffect sfx in _sfxBank.Values)
        {
            sfx.Dispose();
        }
        _sfxBank.Clear();

        foreach (SoundEffect blip in _characterBlips.Values)
        {
            blip.Dispose();
        }
        _characterBlips.Clear();

        foreach (SoundEffect csfx in _characterSfxBank.Values)
        {
            csfx.Dispose();
        }
        _characterSfxBank.Clear();
    }
}
