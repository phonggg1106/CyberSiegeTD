using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using AnutoTD.Core;
using AnutoTD.Data;
using static AnutoTD.UI.SiegeUI;

namespace AnutoTD.UI
{
    public sealed class ForecastHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] internal GameObject prompt;
        public void OnPointerEnter(PointerEventData data) => prompt.SetActive(true);
        public void OnPointerExit(PointerEventData data) => prompt.SetActive(false);
        public void OnSelect(BaseEventData data) => prompt.SetActive(true);
        public void OnDeselect(BaseEventData data) => prompt.SetActive(false);
        private void OnDisable() { if (prompt != null) prompt.SetActive(false); }
    }
}
