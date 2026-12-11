using System.Text.Json;

namespace ArcNull.Core;

public sealed class SaveData
{
    public int SlotIndex { get; set; }
    public string StoryId { get; set; } = "PROLOGUE";
    public string NodeId { get; set; } = "p01_alley_arrival";
    public string LocationName { get; set; } = "Precinct 9 Harbor — Ward Gate";
    public string TimestampUtc { get; set; } = string.Empty;
    public List<string> CollectedEvidenceIds { get; set; } = new();
    public List<string> UnlockedRuleIds { get; set; } = new();
    public Dictionary<string, bool> Flags { get; set; } = new();
    public int SelectedTrackIndex { get; set; }
}

public sealed class AudioSettingsData
{
    public bool MusicEnabled { get; set; } = true;
    public float MusicVolume { get; set; } = 0.72f;
    public float SfxVolume { get; set; } = 0.85f;
    public int SelectedTrackIndex { get; set; }
}

public sealed class SaveSystem
{
    private readonly string _saveDirectory;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public SaveSystem()
    {
        string baseDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(baseDir))
        {
            baseDir = AppContext.BaseDirectory;
        }
        _saveDirectory = Path.Combine(baseDir, "ArcNullPrecinct9");
        Directory.CreateDirectory(_saveDirectory);
    }

    public void SaveSlot(int slotIndex, SaveData data)
    {
        data.SlotIndex = slotIndex;
        data.TimestampUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm 'UTC'");
        string path = GetSlotPath(slotIndex);
        string json = JsonSerializer.Serialize(data, JsonOptions);
        File.WriteAllText(path, json);
    }

    public SaveData? LoadSlot(int slotIndex)
    {
        string path = GetSlotPath(slotIndex);
        if (!File.Exists(path)) return null;
        try
        {
            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<SaveData>(json, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    public bool SlotExists(int slotIndex) => File.Exists(GetSlotPath(slotIndex));

    public void SaveAudioSettings(AudioSettingsData settings)
    {
        try
        {
            string path = Path.Combine(_saveDirectory, "audio_settings.json");
            File.WriteAllText(path, JsonSerializer.Serialize(settings, JsonOptions));
        }
        catch
        {
            // Ignore non-fatal settings write errors
        }
    }

    public AudioSettingsData LoadAudioSettings()
    {
        try
        {
            string path = Path.Combine(_saveDirectory, "audio_settings.json");
            if (File.Exists(path))
            {
                return JsonSerializer.Deserialize<AudioSettingsData>(File.ReadAllText(path), JsonOptions)
                       ?? new AudioSettingsData();
            }
        }
        catch
        {
            // Return defaults if corrupt
        }
        return new AudioSettingsData();
    }

    private string GetSlotPath(int slotIndex) =>
        Path.Combine(_saveDirectory, $"save_slot_{slotIndex}.json");
}
