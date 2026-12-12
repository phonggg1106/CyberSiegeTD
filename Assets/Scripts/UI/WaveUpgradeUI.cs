using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using AnutoTD.Core;

namespace AnutoTD.UI
{
    public sealed class WaveUpgradeUI : MonoBehaviour
    {
        [SerializeField] private Sprite cardFrame;
        [SerializeField] private Sprite[] icons;
        private GameObject overlay;
        private RectTransform content;
        private CanvasGroup group;
        private TextMeshProUGUI subtitle;
        private Button confirmButton;
        private readonly Button[] cards = new Button[3];
        private readonly Image[] cardIcons = new Image[3];
        private readonly TextMeshProUGUI[] titles = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] descriptions = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] footers = new TextMeshProUGUI[3];
        private readonly Outline[] selectionBorders = new Outline[3];
        private RunUpgradeManager manager;
        private int selected = -1;
        private Coroutine reveal;
        private static readonly Color Gold = new Color(1f, 0.84f, 0.25f);

        public static void Create(Transform parent)
        {
            if (parent.GetComponentInChildren<WaveUpgradeUI>(true) != null) return;
            GameObject prefab = Resources.Load<GameObject>("WaveUpgradeUI");
            if (prefab == null) { Debug.LogError("Missing WaveUpgradeUI prefab."); return; }
            RectTransform root = (RectTransform)Instantiate(prefab, parent, false).transform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
        }

        private void Awake()
        {
            RectTransform shade = MenuUIFactory.Stretch("UpgradeOverlay", transform);
            overlay = shade.gameObject;
            MenuUIFactory.Image(shade, null, new Color(0.005f, 0.015f, 0.035f, 0.94f), true);
            group = overlay.AddComponent<CanvasGroup>();
            content = MenuUIFactory.Rect("Choices", shade, new Vector2(1100f, 720f), Vector2.zero);
            Text("Heading", content, "CHỌN NÂNG CẤP", new Vector2(1000f, 60f), new Vector2(0f, 309f), 42).fontStyle = FontStyles.Bold;
            subtitle = Text("Subtitle", content, "", new Vector2(1000f, 36f), new Vector2(0f, 258f), 21);
            subtitle.color = new Color(0.64f, 0.77f, 0.86f);
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                RectTransform card = MenuUIFactory.Rect("UpgradeCard_" + (i + 1), content,
                    new Vector2(300f, 450f), new Vector2((i - 1) * 336f, -8f));
                Image image = MenuUIFactory.Image(card, cardFrame, Color.white, true);
                image.preserveAspect = false;
                cards[i] = card.gameObject.AddComponent<Button>();
                cards[i].targetGraphic = image;
                cards[i].onClick.AddListener(() => Select(index));
                ColorBlock colors = cards[i].colors;
                colors.highlightedColor = new Color(0.82f, 0.94f, 1f);
                colors.pressedColor = new Color(0.65f, 0.8f, 0.9f);
                cards[i].colors = colors;
                selectionBorders[i] = card.gameObject.AddComponent<Outline>();
                selectionBorders[i].effectColor = Gold;
                selectionBorders[i].effectDistance = new Vector2(2f, -2f);
                selectionBorders[i].enabled = false;
                RectTransform icon = MenuUIFactory.Rect("Icon", card, new Vector2(138f, 138f), new Vector2(0f, 108f));
                cardIcons[i] = MenuUIFactory.Image(icon, null, Color.white);
                titles[i] = Text("Title", card, "", new Vector2(248f, 44f), new Vector2(0f, -3f), 23);
                titles[i].fontStyle = FontStyles.Bold;
                titles[i].color = Gold;
                descriptions[i] = Text("Description", card, "", new Vector2(238f, 116f), new Vector2(0f, -91f), 21);
                descriptions[i].color = new Color(0.8f, 0.88f, 0.94f);
                footers[i] = Text("Selection", card, "CHỌN THẺ", new Vector2(232f, 30f), new Vector2(0f, -187f), 17);
            }
            confirmButton = MenuUIFactory.Button("Confirm", content, null, "XÁC NHẬN",
                new Vector2(278f, 60f), new Vector2(0f, -300f), Confirm);
            MenuUIFactory.StyleHudFrame(confirmButton.GetComponent<Image>());
            TextMeshProUGUI confirmLabel = confirmButton.GetComponentInChildren<TextMeshProUGUI>();
            confirmLabel.font = MenuUIFactory.HudFont;
            confirmLabel.fontStyle = FontStyles.Bold;
            confirmLabel.color = Gold;
            overlay.SetActive(false);
        }

        private static TextMeshProUGUI Text(string name, Transform parent, string value, Vector2 size, Vector2 position, int fontSize)
        {
            TextMeshProUGUI text = MenuUIFactory.Text(name, parent, value, size, position, fontSize);
            text.font = MenuUIFactory.HudFont;
            text.enableAutoSizing = true;
            text.fontSizeMin = fontSize - 3;
            text.fontSizeMax = fontSize;
            return text;
        }

        private void OnEnable()
        {
            manager = RunUpgradeManager.Instance;
            if (manager == null) return;
            manager.ChoicesOffered += Open;
            manager.ChoiceFinished += Close;
            if (manager.IsChoosing) Open();
        }

        private void OnDisable()
        {
            if (manager != null)
            {
                manager.ChoicesOffered -= Open;
                manager.ChoiceFinished -= Close;
            }
            Close();
        }

        private void Open()
        {
            selected = -1;
            confirmButton.interactable = false;
            transform.SetAsLastSibling();
            overlay.SetActive(true);
            Rect available = ((RectTransform)transform.parent).rect;
            content.localScale = Vector3.one * Mathf.Min(1f, available.width / 1120f, available.height / 760f);
            subtitle.text = $"Đã kết thúc {manager.RewardWave} đợt  •  Chọn 1 nâng cấp cho phần còn lại của màn";
            for (int i = 0; i < cards.Length; i++)
            {
                bool visible = i < manager.Choices.Count;
                cards[i].gameObject.SetActive(visible);
                if (!visible) continue;
                RunUpgradeKind kind = manager.Choices[i];
                int id = (int)kind;
                titles[i].text = RunUpgradeManager.Titles[id];
                descriptions[i].text = RunUpgradeManager.Descriptions[id];
                cardIcons[i].sprite = id < icons.Length ? icons[id] : null;
                int stacks = manager.StackCount(kind);
                footers[i].text = stacks > 0 ? $"ĐÃ NHẬN {stacks} LẦN" : "CHỌN THẺ";
                footers[i].color = new Color(0.6f, 0.76f, 0.87f);
                cards[i].transform.localScale = Vector3.one;
                selectionBorders[i].enabled = false;
            }
            if (reveal != null) StopCoroutine(reveal);
            reveal = StartCoroutine(Reveal());
        }

        private IEnumerator Reveal()
        {
            group.interactable = false;
            for (float t = 0f; t < 0.2f; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.SmoothStep(0f, 1f, t / 0.2f);
                yield return null;
            }
            group.alpha = 1f;
            group.interactable = true;
            reveal = null;
        }

        private void Select(int index)
        {
            selected = index;
            confirmButton.interactable = true;
            for (int i = 0; i < manager.Choices.Count; i++)
            {
                bool chosen = i == index;
                selectionBorders[i].enabled = chosen;
                cards[i].transform.localScale = Vector3.one * (chosen ? 1.025f : 1f);
                footers[i].text = chosen ? "ĐÃ CHỌN" : "CHỌN THẺ";
                footers[i].color = chosen ? Gold : new Color(0.6f, 0.76f, 0.87f);
            }
            GameAudio.PlayEffect(0, 0.25f, 1.4f);
        }

        private void Confirm()
        {
            if (manager != null && selected >= 0) manager.ConfirmChoice(selected);
        }

        private void Close()
        {
            if (reveal != null) StopCoroutine(reveal);
            reveal = null;
            if (overlay != null) overlay.SetActive(false);
        }
    }
}
