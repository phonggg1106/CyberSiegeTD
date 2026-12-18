using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using AnutoTD.Core;
using AnutoTD.Data;
using AnutoTD.Towers;
using static AnutoTD.UI.SiegeUI;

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
        private RectTransform rangeLayer, rangeDisc;
        private static TowerInfoPanel viewing;
        internal static bool IsInspecting => viewing != null && viewing.panelRoot.activeInHierarchy;
        internal static bool IsSelected(GameObject tower) => IsInspecting && viewing.selectedTower != null &&
            viewing.selectedTower.gameObject == tower;
        private TextMeshProUGUI levelText;
        private TextMeshProUGUI upgradeButtonText;
        private Image towerIcon;
        private Button enhanceButton;
        private Button upgradeButton;
        private Button moveButton;
        private TextMeshProUGUI moveLabel;
        private TextMeshProUGUI moveReason;
        private RectTransform moveHint;
        private int openedFrame;

        private RectTransform layout;
        private RectTransform header, actions;
        private readonly TextMeshProUGUI[] statValues = new TextMeshProUGUI[3];
        private readonly List<RaycastResult> pointerHits = new List<RaycastResult>();
        private float shownRange;

        private void Awake()
        {
            // Keep serialized scene references intact. Only the runtime view is replaced.
            if (panelRoot != null) panelRoot.SetActive(false);
            layout = Fit("TowerControls", transform);
            rangeLayer = Rect("RangeClip", layout, 0, 25.5f, 1600, 679);
            rangeLayer.gameObject.AddComponent<RectMask2D>();
            rangeDisc = Pic("Radius", rangeLayer, Art("Radius"), 0, 0, 1, 1, false).rectTransform;
            rangeLayer.gameObject.SetActive(false);
            RectTransform panel = Frame("Inspector", layout, 0, 25.5f, 427, 506,
                Hex("0E2832FA"), Hex("769194"), true).rectTransform;
            panelRoot = panel.gameObject;
            header = Rect("Header", panel, 0, 0, 427, 506);
            actions = Rect("Actions", panel, 0, 0, 427, 506);
            towerIcon = Pic("TowerIcon", header, null, -149.5f, 189, 78, 78);
            levelText = Label("TowerLevel", header, "", 11, 206, 211, 26, 16, Gold, TextAlignmentOptions.Left);
            levelText.characterSpacing = 5;
            titleText = Label("TowerTitle", header, "", 23, 177, 235, 37, 25, White, TextAlignmentOptions.Left);
            Button close = Btn("Close", header, "", 167.5f, 189, 42, 42, ClosePanel);
            Icon("close", close.transform, 0, 0, 21, White);

            Box("TopLine", header, 0, 134, 377, 1, Line);
            string[] names = { "Sát thương", "Tầm bắn", "Tốc độ" };
            float[] positions = { -117, 14, 131 };
            for (int i = 0; i < names.Length; i++)
            {
                float x = positions[i];
                Label("StatName", header, names[i], x, 106, 122, 26, 17, Muted, bold: false);
                statValues[i] = Label("StatValue", header, "", x, 77, 110, 34, 24, White);
            }
            Box("BottomLine", header, 0, 46, 377, 1, Line);
            Button strategy = Btn("Strategy", header, "", 0, 15, 377, 61, OnClickCycleStrategy);
            strategy.image.color = Color.clear;
            Icon("target", strategy.transform, -176.5f, 0, 24, Muted);
            Label("Caption", strategy.transform, "Mục tiêu", -91.5f, 0, 120, 34, 19, Muted, TextAlignmentOptions.Left, false);
            strategyButtonText = Label("StrategyName", strategy.transform, "", 82.5f, 0, 150, 34, 19, White, TextAlignmentOptions.Right);
            Icon("next", strategy.transform, 179.5f, 0, 18, Muted);

            upgradeButton = PriceButton(actions, "Upgrade", "Nâng cấp", "wave", -57.5f, OnClickUpgrade, true,
                out upgradeButtonText);
            enhanceButton = PriceButton(actions, "Enhance", "Cường hóa", "bolt", -130.5f, OnClickEnhance, false,
                out enhanceButtonText);

            moveButton = Btn("Move", actions, "", -97, -200.5f, 183, 55, OnClickMove);
            Icon("move", moveButton.transform, -51, 0, 20, White);
            moveLabel = Label("Caption", moveButton.transform, "Di chuyển", 14, 0, 118, 29, 19, White);
            moveReason = Label("Reason", moveButton.transform, "", 14, -12, 127, 21, 15, Muted, bold: false);
            Button sell = Btn("Sell", actions, "", 97, -200.5f, 183, 55, OnClickSell);
            Label("Caption", sell.transform, "Bán", -35, 0, 46, 34, 19, White);
            Icon("coin", sell.transform, 2, 0, 20, Gold);
            sellButtonText = Label("Price", sell.transform, "", 48, 0, 60, 34, 19, Gold, TextAlignmentOptions.Left);
            panelRoot.SetActive(false);

            moveHint = Card("RelocationHint", layout, 444, 407, 534, 60, Panel, true).rectTransform;
            Icon("move", moveHint, -244, 0, 24, Gold);
            Label("Instruction", moveHint, "Chọn bệ trống để di chuyển tháp", -40, 0, 356, 38, 20, White);
            Btn("Cancel", moveHint, "Hủy", 207, 0, 100, 36, CancelMove, size: 18);
            moveHint.gameObject.SetActive(false);
        }

        private static Button PriceButton(Transform panel, string name, string title, string icon, float y,
            UnityAction action, bool primary, out TextMeshProUGUI amount)
        {
            Button button = Btn(name, panel, "", 0, y, 377, 63, action, primary);
            Color color = primary ? Ink : White;
            Color price = primary ? Ink : Gold;
            Icon(icon, button.transform, -157, 0, 24, color);
            Label("Caption", button.transform, title, -31, 0, 202, 34, 21, color, TextAlignmentOptions.Left);
            Icon("coin", button.transform, 115, 0, 21, price);
            amount = Label("Price", button.transform, "", 165, 0, 67, 32, 21, price, TextAlignmentOptions.Left);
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

        private static bool ModalOpen()
        {
            if (SupportAbilityController.IsAiming || SupportAbilityController.CancelledAtFrame == Time.frameCount ||
                SettingsUI.IsOpen || (RunUpgradeManager.Instance != null && RunUpgradeManager.Instance.IsChoosing))
                return true;
            GameManager game = GameManager.Instance;
            return game != null && (game.CurrentState == GameState.Won || game.CurrentState == GameState.Lost);
        }

        private static bool PointerPressed(out Vector2 pointer)
        {
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
                pointer = Touchscreen.current.primaryTouch.position.ReadValue();
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                pointer = Mouse.current.position.ReadValue();
            else
            {
                pointer = default;
                return false;
            }
            return true;
        }

        private bool PressOnUI()
        {
            EventSystem events = EventSystem.current;
            if (events == null || !PointerPressed(out Vector2 pointer)) return false;
            events.RaycastAll(new PointerEventData(events) { position = pointer }, pointerHits);
            foreach (RaycastResult hit in pointerHits)
                if (hit.module is GraphicRaycaster) return true;
            return false;
        }

        public void OpenPanel(TowerController tower)
        {
            if (tower == null) return;
            // OnMouseDown is sent to colliders even when a UI button covers the tower.
            // The tower has already shown its ring by the time this event is received.
            if (ModalOpen() || (tower != selectedTower && PressOnUI()))
            {
                if (tower != selectedTower) tower.ShowRangeCircle(false);
                return;
            }
            if (selectedTower != null && selectedTower != tower)
                selectedTower.ShowRangeCircle(false);
            selectedTower = tower;
            viewing = this;
            openedFrame = Time.frameCount;
            layout.SetAsLastSibling();
            panelRoot.SetActive(true);
            float screenX = Camera.main != null
                ? Camera.main.WorldToViewportPoint(tower.transform.position).x : 0f;
            ((RectTransform)panelRoot.transform).anchoredPosition =
                new Vector2(screenX > 0.5f ? -555.5f : 555.5f, 25.5f);
            UpdateUI();
        }

        private void LateUpdate()
        {
            TowerPlacementManager placement = TowerPlacementManager.Instance;
            bool relocating = placement != null && placement.IsRelocating;
            if (moveHint.gameObject.activeSelf != relocating) moveHint.gameObject.SetActive(relocating);
            if (!panelRoot.activeSelf) return;
            if (selectedTower == null || ModalOpen() || (ShortcutsEnabled && Keyboard.current.escapeKey.wasPressedThisFrame))
            {
                ClosePanel();
                return;
            }
            bool canMove = selectedTower.Plateau != null && !selectedTower.IsDisabled &&
                placement != null && placement.CanRelocate;
            if (moveButton.interactable != canMove)
            {
                moveButton.interactable = canMove;
                moveLabel.rectTransform.anchoredPosition = new Vector2(14, canMove ? 0 : 10);
            }
            moveReason.text = canMove ? "" : selectedTower.IsDisabled ? "Tháp bị khóa" : "Chờ hết đợt";
            if (shownRange != selectedTower.Range) UpdateUI();
            if (Time.frameCount == openedFrame || !PointerPressed(out Vector2 pointer)) return;

            Canvas canvas = layout.GetComponentInParent<Canvas>();
            Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera : null;
            if (!RectTransformUtility.RectangleContainsScreenPoint(
                (RectTransform)panelRoot.transform, pointer, uiCamera))
                ClosePanel();
        }

        public void ClosePanel()
        {
            if (selectedTower != null) selectedTower.ShowRangeCircle(false);
            selectedTower = null;
            if (rangeLayer != null) rangeLayer.gameObject.SetActive(false);
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void UpdateUI()
        {
            if (selectedTower == null || selectedTower.Data == null) return;
            TowerDataSO data = selectedTower.Data;
            titleText.text = data.towerName;
            levelText.text = $"CẤP {selectedTower.Level}";
            towerIcon.sprite = Art($"Tower{(int)data.towerType}") ?? data.gunSprite;
            shownRange = selectedTower.Range;
            // Unlike a child LineRenderer, the projected overlay is independent of prefab scale.
            selectedTower.ShowRangeCircle(false);
            rangeLayer.gameObject.SetActive(true);
            Vector3 pos = selectedTower.transform.position;
            const float xUnits = 1600f / 18.60f, yUnits = 679f / 8.46f;
            rangeDisc.anchoredPosition = new Vector2(pos.x * xUnits, pos.y * yUnits);
            rangeDisc.sizeDelta = 2 * shownRange * new Vector2(xUnits, yUnits);
            statValues[0].text = $"{selectedTower.Damage:F0}";
            statValues[1].text = $"{shownRange:0.##}";
            statValues[2].text = $"{selectedTower.FireRate:0.##}/s";
            strategyButtonText.text = StrategyName(selectedTower.Strategy);

            int enhanceCost = selectedTower.GetEnhanceCost();
            enhanceButtonText.text = $"{enhanceCost:N0}";
            enhanceButton.interactable = CanAfford(enhanceCost);

            int upgradeCost = selectedTower.GetUpgradeCost();
            bool canUpgrade = selectedTower.CanUpgrade;
            upgradeButton.interactable = canUpgrade && CanAfford(upgradeCost);
            // The final tier has no next upgrade. Collapse just that row, retaining the centre point.
            upgradeButton.gameObject.SetActive(canUpgrade);
            float offset = canUpgrade ? 0f : 36.5f;
            header.anchoredPosition = new Vector2(0, -offset);
            actions.anchoredPosition = new Vector2(0, offset);
            ((RectTransform)panelRoot.transform).sizeDelta = new Vector2(427, 506 - offset * 2);
            upgradeButtonText.text = canUpgrade ? $"{upgradeCost:N0}" : "";
            sellButtonText.text = $"{(int)(data.cost * 0.7f):N0}";
        }

        private static bool CanAfford(int amount)
        {
            return EconomyManager.Instance != null && EconomyManager.Instance.CanAfford(amount);
        }

        private static string StrategyName(TargetStrategy strategy)
        {
            switch (strategy)
            {
                case TargetStrategy.First: return "Đi đầu";
                case TargetStrategy.Last: return "Đi cuối";
                case TargetStrategy.Closest: return "Gần nhất";
                case TargetStrategy.Strongest: return "Mạnh nhất";
                case TargetStrategy.Weakest: return "Yếu nhất";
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
