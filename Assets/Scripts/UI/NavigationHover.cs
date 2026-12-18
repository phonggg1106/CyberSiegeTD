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
    public sealed class NavigationHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private Image surface, icon, arrow;
        [SerializeField] private TMP_Text caption;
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
