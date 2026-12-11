using ArcNull.Audio;
using ArcNull.Graphics;

namespace ArcNull.Narrative;

public sealed class EvidenceItem
{
    public string Id { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Summary { get; init; } = string.Empty;
    public string Tag { get; init; } = "CLUE";
}

public sealed class WorldRuleItem
{
    public string Id { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string RuleText { get; init; } = string.Empty;
}

public sealed class StageDirective
{
    public StageSlot Slot { get; init; }
    public CharacterId? Character { get; init; }
    public CharacterPose Pose { get; init; } = CharacterPose.Idle;
    public MotionCue Cue { get; init; } = MotionCue.None;
    public bool ClearSlot { get; init; }
}

public sealed class ChoiceOption
{
    public string Label { get; init; } = string.Empty;
    public string NextNodeId { get; init; } = string.Empty;
    public string? RequiredEvidenceId { get; init; }
    public string? RequiredFlag { get; init; }
    public string? SetFlag { get; init; }
    public string? GrantEvidenceId { get; init; }
    public bool IsDeduction { get; init; }
}

public sealed class StoryNode
{
    public string Id { get; init; } = string.Empty;
    public string StoryId { get; init; } = "PROLOGUE";
    public string LocationName { get; init; } = "Precinct 9 Harbor — Ward Gate";
    public BackgroundSceneId Scene { get; init; } = BackgroundSceneId.PrecinctHarborGate;
    public float BarrierStrength { get; init; } = 0.85f;
    public float BarrierAlert { get; init; }
    public bool TriggerFlash { get; init; }
    public bool TriggerBarrierZapSfx { get; init; }
    public CharacterSfxKind? TriggerCharacterSfx { get; init; }
    public CharacterId? SpotlightMotifCharacter { get; init; }
    public int? SuggestedTrackIndex { get; init; }

    public string SpeakerName { get; init; } = string.Empty;
    public CharacterId? SpeakerId { get; init; }
    public string Text { get; init; } = string.Empty;

    public List<StageDirective> StageDirectives { get; init; } = new();
    public string? UnlockEvidenceId { get; init; }
    public string? UnlockRuleId { get; init; }
    public string? SetFlag { get; init; }

    public string? NextNodeId { get; init; }
    public List<ChoiceOption> Choices { get; init; } = new();
    public bool IsEnding { get; init; }
    public string EndingBadge { get; init; } = string.Empty;
}
