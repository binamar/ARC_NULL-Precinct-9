using ArcNull.Audio;
using ArcNull.Core;
using ArcNull.Graphics;
using ArcNull.Narrative;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ArcNull.UI;

public enum ActiveModal
{
    None = 0,
    Dossier = 1,
    SaveLoad = 2,
    Backlog = 3,
    AudioMixer = 4
}

public sealed class InvestigationHud
{
    private readonly Texture2D _pixel;
    private readonly BitmapFontAtlas _bodyFont;
    private readonly BitmapFontAtlas _titleFont;

    public ActiveModal Modal { get; set; } = ActiveModal.None;
    public bool AutoAdvance { get; set; }
    public string ToastMessage { get; private set; } = string.Empty;
    private float _toastTimer;

    // Top bar rects (1920x1080 virtual space)
    private readonly Rectangle _musicToggleRect = new(820, 22, 118, 56);
    private readonly Rectangle _prevTrackRect = new(946, 22, 56, 56);
    private readonly Rectangle _trackTitleRect = new(1008, 22, 340, 56);
    private readonly Rectangle _nextTrackRect = new(1354, 22, 56, 56);
    private readonly Rectangle _mixerBtnRect = new(1418, 22, 92, 56);
    private readonly Rectangle _dossierBtnRect = new(1522, 22, 134, 56);
    private readonly Rectangle _logBtnRect = new(1664, 22, 96, 56);
    private readonly Rectangle _saveBtnRect = new(1768, 22, 112, 56);

    // Dialogue & action rects
    private readonly Rectangle _dialogueBoxRect = new(44, 748, 1832, 304);
    private readonly Rectangle _autoBtnRect = new(1690, 762, 160, 44);
    private readonly Rectangle _restartBtnRect = new(1520, 976, 330, 56);

    // Modal close rect
    private readonly Rectangle _modalCloseRect = new(1640, 126, 150, 54);

    public InvestigationHud(Texture2D pixel, BitmapFontAtlas bodyFont, BitmapFontAtlas titleFont)
    {
        _pixel = pixel;
        _bodyFont = bodyFont;
        _titleFont = titleFont;
    }

    public void ShowToast(string message, float duration = 2.6f)
    {
        ToastMessage = message;
        _toastTimer = duration;
    }

    public void Update(float dt)
    {
        if (_toastTimer > 0f)
        {
            _toastTimer = MathF.Max(0f, _toastTimer - dt);
            if (_toastTimer <= 0f) ToastMessage = string.Empty;
        }
    }

    public void HandleInput(
        InputManager input,
        StoryNode currentNode,
        bool isTypingComplete,
        IReadOnlyCollection<string> collectedEvidence,
        IReadOnlyDictionary<string, bool> flags,
        ProceduralAudioEngine audio,
        SaveSystem saveSystem,
        Action completeTyping,
        Action advanceNext,
        Action<ChoiceOption> selectChoice,
        Action restartDemo,
        Action<int> onSaveSlot,
        Action<int> onLoadSlot)
    {
        if (!input.JustTapped) return;

        // Top bar controls are always accessible
        if (input.TappedInside(_musicToggleRect))
        {
            audio.MusicEnabled = !audio.MusicEnabled;
            audio.PlaySfx(SfxKind.UiClick);
            ShowToast(audio.MusicEnabled ? $"Music ON: {audio.CurrentTrack.Title}" : "Music Muted");
            return;
        }
        if (input.TappedInside(_prevTrackRect))
        {
            audio.PrevTrack();
            audio.PlaySfx(SfxKind.UiClick);
            ShowToast($"Track: {audio.CurrentTrack.Title}");
            return;
        }
        if (input.TappedInside(_nextTrackRect) || input.TappedInside(_trackTitleRect))
        {
            audio.NextTrack();
            audio.PlaySfx(SfxKind.UiClick);
            ShowToast($"Track: {audio.CurrentTrack.Title}");
            return;
        }
        if (input.TappedInside(_mixerBtnRect))
        {
            audio.PlaySfx(SfxKind.UiClick);
            Modal = Modal == ActiveModal.AudioMixer ? ActiveModal.None : ActiveModal.AudioMixer;
            return;
        }
        if (input.TappedInside(_dossierBtnRect))
        {
            audio.PlaySfx(SfxKind.UiClick);
            Modal = Modal == ActiveModal.Dossier ? ActiveModal.None : ActiveModal.Dossier;
            return;
        }
        if (input.TappedInside(_logBtnRect))
        {
            audio.PlaySfx(SfxKind.UiClick);
            Modal = Modal == ActiveModal.Backlog ? ActiveModal.None : ActiveModal.Backlog;
            return;
        }
        if (input.TappedInside(_saveBtnRect))
        {
            audio.PlaySfx(SfxKind.UiClick);
            Modal = Modal == ActiveModal.SaveLoad ? ActiveModal.None : ActiveModal.SaveLoad;
            return;
        }

        // Modal input
        if (Modal != ActiveModal.None)
        {
            if (input.TappedInside(_modalCloseRect))
            {
                audio.PlaySfx(SfxKind.UiClick);
                Modal = ActiveModal.None;
                return;
            }

            if (Modal == ActiveModal.SaveLoad)
            {
                for (int i = 0; i < 3; i++)
                {
                    int rowY = 250 + i * 160;
                    var saveRect = new Rectangle(1240, rowY + 32, 220, 64);
                    var loadRect = new Rectangle(1490, rowY + 32, 220, 64);

                    if (input.TappedInside(saveRect))
                    {
                        onSaveSlot(i);
                        audio.PlaySfx(SfxKind.SaveChime);
                        ShowToast($"Saved to Slot {i + 1}");
                        return;
                    }
                    if (input.TappedInside(loadRect) && saveSystem.SlotExists(i))
                    {
                        onLoadSlot(i);
                        audio.PlaySfx(SfxKind.SaveChime);
                        Modal = ActiveModal.None;
                        ShowToast($"Loaded Slot {i + 1}");
                        return;
                    }
                }
            }
            else if (Modal == ActiveModal.AudioMixer)
            {
                // Music volume buttons
                if (input.TappedInside(new Rectangle(760, 290, 90, 64)))
                {
                    audio.MusicVolume = MathF.Max(0f, audio.MusicVolume - 0.1f);
                    audio.PlaySfx(SfxKind.UiClick);
                    return;
                }
                if (input.TappedInside(new Rectangle(1060, 290, 90, 64)))
                {
                    audio.MusicVolume = MathF.Min(1f, audio.MusicVolume + 0.1f);
                    audio.PlaySfx(SfxKind.UiClick);
                    return;
                }
                // SFX volume buttons
                if (input.TappedInside(new Rectangle(760, 390, 90, 64)))
                {
                    audio.SfxVolume = MathF.Max(0f, audio.SfxVolume - 0.1f);
                    audio.PlaySfx(SfxKind.UiClick);
                    return;
                }
                if (input.TappedInside(new Rectangle(1060, 390, 90, 64)))
                {
                    audio.SfxVolume = MathF.Min(1f, audio.SfxVolume + 0.1f);
                    audio.PlaySfx(SfxKind.UiClick);
                    return;
                }
                // Direct 8-track selector grid
                for (int t = 0; t < audio.Tracks.Count; t++)
                {
                    int col = t % 2;
                    int row = t / 2;
                    var trackBtn = new Rectangle(240 + col * 720, 500 + row * 94, 690, 74);
                    if (input.TappedInside(trackBtn))
                    {
                        audio.SelectTrack(t);
                        audio.MusicEnabled = true;
                        audio.PlaySfx(SfxKind.UiClick);
                        ShowToast($"Playing {audio.CurrentTrack.Title}");
                        return;
                    }
                }
            }
            return;
        }

        // Auto button inside dialogue bar
        if (!currentNode.IsEnding && currentNode.Choices.Count == 0 && input.TappedInside(_autoBtnRect))
        {
            AutoAdvance = !AutoAdvance;
            audio.PlaySfx(SfxKind.UiClick);
            return;
        }

        // Ending replay button
        if (currentNode.IsEnding && isTypingComplete && input.TappedInside(_restartBtnRect))
        {
            audio.PlaySfx(SfxKind.ChoiceConfirm);
            restartDemo();
            return;
        }

        // Choice buttons when typing is complete
        if (isTypingComplete && currentNode.Choices.Count > 0)
        {
            var choiceRects = GetChoiceRects(currentNode.Choices.Count);
            for (int i = 0; i < currentNode.Choices.Count; i++)
            {
                ChoiceOption option = currentNode.Choices[i];
                bool unlocked = IsChoiceUnlocked(option, collectedEvidence, flags);
                if (unlocked && input.TappedInside(choiceRects[i]))
                {
                    audio.PlaySfx(option.IsDeduction ? SfxKind.EvidenceChime : SfxKind.ChoiceConfirm);
                    selectChoice(option);
                    return;
                }
            }
        }

        // Tap dialogue box or stage to complete typewriter or advance
        if (!currentNode.IsEnding && (currentNode.Choices.Count == 0 || !isTypingComplete))
        {
            if (!isTypingComplete)
            {
                completeTyping();
            }
            else
            {
                audio.PlaySfx(SfxKind.UiClick, 0.08f);
                advanceNext();
            }
        }
    }

    public void Draw(
        SpriteBatch sb,
        StoryNode node,
        string wrappedText,
        int visibleChars,
        bool isTypingComplete,
        IReadOnlyCollection<string> collectedEvidence,
        IReadOnlyCollection<string> unlockedRules,
        IReadOnlyDictionary<string, EvidenceItem> evidenceCatalog,
        IReadOnlyDictionary<string, WorldRuleItem> rulesCatalog,
        IReadOnlyDictionary<string, bool> flags,
        IReadOnlyList<(string Speaker, string Text)> backlog,
        ProceduralAudioEngine audio,
        SaveSystem saveSystem,
        InputManager input,
        string? fallbackBanner = null)
    {
        DrawTopBar(sb, node, collectedEvidence.Count, audio, input);
        DrawDialoguePanel(sb, node, wrappedText, visibleChars, isTypingComplete, audio, input);

        if (isTypingComplete && node.Choices.Count > 0 && Modal == ActiveModal.None)
        {
            DrawChoices(sb, node.Choices, collectedEvidence, flags, input);
        }

        if (Modal != ActiveModal.None)
        {
            DrawModal(sb, collectedEvidence, unlockedRules, evidenceCatalog, rulesCatalog, backlog, audio, saveSystem, input);
        }

        if (!string.IsNullOrEmpty(ToastMessage))
        {
            DrawToast(sb, ToastMessage);
        }

        if (!string.IsNullOrEmpty(fallbackBanner))
        {
            var badge = new Rectangle(40, 94, 620, 38);
            DrawCelPanel(sb, badge, new Color(56, 26, 18, 224), new Color(255, 178, 56), 2);
            _bodyFont.DrawText(sb, fallbackBanner, new Vector2(54, 102), new Color(255, 220, 140), 0.54f);
        }
    }

    private void DrawTopBar(SpriteBatch sb, StoryNode node, int evidenceCount, ProceduralAudioEngine audio, InputManager input)
    {
        DrawCelPanel(sb, new Rectangle(36, 16, 1848, 68), new Color(11, 17, 30, 224), new Color(0, 212, 245), 2);

        // Location badge
        _titleFont.DrawText(sb, node.LocationName.ToUpperInvariant(), new Vector2(56, 31), new Color(0, 228, 255), 0.72f);

        // Music controls
        Color musicFill = audio.MusicEnabled ? new Color(16, 62, 74) : new Color(46, 28, 36);
        Color musicBorder = audio.MusicEnabled ? new Color(80, 255, 196) : new Color(255, 110, 96);
        DrawButton(sb, _musicToggleRect, audio.MusicEnabled ? "MUS:ON" : "MUS:OFF", musicFill, musicBorder, input.IsHovering(_musicToggleRect), 0.62f);
        DrawButton(sb, _prevTrackRect, "<", new Color(20, 30, 48), new Color(0, 212, 245), input.IsHovering(_prevTrackRect), 0.72f);

        DrawCelPanel(sb, _trackTitleRect, new Color(14, 22, 36), new Color(64, 116, 148), 2);
        _bodyFont.DrawText(sb, audio.CurrentTrack.Title, new Vector2(_trackTitleRect.X + 14, _trackTitleRect.Y + 14), new Color(224, 246, 255), 0.64f);

        DrawButton(sb, _nextTrackRect, ">", new Color(20, 30, 48), new Color(0, 212, 245), input.IsHovering(_nextTrackRect), 0.72f);
        DrawButton(sb, _mixerBtnRect, "MIX", new Color(24, 34, 54), new Color(172, 128, 255), input.IsHovering(_mixerBtnRect), 0.64f);

        // Investigation tabs
        DrawButton(sb, _dossierBtnRect, $"CASE ({evidenceCount})", new Color(34, 28, 18), new Color(255, 178, 56), input.IsHovering(_dossierBtnRect), 0.64f);
        DrawButton(sb, _logBtnRect, "LOG", new Color(20, 30, 48), new Color(110, 175, 220), input.IsHovering(_logBtnRect), 0.64f);
        DrawButton(sb, _saveBtnRect, "SAVE", new Color(20, 30, 48), new Color(110, 175, 220), input.IsHovering(_saveBtnRect), 0.64f);
    }

    private void DrawDialoguePanel(
        SpriteBatch sb,
        StoryNode node,
        string wrappedText,
        int visibleChars,
        bool isTypingComplete,
        ProceduralAudioEngine audio,
        InputManager input)
    {
        Color accent = node.SpeakerId switch
        {
            CharacterId.KaelVance => new Color(0, 224, 255),
            CharacterId.Bit => new Color(80, 255, 196),
            CharacterId.OfficerLyra => new Color(255, 178, 56),
            CharacterId.Bram => new Color(235, 118, 86),
            _ => new Color(172, 128, 255)
        };

        DrawCelPanel(sb, _dialogueBoxRect, new Color(10, 15, 27, 236), accent, 3);

        // Speaker Nameplate
        var nameRect = new Rectangle(68, 718, 410, 52);
        DrawCelPanel(sb, nameRect, new Color(18, 26, 44), accent, 3);
        _titleFont.DrawText(sb, node.SpeakerName.ToUpperInvariant(), new Vector2(nameRect.X + 20, nameRect.Y + 11), accent, 0.80f);

        if (node.IsEnding)
        {
            var badgeRect = new Rectangle(500, 718, 650, 52);
            DrawCelPanel(sb, badgeRect, new Color(46, 22, 28), new Color(255, 178, 56), 2);
            _titleFont.DrawText(sb, node.EndingBadge, new Vector2(badgeRect.X + 20, badgeRect.Y + 12), new Color(255, 206, 98), 0.72f);
        }

        // Dialogue text
        _bodyFont.DrawText(sb, wrappedText, new Vector2(82, 796), new Color(238, 244, 252), 0.96f, visibleChars);

        if (!node.IsEnding && node.Choices.Count == 0)
        {
            DrawButton(
                sb,
                _autoBtnRect,
                AutoAdvance ? "AUTO: ON" : "AUTO: OFF",
                AutoAdvance ? new Color(16, 62, 74) : new Color(22, 30, 48),
                AutoAdvance ? new Color(80, 255, 196) : new Color(96, 126, 156),
                input.IsHovering(_autoBtnRect),
                0.58f);

            string cueText = isTypingComplete ? "TAP TO CONTINUE >>" : "TAP TO REVEAL";
            _bodyFont.DrawText(sb, cueText, new Vector2(1590, 1004), accent * 0.9f, 0.68f);
        }
        else if (node.IsEnding && isTypingComplete)
        {
            DrawButton(sb, _restartBtnRect, "REPLAY PROLOGUE DEMO", new Color(22, 54, 72), new Color(0, 228, 255), input.IsHovering(_restartBtnRect), 0.68f);
        }
    }

    private void DrawChoices(
        SpriteBatch sb,
        List<ChoiceOption> choices,
        IReadOnlyCollection<string> collectedEvidence,
        IReadOnlyDictionary<string, bool> flags,
        InputManager input)
    {
        var rects = GetChoiceRects(choices.Count);
        for (int i = 0; i < choices.Count; i++)
        {
            ChoiceOption opt = choices[i];
            bool unlocked = IsChoiceUnlocked(opt, collectedEvidence, flags);

            Color fill = !unlocked
                ? new Color(26, 28, 36, 228)
                : (opt.IsDeduction ? new Color(22, 54, 74, 242) : new Color(16, 24, 42, 238));
            Color border = !unlocked
                ? new Color(92, 98, 114)
                : (opt.IsDeduction ? new Color(255, 186, 64) : new Color(0, 224, 255));

            string label = unlocked ? opt.Label : $"[LOCKED CLUE] {opt.Label}";
            DrawButton(sb, rects[i], label, fill, border, unlocked && input.IsHovering(rects[i]), 0.78f);
        }
    }

    private void DrawModal(
        SpriteBatch sb,
        IReadOnlyCollection<string> collectedEvidence,
        IReadOnlyCollection<string> unlockedRules,
        IReadOnlyDictionary<string, EvidenceItem> evidenceCatalog,
        IReadOnlyDictionary<string, WorldRuleItem> rulesCatalog,
        IReadOnlyList<(string Speaker, string Text)> backlog,
        ProceduralAudioEngine audio,
        SaveSystem saveSystem,
        InputManager input)
    {
        sb.Draw(_pixel, new Rectangle(0, 0, ViewportScaler.VirtualWidth, ViewportScaler.VirtualHeight), new Color(4, 8, 16, 195));

        var panelRect = new Rectangle(120, 108, 1680, 864);
        DrawCelPanel(sb, panelRect, new Color(12, 18, 32, 248), new Color(0, 224, 255), 3);

        string header = Modal switch
        {
            ActiveModal.Dossier => "PRECINCT 9 DOSSIER // EVIDENCE & WORLD RULES",
            ActiveModal.SaveLoad => "ENCRYPTED CASE STORAGE // SAVE & LOAD",
            ActiveModal.Backlog => "INVESTIGATION TRANSCRIPT LOG",
            ActiveModal.AudioMixer => "PROCEDURAL SYNTH ENGINE // 8-TRACK JUKEBOX",
            _ => ""
        };
        _titleFont.DrawText(sb, header, new Vector2(162, 134), new Color(0, 228, 255), 0.92f);
        DrawButton(sb, _modalCloseRect, "CLOSE", new Color(56, 24, 32), new Color(255, 110, 96), input.IsHovering(_modalCloseRect), 0.68f);

        if (Modal == ActiveModal.Dossier)
        {
            // Left column: Evidence
            _titleFont.DrawText(sb, "COLLECTED EVIDENCE", new Vector2(168, 214), new Color(255, 178, 56), 0.76f);
            int ey = 264;
            if (collectedEvidence.Count == 0)
            {
                _bodyFont.DrawText(sb, "No physical or telemetry evidence logged yet.", new Vector2(168, ey), Color.LightGray, 0.74f);
            }
            else
            {
                foreach (string id in collectedEvidence)
                {
                    if (!evidenceCatalog.TryGetValue(id, out EvidenceItem? ev)) continue;
                    DrawCelPanel(sb, new Rectangle(164, ey, 760, 162), new Color(18, 28, 46), new Color(255, 178, 56), 2);
                    _titleFont.DrawText(sb, $"[{ev.Tag}] {ev.Title}", new Vector2(186, ey + 16), new Color(255, 206, 108), 0.70f);
                    string sum = _bodyFont.WrapText(ev.Summary, 710, 0.70f);
                    _bodyFont.DrawText(sb, sum, new Vector2(186, ey + 58), new Color(225, 236, 246), 0.70f);
                    ey += 178;
                }
            }

            // Right column: World Rules
            _titleFont.DrawText(sb, "STRICT CITY RULES", new Vector2(972, 214), new Color(80, 255, 196), 0.76f);
            int ry = 264;
            foreach (string id in unlockedRules)
            {
                if (!rulesCatalog.TryGetValue(id, out WorldRuleItem? rule)) continue;
                DrawCelPanel(sb, new Rectangle(968, ry, 780, 162), new Color(16, 30, 44), new Color(80, 255, 196), 2);
                _titleFont.DrawText(sb, rule.Title, new Vector2(990, ry + 16), new Color(118, 255, 214), 0.68f);
                string rText = _bodyFont.WrapText(rule.RuleText, 730, 0.68f);
                _bodyFont.DrawText(sb, rText, new Vector2(990, ry + 58), new Color(220, 240, 246), 0.68f);
                ry += 178;
            }
        }
        else if (Modal == ActiveModal.SaveLoad)
        {
            for (int i = 0; i < 3; i++)
            {
                int rowY = 250 + i * 160;
                DrawCelPanel(sb, new Rectangle(170, rowY, 1580, 130), new Color(18, 28, 46), new Color(72, 136, 178), 2);
                SaveData? data = saveSystem.LoadSlot(i);
                string title = data == null ? $"SLOT {i + 1} // EMPTY" : $"SLOT {i + 1} // {data.LocationName}";
                string sub = data == null ? "No saved case telemetry." : $"Node: {data.NodeId}   |   Clues: {data.CollectedEvidenceIds.Count}   |   {data.TimestampUtc}";

                _titleFont.DrawText(sb, title, new Vector2(204, rowY + 24), Color.White, 0.78f);
                _bodyFont.DrawText(sb, sub, new Vector2(204, rowY + 70), new Color(172, 206, 228), 0.68f);

                DrawButton(sb, new Rectangle(1240, rowY + 32, 220, 64), "SAVE HERE", new Color(18, 56, 74), new Color(0, 224, 255), input.IsHovering(new Rectangle(1240, rowY + 32, 220, 64)), 0.68f);
                bool hasSlot = data != null;
                DrawButton(sb, new Rectangle(1490, rowY + 32, 220, 64), "LOAD", hasSlot ? new Color(24, 52, 46) : new Color(32, 34, 42), hasSlot ? new Color(80, 255, 196) : Color.Gray, hasSlot && input.IsHovering(new Rectangle(1490, rowY + 32, 220, 64)), 0.68f);
            }
        }
        else if (Modal == ActiveModal.Backlog)
        {
            int start = Math.Max(0, backlog.Count - 6);
            int y = 224;
            for (int i = start; i < backlog.Count; i++)
            {
                var entry = backlog[i];
                _titleFont.DrawText(sb, entry.Speaker.ToUpperInvariant(), new Vector2(170, y), new Color(0, 224, 255), 0.66f);
                string wrapped = _bodyFont.WrapText(entry.Text, 1520, 0.72f);
                _bodyFont.DrawText(sb, wrapped, new Vector2(170, y + 34), new Color(230, 238, 246), 0.72f);
                y += 116;
            }
        }
        else if (Modal == ActiveModal.AudioMixer)
        {
            _titleFont.DrawText(sb, "SYNTHESIS ENGINE MIXER", new Vector2(240, 226), new Color(172, 128, 255), 0.76f);

            // Music Volume row
            _bodyFont.DrawText(sb, $"MUSIC VOLUME: {(int)MathF.Round(audio.MusicVolume * 100)}%", new Vector2(240, 304), Color.White, 0.78f);
            DrawButton(sb, new Rectangle(760, 290, 90, 64), "-", new Color(24, 34, 54), new Color(0, 224, 255), false, 0.85f);
            DrawCelPanel(sb, new Rectangle(866, 308, 178, 28), new Color(18, 26, 40), new Color(72, 118, 148), 2);
            sb.Draw(_pixel, new Rectangle(870, 312, (int)(170 * audio.MusicVolume), 20), new Color(0, 224, 255));
            DrawButton(sb, new Rectangle(1060, 290, 90, 64), "+", new Color(24, 34, 54), new Color(0, 224, 255), false, 0.85f);

            // SFX Volume row
            _bodyFont.DrawText(sb, $"SFX VOLUME:   {(int)MathF.Round(audio.SfxVolume * 100)}%", new Vector2(240, 404), Color.White, 0.78f);
            DrawButton(sb, new Rectangle(760, 390, 90, 64), "-", new Color(24, 34, 54), new Color(255, 178, 56), false, 0.85f);
            DrawCelPanel(sb, new Rectangle(866, 408, 178, 28), new Color(18, 26, 40), new Color(72, 118, 148), 2);
            sb.Draw(_pixel, new Rectangle(870, 412, (int)(170 * audio.SfxVolume), 20), new Color(255, 178, 56));
            DrawButton(sb, new Rectangle(1060, 390, 90, 64), "+", new Color(24, 34, 54), new Color(255, 178, 56), false, 0.85f);

            // 8 Track grid
            for (int t = 0; t < audio.Tracks.Count; t++)
            {
                int col = t % 2;
                int row = t / 2;
                var rect = new Rectangle(240 + col * 720, 500 + row * 94, 690, 74);
                bool active = t == audio.CurrentTrackIndex;
                MusicTrackDefinition def = audio.Tracks[t];
                DrawButton(
                    sb,
                    rect,
                    $"{def.Title}  [{def.Bpm} BPM]",
                    active ? new Color(18, 62, 74) : new Color(18, 28, 46),
                    active ? new Color(80, 255, 196) : new Color(72, 118, 148),
                    active,
                    0.68f);
            }
        }
    }

    private void DrawToast(SpriteBatch sb, string message)
    {
        var rect = new Rectangle(580, 102, 760, 54);
        DrawCelPanel(sb, rect, new Color(14, 34, 48, 236), new Color(80, 255, 196), 2);
        Vector2 size = _bodyFont.MeasureString(message, 0.72f);
        _bodyFont.DrawText(sb, message, new Vector2(rect.X + (rect.Width - size.X) * 0.5f, rect.Y + 13), new Color(210, 255, 240), 0.72f);
    }

    private void DrawButton(SpriteBatch sb, Rectangle rect, string text, Color fill, Color border, bool highlighted, float textScale)
    {
        Color finalFill = highlighted ? Color.Lerp(fill, border, 0.25f) : fill;
        DrawCelPanel(sb, rect, finalFill, border, 2);

        Vector2 size = _bodyFont.MeasureString(text, textScale);
        Vector2 pos = new(rect.X + (rect.Width - size.X) * 0.5f, rect.Y + (rect.Height - size.Y) * 0.5f);
        _bodyFont.DrawText(sb, text, pos, Color.White, textScale);
    }

    private void DrawCelPanel(SpriteBatch sb, Rectangle rect, Color fill, Color border, int thickness)
    {
        sb.Draw(_pixel, rect, fill);
        sb.Draw(_pixel, new Rectangle(rect.X, rect.Y, rect.Width, thickness), border);
        sb.Draw(_pixel, new Rectangle(rect.X, rect.Bottom - thickness, rect.Width, thickness), border);
        sb.Draw(_pixel, new Rectangle(rect.X, rect.Y, thickness, rect.Height), border);
        sb.Draw(_pixel, new Rectangle(rect.Right - thickness, rect.Y, thickness, rect.Height), border);
    }

    private static List<Rectangle> GetChoiceRects(int count)
    {
        var list = new List<Rectangle>(count);
        int startY = 714 - count * 92;
        for (int i = 0; i < count; i++)
        {
            list.Add(new Rectangle(260, startY + i * 92, 1400, 76));
        }
        return list;
    }

    private static bool IsChoiceUnlocked(ChoiceOption option, IReadOnlyCollection<string> evidence, IReadOnlyDictionary<string, bool> flags)
    {
        if (!string.IsNullOrEmpty(option.RequiredEvidenceId) && !evidence.Contains(option.RequiredEvidenceId))
        {
            return false;
        }
        if (!string.IsNullOrEmpty(option.RequiredFlag) && (!flags.TryGetValue(option.RequiredFlag, out bool val) || !val))
        {
            return false;
        }
        return true;
    }
}
