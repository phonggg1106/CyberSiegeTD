using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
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

        private static readonly Color Cyan = new Color(0.35f, 0.82f, 0.96f);

        private void Awake()
        {
            BuildPanel();
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void BuildPanel()
        {
            if (panelRoot == null) return;
            RectTransform panel = panelRoot.GetComponent<RectTransform>();
            if (panel == null) return;

            foreach (Transform child in panel) child.gameObject.SetActive(false);
            VerticalLayoutGroup layout = panel.GetComponent<VerticalLayoutGroup>();
            if (layout != null) layout.enabled = false;

            panel.anchorMin = new Vector2(1f, 0.5f);
            panel.anchorMax = new Vector2(1f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = new Vector2(-222f, 0f);
            panel.sizeDelta = new Vector2(392f, 590f);

            Image background = panel.GetComponent<Image>();
            if (background != null)
            {
                background.sprite = null;
                background.type = Image.Type.Simple;
                background.color = new Color(0.035f, 0.085f, 0.15f, 0.97f);
            }
            Outline outline = panel.GetComponent<Outline>();
            if (outline == null) outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(Cyan.r, Cyan.g, Cyan.b, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);
            Shadow shadow = panel.GetComponent<Shadow>();
            if (shadow == null) shadow = panel.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.7f);
            shadow.effectDistance = new Vector2(7f, -7f);

            RectTransform header = MenuUIFactory.Rect("Header", panel,
                new Vector2(368f, 102f), new Vector2(0f, 232f));
            MenuUIFactory.Image(header, null, new Color(0.10f, 0.22f, 0.36f));
            RectTransform iconRect = MenuUIFactory.Rect("TowerIcon", header,
                new Vector2(78f, 78f), new Vector2(-130f, 0f));
            towerIcon = MenuUIFactory.Image(iconRect, null, Color.white);
            titleText = MenuUIFactory.Text("TowerTitle", header, string.Empty,
                new Vector2(230f, 45f), new Vector2(41f, 17f), 29, TextAlignmentOptions.MidlineLeft);
            titleText.enableAutoSizing = true;
            titleText.fontSizeMin = 20;
            levelText = MenuUIFactory.Text("TowerLevel", header, string.Empty,
                new Vector2(230f, 33f), new Vector2(41f, -23f), 21, TextAlignmentOptions.MidlineLeft);
            levelText.color = Cyan;

            Button close = MenuUIFactory.Button("Close", panel, null, "×",
                new Vector2(38f, 38f), new Vector2(162f, 272f), ClosePanel);
            close.GetComponent<Image>().color = new Color(0.35f, 0.15f, 0.19f);

            MenuUIFactory.Text("StatsHeading", panel, "THÔNG SỐ CHIẾN ĐẤU",
                new Vector2(340f, 34f), new Vector2(0f, 154f), 22);
            RectTransform statsCard = MenuUIFactory.Rect("StatsCard", panel,
                new Vector2(348f, 124f), new Vector2(0f, 74f));
            MenuUIFactory.Image(statsCard, null, new Color(0.08f, 0.17f, 0.28f, 0.96f));
            statsText = MenuUIFactory.Text("Stats", statsCard, string.Empty,
                new Vector2(320f, 112f), Vector2.zero, 24, TextAlignmentOptions.MidlineLeft);

            RectTransform divider = MenuUIFactory.Rect("Divider", panel,
                new Vector2(340f, 2f), new Vector2(0f, -5f));
            MenuUIFactory.Image(divider, null, new Color(Cyan.r, Cyan.g, Cyan.b, 0.55f));

            ActionButton("Strategy", panel, -50f, new Color(0.10f, 0.22f, 0.36f),
                OnClickCycleStrategy, out strategyButtonText);
            enhanceButton = ActionButton("Enhance", panel, -116f,
                new Color(0.12f, 0.39f, 0.51f), OnClickEnhance, out enhanceButtonText);
            upgradeButton = ActionButton("Upgrade", panel, -182f,
                new Color(0.17f, 0.48f, 0.45f), OnClickUpgrade, out upgradeButtonText);
            ActionButton("Sell", panel, -248f, new Color(0.42f, 0.18f, 0.21f),
                OnClickSell, out sellButtonText);
        }

        private static Button ActionButton(string name, RectTransform parent, float y,
            Color color, UnityAction action, out TextMeshProUGUI label)
        {
            Button button = MenuUIFactory.Button(name, parent, null, string.Empty,
                new Vector2(348f, 56f), new Vector2(0f, y), action);
            button.GetComponent<Image>().color = color;
            label = button.GetComponentInChildren<TextMeshProUGUI>();
            label.fontSize = 22;
            label.enableAutoSizing = true;
            label.fontSizeMin = 17;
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
            selectedTower = tower;
            if (panelRoot != null) panelRoot.SetActive(true);
            UpdateUI();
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
            statsText.text = $"SÁT THƯƠNG       {selectedTower.Damage:F0}\n" +
                $"TẦM BẮN                 {selectedTower.Range:F1}\n" +
                $"TỐC BẮN                 {selectedTower.FireRate:F1}/s";
            strategyButtonText.text = $"MỤC TIÊU  •  {StrategyName(selectedTower.Strategy)}";

            int enhanceCost = selectedTower.GetEnhanceCost();
            enhanceButtonText.text = $"CƯỜNG HÓA  •  {enhanceCost}$";
            enhanceButton.interactable = CanAfford(enhanceCost);

            int upgradeCost = selectedTower.GetUpgradeCost();
            upgradeButton.interactable = selectedTower.CanUpgrade && CanAfford(upgradeCost);
            upgradeButtonText.text = selectedTower.CanUpgrade
                ? $"NÂNG CẤP  •  {data.nextUpgradeData.towerName}  {upgradeCost}$"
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

        public void OnClickCycleStrategy()
        {
            if (selectedTower == null) return;
            selectedTower.CycleStrategy();
            UpdateUI();
        }
    }
}
