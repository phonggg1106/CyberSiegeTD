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
        private RectTransform root;
        private Image speaker;

        private void Start()
        {
            Time.timeScale = 1f;
            if (FindAnyObjectByType<Camera>() == null)
            {
                var camera = new GameObject("MainMenuCamera", typeof(Camera)).GetComponent<Camera>();
                camera.transform.position = new Vector3(0, 0, -10);
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Ink;
            }
            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var canvas = new GameObject("MainMenuCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.5f;
            Fill("Background", canvas.transform, Hex("060F14"));
            root = Fit("MainMenu", canvas.transform);
            Pic("Cover", root, Art("Cover") ?? backgroundSprite, 0, 0, 1600, 900, false);
            Pic("Shade", root, Art("Shade"), 0, 0, 1600, 900, false);
            var logo = Pic("Logo", root, Art("Logo"), -445, 198.7f, 490, 222.6f);
            Shadow shadow = logo.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Hex("051A23");
            shadow.effectDistance = new Vector2(0, -6);

            // Continue launches the highest unlocked stage from its own starting configuration.
            int index = SaveSystem.HighestUnlockedStage;
            var stage = Resources.Load<StageConfigSO>($"Stages/StageConfig_{index:00}");
            bool fresh = index == 1 && SaveSystem.GetBestStars(1) == 0;
            var play = Btn("Continue", root, "", -482, -30.5f, 406, 100,
                () => { if (!Blocked) StageManager.LaunchStage(index); }, true);
            Icon("play", play.transform, -155, 1, 42, Ink);
            Label("Title", play.transform, fresh ? "Chơi ngay" : "Tiếp tục", 9, 14, 240, 46, 33, Hex("102630"), TextAlignmentOptions.Left).characterSpacing = -1.65f;
            string region = Region(stage != null ? stage.mapIndex : 0);
            Label("Stage", play.transform, $"Màn {index:00} · {region[0]}{region.Substring(1).ToLowerInvariant()}",
                9, -20, 240, 30, 19, Hex("493B1C"), TextAlignmentOptions.Left, weight: 700).characterSpacing = 1.5f;
            Pic("Stripes", play.transform, Art("Rails"), 155, 0, 96, 100, false).color = Hex("9E59082E");

            var settings = SettingsUI.Create(canvas.transform);
            settings.SetEntryButtonVisible(false);
            Row("Campaign", "map", "Chiến dịch", -133, () => SceneManager.LoadScene("LevelSelect"));
            Row("Handbook", "book", "Sổ tay", -206, () => SiegeBook.Open(canvas.transform, true, 0));
            Row("Settings", "gear", "Cài đặt", -279, settings.Open);
            var mute = Btn("Audio", root, "", 658.5f, -381.5f, 55, 55, ToggleSound);
            speaker = Icon(AudioListener.volume > 0 ? "sound" : "mute", mute.transform, 0, 0, 26, White);
            var full = Btn("Fullscreen", root, "", 725.5f, -381.5f, 55, 55, ToggleFullscreen);
            Icon("full", full.transform, 0, 0, 25, White);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(play.gameObject);
        }

        private static bool Blocked => SettingsUI.IsOpen || SiegeBook.IsOpen;

        private void Row(string name, string icon, string label, float y, UnityAction action)
        {
            var button = Btn(name, root, "", -482, y, 406, 73, () => { if (!Blocked) action(); });
            button.transition = Selectable.Transition.None;
            button.image.sprite = Art("Nav");
            button.image.type = Image.Type.Simple;
            button.image.color = Color.white;
            var glyph = Icon(icon, button.transform, -154, 0, 28, Hex("F4DFAF"));
            var caption = Label("Caption", button.transform, label, 33, 0, 298, 45, 26, White,
                TextAlignmentOptions.Left, weight: 700);
            var arrow = Icon("next", button.transform, 169, 0, 18, Gold);
            arrow.enabled = false;
            Box("Rule", button.transform, 0, -36, 406, 1, Hex("D3F1E42B"));
            button.gameObject.AddComponent<NavigationHover>().Init(button.image, glyph, caption, arrow);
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
    internal sealed class NavigationHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        private Image surface, icon, arrow;
        private TMP_Text caption;
        public void Init(Image bg, Image glyph, TMP_Text text, Image next)
        {
            surface = bg;
            icon = glyph;
            caption = text;
            arrow = next;
        }

        private void Draw(bool on)
        {
            surface.sprite = Art(on ? "NavHover" : "Nav");
            icon.color = on ? Gold : Hex("F4DFAF");
            caption.color = on ? Gold : White;
            arrow.enabled = on;
        }

        public void OnPointerEnter(PointerEventData data) => Draw(true);
        public void OnPointerExit(PointerEventData data) => Draw(false);
        public void OnSelect(BaseEventData data) => Draw(true);
        public void OnDeselect(BaseEventData data) => Draw(false);
    }
}
