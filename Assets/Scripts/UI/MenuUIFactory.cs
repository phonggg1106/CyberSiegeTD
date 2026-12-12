using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AnutoTD.UI
{
    internal static class MenuUIFactory
    {
        private static Sprite hudPanel;
        private static TMP_FontAsset hudFont;

        internal static TMP_FontAsset HudFont
        {
            get
            {
                if (hudFont == null)
                {
                    Font source = Resources.Load<Font>("Results/ResultFont");
                    hudFont = source != null ? TMP_FontAsset.CreateFontAsset(source) : TMP_Settings.defaultFontAsset;
                }
                return hudFont;
            }
        }

        internal static void StyleHudFrame(Image image)
        {
            if (hudPanel == null) hudPanel = Resources.Load<Sprite>("Abilities/hud_panel");
            image.sprite = hudPanel;
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 8f;
            image.preserveAspect = false;
            image.color = Color.white;
        }
        internal static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        internal static RectTransform Stretch(string name, Transform parent)
        {
            RectTransform rect = Rect(name, parent, Vector2.zero, Vector2.zero);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        internal static Image Image(RectTransform rect, Sprite sprite, Color color, bool raycast = false)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.preserveAspect = sprite != null;
            image.raycastTarget = raycast;
            return image;
        }

        internal static TextMeshProUGUI Text(string name, Transform parent, string value,
            Vector2 size, Vector2 position, int fontSize, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            RectTransform rect = Rect(name, parent, size, position);
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = value;
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        internal static Button Button(string name, Transform parent, Sprite sprite, string label,
            Vector2 size, Vector2 position, UnityAction action)
        {
            RectTransform rect = Rect(name, parent, size, position);
            Image image = Image(rect, sprite, Color.white, true);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            if (action != null) button.onClick.AddListener(action);
            Text("Label", rect, label, new Vector2(size.x - 12, size.y - 12), Vector2.zero, 25);
            return button;
        }
    }
}
