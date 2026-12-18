using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.TextCore.LowLevel;

namespace AnutoTD.UI
{
    // Local coordinates are relative to the centre of a 1600 x 900 design surface.
    internal static class SiegeUI
    {
        internal static bool ShortcutsEnabled
        {
            get
            {
                var keyboard = UnityEngine.InputSystem.Keyboard.current;
                return keyboard != null && !keyboard.ctrlKey.isPressed && !keyboard.altKey.isPressed &&
                    !keyboard.leftMetaKey.isPressed && !keyboard.rightMetaKey.isPressed;
            }
        }

        // The design darkens a paused view by 71% in sRGB. Linear projects need higher opacity.
        internal static Color ModalShade => Hex(QualitySettings.activeColorSpace == ColorSpace.Linear
            ? "021116EA" : "021116B5");

        internal static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out Color color);
            return color;
        }

        internal static readonly Color Ink = Hex("0B222B"), Panel = Hex("112E38"),
            Tile = Hex("203E49"), Line = Hex("35535B"), White = Hex("FFF8E6"),
            Muted = Hex("ADC4C7"), Gold = Hex("FFBC38"), Mint = Hex("6AE1C6"), Red = Hex("FF8563");
        private static readonly string[] Regions = { "OUTPOST", "INDUSTRIAL", "WASTELAND", "ENERGY", "CORE" };
        internal static string Region(int index) => Regions[Mathf.Clamp(index, 0, Regions.Length - 1)];
        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        private static readonly Dictionary<int, TMP_FontAsset> Fonts = new Dictionary<int, TMP_FontAsset>();
        private static Material unitMaterial;
        private static readonly HashSet<Sprite> Units = new HashSet<Sprite>();
        private static SiegeCatalogue catalogue;
        internal static SiegeCatalogue Catalogue => catalogue != null
            ? catalogue : catalogue = Resources.Load<SiegeCatalogue>("Siege/Catalogue");

        internal static Sprite Art(string key)
        {
            if (Sprites.TryGetValue(key, out Sprite sprite) && sprite != null) return sprite;
            if (key.StartsWith("Tower") && int.TryParse(key.Substring(5), out int tower))
                sprite = Catalogue?.Tower(tower)?.gunSprite;
            else if (key.StartsWith("Enemy") && int.TryParse(key.Substring(5), out int enemy))
                sprite = Catalogue?.Enemy(enemy)?.sprite;
            else if (key.StartsWith("Region") && key != "Region0" && int.TryParse(key.Substring(6), out int area))
                sprite = Slice("Atlas", area - 1, 2, 2, key);
            else
            {
                int icon = Catalogue != null ? Catalogue.IconIndex(key) : -1;
                sprite = icon < 0 ? Resources.Load<Sprite>("Siege/" + key) : Slice("Icons", icon, 8, 4, key);
            }
            if (sprite == null) Debug.LogWarning($"[SiegeUI] Missing sprite {key}");
            else if (key.StartsWith("Tower") && key != "TowerSlot" || key.StartsWith("Enemy")) Units.Add(sprite);
            Sprites[key] = sprite;
            return sprite;
        }

        private static Sprite Slice(string sheet, int index, int cols, int rows, string key)
        {
            Texture2D texture = Resources.Load<Texture2D>("Siege/" + sheet);
            if (texture == null || index < 0 || index >= cols * rows) return null;
            int w = texture.width / cols, h = texture.height / rows;
            var rect = new UnityEngine.Rect(index % cols * w + 1, (rows - 1 - index / cols) * h + 1, w - 2, h - 2);
            var sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
            sprite.name = key;
            return sprite;
        }

        internal static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h) =>
            MenuUIFactory.Rect(name, parent, new Vector2(w, h), new Vector2(x, y));

        internal static RectTransform Fit(string name, Transform parent)
        {
            RectTransform rect = Rect(name, parent, 0, 0, 1600, 900);
            rect.gameObject.AddComponent<SiegeViewport>();
            return rect;
        }

        internal static void FitBattleCamera(Transform fitRoot) => fitRoot.gameObject.AddComponent<SiegeBattleView>();

        internal static Image Fill(string name, Transform parent, Color color, bool block = false) =>
            MenuUIFactory.Image(MenuUIFactory.Stretch(name, parent), null, color, block);

        internal static Image Box(string name, Transform parent, float x, float y, float w, float h, Color color, bool block = false) =>
            MenuUIFactory.Image(Rect(name, parent, x, y, w, h), null, color, block);

        internal static Image Card(string name, Transform parent, float x, float y, float w, float h, Color color, bool block = false)
        {
            Image image = Box(name, parent, x, y, w, h, color, block);
            image.sprite = Art("Tile");
            image.type = Image.Type.Sliced;
            return image;
        }

        internal static Image Pic(string name, Transform parent, Sprite sprite, float x, float y,
            float w, float h, bool preserve = true)
        {
            Image image = MenuUIFactory.Image(Rect(name, parent, x, y, w, h), sprite, Color.white);
            image.preserveAspect = preserve;
            if (sprite != null && Units.Contains(sprite)) StyleUnit(image);
            return image;
        }

        internal static void StyleUnit(Image image)
        {
            if (unitMaterial == null)
            {
                unitMaterial = new Material(Graphic.defaultGraphicMaterial) { name = "Siege portraits" };
                float gain = QualitySettings.activeColorSpace == ColorSpace.Linear ? 1.07f : 1.2f;
                unitMaterial.color = new Color(gain, gain, gain, 1f);
            }
            image.material = unitMaterial;
            Shadow drop = image.GetComponent<Shadow>();
            if (drop == null) drop = image.gameObject.AddComponent<Shadow>();
            drop.effectColor = Hex("06182080");
            drop.effectDistance = new Vector2(0, -4);
        }

        internal static Image Gradient(string name, Transform parent, float x, float y, float w, float h,
            Color from, Color to, bool vertical = false)
        {
            var image = Box(name, parent, x, y, w, h, Color.white);
            image.gameObject.AddComponent<SiegeGradient>().Set(from, to, vertical);
            return image;
        }

        internal static Image Frame(string name, Transform parent, float x, float y, float w, float h,
            Color inside, Color edge, bool block = false)
        {
            Image frame = Card(name, parent, x, y, w, h, edge, block);
            Image face = Card("Surface", frame.transform, 0, 0, w - 4, h - 4, inside);
            face.rectTransform.anchorMin = Vector2.zero;
            face.rectTransform.anchorMax = Vector2.one;
            face.rectTransform.sizeDelta = new Vector2(-4, -4);
            return frame;
        }

        internal static Image Window(string name, Transform parent, float x, float y, float w, float h, bool block = false)
        {
            var frame = Frame(name, parent, x, y, w, h, Color.white, Hex("55727C"), block);
            frame.transform.GetChild(0).GetComponent<Image>().sprite = Art("Dialog");
            var shadow = frame.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(0,-10);
            shadow.effectColor = Hex("00000040");
            return frame;
        }

        internal static void Backdrop(GameObject overlay)
        {
            if (!overlay.TryGetComponent<SiegeBackdrop>(out _)) overlay.AddComponent<SiegeBackdrop>();
        }

        // The preview uses installed Windows faces. No system font files are bundled.
        // Prefabs store a portable preview font. Resolve the same platform faces as dynamic labels.
        internal static void BindFonts(Component root)
        {
            foreach (var label in root.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (label.font != TMP_Settings.defaultFontAsset) continue;
                int weight = (int)label.fontWeight;
                label.font = Typeface(weight);
                label.fontStyle = weight >= 600 && label.font == MenuUIFactory.HudFont
                    ? FontStyles.Bold : FontStyles.Normal;
            }
        }

        private static TMP_FontAsset Typeface(int weight)
        {
            if (Fonts.TryGetValue(weight, out var font) && font != null) return font;
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            string file = weight >= 900 ? "ariblk.ttf" : weight >= 800 ? "seguibl.ttf" :
                weight >= 700 ? "segoeuib.ttf" : weight >= 600 ? "seguisb.ttf" : "segoeui.ttf";
            string dir = System.Environment.GetFolderPath(System.Environment.SpecialFolder.Fonts);
            string path = System.IO.Path.Combine(dir, file);
            if (System.IO.File.Exists(path))
            {
                font = TMP_FontAsset.CreateFontAsset(path, 0, 80, 8, GlyphRenderMode.SDFAA, 1024, 1024);
                if (font != null)
                {
                    font.name = "Siege " + weight;
                    font.fallbackFontAssetTable = new List<TMP_FontAsset> { MenuUIFactory.HudFont };
                }
            }
#endif
            return Fonts[weight] = font != null ? font : MenuUIFactory.HudFont;
        }

        internal static Image Icon(string key, Transform parent, float x, float y, float size, Color color)
        {
            Image image = Pic(key, parent, Art(key), x, y, size, size);
            image.color = color;
            return image;
        }

        internal static TextMeshProUGUI Label(string name, Transform parent, string text, float x, float y,
            float w, float h, int size, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center,
            bool bold = true, int weight = 0)
        {
            var label = MenuUIFactory.Text(name, parent, text, new Vector2(w, h), new Vector2(x, y), size, align);
            if (weight == 0) weight = bold ? 800 : 500;
            label.font = Typeface(weight);
            label.fontStyle = weight >= 600 && label.font == MenuUIFactory.HudFont ? FontStyles.Bold : FontStyles.Normal;
            label.extraPadding = true;
            label.color = color;
            label.fontSizeMin = size * .75f;
            label.fontSizeMax = size;
            label.enableAutoSizing = true;
            return label;
        }

        internal static Button Btn(string name, Transform parent, string text, float x, float y, float w, float h,
            UnityAction action, bool primary = false, int size = 22)
        {
            Image shape = Card(name, parent, x, y, w, h, primary ? Gold : Tile, true);
            if (primary)
            {
                shape.sprite = Art("Action");
                shape.color = Color.white;
            }
            else if (string.IsNullOrEmpty(text) && w <= 72 && h <= 64)
            {
                shape.sprite = Art("MenuButton");
                shape.color = Color.white;
            }
            var button = shape.gameObject.AddComponent<Button>();
            button.targetGraphic = shape;
            if (action != null) button.onClick.AddListener(action);
            var colors = button.colors;
            colors.colorMultiplier = 1.24f;
            colors.normalColor = new Color(.806f, .806f, .806f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = colors.normalColor;
            colors.pressedColor = new Color(.62f, .62f, .62f);
            colors.disabledColor = new Color(.58f, .60f, .61f, .65f);
            colors.fadeDuration = .09f;
            button.colors = colors;
            Label("Label", shape.transform, text, 0, 0, w - 10, h - 6, size, primary ? Ink : White);
            return button;
        }
    }
}
