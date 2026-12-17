using AnutoTD.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static AnutoTD.UI.SiegeUI;

namespace AnutoTD.UI
{
    public partial class StageResultUI
    {
        private RectTransform resultWindow;
        private RectTransform resultsSurface;
        private RectTransform resultAccent;
        private RectTransform resultStars;
        private TextMeshProUGUI resultStage;
        private Sprite starShape;

        private void BuildResultLayout()
        {
            // Keep the scene overlay and its full-screen raycast blocker.
            foreach (Transform child in resultOverlay.transform) child.gameObject.SetActive(false);
            Image shade = resultOverlay.GetComponent<Image>();
            shade.color = Hex("021116DB");
            shade.raycastTarget = true;

            RectTransform layout = Fit("ResultLayout", resultOverlay.transform);
            resultWindow = Card("ResultWindow", layout, 0, 0, 532, 624, Line).rectTransform;
            resultsSurface = Card("Surface", resultWindow, 0, 0, 528, 620, Panel).rectTransform;
            resultAccent = Box("Accent", resultWindow, -180, 311, 85, 6, Gold).rectTransform;
            resultStage = Label("Stage", resultWindow, "", 0, 256, 440, 30, 18, Gold);
            titleText = Label("Title", resultWindow, "", 0, 196, 466, 67, 44, White);
            resultMessageText = Label("Message", resultWindow, "", 0, -10, 460, 87, 22, White, bold: false);

            resultStars = Rect("Stars", resultWindow, 0, 89, 350, 106);
            starShape = Art("star");
            for (int i = 0; i < starImages.Length; i++)
            {
                Image star = starImages[i];
                if (star == null) continue;
                RectTransform rect = star.rectTransform;
                rect.SetParent(resultStars, false);
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(70, 70);
                rect.anchoredPosition = new Vector2(85 * (i - (starImages.Length - 1) * 0.5f), 0);
                star.raycastTarget = false;
                star.preserveAspect = true;
            }

            // The listeners are owned by StageResultUI.Awake/OnDestroy.
            nextButton = Btn("NextButton", resultWindow, "Màn tiếp theo", 0, -84, 444, 66, null, true, 24);
            Icon("arrow", nextButton.transform, 167, 0, 25, Ink);
            retryButton = Btn("RetryButton", resultWindow, "Chơi lại", 0, -163, 444, 66, null);
            Icon("reset", retryButton.transform, -167, 0, 23, White);
            levelSelectButton = Btn("LevelSelectButton", resultWindow, "Chiến dịch", 0, -242, 444, 66, null);
            Icon("map", levelSelectButton.transform, -167, 0, 23, White);
        }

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
