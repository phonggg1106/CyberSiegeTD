using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using AnutoTD.Core;

namespace AnutoTD.UI
{
    public sealed class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private Sprite backgroundSprite;

        private void Start()
        {
            Time.timeScale = 1f;
            if (FindAnyObjectByType<Camera>() == null)
            {
                GameObject cameraObject = new GameObject("MainMenuCamera", typeof(Camera));
                Camera camera = cameraObject.GetComponent<Camera>();
                camera.transform.position = new Vector3(0f, 0f, -10f);
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.01f, 0.03f, 0.06f);
            }
            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            GameObject canvasObject = new GameObject("MainMenuCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            RectTransform root = (RectTransform)canvasObject.transform;
            Image background = MenuUIFactory.Image(MenuUIFactory.Stretch("Background", root), backgroundSprite, Color.white);
            background.preserveAspect = false;
            MenuUIFactory.Image(MenuUIFactory.Stretch("Shade", root), null, new Color(0.005f, 0.015f, 0.03f, 0.22f));

            RectTransform menu = MenuUIFactory.Rect("MainMenu", root, new Vector2(760f, 660f), Vector2.zero);
            TextMeshProUGUI title = MenuUIFactory.Text("Title", menu, "ANUTO <color=#68E5FF>TD</color>",
                new Vector2(760f, 130f), new Vector2(0f, 222f), 94);
            title.font = MenuUIFactory.HudFont;
            title.fontStyle = FontStyles.Bold;
            TextMeshProUGUI subtitle = MenuUIFactory.Text("Subtitle", menu, "TOWER DEFENSE",
                new Vector2(640f, 42f), new Vector2(0f, 140f), 25);
            subtitle.font = MenuUIFactory.HudFont;
            subtitle.characterSpacing = 8f;
            subtitle.color = new Color(0.65f, 0.8f, 0.9f);

            Button play = MenuButton(menu, "Play", "CHƠI", 18f, () =>
            {
                if (!SettingsUI.IsOpen) SceneManager.LoadScene("LevelSelect");
            });
            play.GetComponentInChildren<TextMeshProUGUI>().color = new Color(0.5f, 0.95f, 1f);
            SettingsUI settings = SettingsUI.Create(root);
            settings.SetEntryButtonVisible(false);
            MenuButton(menu, "Settings", "CÀI ĐẶT", -76f, settings.Open);
            MenuButton(menu, "Quit", "THOÁT GAME", -170f, QuitGame);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(play.gameObject);
        }

        private static Button MenuButton(Transform parent, string name, string caption, float y,
            UnityEngine.Events.UnityAction action)
        {
            Button button = MenuUIFactory.Button(name, parent, null, caption,
                new Vector2(390f, 76f), new Vector2(0f, y), action);
            MenuUIFactory.StyleHudFrame(button.GetComponent<Image>());
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
            label.font = MenuUIFactory.HudFont;
            label.fontStyle = FontStyles.Bold;
            label.fontSize = 29f;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0.65f, 0.9f, 1f);
            colors.pressedColor = new Color(0.4f, 0.65f, 0.85f);
            button.colors = colors;
            return button;
        }

        private static void QuitGame()
        {
            if (SettingsUI.IsOpen) return;
            GamePreferences.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
