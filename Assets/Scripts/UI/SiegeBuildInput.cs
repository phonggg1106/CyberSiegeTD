using System.Collections.Generic;
using AnutoTD.Core;
using AnutoTD.Map;
using AnutoTD.Towers;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static AnutoTD.UI.SiegeUI;

namespace AnutoTD.UI
{
    // Keyboard and click selection lead to the same placement checks as dragging.
    public sealed class SiegeBuildInput : MonoBehaviour
    {
        private static SiegeBuildInput active;
        private readonly List<RaycastResult> hits = new List<RaycastResult>();
        private TowerCardUI[] cards;
        private Image[] borders;
        private RectTransform hint, padRing;
        private TextMeshProUGUI message;
        private TowerInfoPanel inspector;
        private PlateauSlot target;
        private int picked = -1;
        private bool dragging;
        private int ignoreFrame = -1;
        private float hideAt;

        internal static bool IsPicking => active != null && (active.target != null || active.picked >= 0);
        internal static int CancelledAtFrame { get; private set; } = -1;
        internal static void CancelPick()
        {
            if (active != null) active.Clear();
        }

        internal static void Attach(RectTransform hud, TowerCardUI[] cards)
        {
            var input = hud.gameObject.AddComponent<SiegeBuildInput>();
            active = input;
            input.cards = cards;
            input.inspector = hud.parent.GetComponentInChildren<TowerInfoPanel>(true);
            input.borders = new Image[cards.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                var edge = Pic("Selection", card.transform, Art("ThinEdge"), 0, 0, 196, 106, false);
                edge.type = Image.Type.Sliced;
                edge.color = Gold;
                edge.enabled = false;
                input.borders[i] = edge;
                card.gameObject.AddComponent<SiegeCardPick>().Bind(input, i);
            }

            input.padRing = Pic("PickedPad", hud, Art("ThinEdge"), 0, 0, 57, 55, false).rectTransform;
            input.padRing.GetComponent<Image>().color = Gold;
            input.padRing.gameObject.SetActive(false);
            // A non-blocking caption keeps the uppermost platforms reachable.
            input.hint = Frame("Hint", hud, 0, 320, 496, 55, Hex("0A232DEF"), Hex("658189")).rectTransform;
            Icon("tower", input.hint, -216, 0, 25, Gold);
            input.message = Label("Prompt", input.hint, "", -4, 0, 372, 40, 20, White, weight: 700);
            var close = Btn("Dismiss", input.hint, "", 218, 0, 35, 35, CancelPick);
            close.navigation = new Navigation { mode = Navigation.Mode.None };
            Icon("close", close.transform, 0, 0, 19, White);
            input.hint.gameObject.SetActive(false);
        }

        private static bool CanInteract =>
            TowerPlacementManager.Instance != null && !TowerPlacementManager.Instance.IsRelocating &&
            !SettingsUI.IsOpen && !(RunUpgradeManager.Instance != null && RunUpgradeManager.Instance.IsChoosing) &&
            GameManager.Instance != null && (GameManager.Instance.CurrentState == GameState.Preparing ||
            GameManager.Instance.CurrentState == GameState.Playing);

        private void Clear()
        {
            if (picked >= 0) borders[picked].enabled = false;
            if (IsPicking) CancelledAtFrame = Time.frameCount;
            picked = -1;
            target = null;
            hint.gameObject.SetActive(false);
            padRing.gameObject.SetActive(false);
            ignoreFrame = Time.frameCount;
        }

        private void Prompt(string text, float seconds = 0)
        {
            message.text = text;
            hideAt = seconds > 0 ? Time.unscaledTime + seconds : float.PositiveInfinity;
            hint.gameObject.SetActive(true);
        }

        private void OnDestroy()
        {
            if (active == this) active = null;
        }

        internal void Dragging(bool value)
        {
            dragging = value;
            if (dragging)
            {
                Clear();
                SupportAbilityController.CancelAim();
            }
        }

        internal void Pick(int index)
        {
            if (!CanInteract || dragging || index >= cards.Length) return;
            if (picked == index) { Clear(); return; }
            var data = cards[index].Data;
            if (data == null) return;
            if (inspector != null) inspector.ClosePanel();
            SupportAbilityController.CancelAim();
            PlateauSlot pad = target;
            Clear();
            if (StageManager.Instance != null && !StageManager.Instance.IsTowerAllowed(data.towerType))
            {
                Prompt("Tháp này bị khóa trong màn chơi.", 2);
                return;
            }
            if (EconomyManager.Instance == null || !EconomyManager.Instance.CanAfford(data.cost))
            {
                Prompt("Không đủ tín dụng để xây tháp.", 2);
                return;
            }
            picked = index;
            borders[picked].enabled = true;
            if (pad != null) { Place(pad); return; }
            Prompt("Chọn bệ trống để xây " + data.towerName);
        }

        private void Place(PlateauSlot pad)
        {
            if (!CanInteract || pad == null || picked < 0 || pad.isOccupied || pad.IsEventLocked ||
                Camera.main == null || EventSystem.current == null) { Clear(); return; }
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = Camera.main.WorldToScreenPoint(pad.transform.position)
            };
            TowerCardUI card = cards[picked];
            Clear();
            card.OnBeginDrag(pointer);
            card.OnEndDrag(pointer);
        }

        private void LateUpdate()
        {
            if (!CanInteract || dragging || SupportAbilityController.IsAiming)
            {
                if (hint.gameObject.activeSelf) Clear();
                return;
            }
            if (Time.unscaledTime > hideAt && hint.gameObject.activeSelf) Clear();
            if (Time.frameCount == ignoreFrame || SupportAbilityController.CancelledAtFrame == Time.frameCount) return;
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame ||
                mouse != null && mouse.rightButton.wasPressedThisFrame) { Clear(); return; }
            if (ShortcutsEnabled)
            {
                for (int i = 0; i < cards.Length && i < 4; i++)
                    if (keys[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) { Pick(i); return; }
            }

            bool touch = Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
            if (!touch && (mouse == null || !mouse.leftButton.wasPressedThisFrame)) return;
            Vector2 pos = touch ? Touchscreen.current.primaryTouch.position.ReadValue() : mouse.position.ReadValue();
            var events = EventSystem.current;
            if (events == null || Camera.main == null) return;
            events.RaycastAll(new PointerEventData(events) { position = pos }, hits);
            foreach (var hit in hits) if (hit.module is GraphicRaycaster) return;
            Vector2 world = Camera.main.ScreenToWorldPoint(pos);
            foreach (var hit in Physics2D.OverlapPointAll(world))
            {
                if (!hit.TryGetComponent<PlateauSlot>(out var slot) || slot.isOccupied || slot.IsEventLocked) continue;
                if (picked >= 0) { Place(slot); return; }
                if (slot == target) { Clear(); return; }
                target = slot;
                padRing.position = Camera.main.WorldToScreenPoint(slot.transform.position);
                padRing.gameObject.SetActive(true);
                Prompt("Chọn tháp ở thanh bên dưới để xây");
                return;
            }
            Clear();
        }
    }

    internal sealed class SiegeCardPick : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IPointerClickHandler, IBeginDragHandler, IEndDragHandler
    {
        private SiegeBuildInput owner;
        private int index;
        public void Bind(SiegeBuildInput input, int i) { owner = input; index = i; }
        public void OnPointerDown(PointerEventData data) { }
        public void OnPointerClick(PointerEventData data)
        {
            if (!data.dragging && data.button == PointerEventData.InputButton.Left) owner.Pick(index);
        }
        public void OnBeginDrag(PointerEventData data)
        {
            data.eligibleForClick = false;
            owner.Dragging(true);
        }
        public void OnPointerUp(PointerEventData data)
        {
            // PointerUp arrives before EndDrag. Include the last position, even on fast releases.
            if (data.dragging && TowerPlacementManager.Instance != null)
                TowerPlacementManager.Instance.OnDragging(data.position);
        }
        public void OnEndDrag(PointerEventData data) => owner.Dragging(false);
    }
}
