using AnutoTD.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static AnutoTD.UI.SiegeUI;

namespace AnutoTD.UI
{
    public partial class StageResultUI
    {
        [SerializeField] private RectTransform resultWindow;
        [SerializeField] private RectTransform resultsSurface;
        [SerializeField] private RectTransform resultAccent;
        [SerializeField] private RectTransform resultStars;
        [SerializeField] private TextMeshProUGUI resultStage;
        private Sprite starShape;

        private void StyleStar(Image image, bool filled)
        {
            if (starShape == null)
            {
                image.sprite = filled ? filledStarSprite : emptyStarSprite;
                return;
            }
            image.sprite = starShape;
            image.color = filled ? Gold : Line;
        }

        private void LayoutResultButtons(bool won)
        {
            StageManager stage = StageManager.Instance;
            resultStage.text = stage != null && stage.CurrentStage != null
                ? $"{Region(stage.CurrentStage.mapIndex)}   /   MÀN {stage.CurrentStageIndex:00}" : "CYBERSIEGE";
            resultStars.gameObject.SetActive(won);
            bool hasNext = nextButton.gameObject.activeSelf;
            float halfHeight = won ? (hasNext ? 312f : 272f) : 222f;
            resultWindow.sizeDelta = new Vector2(532, 2 * halfHeight);
            resultsSurface.sizeDelta = resultWindow.sizeDelta - new Vector2(4, 4);
            resultAccent.anchoredPosition = new Vector2(-180, halfHeight - 1);
            resultStage.rectTransform.anchoredPosition = new Vector2(0, halfHeight - 55);
            titleText.rectTransform.anchoredPosition = new Vector2(0, halfHeight - 113);
            titleText.color = won ? White : Red;
            resultStars.anchoredPosition = new Vector2(0, halfHeight - 224);
            resultMessageText.rectTransform.anchoredPosition = new Vector2(0, halfHeight - (won ? 316 : 193));
            ((RectTransform)retryButton.transform).anchoredPosition = new Vector2(0, -halfHeight + 149);
            ((RectTransform)levelSelectButton.transform).anchoredPosition = new Vector2(0, -halfHeight + 70);

            if (!hasNext)
            {
                // Retry is the primary action after a defeat and on the last stage.
                retryButton.image.sprite = nextButton.image.sprite;
                retryButton.image.type = nextButton.image.type;
                retryButton.image.color = nextButton.image.color;
                retryButton.colors = nextButton.colors;
                retryButton.GetComponentInChildren<TextMeshProUGUI>(true).color = Ink;
                foreach (Image image in retryButton.GetComponentsInChildren<Image>(true))
                    if (image != retryButton.image) image.color = Ink;
            }
        }
    }
}
