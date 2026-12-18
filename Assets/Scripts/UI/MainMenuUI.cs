using AnutoTD.Core;
using AnutoTD.Data;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static AnutoTD.UI.SiegeUI;

namespace AnutoTD.UI
{
    public sealed class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private Sprite backgroundSprite;
        [SerializeField] private RectTransform root;
        [SerializeField] private Image speaker;

        private void Start()
        {
            Time.timeScale = 1f;
            SiegeUI.BindFonts(root);
            var canvas = root.GetComponentInParent<Canvas>().transform;
            int index = SaveSystem.HighestUnlockedStage;
            var stage = Resources.Load<StageConfigSO>($"Stages/StageConfig_{index:00}");
            bool fresh = index == 1 && SaveSystem.GetBestStars(1) == 0;
            var play = root.Find("Continue");
            play.Find("Title").GetComponent<TextMeshProUGUI>().text = fresh ? "Chơi ngay" : "Tiếp tục";
            string region = Region(stage != null ? stage.mapIndex : 0);
            play.Find("Stage").GetComponent<TextMeshProUGUI>().text = $"Màn {index:00} · {region[0]}{region.Substring(1).ToLowerInvariant()}";
            Bind("Continue", () => StageManager.LaunchStage(index));
            Bind("Campaign", () => SceneManager.LoadScene("LevelSelect"));
            Bind("Handbook", () => SiegeBook.Open(canvas, true, 0));
            Bind("Settings", () => SettingsUI.Create(canvas).Open());
            Bind("Audio", ToggleSound);
            Bind("Fullscreen", ToggleFullscreen);
            EventSystem.current?.SetSelectedGameObject(play.gameObject);
        }
        private static bool Blocked => SettingsUI.IsOpen || SiegeBook.IsOpen;
        private void Bind(string name, UnityAction action)
        {
            root.Find(name).GetComponent<Button>().onClick.AddListener(() => { if (!Blocked) action(); });
        }

        private bool muted;

        private void Update()
        {
            bool off = AudioListener.volume <= 0;
            if (off == muted) return;
            muted = off;
            speaker.sprite = Art(off ? "mute" : "sound");
        }

        private void ToggleSound()
        {
            if (Blocked) return;
            AudioListener.volume = AudioListener.volume > 0 ? 0 : 1;
            speaker.sprite = Art(AudioListener.volume > 0 ? "sound" : "mute");
        }

        private static void ToggleFullscreen()
        {
            if (!Blocked) Screen.fullScreen = !Screen.fullScreen;
        }

        internal static void QuitGame()
        {
            GamePreferences.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

}
