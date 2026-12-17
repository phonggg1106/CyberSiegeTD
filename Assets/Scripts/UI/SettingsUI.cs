using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using AnutoTD.Core;
using AnutoTD.Towers;
using static AnutoTD.UI.SiegeUI;

namespace AnutoTD.UI
{
    public sealed class SettingsUI : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        private GameObject overlay;
        public static int ClosedAtFrame { get; private set; } = -1;
        private RectTransform panel, pause;
        private Button resumeButton;
        private TextMeshProUGUI muteLabel;
        private Image muteIcon;
        private Slider musicSlider;
        private Slider effectsSlider;
        private TextMeshProUGUI musicPercent;
        private TextMeshProUGUI effectsPercent;
        private Toggle enemyHealth;
        private Image toggleTrack;
        private Image toggleKnob;
        private Button openButton;
        private bool ownsPause;
        private float previousTimeScale;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState() { IsOpen = false; ClosedAtFrame = -1; }

        public static SettingsUI Create(Transform parent)
        {
            SettingsUI existing = parent.GetComponentInChildren<SettingsUI>(true);
            if (existing != null) return existing;
            return MenuUIFactory.Stretch("SettingsUI", parent).gameObject.AddComponent<SettingsUI>();
        }

        public void SetEntryButtonVisible(bool visible) { openButton.gameObject.SetActive(visible); }

        private void Awake()
        {
            openButton = Btn("SettingsButton", transform, "", 0, 0, 55, 55, Open);
            Icon("gear", openButton.transform, 0, 0, 28, White);
            RectTransform buttonRect = (RectTransform)openButton.transform;
            buttonRect.anchorMin = buttonRect.anchorMax = buttonRect.pivot = Vector2.one;
            buttonRect.anchoredPosition = new Vector2(-20f, -18f);

            string scene = SceneManager.GetActiveScene().name;
            bool menu = scene == "MainMenu";
            float offset = menu ? 28 : 0;
            overlay = Fill("SettingsOverlay", transform, ModalShade, true).gameObject;
            RectTransform layout = Fit("SettingsLayout", overlay.transform);
            if (scene == "SampleScene") BuildPause(layout);
            panel = Window("Panel", layout, 0, 0, 615, 499 + 2 * offset, true).rectTransform;
            Box("Accent", panel, -220, 248 + offset, 85, 6, Gold);
            Label("Title", panel, "Cài đặt", -90, 184 + offset, 350, 62, 39, White, TextAlignmentOptions.Left);
            Button close = Btn("Close", panel, "", 237, 184 + offset, 55, 55, ReturnFromSettings);
            Icon("close", close.transform, 0, 0, 24, White);
            Button defaults = Btn("Defaults", panel, "", 129, 184 + offset, 138, 55, () =>
            {
                GamePreferences.RestoreDefaults();
                Refresh();
            });
            Label("Reset", defaults.transform, "Mặc định", 12, 0, 97, 31, 17, White);
            Icon("reset", defaults.transform, -48, 0, 19, White);
            Box("Divider", panel, 0, 132 + offset, 529, 1, Line);

            musicSlider = VolumeRow("Music", "music", "Nhạc nền", 81 + offset, out musicPercent);
            effectsSlider = VolumeRow("Effects", "sound", "Hiệu ứng", 3 + offset, out effectsPercent);
            musicSlider.onValueChanged.AddListener(value =>
            {
                GamePreferences.SetMusic(value / 100f);
                musicPercent.text = $"{value:0}%";
            });
            effectsSlider.onValueChanged.AddListener(value =>
            {
                GamePreferences.SetEffects(value / 100f);
                effectsPercent.text = $"{value:0}%";
                GameAudio.PlayEffect(0, 0.35f, 1.3f);
            });

            RectTransform row = Box("EnemyHealth", panel, 0, -77 + offset, 530, 62, Color.clear, true).rectTransform;
            Icon("enemy", row, -250, 0, 28, White);
            Label("Caption", row, "Hiện thanh máu quái", -38, 0, 366, 45, 21, White, TextAlignmentOptions.Left);
            toggleTrack = Card("Switch", row, 232, 0, 64, 34, Mint);
            toggleKnob = Pic("Knob", toggleTrack.transform, Art("Circle"), 15, 0, 24, 24);
            toggleKnob.color = Ink;
            enemyHealth = row.gameObject.AddComponent<Toggle>();
            enemyHealth.targetGraphic = toggleTrack;
            enemyHealth.onValueChanged.AddListener(visible =>
            {
                PaintToggle(visible);
                GamePreferences.SetEnemyHealth(visible);
            });

            Button mute = Btn("Mute", panel, "", -136, -175 + offset, 257, 65, () =>
            {
                AudioListener.volume = AudioListener.volume > 0 ? 0 : 1;
                PaintMute();
            });
            muteLabel = Label("Caption", mute.transform, "", 18, 0, 155, 40, 22, White);
            muteIcon = Icon("sound", mute.transform, -50, 0, 24, White);
            Button done = Btn("Done", panel, "", 136, -175 + offset, 257, 65, ReturnFromSettings, true);
            Label("Caption", done.transform, "Xong", -18, 0, 100, 40, 22, Ink);
            Icon("check", done.transform, 34, 0, 24, Ink);
            if (menu)
            {
                var quit = Btn("Quit", panel, "Thoát game", 0, -220, 529, 44, MainMenuUI.QuitGame, size: 18);
                quit.GetComponentInChildren<TextMeshProUGUI>(true).color = Red;
            }
            overlay.SetActive(false);
        }

        private void BuildPause(RectTransform layout)
        {
            pause = Window("PausePanel", layout, 0, 0, 492, 574, true).rectTransform;
            Box("Accent", pause, -159, 286, 85, 6, Gold);
            var stage = StageManager.Instance != null ? StageManager.Instance.CurrentStage : null;
            string tag = stage != null ? $"{Region(stage.mapIndex)}  /  MÀN {stage.stageIndex:00}" : "CYBERSIEGE";
            Label("Stage", pause, tag, 0, 238, 406, 33, 17, Gold).characterSpacing = 5;
            Label("Title", pause, "Tạm dừng", 0, 190, 406, 62, 44, White).characterSpacing = -2;
            resumeButton = PauseAction("Resume", "Tiếp tục", "play", 99, 68, Close, true);
            PauseAction("Retry", "Chơi lại", "reset", 20, 64, Retry);
            PauseAction("Options", "Cài đặt", "gear", -57, 64, () => ShowPage(false));
            PauseAction("Campaign", "Chiến dịch", "map", -134, 64, () => LeaveStage("LevelSelect"));
            PauseAction("Home", "Menu chính", "home", -211, 64, () => LeaveStage("MainMenu"));
        }

        private Button PauseAction(string name, string title, string icon, float y, float height,
            UnityEngine.Events.UnityAction action, bool primary = false)
        {
            Button button = Btn(name, pause, "", 0, y, 406, height, action, primary);
            Color color = primary ? Ink : White;
            Label("Caption", button.transform, title, 18, 0, 320, 44, primary ? 26 : 22, color);
            Icon(icon, button.transform, title.Length > 8 ? -77 : -60, 0, 24, color);
            return button;
        }

        private void PaintMute()
        {
            bool muted = AudioListener.volume <= 0;
            muteLabel.text = muted ? "Bật âm" : "Tắt âm";
            muteIcon.sprite = Art(muted ? "mute" : "sound");
        }

        private void PaintToggle(bool visible)
        {
            toggleTrack.color = visible ? Mint : Hex("65818A");
            toggleKnob.color = visible ? Ink : White;
            toggleKnob.rectTransform.anchoredPosition = new Vector2(visible ? 15 : -15, 0);
        }

        private Slider VolumeRow(string name, string icon, string caption, float y, out TextMeshProUGUI percentage)
        {
            Icon(icon, panel, -250, y, 28, White);
            Label(name + "Label", panel, caption, -141, y, 160, 43, 21, White, TextAlignmentOptions.Left);
            percentage = Label(name + "Percent", panel, "", 228, y, 74, 43, 21, Gold, TextAlignmentOptions.Right);

            // Keep a comfortable drag target around the thin visible track.
            RectTransform row = Box(name + "Slider", panel, 72, y, 244, 54, Color.clear, true).rectTransform;
            RectTransform track = Box("Track", row, 0, 0, 220, 8, Line).rectTransform;
            RectTransform fill = Fill("Fill", track, Gold).rectTransform;
            RectTransform handleArea = SiegeUI.Rect("HandleArea", row, 0, 0, 220, 20);
            Image grip = Pic("Handle", handleArea, Art("Circle"), 0, 0, 20, 0);
            grip.color = Gold;
            Slider slider = row.gameObject.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 100f;
            slider.wholeNumbers = true;
            slider.fillRect = fill;
            slider.handleRect = grip.rectTransform;
            slider.targetGraphic = grip;
            return slider;
        }

        private void OnEnable() { GameManager.OnGameStateChanged += HandleGameState; }
        private void OnDisable()
        {
            GameManager.OnGameStateChanged -= HandleGameState;
            Close();
        }

        private void Update()
        {
            bool upgradeOpen = RunUpgradeManager.Instance != null && RunUpgradeManager.Instance.IsChoosing;
            openButton.interactable = !upgradeOpen;
            if (!ShortcutsEnabled) return;
            bool escape = Keyboard.current.escapeKey.wasPressedThisFrame;
            bool togglePause = pause != null && Keyboard.current.pKey.wasPressedThisFrame;
            if (!escape && !togglePause) return;
            if (ownsPause)
            {
                if (escape && panel.gameObject.activeSelf) ReturnFromSettings();
                else Close();
                return;
            }
            if (SiegeBook.IsOpen || SiegeBook.ClosedAtFrame == Time.frameCount || upgradeOpen) return;
            if (escape && pause == null)
            {
                if (SceneManager.GetActiveScene().name == "LevelSelect") SceneManager.LoadScene("MainMenu");
                return;
            }
            if (escape && (TowerInfoPanel.IsInspecting || SiegeBuildInput.IsPicking || SiegeBuildInput.CancelledAtFrame == Time.frameCount ||
                SupportAbilityController.IsAiming || SupportAbilityController.CancelledAtFrame == Time.frameCount ||
                TowerPlacementManager.Instance != null && TowerPlacementManager.Instance.IsRelocating)) return;
            Open();
        }

        public void Open()
        {
            if (IsOpen || RunUpgradeManager.Instance != null && RunUpgradeManager.Instance.IsChoosing) return;
            GameManager game = GameManager.Instance;
            if (game != null && (game.CurrentState == GameState.Won || game.CurrentState == GameState.Lost)) return;
            previousTimeScale = Time.timeScale;
            ownsPause = true;
            IsOpen = true;
            Time.timeScale = 0f;
            GameAudio.StopEffects();
            transform.SetAsLastSibling();
            Backdrop(overlay);
            overlay.SetActive(true);
            ShowPage(pause != null);
        }

        private void ReturnFromSettings()
        {
            if (pause != null) ShowPage(true);
            else Close();
        }

        private void ShowPage(bool paused)
        {
            if (pause != null) pause.gameObject.SetActive(paused);
            panel.gameObject.SetActive(!paused);
            if (!paused) Refresh();
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(paused ? resumeButton.gameObject : musicSlider.gameObject);
        }

        private void Refresh()
        {
            PaintMute();
            musicSlider.SetValueWithoutNotify(Mathf.Round(GamePreferences.MusicVolume * 100f));
            effectsSlider.SetValueWithoutNotify(Mathf.Round(GamePreferences.EffectsVolume * 100f));
            musicPercent.text = $"{musicSlider.value:0}%";
            effectsPercent.text = $"{effectsSlider.value:0}%";
            enemyHealth.SetIsOnWithoutNotify(GamePreferences.ShowEnemyHealth);
            PaintToggle(enemyHealth.isOn);
        }

        private void Close() { Hide(true); }

        private void Hide(bool restoreTime)
        {
            if (!ownsPause) return;
            ClosedAtFrame = Time.frameCount;
            ownsPause = false;
            IsOpen = false;
            overlay.SetActive(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            if (restoreTime) Time.timeScale = previousTimeScale;
            GamePreferences.Save();
        }

        private void HandleGameState(GameState state)
        {
            if (state == GameState.Won || state == GameState.Lost) Hide(false);
        }

        private void Retry()
        {
            var stage = StageManager.Instance;
            int index = stage != null ? stage.CurrentStageIndex : 0;
            Hide(false);
            Time.timeScale = 1f;
            if (index > 0) StageManager.LaunchStage(index);
            else SceneManager.LoadScene("SampleScene");
        }

        private void LeaveStage(string scene)
        {
            Hide(false);
            Time.timeScale = 1f;
            SceneManager.LoadScene(scene);
        }

        private void OnApplicationFocus(bool focused) { if (!focused) GamePreferences.Save(); }
        private void OnApplicationQuit() { GamePreferences.Save(); }
    }
}
