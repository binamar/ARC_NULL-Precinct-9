using ArcNull.Audio;
using ArcNull.Graphics;

namespace ArcNull.Narrative;

public static class PrologueDemoScript
{
    public static Dictionary<string, EvidenceItem> BuildEvidenceCatalog()
    {
        return new Dictionary<string, EvidenceItem>
        {
            ["ev_dry_seal"] = new EvidenceItem
            {
                Id = "ev_dry_seal",
                Title = "Intact Ward Seal (40m Radius)",
                Tag = "TELEMETRY",
                Summary = "Precinct 9 Pylon logs show zero mana spikes or barrier interruptions between 01:40 and 02:15."
            },
            ["ev_copper_shaving"] = new EvidenceItem
            {
                Id = "ev_copper_shaving",
                Title = "Damp Copper Shaving",
                Tag = "PHYSICAL",
                Summary = "Found beneath the steel storm drain grate. Freshly sheared by heavy iron—not melted by spellfire."
            },
            ["ev_charm_flicker"] = new EvidenceItem
            {
                Id = "ev_charm_flicker",
                Title = "Giant Hospital Charm Resonance",
                Tag = "ARCANE",
                Summary = "Bram's collar charm dimmed by 40% when he crossed the outer perimeter—proving the field works on active charms too."
            }
        };
    }

    public static Dictionary<string, WorldRuleItem> BuildRulesCatalog()
    {
        return new Dictionary<string, WorldRuleItem>
        {
            ["rule_ward_zone"] = new WorldRuleItem
            {
                Id = "rule_ward_zone",
                Title = "RULE 01: Anti-Magic Suppression Zone",
                RuleText = "Active Police Ward Pylons neutralize all spellcasting and teleportation within 40 meters. Passive medical charms suffer severe attenuation, never silent bypass."
            },
            ["rule_digital_link"] = new WorldRuleItem
            {
                Id = "rule_digital_link",
                Title = "RULE 02: Digital Consciousness Limits",
                RuleText = "Bit occupies physical encrypted flash storage inside Kael's handset. Air-gapped hardware cannot be entered remotely without a physical tap."
            },
            ["rule_giant_mass"] = new WorldRuleItem
            {
                Id = "rule_giant_mass",
                Title = "RULE 03: Shrinking Charm Residual Mass",
                RuleText = "Giant Hospital charms compress height to ~1.95m, but kinetic grip strength and saltwater lung-scarring remain disproportionately dense."
            }
        };
    }

    public static Dictionary<string, StoryNode> BuildPrologueNodes()
    {
        var nodes = new Dictionary<string, StoryNode>();

        void Add(StoryNode node) => nodes[node.Id] = node;

        Add(new StoryNode
        {
            Id = "p01_alley_arrival",
            LocationName = "Precinct 9 Harbor — Ward Gate 04",
            Scene = BackgroundSceneId.PrecinctHarborGate,
            BarrierStrength = 0.90f,
            SuggestedTrackIndex = 0,
            TriggerCharacterSfx = CharacterSfxKind.LyraTaserCrackle,
            SpotlightMotifCharacter = CharacterId.OfficerLyra,
            SpeakerName = "Officer Lyra",
            SpeakerId = CharacterId.OfficerLyra,
            Text = "Step behind the blue line, Vance. My arc-taser has been humming since the courier tripped the alarm, and I am not filing another charred-coat report tonight.",
            StageDirectives = new()
            {
                new StageDirective { Slot = StageSlot.Left, Character = CharacterId.KaelVance, Pose = CharacterPose.Idle, Cue = MotionCue.EnterSlide },
                new StageDirective { Slot = StageSlot.Right, Character = CharacterId.OfficerLyra, Pose = CharacterPose.Action, Cue = MotionCue.LeanIn },
                new StageDirective { Slot = StageSlot.Center, ClearSlot = true },
                new StageDirective { Slot = StageSlot.PhoneHolo, ClearSlot = true }
            },
            NextNodeId = "p02_bit_hologram"
        });

        Add(new StoryNode
        {
            Id = "p02_bit_hologram",
            LocationName = "Precinct 9 Harbor — Ward Gate 04",
            Scene = BackgroundSceneId.PrecinctHarborGate,
            BarrierStrength = 0.90f,
            TriggerCharacterSfx = CharacterSfxKind.BitHoloBuzz,
            SpotlightMotifCharacter = CharacterId.Bit,
            SpeakerName = "Bit",
            SpeakerId = CharacterId.Bit,
            Text = "She's bluffing, Kael. Battery indicator on her baton is at eleven percent. Though—oof—that pylon behind her is throwing enough null-static to make my projection itch.",
            StageDirectives = new()
            {
                new StageDirective { Slot = StageSlot.Left, Character = CharacterId.KaelVance, Pose = CharacterPose.Smirk },
                new StageDirective { Slot = StageSlot.Right, Character = CharacterId.OfficerLyra, Pose = CharacterPose.Serious },
                new StageDirective { Slot = StageSlot.PhoneHolo, Character = CharacterId.Bit, Pose = CharacterPose.Smirk, Cue = MotionCue.EnterSlide }
            },
            UnlockRuleId = "rule_digital_link",
            NextNodeId = "p03_lyra_claim"
        });

        Add(new StoryNode
        {
            Id = "p03_lyra_claim",
            LocationName = "Precinct 9 Harbor — Ward Gate 04",
            Scene = BackgroundSceneId.PrecinctHarborGate,
            BarrierStrength = 0.95f,
            BarrierAlert = 0.45f,
            TriggerBarrierZapSfx = true,
            SpeakerName = "Officer Lyra",
            SpeakerId = CharacterId.OfficerLyra,
            Text = "Watch the hologram bleed, detective. Courier's case vanished from the locked cage five minutes ago. Gate padlock wasn't cut—so either a ghost walked through, or someone warped it out.",
            StageDirectives = new()
            {
                new StageDirective { Slot = StageSlot.Left, Character = CharacterId.KaelVance, Pose = CharacterPose.Thinking, Cue = MotionCue.Breathing },
                new StageDirective { Slot = StageSlot.Right, Character = CharacterId.OfficerLyra, Pose = CharacterPose.Serious, Cue = MotionCue.LeanIn },
                new StageDirective { Slot = StageSlot.PhoneHolo, Character = CharacterId.Bit, Pose = CharacterPose.Surprised, Cue = MotionCue.Shock }
            },
            UnlockRuleId = "rule_ward_zone",
            NextNodeId = "p04_bram_suspect"
        });

        Add(new StoryNode
        {
            Id = "p04_bram_suspect",
            LocationName = "Precinct 9 Harbor — Ward Gate 04",
            Scene = BackgroundSceneId.PrecinctHarborGate,
            BarrierStrength = 0.88f,
            TriggerCharacterSfx = CharacterSfxKind.BramCharmHum,
            SpotlightMotifCharacter = CharacterId.Bram,
            SpeakerName = "Bram",
            SpeakerId = CharacterId.Bram,
            Text = "Don't look at me with that scanner eye, copper. My hospital charm's already wheezing just sitting ten paces from your blue pole. If I tried a blink-spell, my ribs would snap back to three meters.",
            StageDirectives = new()
            {
                new StageDirective { Slot = StageSlot.Left, Character = CharacterId.KaelVance, Pose = CharacterPose.Serious },
                new StageDirective { Slot = StageSlot.Center, Character = CharacterId.Bram, Pose = CharacterPose.Serious, Cue = MotionCue.EnterSlide },
                new StageDirective { Slot = StageSlot.Right, Character = CharacterId.OfficerLyra, Pose = CharacterPose.Idle },
                new StageDirective { Slot = StageSlot.PhoneHolo, ClearSlot = true }
            },
            UnlockEvidenceId = "ev_charm_flicker",
            UnlockRuleId = "rule_giant_mass",
            NextNodeId = "p05_kael_choice"
        });

        Add(new StoryNode
        {
            Id = "p05_kael_choice",
            LocationName = "Precinct 9 Harbor — Ward Gate 04",
            Scene = BackgroundSceneId.PrecinctHarborGate,
            BarrierStrength = 0.90f,
            SpeakerName = "Kael Vance",
            SpeakerId = CharacterId.KaelVance,
            Text = "Wait. Everyone shut up for ten seconds. Let's check what actually broke before we blame magic inside a suppression cage.",
            StageDirectives = new()
            {
                new StageDirective { Slot = StageSlot.Left, Character = CharacterId.KaelVance, Pose = CharacterPose.Thinking },
                new StageDirective { Slot = StageSlot.Center, Character = CharacterId.Bram, Pose = CharacterPose.Idle },
                new StageDirective { Slot = StageSlot.Right, Character = CharacterId.OfficerLyra, Pose = CharacterPose.Idle }
            },
            Choices = new()
            {
                new ChoiceOption
                {
                    Label = "Have Bit audit the Ward Pylon telemetry log",
                    NextNodeId = "p06_pylon_log",
                    GrantEvidenceId = "ev_dry_seal",
                    SetFlag = "checked_pylon"
                },
                new ChoiceOption
                {
                    Label = "Inspect the storm drain beneath the courier cage",
                    NextNodeId = "p07_storm_drain",
                    GrantEvidenceId = "ev_copper_shaving",
                    SetFlag = "checked_drain"
                },
                new ChoiceOption
                {
                    Label = "Trust Lyra's report and arrest Bram for arcane smuggling",
                    NextNodeId = "end_early_warrant"
                }
            }
        });

        Add(new StoryNode
        {
            Id = "p06_pylon_log",
            LocationName = "Precinct 9 Harbor — Ward Gate 04",
            Scene = BackgroundSceneId.PrecinctHarborGate,
            BarrierStrength = 0.95f,
            SuggestedTrackIndex = 1,
            SpeakerName = "Bit",
            SpeakerId = CharacterId.Bit,
            Text = "Pulling pylon telemetry over short-range NFC—cleanest signal I've seen all week. Zero mana discharge, zero blink-distortion, not even a stray spark between 01:40 and 02:15.",
            StageDirectives = new()
            {
                new StageDirective { Slot = StageSlot.Left, Character = CharacterId.KaelVance, Pose = CharacterPose.Serious },
                new StageDirective { Slot = StageSlot.Center, Character = CharacterId.Bram, Pose = CharacterPose.Idle },
                new StageDirective { Slot = StageSlot.Right, Character = CharacterId.OfficerLyra, Pose = CharacterPose.Surprised, Cue = MotionCue.Recoil },
                new StageDirective { Slot = StageSlot.PhoneHolo, Character = CharacterId.Bit, Pose = CharacterPose.Action, Cue = MotionCue.EnterSlide }
            },
            NextNodeId = "p08_second_check"
        });

        Add(new StoryNode
        {
            Id = "p07_storm_drain",
            LocationName = "Precinct 9 Harbor — Ward Gate 04",
            Scene = BackgroundSceneId.PrecinctHarborGate,
            BarrierStrength = 0.85f,
            SuggestedTrackIndex = 3,
            TriggerCharacterSfx = CharacterSfxKind.KaelCyberScan,
            SpeakerName = "Kael Vance",
            SpeakerId = CharacterId.KaelVance,
            Text = "Look under the cage floor, Lyra. The padlock didn't budge because nobody used the door. Fresh copper shavings on the storm grate—sheared clean by cold steel.",
            StageDirectives = new()
            {
                new StageDirective { Slot = StageSlot.Left, Character = CharacterId.KaelVance, Pose = CharacterPose.Action, Cue = MotionCue.LeanIn },
                new StageDirective { Slot = StageSlot.Center, Character = CharacterId.Bram, Pose = CharacterPose.Surprised, Cue = MotionCue.Recoil },
                new StageDirective { Slot = StageSlot.Right, Character = CharacterId.OfficerLyra, Pose = CharacterPose.Surprised }
            },
            NextNodeId = "p08_second_check"
        });

        Add(new StoryNode
        {
            Id = "p08_second_check",
            LocationName = "Precinct 9 Harbor — Ward Gate 04",
            Scene = BackgroundSceneId.PrecinctHarborGate,
            BarrierStrength = 0.92f,
            SpeakerName = "Officer Lyra",
            SpeakerId = CharacterId.OfficerLyra,
            Text = "Hold on. Even if the thief didn't warp it, that iron grate is bolted into harbor granite. Nobody pries a storm plate from underneath without hydraulic rigs—or a Giant.",
            StageDirectives = new()
            {
                new StageDirective { Slot = StageSlot.Left, Character = CharacterId.KaelVance, Pose = CharacterPose.Thinking },
                new StageDirective { Slot = StageSlot.Center, Character = CharacterId.Bram, Pose = CharacterPose.Serious },
                new StageDirective { Slot = StageSlot.Right, Character = CharacterId.OfficerLyra, Pose = CharacterPose.Action, Cue = MotionCue.LeanIn },
                new StageDirective { Slot = StageSlot.PhoneHolo, Character = CharacterId.Bit, Pose = CharacterPose.Idle }
            },
            Choices = new()
            {
                new ChoiceOption
                {
                    Label = "[DEDUCTION] Present Ward Seal + Charm Resonance: Teleportation was impossible",
                    NextNodeId = "p09_true_deduction",
                    RequiredEvidenceId = "ev_dry_seal",
                    IsDeduction = true
                },
                new ChoiceOption
                {
                    Label = "[DEDUCTION] Present Copper Shaving: Someone came up from the harbor pipe",
                    NextNodeId = "p09_true_deduction",
                    RequiredEvidenceId = "ev_copper_shaving",
                    IsDeduction = true
                },
                new ChoiceOption
                {
                    Label = "Examine the remaining clue before confronting Lyra",
                    NextNodeId = "p08b_fill_gap",
                    GrantEvidenceId = "ev_copper_shaving"
                }
            }
        });

        Add(new StoryNode
        {
            Id = "p08b_fill_gap",
            LocationName = "Precinct 9 Harbor — Ward Gate 04",
            Scene = BackgroundSceneId.PrecinctHarborGate,
            BarrierStrength = 0.90f,
            SpeakerName = "Bit",
            SpeakerId = CharacterId.Bit,
            Text = "Wait—cross-referencing my phone's barometric sensor with the grate angle. That copper shaving wasn't pried upward from below; it was clipped downward from the lock-pin.",
            StageDirectives = new()
            {
                new StageDirective { Slot = StageSlot.PhoneHolo, Character = CharacterId.Bit, Pose = CharacterPose.Action, Cue = MotionCue.LeanIn },
                new StageDirective { Slot = StageSlot.Left, Character = CharacterId.KaelVance, Pose = CharacterPose.Smirk }
            },
            UnlockEvidenceId = "ev_dry_seal",
            NextNodeId = "p09_true_deduction"
        });

        Add(new StoryNode
        {
            Id = "p09_true_deduction",
            LocationName = "Precinct 9 Harbor — Ward Gate 04",
            Scene = BackgroundSceneId.PrecinctHarborGate,
            BarrierStrength = 0.98f,
            BarrierAlert = 0.75f,
            TriggerFlash = true,
            TriggerBarrierZapSfx = true,
            SpotlightMotifCharacter = CharacterId.KaelVance,
            SuggestedTrackIndex = 5,
            SpeakerName = "Kael Vance",
            SpeakerId = CharacterId.KaelVance,
            Text = "Think about the rule, Lyra. The pylon was live—even Bram's medical charm nearly stalled just standing at the edge. Teleporting through a dry seal leaves ash and a breaker trip. You got hit by someone who used plain mechanical leverage... and already had a key-cut.",
            StageDirectives = new()
            {
                new StageDirective { Slot = StageSlot.Left, Character = CharacterId.KaelVance, Pose = CharacterPose.Action, Cue = MotionCue.LeanIn },
                new StageDirective { Slot = StageSlot.Center, Character = CharacterId.Bram, Pose = CharacterPose.Smirk },
                new StageDirective { Slot = StageSlot.Right, Character = CharacterId.OfficerLyra, Pose = CharacterPose.Surprised, Cue = MotionCue.Shock },
                new StageDirective { Slot = StageSlot.PhoneHolo, Character = CharacterId.Bit, Pose = CharacterPose.Smirk }
            },
            NextNodeId = "p10_bram_reveal"
        });

        Add(new StoryNode
        {
            Id = "p10_bram_reveal",
            LocationName = "Giant Hospital — Pier Overlook",
            Scene = BackgroundSceneId.GiantHospitalPier,
            BarrierStrength = 0.0f,
            SuggestedTrackIndex = 7,
            SpeakerName = "Bram",
            SpeakerId = CharacterId.Bram,
            Text = "Appreciate you actually looking down instead of just measuring my shoulders, detective. Last guy I saw near that drain wore a hospital visitor pass—and walked with wings tucked under a rain slicker.",
            StageDirectives = new()
            {
                new StageDirective { Slot = StageSlot.Left, Character = CharacterId.KaelVance, Pose = CharacterPose.Serious },
                new StageDirective { Slot = StageSlot.Center, Character = CharacterId.Bram, Pose = CharacterPose.Thinking, Cue = MotionCue.EnterSlide },
                new StageDirective { Slot = StageSlot.Right, ClearSlot = true },
                new StageDirective { Slot = StageSlot.PhoneHolo, Character = CharacterId.Bit, Pose = CharacterPose.Serious }
            },
            NextNodeId = "end_prologue_clean"
        });

        Add(new StoryNode
        {
            Id = "end_early_warrant",
            LocationName = "Interrogation Zero — Precinct 9",
            Scene = BackgroundSceneId.InterrogationZero,
            BarrierStrength = 0.0f,
            SuggestedTrackIndex = 3,
            SpeakerName = "Bit",
            SpeakerId = CharacterId.Bit,
            Text = "Kael... Internal Affairs bounced the warrant in four minutes. You cuffed a Giant Hospital outpatient without checking the pylon log or the grate. Whoever stole the case is already across the bay.",
            StageDirectives = new()
            {
                new StageDirective { Slot = StageSlot.Left, Character = CharacterId.KaelVance, Pose = CharacterPose.Thinking },
                new StageDirective { Slot = StageSlot.Center, ClearSlot = true },
                new StageDirective { Slot = StageSlot.Right, ClearSlot = true },
                new StageDirective { Slot = StageSlot.PhoneHolo, Character = CharacterId.Bit, Pose = CharacterPose.Surprised, Cue = MotionCue.Shock }
            },
            IsEnding = true,
            EndingBadge = "EARLY ENDING // MISFILED WARRANT"
        });

        Add(new StoryNode
        {
            Id = "end_prologue_clean",
            LocationName = "Giant Hospital — Pier Overlook",
            Scene = BackgroundSceneId.GiantHospitalPier,
            BarrierStrength = 0.0f,
            SuggestedTrackIndex = 7,
            SpeakerName = "Bit",
            SpeakerId = CharacterId.Bit,
            Text = "Wings under a rain slicker, copper lock-shavings, and a stolen Precinct courier drive. That narrows our suspect pool across District 9 fast—ready when you are, partner.",
            StageDirectives = new()
            {
                new StageDirective { Slot = StageSlot.Left, Character = CharacterId.KaelVance, Pose = CharacterPose.Smirk },
                new StageDirective { Slot = StageSlot.Center, Character = CharacterId.Bram, Pose = CharacterPose.Idle },
                new StageDirective { Slot = StageSlot.PhoneHolo, Character = CharacterId.Bit, Pose = CharacterPose.Smirk }
            },
            IsEnding = true,
            EndingBadge = "PROLOGUE COMPLETE // TRUE BREACH LEAD"
        });

        return nodes;
    }
}
