using ArcNull.Audio;
using ArcNull.Core;
using ArcNull.Graphics;
using ArcNull.Narrative;
using ArcNull.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ArcNull;

public sealed class ArcNullGame : Game
{
    // Diagnostic isolation switch: set true to bypass LoadContent and render CornflowerBlue only.
    private const bool IsolationColorTestMode = false;

    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch? _spriteBatch;

    private readonly ViewportScaler _scaler = new();
    private readonly InputManager _input = new();
    private readonly SaveSystem _saveSystem = new();

    private Texture2D? _pixel;
    private BitmapFontAtlas? _bodyFont;
    private BitmapFontAtlas? _titleFont;
    private CharacterAtlasManager? _characterAtlases;
    private BackgroundRenderer? _backgroundRenderer;
    private ProceduralAudioEngine? _audioEngine;
    private InvestigationHud? _hud;

    private Dictionary<string, EvidenceItem> _evidenceCatalog = new();
    private Dictionary<string, WorldRuleItem> _rulesCatalog = new();
    private Dictionary<string, StoryNode> _storyNodes = new();
    private StoryNode _currentNode = new();

    private readonly Dictionary<StageSlot, CharacterMotionState> _stageSlots = new()
    {
        [StageSlot.Left] = new CharacterMotionState(),
        [StageSlot.Center] = new CharacterMotionState(),
        [StageSlot.Right] = new CharacterMotionState(),
        [StageSlot.PhoneHolo] = new CharacterMotionState()
    };

    private readonly HashSet<string> _collectedEvidence = new();
    private readonly HashSet<string> _unlockedRules = new();
    private readonly Dictionary<string, bool> _flags = new();
    private readonly List<(string Speaker, string Text)> _backlog = new();

    private string _wrappedDialogue = string.Empty;
    private float _typewriterTimer;
    private int _visibleChars;
    private float _blipAccumulator;
    private float _autoAdvanceTimer;
    private float _cameraShakeTimer;
    private float _elapsed;
    private bool _firstDrawLogged;
    private string _fallbackBanner = string.Empty;

    private float _leftAnchorX = 350f;
    private float _centerAnchorX = 960f;
    private float _rightAnchorX = 1570f;
    private float _holoAnchorX = 810f;

    public ArcNullGame()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            IsFullScreen = true,
            SupportedOrientations = DisplayOrientation.LandscapeLeft | DisplayOrientation.LandscapeRight
        };
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void Initialize()
    {
        try
        {
            CrashDiagnostics.LogStep("[05] Initialize start");
            _scaler.Update(GraphicsDevice);
            base.Initialize();
            CrashDiagnostics.LogStep("[05b] Initialize complete");
        }
        catch (Exception ex)
        {
            CrashDiagnostics.RecordException("ArcNullGame.Initialize", ex);
            throw;
        }
    }

    protected override void LoadContent()
    {
        try
        {
            CrashDiagnostics.LogStep("[06] LoadContent start");
            _spriteBatch = new SpriteBatch(GraphicsDevice);

            if (IsolationColorTestMode)
            {
                CrashDiagnostics.LogStep("[06b] IsolationColorTestMode active - skipping asset load");
                return;
            }

            CrashDiagnostics.LogStep("[07] Creating 1x1 pixel texture");
            _pixel = SkiaTextureFactory.CreateSolidPixel(GraphicsDevice);

            CrashDiagnostics.LogStep("[08] Baking BitmapFontAtlas (SkiaSharp)");
            var fallbackNotes = new List<string>();
            try
            {
                _bodyFont = BitmapFontAtlas.Bake(GraphicsDevice, 32f, bold: false);
                _titleFont = BitmapFontAtlas.Bake(GraphicsDevice, 36f, bold: true);
            }
            catch (Exception ex)
            {
                // TEMP FALLBACK: Use pure-C# 5x7 pixel font if SkiaSharp font baking fails on device.
                CrashDiagnostics.RecordSubsystemError("BitmapFontAtlas", ex);
                _bodyFont?.Dispose();
                _titleFont?.Dispose();
                _bodyFont = BitmapFontAtlas.CreateFallbackPixelFont(GraphicsDevice, 32f);
                _titleFont = BitmapFontAtlas.CreateFallbackPixelFont(GraphicsDevice, 36f);
                fallbackNotes.Add("Fallback Fonts");
            }

            CrashDiagnostics.LogStep("[09] Loading CharacterAtlasManager");
            _characterAtlases = new CharacterAtlasManager();
            _characterAtlases.LoadPrologueCast(GraphicsDevice);
            if (_characterAtlases.UsingFallbackSprites)
            {
                fallbackNotes.Add("Fallback Sprites");
            }

            CrashDiagnostics.LogStep("[10] Loading BackgroundRenderer & Shaders");
            _backgroundRenderer = new BackgroundRenderer();
            _backgroundRenderer.Load(GraphicsDevice, Content);
            if (_backgroundRenderer.UsingRenderTargetFallback) fallbackNotes.Add("No RenderTarget");
            if (_backgroundRenderer.UsingShaderFallback) fallbackNotes.Add("No Shaders");
            if (_backgroundRenderer.UsingSceneFallback) fallbackNotes.Add("Simple BG");

            CrashDiagnostics.LogStep("[11] Initializing ProceduralAudioEngine");
            _audioEngine = new ProceduralAudioEngine();
            AudioSettingsData audioSettings = _saveSystem.LoadAudioSettings();
            _audioEngine.MusicEnabled = audioSettings.MusicEnabled;
            _audioEngine.MusicVolume = audioSettings.MusicVolume;
            _audioEngine.SfxVolume = audioSettings.SfxVolume;
            _audioEngine.SelectTrack(audioSettings.SelectedTrackIndex);
            _audioEngine.StartMusic();
            if (_audioEngine.IsAudioFallbackActive)
            {
                fallbackNotes.Add("Audio Off");
            }

            CrashDiagnostics.LogStep("[12] Building InvestigationHud & Narrative");
            _hud = new InvestigationHud(_pixel, _bodyFont, _titleFont);

            _evidenceCatalog = PrologueDemoScript.BuildEvidenceCatalog();
            _rulesCatalog = PrologueDemoScript.BuildRulesCatalog();
            _storyNodes = PrologueDemoScript.BuildPrologueNodes();

            if (fallbackNotes.Count > 0)
            {
                _fallbackBanner = "TEMP MODE: " + string.Join(" | ", fallbackNotes);
            }

            CrashDiagnostics.LogStep("[13] Starting Prologue Demo");
            StartPrologueDemo();
            CrashDiagnostics.LogStep("[13b] LoadContent complete");
        }
        catch (Exception ex)
        {
            CrashDiagnostics.RecordException("ArcNullGame.LoadContent", ex);
            throw;
        }
    }

    private void StartPrologueDemo()
    {
        _collectedEvidence.Clear();
        _unlockedRules.Clear();
        _flags.Clear();
        _backlog.Clear();
        foreach (CharacterMotionState slot in _stageSlots.Values)
        {
            slot.Visible = false;
            slot.Alpha = 0f;
            slot.TargetAlpha = 0f;
            slot.Character = null;
        }
        EnterNode("p01_alley_arrival");
    }

    private void EnterNode(string nodeId)
    {
        if (!_storyNodes.TryGetValue(nodeId, out StoryNode? node))
        {
            return;
        }

        _currentNode = node;
        _wrappedDialogue = _bodyFont?.WrapText(node.Text, 1710f, 0.96f) ?? node.Text;
        _visibleChars = 0;
        _typewriterTimer = 0f;
        _blipAccumulator = 0f;
        _autoAdvanceTimer = 0f;

        if (_backlog.Count == 0 || _backlog[^1].Text != node.Text)
        {
            _backlog.Add((node.SpeakerName, node.Text));
        }

        if (_backgroundRenderer != null)
        {
            _backgroundRenderer.BarrierStrength = node.BarrierStrength;
            _backgroundRenderer.BarrierAlert = node.BarrierAlert;
            if (node.TriggerFlash)
            {
                _backgroundRenderer.FlashAmount = 0.65f;
                _cameraShakeTimer = 0.25f;
            }
        }

        if (node.TriggerBarrierZapSfx)
        {
            _audioEngine?.PlaySfx(SfxKind.BarrierZap);
        }

        if (node.TriggerCharacterSfx.HasValue)
        {
            _audioEngine?.PlayCharacterSfx(node.TriggerCharacterSfx.Value);
        }

        if (node.SuggestedTrackIndex.HasValue && _audioEngine != null)
        {
            _audioEngine.SelectTrack(node.SuggestedTrackIndex.Value);
        }

        if (!string.IsNullOrEmpty(node.UnlockEvidenceId) && _collectedEvidence.Add(node.UnlockEvidenceId))
        {
            if (_evidenceCatalog.TryGetValue(node.UnlockEvidenceId, out EvidenceItem? ev))
            {
                _hud?.ShowToast($"NEW EVIDENCE: {ev.Title}");
                _audioEngine?.PlaySfx(SfxKind.EvidenceChime);
            }
        }

        if (!string.IsNullOrEmpty(node.UnlockRuleId) && _unlockedRules.Add(node.UnlockRuleId))
        {
            if (_rulesCatalog.TryGetValue(node.UnlockRuleId, out WorldRuleItem? rule))
            {
                _hud?.ShowToast($"RULE LOGGED: {rule.Title}");
            }
        }

        if (!string.IsNullOrEmpty(node.SetFlag))
        {
            _flags[node.SetFlag] = true;
        }

        CharacterId? autoEntranceMotif = null;
        foreach (StageDirective dir in node.StageDirectives)
        {
            CharacterMotionState state = _stageSlots[dir.Slot];
            if (dir.ClearSlot)
            {
                state.Visible = false;
                state.TargetAlpha = 0f;
                continue;
            }

            if (dir.Character.HasValue)
            {
                bool isNewEntrance = !state.Visible || state.Character != dir.Character.Value;
                state.Character = dir.Character.Value;
                state.Pose = dir.Pose;
                state.Visible = true;
                state.TargetAlpha = 1f;
                if (state.Alpha < 0.05f) state.Alpha = 0.05f;
                state.TriggerCue(dir.Cue, dir.Slot);

                if (isNewEntrance && dir.Cue == MotionCue.EnterSlide && !autoEntranceMotif.HasValue)
                {
                    autoEntranceMotif = dir.Character.Value;
                }
            }
        }

        if (node.SpotlightMotifCharacter.HasValue)
        {
            _audioEngine?.PlayCharacterSpotlightMotif(node.SpotlightMotifCharacter.Value);
        }
        else if (autoEntranceMotif.HasValue)
        {
            _audioEngine?.PlayCharacterSpotlightMotif(autoEntranceMotif.Value);
        }

        foreach (CharacterMotionState slot in _stageSlots.Values)
        {
            slot.IsSpeaking = slot.Visible && slot.Character.HasValue && slot.Character == node.SpeakerId;
        }
    }

    protected override void Update(GameTime gameTime)
    {
        try
        {
            if (IsolationColorTestMode)
            {
                base.Update(gameTime);
                return;
            }

            float dt = MathF.Min(0.05f, (float)gameTime.ElapsedGameTime.TotalSeconds);
            _elapsed += dt;

            _scaler.Update(GraphicsDevice);
            _input.Update(_scaler);
            _backgroundRenderer?.Update(dt);
            _hud?.Update(dt);

            if (_cameraShakeTimer > 0f)
            {
                _cameraShakeTimer = MathF.Max(0f, _cameraShakeTimer - dt);
            }

            foreach (CharacterMotionState slot in _stageSlots.Values)
            {
                slot.Update(dt, slot.IsSpeaking ? 1.25f : 0.85f);
            }

            UpdateStageAnchors(dt);

            int totalChars = _wrappedDialogue.Length;
            bool typingComplete = _visibleChars >= totalChars;

            if (!typingComplete && _hud?.Modal == ActiveModal.None)
            {
                _typewriterTimer += dt * 46f;
                int nextChars = Math.Min(totalChars, (int)_typewriterTimer);
                if (nextChars > _visibleChars)
                {
                    _visibleChars = nextChars;
                    _blipAccumulator += dt;
                    if (_blipAccumulator > 0.065f)
                    {
                        _blipAccumulator = 0f;
                        float pitchJitter = MathF.Sin(_elapsed * 31f) * 0.045f;
                        _audioEngine?.PlayCharacterBlip(_currentNode.SpeakerId, pitchJitter);
                    }
                }
                typingComplete = _visibleChars >= totalChars;
            }
            else if (typingComplete && (_hud?.AutoAdvance ?? false) && _hud.Modal == ActiveModal.None &&
                     !_currentNode.IsEnding && _currentNode.Choices.Count == 0)
            {
                _autoAdvanceTimer += dt;
                if (_autoAdvanceTimer > 2.2f && !string.IsNullOrEmpty(_currentNode.NextNodeId))
                {
                    EnterNode(_currentNode.NextNodeId);
                }
            }

            if (_hud != null && _audioEngine != null)
            {
                _hud.HandleInput(
                    _input,
                    _currentNode,
                    typingComplete,
                    _collectedEvidence,
                    _flags,
                    _audioEngine,
                    _saveSystem,
                    completeTyping: () => _visibleChars = _wrappedDialogue.Length,
                    advanceNext: () =>
                    {
                        if (!string.IsNullOrEmpty(_currentNode.NextNodeId))
                        {
                            EnterNode(_currentNode.NextNodeId);
                        }
                    },
                    selectChoice: option =>
                    {
                        if (!string.IsNullOrEmpty(option.SetFlag)) _flags[option.SetFlag] = true;
                        if (!string.IsNullOrEmpty(option.GrantEvidenceId) && _collectedEvidence.Add(option.GrantEvidenceId))
                        {
                            if (_evidenceCatalog.TryGetValue(option.GrantEvidenceId, out EvidenceItem? ev))
                            {
                                _hud.ShowToast($"NEW EVIDENCE: {ev.Title}");
                                _audioEngine.PlaySfx(SfxKind.EvidenceChime);
                            }
                        }
                        EnterNode(option.NextNodeId);
                    },
                    restartDemo: StartPrologueDemo,
                    onSaveSlot: slot =>
                    {
                        _saveSystem.SaveSlot(slot, new SaveData
                        {
                            StoryId = _currentNode.StoryId,
                            NodeId = _currentNode.Id,
                            LocationName = _currentNode.LocationName,
                            CollectedEvidenceIds = _collectedEvidence.ToList(),
                            UnlockedRuleIds = _unlockedRules.ToList(),
                            Flags = new Dictionary<string, bool>(_flags),
                            SelectedTrackIndex = _audioEngine.CurrentTrackIndex
                        });
                    },
                    onLoadSlot: slot =>
                    {
                        SaveData? loaded = _saveSystem.LoadSlot(slot);
                        if (loaded == null) return;
                        _collectedEvidence.Clear();
                        foreach (string e in loaded.CollectedEvidenceIds) _collectedEvidence.Add(e);
                        _unlockedRules.Clear();
                        foreach (string r in loaded.UnlockedRuleIds) _unlockedRules.Add(r);
                        _flags.Clear();
                        foreach (var kv in loaded.Flags) _flags[kv.Key] = kv.Value;
                        _audioEngine.SelectTrack(loaded.SelectedTrackIndex);
                        EnterNode(loaded.NodeId);
                    });
            }

            base.Update(gameTime);
        }
        catch (Exception ex)
        {
            CrashDiagnostics.RecordException("ArcNullGame.Update", ex);
            throw;
        }
    }

    protected override void Draw(GameTime gameTime)
    {
        try
        {
            if (IsolationColorTestMode)
            {
                GraphicsDevice.Clear(Color.CornflowerBlue);
                if (!_firstDrawLogged)
                {
                    _firstDrawLogged = true;
                    CrashDiagnostics.LogStep("[14] First Draw Complete");
                }
                base.Draw(gameTime);
                return;
            }

            if (_spriteBatch == null || _backgroundRenderer == null || _characterAtlases == null || _hud == null || _pixel == null)
            {
                GraphicsDevice.Clear(new Color(8, 12, 22));
                base.Draw(gameTime);
                return;
            }

            Vector2 cameraShake = _cameraShakeTimer > 0f
                ? new Vector2(MathF.Sin(_elapsed * 75f) * 10f, MathF.Cos(_elapsed * 62f) * 7f)
                : Vector2.Zero;

            if (_backgroundRenderer.HasRenderTarget)
            {
                _backgroundRenderer.BeginSceneCapture(GraphicsDevice);
                _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
                _backgroundRenderer.DrawBackgroundLayer(_spriteBatch, _currentNode.Scene, cameraShake);
                DrawStageCharacters(_spriteBatch, cameraShake);
                _spriteBatch.End();

                _backgroundRenderer.ApplyBarrierPassIfActive(GraphicsDevice, _spriteBatch);

                bool isRainScene = _currentNode.Scene != BackgroundSceneId.InterrogationZero;
                _backgroundRenderer.CompositeToScreen(GraphicsDevice, _spriteBatch, _scaler, isRainScene);
            }
            else
            {
                // TEMP FALLBACK: Draw background and stage directly to screen when RenderTarget2D is disabled.
                GraphicsDevice.Clear(Color.Black);
                _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, null, null, null, _scaler.TransformMatrix);
                _backgroundRenderer.DrawBackgroundLayer(_spriteBatch, _currentNode.Scene, cameraShake);
                DrawStageCharacters(_spriteBatch, cameraShake);
                _spriteBatch.End();
            }

            _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, null, null, null, _scaler.TransformMatrix);
            bool typingComplete = _visibleChars >= _wrappedDialogue.Length;
            _hud.Draw(
                _spriteBatch,
                _currentNode,
                _wrappedDialogue,
                _visibleChars,
                typingComplete,
                _collectedEvidence,
                _unlockedRules,
                _evidenceCatalog,
                _rulesCatalog,
                _flags,
                _backlog,
                _audioEngine!,
                _saveSystem,
                _characterAtlases,
                _input,
                _fallbackBanner);
            _spriteBatch.End();

            if (!_firstDrawLogged)
            {
                _firstDrawLogged = true;
                CrashDiagnostics.LogStep("[14] First Draw Complete");
            }

            base.Draw(gameTime);
        }
        catch (Exception ex)
        {
            CrashDiagnostics.RecordException("ArcNullGame.Draw", ex);
            throw;
        }
    }

    private void UpdateStageAnchors(float dt)
    {
        bool centerActive = _stageSlots[StageSlot.Center].Visible && _stageSlots[StageSlot.Center].TargetAlpha > 0.05f;
        bool rightActive = _stageSlots[StageSlot.Right].Visible && _stageSlots[StageSlot.Right].TargetAlpha > 0.05f;
        bool holoActive = _stageSlots[StageSlot.PhoneHolo].Visible && _stageSlots[StageSlot.PhoneHolo].TargetAlpha > 0.05f;

        float targetLeft = 350f;
        float targetCenter = 960f;
        float targetRight = 1570f;
        float targetHolo = 810f;

        if (holoActive)
        {
            if (centerActive && rightActive)
            {
                // All 4 characters on screen: dedicate open left-center pocket strictly to Bit's handset link
                targetLeft = 250f;
                targetHolo = 496f;
                targetCenter = 1090f;
                targetRight = 1630f;
            }
            else if (!centerActive && rightActive)
            {
                targetLeft = 340f;
                targetHolo = 810f;
                targetRight = 1580f;
            }
            else if (centerActive && !rightActive)
            {
                targetLeft = 340f;
                targetCenter = 960f;
                targetHolo = 1440f;
            }
            else
            {
                targetLeft = 430f;
                targetHolo = 1140f;
            }
        }

        float lerpSpeed = MathF.Min(1f, dt * 8f);
        _leftAnchorX = MathHelper.Lerp(_leftAnchorX, targetLeft, lerpSpeed);
        _centerAnchorX = MathHelper.Lerp(_centerAnchorX, targetCenter, lerpSpeed);
        _rightAnchorX = MathHelper.Lerp(_rightAnchorX, targetRight, lerpSpeed);
        _holoAnchorX = MathHelper.Lerp(_holoAnchorX, targetHolo, lerpSpeed);
    }

    private void DrawStageCharacters(SpriteBatch sb, Vector2 cameraShake)
    {
        DrawCharacterSlot(sb, StageSlot.Left, new Vector2(_leftAnchorX, 832f), 0.96f, SpriteEffects.None, cameraShake);
        DrawCharacterSlot(sb, StageSlot.Center, new Vector2(_centerAnchorX, 836f), 0.98f, SpriteEffects.None, cameraShake);
        DrawCharacterSlot(sb, StageSlot.Right, new Vector2(_rightAnchorX, 832f), 0.96f, SpriteEffects.FlipHorizontally, cameraShake);
        DrawPhoneHologramOverlay(sb, cameraShake);
    }

    private void DrawCharacterSlot(SpriteBatch sb, StageSlot slot, Vector2 anchor, float baseScale, SpriteEffects flip, Vector2 cameraShake)
    {
        CharacterMotionState state = _stageSlots[slot];
        if (!state.Character.HasValue || state.Alpha <= 0.02f || _characterAtlases == null) return;

        CharacterAtlas atlas = _characterAtlases.Get(state.Character.Value);
        Rectangle src = atlas.GetSourceRect(state.Pose);

        float bobY = MathF.Sin(state.BreathPhase) * (state.IsSpeaking ? 5.5f : 3f);
        float shakeX = state.ShakeTimer > 0f ? MathF.Sin(_elapsed * 85f) * state.ShakeIntensity : 0f;

        Vector2 pos = new(
            anchor.X + state.OffsetX + state.RecoilOffset + shakeX + cameraShake.X,
            anchor.Y + bobY + cameraShake.Y);

        Color tint = (state.IsSpeaking ? Color.White : new Color(172, 182, 202)) * state.Alpha;
        Vector2 origin = new(CharacterAtlas.CellWidth * 0.5f, CharacterAtlas.CellHeight);

        sb.Draw(
            atlas.AtlasTexture,
            pos,
            src,
            tint,
            0f,
            origin,
            baseScale * state.ScaleBoost,
            flip,
            0f);
    }

    private void DrawPhoneHologramOverlay(SpriteBatch sb, Vector2 cameraShake)
    {
        CharacterMotionState state = _stageSlots[StageSlot.PhoneHolo];
        if (!state.Character.HasValue || state.Alpha <= 0.02f || _characterAtlases == null || _pixel == null || _titleFont == null)
            return;

        CharacterAtlas atlas = _characterAtlases.Get(state.Character.Value);
        Rectangle src = atlas.GetSourceRect(state.Pose);

        bool compact = _stageSlots[StageSlot.Center].Visible && _stageSlots[StageSlot.Center].TargetAlpha > 0.05f
                    && _stageSlots[StageSlot.Right].Visible && _stageSlots[StageSlot.Right].TargetAlpha > 0.05f;

        int frameW = compact ? 280 : 300;
        int imgW = frameW - 28;
        int imgH = (int)(imgW * 1.2f); // Exact 640:768 (5:6) aspect ratio
        int frameH = imgH + 58;

        int fx = (int)_holoAnchorX + (int)(state.OffsetX * 0.25f + cameraShake.X);
        int fy = (compact ? 156 : 146) + (int)(MathF.Sin(state.BreathPhase * 1.4f) * 6f + cameraShake.Y);
        var frameRect = new Rectangle(fx, fy, frameW, frameH);

        float flicker = 0.90f + 0.10f * MathF.Sin(_elapsed * 24f);
        Color frameColor = new Color(8, 34, 46, 208) * state.Alpha;
        Color borderCol = (state.IsSpeaking ? new Color(96, 255, 212) : new Color(56, 204, 176)) * state.Alpha * flicker;

        sb.Draw(_pixel, frameRect, frameColor);
        sb.Draw(_pixel, new Rectangle(frameRect.X, frameRect.Y, frameRect.Width, 3), borderCol);
        sb.Draw(_pixel, new Rectangle(frameRect.X, frameRect.Bottom - 3, frameRect.Width, 3), borderCol);
        sb.Draw(_pixel, new Rectangle(frameRect.X, frameRect.Y, 3, frameRect.Height), borderCol);
        sb.Draw(_pixel, new Rectangle(frameRect.Right - 3, frameRect.Y, 3, frameRect.Height), borderCol);

        // Sleek glowing corner brackets
        sb.Draw(_pixel, new Rectangle(frameRect.X - 3, frameRect.Y - 3, 22, 5), borderCol);
        sb.Draw(_pixel, new Rectangle(frameRect.Right - 19, frameRect.Y - 3, 22, 5), borderCol);
        sb.Draw(_pixel, new Rectangle(frameRect.X - 3, frameRect.Bottom - 2, 22, 5), borderCol);
        sb.Draw(_pixel, new Rectangle(frameRect.Right - 19, frameRect.Bottom - 2, 22, 5), borderCol);

        _titleFont.DrawText(sb, "BIT // HANDSET LINK", new Vector2(fx + 14, fy + 10), borderCol, 0.48f);

        var destRect = new Rectangle(fx + 14, fy + 44, imgW, imgH);
        sb.Draw(atlas.AtlasTexture, destRect, src, Color.White * state.Alpha * flicker);
    }

    protected override void OnExiting(object sender, ExitingEventArgs args)
    {
        if (_audioEngine != null)
        {
            _saveSystem.SaveAudioSettings(new AudioSettingsData
            {
                MusicEnabled = _audioEngine.MusicEnabled,
                MusicVolume = _audioEngine.MusicVolume,
                SfxVolume = _audioEngine.SfxVolume,
                SelectedTrackIndex = _audioEngine.CurrentTrackIndex
            });
        }

        _bodyFont?.Dispose();
        _titleFont?.Dispose();
        _characterAtlases?.Dispose();
        _backgroundRenderer?.Dispose();
        _audioEngine?.Dispose();
        _pixel?.Dispose();
        base.OnExiting(sender, args);
    }
}
