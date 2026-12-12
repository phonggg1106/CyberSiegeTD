using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AnutoTD.UI
{
    public partial class StageResultUI
    {
        private TMP_FontAsset resultFont;

        // Keep the original scene panel, ribbon, stars and message.
        private void BuildResultLayout()
        {
            Font source = Resources.Load<Font>("Results/ResultFont");
            if (source != null) resultFont = TMP_FontAsset.CreateFontAsset(source);
            if (titleText != null)
            {
                if (resultFont != null) titleText.font = resultFont;
                titleText.fontStyle = FontStyles.Bold;
                titleText.enableAutoSizing = true;
                titleText.fontSizeMin = 26f;
                titleText.fontSizeMax = 44f;
                titleText.alignment = TextAlignmentOptions.Center;
            }

            levelSelectButton = Instantiate(retryButton, retryButton.transform.parent);
            if (resultMessageText != null)
            {
                resultMessageText.font = MenuUIFactory.HudFont;
                resultMessageText.enableAutoSizing = true;
                resultMessageText.fontSizeMin = 18f;
                resultMessageText.fontSizeMax = 26f;
                resultMessageText.rectTransform.sizeDelta = new Vector2(740f, 94f);
            }
            levelSelectButton.name = "LevelSelectButton";
            levelSelectButton.onClick = new Button.ButtonClickedEvent();
            StyleResultButton(retryButton, "CHƠI LẠI", new Color(0.12f, 0.25f, 0.36f));
            StyleResultButton(nextButton, "TIẾP TỤC", new Color(0.04f, 0.4f, 0.52f));
            StyleResultButton(levelSelectButton, "CHỌN MÀN", new Color(0.12f, 0.25f, 0.36f));
            levelSelectButton.transform.SetAsFirstSibling();

            RectTransform row = (RectTransform)retryButton.transform.parent;
            row.anchorMin = row.anchorMax = new Vector2(0.5f, 0f);
            row.pivot = new Vector2(0.5f, 0.5f);
            row.anchoredPosition = new Vector2(0f, 65f);
            row.sizeDelta = new Vector2(740f, 60f);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            if (layout == null) layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 20f;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        }

        private void StyleResultButton(Button button, string caption, Color color)
        {
            RectTransform rect = (RectTransform)button.transform;
            rect.sizeDelta = new Vector2(220f, 60f);
            Image image = button.GetComponent<Image>();
            if (image != null) image.color = color;
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
            if (label == null) return;
            label.text = caption;
            if (resultFont != null) label.font = resultFont;
            label.fontStyle = FontStyles.Bold;
            label.fontSize = 24f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        }

        private void LayoutResultButtons()
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)retryButton.transform.parent);
        }
    }
}
