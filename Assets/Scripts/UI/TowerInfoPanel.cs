using System.Collections.Generic;
using TMPro;
using UnityEngine;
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
        [SerializeField] private TextMeshProUGUI strategyButtonText;
        [SerializeField] private TextMeshProUGUI enhanceButtonText;
        [SerializeField] private TextMeshProUGUI sellButtonText;

        private TowerController selectedTower;
        [SerializeField] private RectTransform rangeLayer, rangeDisc;
        private static TowerInfoPanel viewing;
        internal static bool IsInspecting => viewing != null && viewing.panelRoot.activeInHierarchy;
        internal static bool IsSelected(GameObject tower) => IsInspecting && viewing.selectedTower != null &&
            viewing.selectedTower.gameObject == tower;
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private TextMeshProUGUI upgradeButtonText;
        [SerializeField] private Image towerIcon;
        [SerializeField] private Button enhanceButton;
        [SerializeField] private Button upgradeButton;
        [SerializeField] private Button moveButton;
        [SerializeField] private TextMeshProUGUI moveLabel;
        [SerializeField] private TextMeshProUGUI moveReason;
        [SerializeField] private RectTransform moveHint;
        private int openedFrame;

        [SerializeField] private RectTransform layout;
        [SerializeField] private RectTransform header, actions;
        [SerializeField] private TextMeshProUGUI[] statValues = new TextMeshProUGUI[3];
        private readonly List<RaycastResult> pointerHits = new List<RaycastResult>();
        private float shownRange;

        private void Awake()
        {
            SiegeUI.BindFonts(this);
            panelRoot.SetActive(false);
            header.Find("Close").GetComponent<Button>().onClick.AddListener(ClosePanel);
            header.Find("Strategy").GetComponent<Button>().onClick.AddListener(OnClickCycleStrategy);
            actions.Find("Sell").GetComponent<Button>().onClick.AddListener(OnClickSell);
            moveHint.Find("Cancel").GetComponent<Button>().onClick.AddListener(CancelMove);
            enhanceButton.onClick.AddListener(OnClickEnhance);
            upgradeButton.onClick.AddListener(OnClickUpgrade);
            moveButton.onClick.AddListener(OnClickMove);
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
