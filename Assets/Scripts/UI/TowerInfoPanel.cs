using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using AnutoTD.Core;
using AnutoTD.Data;
using AnutoTD.Towers;

namespace AnutoTD.UI
{
    public class TowerInfoPanel : MonoBehaviour
    {
        [Header("Tham chiếu UI")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI statsText;
        [SerializeField] private TextMeshProUGUI strategyButtonText;
        [SerializeField] private TextMeshProUGUI enhanceButtonText;
        [SerializeField] private TextMeshProUGUI sellButtonText;

        private TowerController selectedTower;
        private TextMeshProUGUI levelText;
        private TextMeshProUGUI upgradeButtonText;
        private Image towerIcon;
        private Button enhanceButton;
        private Button upgradeButton;
        private Button moveButton;
        private RectTransform moveHint;
        private int openedFrame;

        private static readonly Color Cyan = new Color(0.35f, 0.82f, 0.96f);

        private void Awake()
        {
            BuildPanel();
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private TextMeshProUGUI[] statValues;

        private void BuildPanel()
        {
            if (panelRoot == null) return;
            RectTransform panel = panelRoot.GetComponent<RectTransform>();
            if (panel == null) return;
            foreach (Transform child in panel) child.gameObject.SetActive(false);
            foreach (LayoutGroup layout in panel.GetComponents<LayoutGroup>()) layout.enabled = false;
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(380f, 548f);
            Image background = panel.GetComponent<Image>();
            if (background == null) background = panel.gameObject.AddComponent<Image>();
            MenuUIFactory.StyleHudFrame(background);
            background.raycastTarget = true;
            Outline outline = panel.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;
            Shadow shadow = panel.GetComponent<Shadow>();
            if (shadow != null) shadow.enabled = false;

            RectTransform portrait = MenuUIFactory.Rect("Portrait", panel,
                new Vector2(76f, 76f), new Vector2(-132f, 208f));
            MenuUIFactory.StyleHudFrame(MenuUIFactory.Image(portrait, null, Color.white));
            RectTransform icon = MenuUIFactory.Rect("TowerIcon", portrait, new Vector2(62f, 62f), Vector2.zero);
            towerIcon = MenuUIFactory.Image(icon, null, Color.white);
            titleText = PanelText("TowerTitle", panel, "", new Vector2(208f, 46f), new Vector2(21f, 224f), 25);
            titleText.alignment = TextAlignmentOptions.MidlineLeft;
            titleText.fontStyle = FontStyles.Bold;
            levelText = PanelText("TowerLevel", panel, "", new Vector2(208f, 26f), new Vector2(21f, 188f), 17);
            levelText.alignment = TextAlignmentOptions.MidlineLeft;
            levelText.color = Cyan;
            Button close = MenuUIFactory.Button("Close", panel, null, "×",
                new Vector2(28f, 28f), new Vector2(163f, 245f), ClosePanel);
            close.GetComponent<Image>().color = new Color(0.17f, 0.23f, 0.3f);
            close.GetComponentInChildren<TextMeshProUGUI>().font = MenuUIFactory.HudFont;

            string[] names = { "SÁT THƯƠNG", "TẦM BẮN", "TỐC BẮN" };
            statValues = new TextMeshProUGUI[3];
            for (int i = 0; i < names.Length; i++)
            {
                RectTransform row = MenuUIFactory.Rect("Stat_" + i, panel,
                    new Vector2(328f, 34f), new Vector2(0f, 120f - i * 38f));
                MenuUIFactory.Image(row, null, new Color(0.08f, 0.15f, 0.23f, 0.95f));
                TextMeshProUGUI caption = PanelText("Name", row, names[i], new Vector2(210f, 28f), new Vector2(-48f, 0f), 16);
                caption.alignment = TextAlignmentOptions.MidlineLeft;
                caption.color = new Color(0.6f, 0.72f, 0.82f);
                statValues[i] = PanelText("Value", row, "", new Vector2(90f, 28f), new Vector2(110f, 0f), 23);
                statValues[i].alignment = TextAlignmentOptions.MidlineRight;
                statValues[i].fontStyle = FontStyles.Bold;
            }
            ActionButton("Strategy", panel, -10f, 34f, new Color(0.68f, 0.82f, 0.94f), OnClickCycleStrategy, out strategyButtonText);
            enhanceButton = ActionButton("Enhance", panel, -58f, 50f, Cyan, OnClickEnhance, out enhanceButtonText);
            upgradeButton = ActionButton("Upgrade", panel, -119f, 58f,
                new Color(0.55f, 1f, 0.8f), OnClickUpgrade, out upgradeButtonText);
            moveButton = ActionButton("Move", panel, -180f, 46f,
                new Color(1f, 0.84f, 0.45f), OnClickMove, out TextMeshProUGUI moveText);
            moveText.text = "DI CHUYỂN\n<size=14>Chỉ khi hết wave và sạch quái</size>";
            ActionButton("Sell", panel, -232f, 38f, new Color(1f, 0.6f, 0.55f), OnClickSell, out sellButtonText);

            moveHint = MenuUIFactory.Rect("RelocationHint", panel.parent, new Vector2(800f, 54f), new Vector2(0f, -184f));
            moveHint.anchorMin = moveHint.anchorMax = new Vector2(0.5f, 1f);
            moveHint.pivot = new Vector2(0.5f, 1f);
            MenuUIFactory.StyleHudFrame(MenuUIFactory.Image(moveHint, null, Color.white));
            PanelText("Instruction", moveHint, "CHỌN BỆ TRỐNG ĐỂ DI CHUYỂN THÁP",
                new Vector2(630f, 42f), new Vector2(-64f, 0f), 19);
            Button cancel = MenuUIFactory.Button("Cancel", moveHint, null, "HỦY",
                new Vector2(106f, 36f), new Vector2(326f, 0f), CancelMove);
            cancel.GetComponent<Image>().color = new Color(0.22f, 0.32f, 0.4f);
            cancel.GetComponentInChildren<TextMeshProUGUI>().font = MenuUIFactory.HudFont;
            moveHint.gameObject.SetActive(false);
        }

        private static TextMeshProUGUI PanelText(string name, Transform parent, string value,
            Vector2 size, Vector2 position, int fontSize)
        {
            TextMeshProUGUI text = MenuUIFactory.Text(name, parent, value, size, position, fontSize);
            text.font = MenuUIFactory.HudFont;
            text.enableAutoSizing = true;
            text.fontSizeMin = fontSize - 3;
            text.fontSizeMax = fontSize;
            return text;
        }

        private static Button ActionButton(string name, RectTransform parent, float y, float height,
            Color color, UnityAction action, out TextMeshProUGUI label)
        {
            Button button = MenuUIFactory.Button(name, parent, null, "",
                new Vector2(328f, height), new Vector2(0f, y), action);
            MenuUIFactory.StyleHudFrame(button.GetComponent<Image>());
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.7f, 0.92f, 1f);
            colors.pressedColor = new Color(0.45f, 0.7f, 0.85f);
            colors.disabledColor = new Color(0.4f, 0.45f, 0.5f, 0.8f);
            button.colors = colors;
            label = button.GetComponentInChildren<TextMeshProUGUI>();
            label.font = MenuUIFactory.HudFont;
            label.color = color;
            label.fontSize = 19;
            label.enableAutoSizing = true;
            label.fontSizeMin = 16;
            label.fontSizeMax = 19;
            return button;
        }

        private void OnEnable()
        {
            TowerController.OnTowerSelected += OpenPanel;
            TowerController.OnTowerDeselected += ClosePanel;
            EconomyManager.OnCreditsChanged += HandleCreditsChanged;
        }

        private void OnDisable()
        {
            TowerController.OnTowerSelected -= OpenPanel;
            TowerController.OnTowerDeselected -= ClosePanel;
            EconomyManager.OnCreditsChanged -= HandleCreditsChanged;
        }

        private void HandleCreditsChanged(int credits)
        {
            if (selectedTower != null) UpdateUI();
        }

        public void OpenPanel(TowerController tower)
        {
            if (selectedTower != null && selectedTower != tower)
                selectedTower.ShowRangeCircle(false);
            selectedTower = tower;
            openedFrame = Time.frameCount;
            if (panelRoot != null)
            {
                panelRoot.transform.SetAsLastSibling();
                panelRoot.SetActive(true);
            }
            UpdateUI();
            PositionBesideTower();
        }

        private void LateUpdate()
        {
            if (moveHint != null)
                moveHint.gameObject.SetActive(TowerPlacementManager.Instance != null && TowerPlacementManager.Instance.IsRelocating);
            if (panelRoot == null || !panelRoot.activeSelf) return;
            if (selectedTower == null) { ClosePanel(); return; }
            PositionBesideTower();
            moveButton.interactable = selectedTower.Plateau != null && !selectedTower.IsDisabled &&
                TowerPlacementManager.Instance != null && TowerPlacementManager.Instance.CanRelocate;
            if (Time.frameCount == openedFrame) return;

            Vector2 pointer;
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
                pointer = Touchscreen.current.primaryTouch.position.ReadValue();
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                pointer = Mouse.current.position.ReadValue();
            else return;

            Canvas canvas = panelRoot.GetComponentInParent<Canvas>();
            Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera : null;
            if (!RectTransformUtility.RectangleContainsScreenPoint(
                (RectTransform)panelRoot.transform, pointer, uiCamera))
                ClosePanel();
        }

        private void PositionBesideTower()
        {
            if (selectedTower == null || panelRoot == null || Camera.main == null) return;
            RectTransform panel = (RectTransform)panelRoot.transform;
            RectTransform parent = panel.parent as RectTransform;
            if (parent == null) return;
            Canvas canvas = panel.GetComponentInParent<Canvas>();
            Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera : null;
            // Place the left edge just beyond the tower's selection collider.
            Collider2D collider = selectedTower.GetComponent<Collider2D>();
            float right = collider != null ? collider.bounds.max.x : selectedTower.transform.position.x + 0.4f;
            Vector3 world = new Vector3(right, selectedTower.transform.position.y, selectedTower.transform.position.z);
            Vector2 screen = Camera.main.WorldToScreenPoint(world);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, uiCamera, out Vector2 point)) return;
            Vector2 half = panel.rect.size * 0.5f;
            Vector2 towerPoint = point;
            point.x += half.x + 16f;
            // Keep the popup usable when the selected tower is near a screen edge.
            Rect bounds = parent.rect;
            float left = bounds.xMin + 208f;
            float rightEdge = bounds.xMax - 200f;
            if (point.x + half.x > rightEdge)
            {
                float towerLeft = collider != null ? collider.bounds.min.x : selectedTower.transform.position.x - 0.4f;
                Vector2 leftScreen = Camera.main.WorldToScreenPoint(new Vector3(towerLeft, world.y, world.z));
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, leftScreen, uiCamera, out Vector2 leftPoint))
                    point.x = leftPoint.x - half.x - 16f;
                else point.x = towerPoint.x - half.x - 48f;
            }
            if (rightEdge - left < panel.rect.width)
            {
                left = bounds.xMin + 8f;
                rightEdge = bounds.xMax - 8f;
            }
            point.x = Mathf.Clamp(point.x, left + half.x, rightEdge - half.x);
            point.y = Mathf.Clamp(point.y, bounds.yMin + half.y + 16f, bounds.yMax - half.y - 104f);
            panel.anchoredPosition = point - bounds.center;
        }

        public void ClosePanel()
        {
            if (selectedTower != null) selectedTower.ShowRangeCircle(false);
            selectedTower = null;
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void UpdateUI()
        {
            if (selectedTower == null || selectedTower.Data == null) return;
            TowerDataSO data = selectedTower.Data;
            titleText.text = data.towerName.ToUpperInvariant();
            levelText.text = $"CẤP {selectedTower.Level}";
            towerIcon.sprite = data.gunSprite;
            statValues[0].text = $"{selectedTower.Damage:F0}";
            statValues[1].text = $"{selectedTower.Range:F1}";
            statValues[2].text = $"{selectedTower.FireRate:F1}/s";
            strategyButtonText.text = $"MỤC TIÊU  •  {StrategyName(selectedTower.Strategy)}";

            int enhanceCost = selectedTower.GetEnhanceCost();
            enhanceButtonText.text = $"CƯỜNG HÓA  <b>{enhanceCost:N0}$</b>\n<size=14>+25% sát thương  ·  +0.2 tầm bắn</size>";
            enhanceButton.interactable = CanAfford(enhanceCost);

            int upgradeCost = selectedTower.GetUpgradeCost();
            upgradeButton.interactable = selectedTower.CanUpgrade && CanAfford(upgradeCost);
            upgradeButtonText.text = selectedTower.CanUpgrade
                ? $"NÂNG CẤP  <b>{upgradeCost:N0}$</b>\n<size=15>{data.nextUpgradeData.towerName}</size>"
                : "ĐÃ ĐẠT CẤP CUỐI";
            sellButtonText.text = $"BÁN THÁP  •  +{(int)(data.cost * 0.7f)}$";
        }

        private static bool CanAfford(int amount)
        {
            return EconomyManager.Instance != null && EconomyManager.Instance.CanAfford(amount);
        }

        private static string StrategyName(TargetStrategy strategy)
        {
            switch (strategy)
            {
                case TargetStrategy.First: return "ĐI ĐẦU";
                case TargetStrategy.Last: return "ĐI CUỐI";
                case TargetStrategy.Closest: return "GẦN NHẤT";
                case TargetStrategy.Strongest: return "MẠNH NHẤT";
                case TargetStrategy.Weakest: return "YẾU NHẤT";
                default: return strategy.ToString();
            }
        }

        public void OnClickEnhance()
        {
            if (selectedTower != null && selectedTower.Enhance()) UpdateUI();
        }

        public void OnClickUpgrade()
        {
            if (selectedTower == null) return;
            TowerController upgraded = selectedTower.Upgrade();
            if (upgraded != null)
            {
                selectedTower = upgraded;
                UpdateUI();
            }
        }

        public void OnClickSell()
        {
            if (selectedTower == null) return;
            selectedTower.Sell();
            ClosePanel();
        }

        public void OnClickMove()
        {
            if (selectedTower != null && TowerPlacementManager.Instance != null)
                TowerPlacementManager.Instance.BeginRelocation(selectedTower);
        }

        private void CancelMove()
        {
            if (TowerPlacementManager.Instance != null) TowerPlacementManager.Instance.CancelRelocation();
        }

        public void OnClickCycleStrategy()
        {
            if (selectedTower == null) return;
            selectedTower.CycleStrategy();
            UpdateUI();
        }
    }
}
