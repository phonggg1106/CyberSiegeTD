using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using AnutoTD.Core;
using AnutoTD.Data;

namespace AnutoTD.UI
{
    public class LevelSelectUI : MonoBehaviour
    {
        [Header("Menu assets")]
        [SerializeField] private Sprite backgroundSprite;
        [SerializeField] private Sprite levelTileSprite;
        [SerializeField] private Sprite panelSprite;
        [SerializeField] private Sprite ribbonSprite;
        [SerializeField] private Sprite filledStarSprite;
        [SerializeField] private Sprite emptyStarSprite;
        [SerializeField] private Sprite[] mapPreviews;
        [SerializeField] private Sprite[] towerIcons;
        [SerializeField] private Sprite[] enemyIcons;

        private void Start()
        {
            Time.timeScale = 1f;
            EnsureCamera();
            EnsureEventSystem();

            GameObject canvasObject = new GameObject("LevelSelectCanvas", typeof(RectTransform));
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            RectTransform root = canvasObject.GetComponent<RectTransform>();
            MenuUIFactory.Image(MenuUIFactory.Stretch("Background", root), backgroundSprite, Color.white);
            MenuUIFactory.Image(MenuUIFactory.Stretch("Shade", root), null,
                new Color(0.02f, 0.06f, 0.12f, 0.32f));

            MenuUIFactory.Text("Title", root, "CHỌN MÀN", new Vector2(900, 92),
                new Vector2(0, 460), 58);
            MenuUIFactory.Text("Progress", root,
                SaveSystem.UnlockAllStagesForTesting
                    ? $"TEST: Đã mở {SaveSystem.MaxStage}/{SaveSystem.MaxStage} màn"
                    : $"Đã mở: {SaveSystem.HighestUnlockedStage}/{SaveSystem.MaxStage}",
                new Vector2(520, 50), new Vector2(0, 403), 28);

            RectTransform frame = MenuUIFactory.Rect("StageListFrame", root,
                new Vector2(1740, 755), new Vector2(0, -32));
            MenuUIFactory.Image(frame, null, new Color(0.02f, 0.08f, 0.16f, 0.72f), true);
            RectTransform viewport = MenuUIFactory.Rect("Viewport", frame,
                new Vector2(1690, 710), Vector2.zero);
            MenuUIFactory.Image(viewport, null, new Color(0, 0, 0, 0.01f), true);
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = MenuUIFactory.Rect("Content", viewport,
                new Vector2(1660, 910), Vector2.zero);
            content.anchorMin = new Vector2(0.5f, 1f);
            content.anchorMax = new Vector2(0.5f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            GridLayoutGroup grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(145, 160);
            grid.spacing = new Vector2(18, 18);
            grid.padding = new RectOffset(15, 0, 12, 0);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 10;

            ScrollRect scroll = frame.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 35;

            StageBriefingUI briefing = gameObject.AddComponent<StageBriefingUI>();
            briefing.Initialize(root, panelSprite, ribbonSprite,
                mapPreviews, towerIcons, enemyIcons);

            for (int stage = 1; stage <= SaveSystem.MaxStage; stage++)
                AddStageButton(content, stage, briefing);
            Button back = MenuUIFactory.Button("MainMenuButton", root, null, "VỀ TRANG CHỦ",
                new Vector2(220f, 54f), Vector2.zero, () => SceneManager.LoadScene("MainMenu"));
            MenuUIFactory.StyleHudFrame(back.GetComponent<Image>());
            back.GetComponentInChildren<TextMeshProUGUI>().font = MenuUIFactory.HudFont;
            back.GetComponentInChildren<TextMeshProUGUI>().fontSize = 20f;
            RectTransform backRect = (RectTransform)back.transform;
            backRect.anchorMin = backRect.anchorMax = new Vector2(0f, 1f);
            backRect.pivot = new Vector2(0f, 1f);
            backRect.anchoredPosition = new Vector2(28f, -28f);
        }

        private void AddStageButton(RectTransform parent, int stageIndex, StageBriefingUI briefing)
        {
            bool unlocked = SaveSystem.IsStageUnlocked(stageIndex);
            int index = stageIndex;
            Button button = MenuUIFactory.Button($"Stage_{index:00}", parent, levelTileSprite,
                string.Empty, new Vector2(145, 160), Vector2.zero,
                unlocked ? (UnityEngine.Events.UnityAction)(() => briefing.Show(index)) : null);
            button.interactable = unlocked;
            Image tile = button.GetComponent<Image>();
            tile.color = unlocked ? Color.white : new Color(0.42f, 0.47f, 0.56f, 0.8f);
            TextMeshProUGUI label = button.transform.GetChild(0).GetComponent<TextMeshProUGUI>();
            label.text = stageIndex.ToString("00");
            label.fontSize = 39;
            label.rectTransform.anchoredPosition = new Vector2(0, 19);

            int stars = SaveSystem.GetBestStars(stageIndex);
            if (!unlocked)
            {
                MenuUIFactory.Text("Locked", button.transform, "KHÓA",
                    new Vector2(120, 28), new Vector2(0, -43), 17);
                return;
            }

            for (int i = 0; i < 3; i++)
            {
                RectTransform star = MenuUIFactory.Rect($"Star_{i + 1}", button.transform,
                    new Vector2(32, 32), new Vector2((i - 1) * 37, -48));
                MenuUIFactory.Image(star, i < stars ? filledStarSprite : emptyStarSprite, Color.white);
            }
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            GameObject go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        private static void EnsureCamera()
        {
            if (FindFirstObjectByType<Camera>() != null) return;

            GameObject go = new GameObject("LevelSelectCamera");
            go.transform.position = new Vector3(0f, 0f, -10f);
            Camera camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.02f, 0.06f, 0.12f);
            camera.orthographic = true;
            camera.orthographicSize = 5.4f;
        }
    }
}
