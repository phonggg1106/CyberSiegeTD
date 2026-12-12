using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using AnutoTD.Core;

namespace AnutoTD.UI
{
    public sealed class SettingsUI : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        private GameObject overlay;
        private RectTransform panel;
        private Slider musicSlider;
        private Slider effectsSlider;
        private TextMeshProUGUI musicPercent;
        private TextMeshProUGUI effectsPercent;
        private Toggle enemyHealth;
        private Button openButton;
        private bool ownsPause;
        private float previousTimeScale;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState() { IsOpen = false; }

        public static SettingsUI Create(Transform parent)
        {
            SettingsUI existing = parent.GetComponentInChildren<SettingsUI>(true);
            if (existing != null) return existing;
            return MenuUIFactory.Stretch("SettingsUI", parent).gameObject.AddComponent<SettingsUI>();
        }

        public void SetEntryButtonVisible(bool visible) { openButton.gameObject.SetActive(visible); }

        private void Awake()
        {
            openButton = StyledButton("SettingsButton", transform, "CÀI ĐẶT",
                new Vector2(150f, 54f), Vector2.zero, Open);
            RectTransform buttonRect = (RectTransform)openButton.transform;
            buttonRect.anchorMin = buttonRect.anchorMax = Vector2.one;
            buttonRect.pivot = Vector2.one;
            buttonRect.anchoredPosition = new Vector2(-20f, -18f);

            RectTransform shade = MenuUIFactory.Stretch("SettingsOverlay", transform);
            overlay = shade.gameObject;
            MenuUIFactory.Image(shade, null, new Color(0.005f, 0.015f, 0.035f, 0.92f), true);
            panel = MenuUIFactory.Rect("Panel", shade, new Vector2(620f, 500f), Vector2.zero);
            MenuUIFactory.StyleHudFrame(MenuUIFactory.Image(panel, null, Color.white, true));
            TextMeshProUGUI heading = Text("Title", panel, "CÀI ĐẶT", new Vector2(520f, 50f), new Vector2(0f, 200f), 34);
            heading.fontStyle = FontStyles.Bold;
            musicSlider = VolumeRow("Music", "Âm lượng nhạc", 132f, out musicPercent);
            effectsSlider = VolumeRow("Effects", "Âm lượng hiệu ứng", 48f, out effectsPercent);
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

            RectTransform toggleRow = MenuUIFactory.Rect("EnemyHealth", panel, new Vector2(500f, 54f), new Vector2(0f, -65f));
            MenuUIFactory.Image(toggleRow, null, new Color(0.06f, 0.12f, 0.19f), true);
            TextMeshProUGUI healthLabel = Text("Label", toggleRow, "Thanh HP trên đầu quái",
                new Vector2(390f, 40f), new Vector2(-35f, 0f), 22);
            healthLabel.alignment = TextAlignmentOptions.MidlineLeft;
            RectTransform check = MenuUIFactory.Rect("Checkbox", toggleRow, new Vector2(34f, 34f), new Vector2(218f, 0f));
            Image checkFrame = MenuUIFactory.Image(check, null, new Color(0.12f, 0.24f, 0.33f));
            RectTransform mark = MenuUIFactory.Rect("Mark", check, new Vector2(20f, 20f), Vector2.zero);
            Image checkmark = MenuUIFactory.Image(mark, null, new Color(0.3f, 0.88f, 1f));
            enemyHealth = toggleRow.gameObject.AddComponent<Toggle>();
            enemyHealth.targetGraphic = checkFrame;
            enemyHealth.graphic = checkmark;
            enemyHealth.onValueChanged.AddListener(GamePreferences.SetEnemyHealth);

            StyledButton("Defaults", panel, "MẶC ĐỊNH", new Vector2(232f, 58f), new Vector2(-135f, -188f), () =>
            {
                GamePreferences.RestoreDefaults();
                Refresh();
            });
            StyledButton("Close", panel, "ĐÓNG", new Vector2(232f, 58f), new Vector2(135f, -188f), Close);
            if (SceneManager.GetActiveScene().name == "SampleScene")
            {
                panel.sizeDelta = new Vector2(620f, 580f);
                foreach (RectTransform child in panel)
                    child.anchoredPosition += Vector2.up * 24f;
                Button leave = StyledButton("LeaveStage", panel, "THOÁT MÀN CHƠI",
                    new Vector2(500f, 50f), new Vector2(0f, -242f), LeaveStage);
                leave.GetComponentInChildren<TextMeshProUGUI>().color = new Color(1f, 0.55f, 0.5f);
            }
            overlay.SetActive(false);
        }

        private Slider VolumeRow(string name, string caption, float y, out TextMeshProUGUI percentage)
        {
            TextMeshProUGUI label = Text(name + "Label", panel, caption, new Vector2(400f, 34f), new Vector2(-45f, y), 23);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            percentage = Text(name + "Percent", panel, "", new Vector2(90f, 34f), new Vector2(208f, y), 23);
            percentage.color = new Color(0.4f, 0.88f, 1f);
            RectTransform row = MenuUIFactory.Rect(name + "Slider", panel, new Vector2(500f, 30f), new Vector2(0f, y - 35f));
            MenuUIFactory.Image(row, null, Color.clear, true);
            RectTransform track = MenuUIFactory.Rect("Track", row, new Vector2(488f, 6f), Vector2.zero);
            MenuUIFactory.Image(track, null, new Color(0.11f, 0.23f, 0.33f));
            RectTransform fill = MenuUIFactory.Stretch("Fill", track);
            MenuUIFactory.Image(fill, null, new Color(0.3f, 0.8f, 0.96f));
            RectTransform handleArea = MenuUIFactory.Rect("HandleArea", row, new Vector2(488f, 30f), Vector2.zero);
            RectTransform handle = MenuUIFactory.Rect("Handle", handleArea, new Vector2(16f, 26f), Vector2.zero);
            Image grip = MenuUIFactory.Image(handle, null, new Color(0.8f, 0.96f, 1f), true);
            Slider slider = row.gameObject.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 100f;
            slider.wholeNumbers = true;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = grip;
            return slider;
        }

        private static TextMeshProUGUI Text(string name, Transform parent, string caption, Vector2 size, Vector2 position, int fontSize)
        {
            TextMeshProUGUI label = MenuUIFactory.Text(name, parent, caption, size, position, fontSize);
            label.font = MenuUIFactory.HudFont;
            return label;
        }

        private static Button StyledButton(string name, Transform parent, string caption, Vector2 size, Vector2 position, UnityEngine.Events.UnityAction action)
        {
            Button button = MenuUIFactory.Button(name, parent, null, caption, size, position, action);
            MenuUIFactory.StyleHudFrame(button.GetComponent<Image>());
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
            label.font = MenuUIFactory.HudFont;
            label.fontSize = 21f;
            label.fontStyle = FontStyles.Bold;
            return button;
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
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            if (ownsPause) Close();
            else if (!upgradeOpen) Open();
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
            Refresh();
            transform.SetAsLastSibling();
            overlay.SetActive(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(musicSlider.gameObject);
            Rect size = ((RectTransform)transform.parent).rect;
            panel.localScale = Vector3.one * Mathf.Min(1f, size.width / 680f, size.height / (panel.sizeDelta.y + 60f));
        }

        private void Refresh()
        {
            musicSlider.SetValueWithoutNotify(Mathf.Round(GamePreferences.MusicVolume * 100f));
            effectsSlider.SetValueWithoutNotify(Mathf.Round(GamePreferences.EffectsVolume * 100f));
            musicPercent.text = $"{musicSlider.value:0}%";
            effectsPercent.text = $"{effectsSlider.value:0}%";
            enemyHealth.SetIsOnWithoutNotify(GamePreferences.ShowEnemyHealth);
        }

        private void Close() { Hide(true); }

        private void Hide(bool restoreTime)
        {
            if (!ownsPause) return;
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

        private void LeaveStage()
        {
            Hide(false);
            Time.timeScale = 1f;
            SceneManager.LoadScene("LevelSelect");
        }

        private void OnApplicationFocus(bool focused) { if (!focused) GamePreferences.Save(); }
        private void OnApplicationQuit() { GamePreferences.Save(); }
    }
}
