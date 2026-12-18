using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static AnutoTD.UI.SiegeUI;

namespace AnutoTD.UI
{
    public sealed class SiegeBook : MonoBehaviour
    {
        private static readonly string[] TowerNotes = {
            "Chi phí thấp, linh hoạt ở đầu trận.", "Hai nòng bắn luân phiên.",
            "Bắn liên tục với tốc độ cao.", "Dùng tia năng lượng xuyên giáp.",
            "Tia năng lượng xuyên qua nhiều mục tiêu.", "Tia năng lượng nảy giữa các mục tiêu.",
            "Làm chậm mục tiêu trên đường đi.", "Làm chậm nhiều mục tiêu ở gần.",
            "Đưa mục tiêu lùi lại trên đường đi.", "Gây sát thương trong vùng nổ.",
            "Tầm bắn xa, sát thương lớn.", "Rải mìn trên đường di chuyển của quái."
        };
        private static readonly string[] EnemyNotes = {
            "Di chuyển chậm, nhiều máu.", "Bộ binh có chỉ số cân bằng.",
            "Di chuyển rất nhanh, ít máu.", "Có giáp chống sát thương vật lý.",
            "Bay qua các bãi mìn.", "Hồi máu cho đồng đội ở gần.",
            "Vô hiệu hóa tháp phòng thủ.", "Gây nhiễu tháp bằng xung EMP.",
            "Mở cổng dịch chuyển cho đoàn quái."
        };
        private static SiegeBook current;
        internal static bool IsOpen => current != null;
        internal static int ClosedAtFrame { get; private set; } = -1;

        private readonly List<Image> outlines = new List<Image>();
        private readonly List<CanvasGroup> blocked = new List<CanvasGroup>();
        private RectTransform root, grid, detail;
        private bool towers;
        private int choice;

        public static void Open(Transform canvas, bool towers, int index)
        {
            if (IsOpen || SettingsUI.IsOpen || Catalogue == null) return;
            current = Fill("Handbook", canvas, Hex("060F14"), true).gameObject.AddComponent<SiegeBook>();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            foreach (Transform sibling in canvas)
            {
                if (sibling == current.transform || !sibling.TryGetComponent<SiegeViewport>(out _)) continue;
                var group = sibling.GetComponent<CanvasGroup>();
                if (group == null) group = sibling.gameObject.AddComponent<CanvasGroup>();
                if (!group.interactable) continue;
                current.blocked.Add(group);
                group.interactable = false;
            }
            current.Build(towers, index);
        }

        private void Build(bool firstTab, int index)
        {
            root = Fit("Book", transform);
            Pic("Background", root, Art("Cover"), 0, 0, 1600, 900, false);
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            Gradient("Wash", root, 0, 0, 1600, 900, Hex(linear ? "081E27FF" : "081E27FA"),
                Hex(linear ? "0B222BFA" : "0B222BE6"));
            Box("Header", root, 0, 403, 1600, 94, Ink);
            Box("Edge", root, 0, 357, 1600, 2, Line);
            var back = Btn("Back", root, "", -740, 403, 55, 55, Close);
            Icon("back", back.transform, 0, 0, 30, White);
            Label("Title", root, "Sổ tay", -598, 403, 174, 56, 34, White, TextAlignmentOptions.Left);
            Gradient("Rule", root, 60, 403, 1258, 1, Hex("45616A"), Hex("233E48"));
            SettingsUI settings = transform.parent.GetComponentInChildren<SettingsUI>(true);
            if (settings != null)
            {
                var gear = Btn("Settings", root, "", 740, 403, 55, 55, settings.Open);
                Icon("gear", gear.transform, 0, 0, 27, White);
            }
            Show(firstTab, index);
        }

        private void Tab(bool tower, float x, string title, string key)
        {
            bool active = towers == tower;
            var tab = Btn(key, grid, "", x, 269, 428, 68, () => { if (towers != tower) Show(tower, 0); });
            tab.image.sprite = null;
            tab.image.type = Image.Type.Simple;
            tab.image.color = active ? Hex("26464C") : Hex("17343E");
            Color color = active ? Gold : White;
            Icon(key, tab.transform, tower ? -100 : -42, 0, 23, color);
            Label("Caption", tab.transform, title, 17, 0, 336, 40, 24, color);
            Box("Underline", tab.transform, 0, -33, 428, 3, active ? Gold : Hex("41616A"));
        }

        private void Show(bool tower, int index)
        {
            if (grid != null)
            {
                grid.gameObject.SetActive(false);
                Destroy(grid.gameObject);
            }
            grid = Rect("Grid", root, 0, 0, 1600, 900);
            outlines.Clear();
            towers = tower;
            Tab(true, -511, "Tháp phòng thủ", "tower");
            Tab(false, -66, "Quái", "enemy");
            int count = tower ? Catalogue.TowerCount : Catalogue.EnemyCount;
            for (int i = 0; i < count; i++)
            {
                int id = i;
                var card = Btn("Entry_" + i, grid, "", -623 + i % 4 * 222, 118 - i / 4 * 201,
                    206, 185, () => Select(id));
                outlines.Add(card.image);
                card.gameObject.AddComponent<BookHighlight>().Changed = hover =>
                    Paint(id, hover || choice == id);
                Card("Inside", card.transform, 0, 0, 202, 181, Hex("193742"));
                Pic("Portrait", card.transform, Portrait(i), 0, 19, 100, 100);
                Label("Name", card.transform, Title(i), 0, -62, 192, 37, 20, White, weight: 700);
            }
            if (count > 0) Select(Mathf.Clamp(index, 0, count - 1));
        }

        private string Title(int id) => towers ? Catalogue.Tower(id).towerName : Catalogue.Enemy(id).enemyName;
        private Sprite Portrait(int id) => Art((towers ? "Tower" : "Enemy") + id);

        private void Paint(int id, bool active)
        {
            outlines[id].color = active ? Gold : Line;
            outlines[id].transform.Find("Inside").GetComponent<Image>().color =
                active ? Hex("2D464B") : Hex("15303A");
        }

        private void Select(int index)
        {
            choice = index;
            for (int i = 0; i < outlines.Count; i++) Paint(i, i == index);
            if (detail != null)
            {
                detail.gameObject.SetActive(false);
                Destroy(detail.gameObject);
            }
            detail = Pic("Unit", root, Art("Detail"), 463, -46, 526, 698, false).rectTransform;
            Pic("Halo", detail, Art("Halo"), 0, 158, 280, 280);
            var image = Pic("UnitArt", detail, Portrait(index), 0, 158, 179, 179);
            if (image.TryGetComponent<Shadow>(out var drop)) drop.effectDistance = new Vector2(0, -8);
            string category = towers ? "THÁP PHÒNG THỦ" : "ĐƠN VỊ ĐỊCH";
            Label("Category", detail, $"{category}  /  {index + 1:00}", 0, -14, 445, 34, 17, Gold).characterSpacing = 7.35f;
            Label("Name", detail, Title(index), 0, -56, 470, 62, 44, White).characterSpacing = -2.25f;
            var hints = towers ? TowerNotes : EnemyNotes;
            Label("Note", detail, index < hints.Length ? hints[index] : "", 0, -108, 471, 66, 22, Hex("D0E0DF"), weight: 600);
            Box("Rule", detail, 0, -170, 454, 1, Line);
            if (towers)
            {
                var data = Catalogue.Tower(index);
                Stat(-150, "Sát thương", $"{data.damage:0.##}");
                Stat(0, "Tầm bắn", $"{data.attackRange:0.##}");
                Stat(150, "Tốc độ", $"{data.fireRate:0.##}/s");
            }
            else
            {
                var data = Catalogue.Enemy(index);
                Stat(-150, "Máu", $"{data.maxHealth:0.##}");
                Stat(0, "Tốc độ", $"{data.moveSpeed:0.##}");
                Stat(150, "Thưởng", $"+{data.rewardCredits}");
            }
        }

        private void Stat(float x, string name, string value)
        {
            Label("Key", detail, name, x, -207, 146, 34, 19, Muted, weight: 600);
            Label("Value", detail, value, x, -243, 144, 46, 28, White);
        }

        private void Update()
        {
            if (SettingsUI.IsOpen || SettingsUI.ClosedAtFrame == Time.frameCount) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
        }

        private void Close()
        {
            if (SettingsUI.IsOpen) return;
            foreach (var group in blocked)
                if (group != null) group.interactable = true;
            current = null;
            ClosedAtFrame = Time.frameCount;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
    internal sealed class BookHighlight : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public System.Action<bool> Changed;
        public void OnPointerEnter(PointerEventData data) => Changed?.Invoke(true);
        public void OnPointerExit(PointerEventData data) { if (isActiveAndEnabled) Changed?.Invoke(false); }
    }
}
