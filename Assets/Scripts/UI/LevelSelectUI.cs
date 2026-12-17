using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using AnutoTD.Core;
using AnutoTD.Data;
using static AnutoTD.UI.SiegeUI;

namespace AnutoTD.UI
{
    public class LevelSelectUI : MonoBehaviour
    {
        // Keep the LevelSelect scene's original sprite references intact.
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

        private const int RegionCount = 5;
        private const int PerRegion = 10;
        // The same positions drive both the route and the hit targets on the 1060 × 718 map.
        private static readonly Vector2[] Pins =
        {
            new Vector2(-376, -241), new Vector2(-210, -179), new Vector2(-18, -247),
            new Vector2(160, -164), new Vector2(33, -59), new Vector2(-164, -20),
            new Vector2(-97, 111), new Vector2(110, 78), new Vector2(262, 4), new Vector2(377, 162)
        };
        private readonly CampaignPin[] markers = new CampaignPin[PerRegion];
        private readonly int[] lastSelection = new int[RegionCount];
        private RectTransform root;
        private RectTransform regionView;
        private StageBriefingUI briefing;
        private int region = -1;

        private void Start()
        {
            Time.timeScale = 1f;
            EnsureCamera();
            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var go = new GameObject("LevelSelectCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.5f;
            Fill("Background", go.transform, Ink);
            root = Fit("Campaign", go.transform);
            var settings = SettingsUI.Create(go.transform);
            settings.SetEntryButtonVisible(false);
            DrawHeader(settings);
            briefing = gameObject.AddComponent<StageBriefingUI>();
            briefing.Initialize(root, panelSprite, ribbonSprite, mapPreviews, towerIcons, enemyIcons);

            int saved = SaveSystem.HighestUnlockedStage;
            int savedRegion = (saved - 1) / PerRegion;
            lastSelection[savedRegion] = saved;
            OpenRegion(savedRegion);
        }

        private void Update()
        {
            if (!ShortcutsEnabled || region < 0 || SettingsUI.IsOpen || SettingsUI.ClosedAtFrame == Time.frameCount) return;
            var keys = Keyboard.current;
            int step = keys.rightArrowKey.wasPressedThisFrame ? 1 : keys.leftArrowKey.wasPressedThisFrame ? -1 : 0;
            if (step == 0) return;
            int current = lastSelection[region] == 0 ? region * PerRegion + 1 : lastSelection[region];
            int next = Mathf.Clamp(current + step, 1, SaveSystem.MaxStage);
            if (next == current || !SaveSystem.IsStageUnlocked(next)) return;
            int target = (next - 1) / PerRegion;
            if (target == region) Select(next);
            else
            {
                lastSelection[target] = next;
                OpenRegion(target);
            }
        }

        private void DrawHeader(SettingsUI settings)
        {
            Box("Header", root, 0, 403, 1600, 94, Hex("0B222C"));
            Box("Edge", root, 0, 357, 1600, 2, Hex("46616A"));
            var back = Btn("MainMenuButton", root, "", -740, 403, 55, 55, () =>
            {
                if (!SettingsUI.IsOpen) SceneManager.LoadScene("MainMenu");
            });
            Icon("back", back.transform, 0, 0, 31, White);
            Label("Title", root, "Chiến dịch", -588, 403, 202, 56, 34, White, TextAlignmentOptions.Left)
                .characterSpacing = -2.35f;
            int stars = 0;
            for (int n = 1; n <= SaveSystem.MaxStage; n++) stars += SaveSystem.GetBestStars(n);
            float starX = 576 - 15 * (stars.ToString().Length - 1);
            Gradient("Rule", root, (starX - 538) / 2, 404, starX + 462, 1, Hex("45616A"), Hex("233E48"));
            Icon("star", root, starX, 404, 28, Gold);
            Label("TotalStars", root, stars.ToString(), 601, 403, 52, 42, 26, White, TextAlignmentOptions.Right);
            Label("PossibleStars", root, $"/ {3 * SaveSystem.MaxStage}", 664, 402, 58, 41, 21, Muted, TextAlignmentOptions.Left);
            var gear = Btn("Settings", root, "", 740, 403, 55, 55, settings.Open);
            Icon("gear", gear.transform, 0, 0, 27, White);
        }

        private void OpenRegion(int index)
        {
            if (SettingsUI.IsOpen || index == region) return;
            region = index;
            if (regionView != null)
            {
                regionView.gameObject.SetActive(false);
                Destroy(regionView.gameObject);
            }
            regionView = Rect("Region", root, -270, -3, 1060, 718);
            Sprite landscape = Art("Region" + region);
            Pic("Landscape", regionView, landscape != null ? landscape : backgroundSprite, 0, 0, 1060, 718, false);
            Pic("Shade", regionView, Art("CampaignWash"), 0, 0, 1060, 718, false);
            Gradient("PanelShadow", regionView, 515, 0, 30, 718, Hex("061B2500"), Hex("061B2566"));
            int first = region * PerRegion + 1;
            var trail = Rect("Trail", regionView, 0, 0, 1060, 718).gameObject.AddComponent<CampaignTrail>();
            trail.SetPath(Pins, first);

            Pic("Stripes", regionView, Art("Stripes"), -462, 304, 35, 15, false);
            var chapter = Label("Chapter", regionView, $"KHU VỰC {region + 1:00}", -265, 304, 330, 34, 19, Gold,
                TextAlignmentOptions.Left);
            chapter.characterSpacing = 10.5f;
            DropShadow(chapter, 3);
            var name = Label("RegionName", regionView, Region(region), -155, 254, 648, 88, 69, White,
                TextAlignmentOptions.Left, weight: 900);
            name.fontStyle |= FontStyles.Italic;
            name.characterSpacing = -2.9f;
            DropShadow(name, 4);

            for (int i = 0; i < PerRegion; i++) AddPin(i, first + i);
            Box("Regions", regionView, 0, -403, 1060, 88, Hex("071B25"));
            Box("Edge", regionView, 0, -360.5f, 1060, 3, Hex("112931"));
            for (int i = 0; i < RegionCount; i++) AddTab(i);
            int stage = lastSelection[region] == 0 ? first : lastSelection[region];
            if (SaveSystem.IsStageUnlocked(stage)) Select(stage);
            else briefing.ShowLocked(first);
        }

        private static void DropShadow(Graphic graphic, float distance)
        {
            var shadow = graphic.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Hex("061C25BC");
            shadow.effectDistance = new Vector2(0, -distance);
        }

        private void AddTab(int i)
        {
            bool here = region == i;
            var tab = Rect("Tab_" + i, regionView, -425 + i * 212, -404.5f, 210, 85);
            tab.gameObject.AddComponent<RectMask2D>();
            // The atlas uses the top edge for its first row and bottom edge for its second.
            float offset = i == 0 ? 0 : i <= 2 ? -29 : 29;
            var art = Pic("Thumbnail", tab, Art("Region" + i), 0, offset, 210, 143, false);
            art.raycastTarget = true;
            var button = tab.gameObject.AddComponent<Button>();
            button.targetGraphic = art;
            ColorBlock colors = button.colors;
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            float selected = linear ? .36f : .58f;
            colors.normalColor = here ? new Color(1, 1, 1, selected) :
                new Color(.75f, .88f, .97f, linear ? .065f : .22f);
            colors.highlightedColor = colors.selectedColor = new Color(1, 1, 1, selected);
            button.colors = colors;
            button.onClick.AddListener(() => OpenRegion(i));
            string title = Region(i);
            title = title.Substring(0, 1) + title.Substring(1).ToLowerInvariant();
            DropShadow(Label("Name", tab, title, 0, 0, 194, 47, 21, here ? Hex("FFCF65") : White), 2);
            if (here) Box("Selection", tab, 0, -40, 210, 5, Gold);
        }

        private void AddPin(int i, int stage)
        {
            bool unlocked = SaveSystem.IsStageUnlocked(stage);
            int stars = SaveSystem.GetBestStars(stage);
            var pin = Rect($"Stage_{stage:00}", regionView, Pins[i].x, Pins[i].y, 90, 90);
            var marker = pin.gameObject.AddComponent<CampaignPin>();
            markers[i] = marker;
            marker.cleared = stars > 0;
            marker.number = Label("Number", pin, stage.ToString("00"), 0, 2, 62, 44, 29, Hex("ECEDE0"));
            var button = pin.gameObject.AddComponent<Button>();
            button.targetGraphic = marker;
            if (unlocked) button.transition = Selectable.Transition.None;
            button.interactable = unlocked;
            button.onClick.AddListener(() => Select(stage));
            if (!unlocked)
            {
                Card("Locked", pin, 0, -38, 35, 29, Ink);
                Icon("lock", pin, 0, -38, 21, Muted);
                return;
            }
            if (stars > 0)
            {
                Badge(pin, 0, -39, 84, 28);
                for (int j = 0; j < 3; j++)
                    Icon("star", pin, (j - 1) * 23, -39, 22, j < stars ? Gold : Hex("38505B"));
            }
            var data = Resources.Load<StageConfigSO>($"Stages/StageConfig_{stage:00}");
            if (data != null && data.waves.Exists(StageBriefingUI.HasBoss))
            {
                // Other boss encounters are identified on hover and in the wave forecast.
                int x = stars > 0 ? 33 : 0, y = stars > 0 ? 30 : -34;
                var boss = Badge(pin, x, y, 42, 32);
                Icon("enemy", boss, 0, 0, 26, Hex("FF8966"));
                if (stars > 0 || i != PerRegion - 1)
                {
                    marker.hoverBadge = boss.gameObject;
                    marker.hoverBadge.SetActive(false);
                }
            }
        }

        private static RectTransform Badge(Transform pin, float x, float y, float width, float height)
        {
            var badge = Rect("Badge", pin, x, y, width, height);
            float mid = width - height;
            for (int layer = 0; layer < 2; layer++)
            {
                float dy = layer == 0 ? -2 : 0;
                Color tint = layer == 0 ? Hex("0A1B22") : Hex("0A2029");
                Box("Bar", badge, 0, dy, mid + 1, height, tint);
                for (int sign = -1; sign <= 1; sign += 2)
                    Pic("End", badge, Art("Circle"), sign * mid / 2, dy, height, height).color = tint;
            }
            return badge;
        }

        private void Select(int stage)
        {
            if (SettingsUI.IsOpen || !SaveSystem.IsStageUnlocked(stage)) return;
            lastSelection[region] = stage;
            for (int i = 0; i < markers.Length; i++)
                markers[i].SelectPin(i + region * PerRegion + 1 == stage);
            briefing.Show(stage);
        }

        private static void EnsureCamera()
        {
            if (FindAnyObjectByType<Camera>() != null) return;
            GameObject go = new GameObject("LevelSelectCamera");
            go.transform.position = new Vector3(0, 0, -10);
            Camera camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Ink;
            camera.orthographic = true;
        }
    }

    // Draw the route in the same coordinates as the clickable stage pins.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class CampaignTrail : Graphic
    {
        private Vector2[] points;
        private bool[] cleared;

        internal void SetPath(Vector2[] positions, int first)
        {
            raycastTarget = false;
            points = positions;
            cleared = new bool[points.Length - 1];
            for (int i = 0; i < cleared.Length; i++) cleared[i] = SaveSystem.GetBestStars(first + i) > 0;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (points == null) return;
            Color edge = Hex("061B22AD"), dash = Hex("FFF7DE"), shade = Hex("06202970");
            Vector2 drop = new Vector2(0, -3);
            float phase = 0;
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector2 a = points[i], b = points[i + 1], dir = (b - a).normalized;
                float length = (b - a).magnitude;
                Stroke(mesh, a + drop, b + drop, 13, shade);
                Stroke(mesh, a, b, 11, edge);
                if (cleared[i]) Stroke(mesh, a, b, 5, Hex("FFBE3F"));
                else for (float d = 34 - phase; d < length - 30; d += 17)
                {
                    Vector2 start = a + d * dir, end = start + 5 * dir;
                    Stroke(mesh, start, end, 4, dash);
                    RoundEnd(mesh, start, dir, dash);
                    RoundEnd(mesh, end, -dir, dash);
                }
                phase = (phase + length) % 17;
            }
        }

        private static void RoundEnd(VertexHelper mesh, Vector2 center, Vector2 direction, Color tint)
        {
            int n = mesh.currentVertCount;
            mesh.AddVert(center, tint, Vector2.zero);
            for (int i = 0; i <= 6; i++)
            {
                float angle = i * Mathf.PI / 6;
                Vector2 offset = Vector2.Perpendicular(direction) * Mathf.Cos(angle) + direction * Mathf.Sin(angle);
                mesh.AddVert(center - offset * 2, tint, Vector2.zero);
                if (i > 0) mesh.AddTriangle(n, n + i, n + i + 1);
            }
        }

        private static void Stroke(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color tint)
        {
            Vector2 offset = Vector2.Perpendicular((b - a).normalized) * (width / 2);
            int n = mesh.currentVertCount;
            mesh.AddVert(a + offset, tint, Vector2.zero);
            mesh.AddVert(b + offset, tint, Vector2.zero);
            mesh.AddVert(b - offset, tint, Vector2.zero);
            mesh.AddVert(a - offset, tint, Vector2.zero);
            mesh.AddTriangle(n, n + 1, n + 2);
            mesh.AddTriangle(n, n + 2, n + 3);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class CampaignPin : Graphic, IPointerEnterHandler, IPointerExitHandler
    {
        internal TextMeshProUGUI number;
        internal bool cleared;
        internal GameObject hoverBadge;
        private bool chosen, hovered;

        internal void SelectPin(bool selected)
        {
            if (chosen == selected) return;
            chosen = selected;
            number.color = chosen ? Hex("10232C") : Hex("ECEDE0");
            SetVerticesDirty();
        }

        public void OnPointerEnter(PointerEventData data)
        {
            if (!GetComponent<Button>().interactable) return;
            SetHover(true);
        }

        public void OnPointerExit(PointerEventData data) => SetHover(false);

        private void SetHover(bool value)
        {
            hovered = value;
            transform.localScale = Vector3.one * (value ? 1.08f : 1);
            if (hoverBadge != null) hoverBadge.SetActive(value);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (chosen)
            {
                for (int i = 0; i < 2; i++)
                {
                    int n = mesh.currentVertCount;
                    float y = i == 0 ? 75 : 78;
                    Color tint = i == 0 ? Hex("071822B0") : Gold;
                    mesh.AddVert(new Vector2(-14, y), tint, Vector2.zero);
                    mesh.AddVert(new Vector2(14, y), tint, Vector2.zero);
                    mesh.AddVert(new Vector2(0, y - 17), tint, Vector2.zero);
                    mesh.AddTriangle(n, n + 1, n + 2);
                }
                Disc(mesh, 52, 0, Hex("112B35"));
                Disc(mesh, 48, 0, Gold);
            }
            else Disc(mesh, 44, -7, Hex("07182266"));
            Disc(mesh, chosen ? 42 : 41, -4, chosen ? Hex("10232C") : Hex("081C23"));
            Disc(mesh, 38, 0, hovered ? Color.white : cleared || chosen ? Hex("FFF3CD") : Hex("9AACAA"));
            Disc(mesh, 34, 0, chosen ? Hex("E89022") : Hex("071820"));
            Disc(mesh, 31, 3, chosen ? Hex("FFB929") : cleared ? Hex("174249") : Hex("102732"));
        }

        private static void Disc(VertexHelper mesh, float r, float y, Color tint)
        {
            int n = mesh.currentVertCount;
            mesh.AddVert(new Vector2(0, y), tint, Vector2.zero);
            for (int i = 0; i <= 64; i++)
            {
                float a = -2 * Mathf.PI * i / 64;
                mesh.AddVert(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r + y), tint, Vector2.zero);
                if (i > 0) mesh.AddTriangle(n, n + i, n + i + 1);
            }
        }
    }
}
