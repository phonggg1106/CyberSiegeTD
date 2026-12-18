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
        [SerializeField] private GameObject overlay;
        public static int ClosedAtFrame { get; private set; } = -1;
        [SerializeField] private RectTransform panel, pause;
        [SerializeField] private Button resumeButton;
        [SerializeField] private TextMeshProUGUI muteLabel;
        [SerializeField] private Image muteIcon;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider effectsSlider;
        [SerializeField] private TextMeshProUGUI musicPercent;
        [SerializeField] private TextMeshProUGUI effectsPercent;
        [SerializeField] private Toggle enemyHealth;
        [SerializeField] private Image toggleTrack;
        [SerializeField] private Image toggleKnob;
        [SerializeField] private Button openButton;
        private bool ownsPause;
        private float previousTimeScale;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState() { IsOpen = false; ClosedAtFrame = -1; }

        public static SettingsUI Create(Transform parent)
        {
            SettingsUI existing = parent.GetComponentInChildren<SettingsUI>(true);
            if (existing != null) return existing;
            string scene = SceneManager.GetActiveScene().name;
            string key = scene == "MainMenu" ? "MainMenuSettings" :
                scene == "LevelSelect" ? "LevelSelectSettings" : "SettingsUI";
            return Instantiate(Resources.Load<GameObject>("UI/" + key), parent, false).GetComponent<SettingsUI>();
        }

        public void SetEntryButtonVisible(bool visible) { openButton.gameObject.SetActive(visible); }

        private void Awake()
        {
            SiegeUI.BindFonts(this);
            overlay.SetActive(false);
            openButton.onClick.AddListener(Open);
            panel.Find("Close").GetComponent<Button>().onClick.AddListener(ReturnFromSettings);
            panel.Find("Done").GetComponent<Button>().onClick.AddListener(ReturnFromSettings);
            panel.Find("Defaults").GetComponent<Button>().onClick.AddListener(() =>
            {
                GamePreferences.RestoreDefaults();
                Refresh();
            });
            panel.Find("Mute").GetComponent<Button>().onClick.AddListener(() =>
            {
                AudioListener.volume = AudioListener.volume > 0 ? 0 : 1;
                PaintMute();
            });
            var quit = panel.Find("Quit");
            if (quit != null) quit.GetComponent<Button>().onClick.AddListener(MainMenuUI.QuitGame);
            if (pause != null)
            {
                resumeButton.onClick.AddListener(Close);
                pause.Find("Retry").GetComponent<Button>().onClick.AddListener(Retry);
                pause.Find("Options").GetComponent<Button>().onClick.AddListener(() => ShowPage(false));
                pause.Find("Campaign").GetComponent<Button>().onClick.AddListener(() => LeaveStage("LevelSelect"));
                pause.Find("Home").GetComponent<Button>().onClick.AddListener(() => LeaveStage("MainMenu"));
            }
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

            enemyHealth.onValueChanged.AddListener(visible =>
            {
                PaintToggle(visible);
                GamePreferences.SetEnemyHealth(visible);
            });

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
            var stage = StageManager.Instance != null ? StageManager.Instance.CurrentStage : null;
            if (pause != null && stage != null)
                pause.Find("Stage").GetComponent<TextMeshProUGUI>().text = $"{Region(stage.mapIndex)}  /  MÀN {stage.stageIndex:00}";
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
