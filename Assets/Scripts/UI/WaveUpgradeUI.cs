using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using AnutoTD.Core;
using static AnutoTD.UI.SiegeUI;

namespace AnutoTD.UI
{
    public sealed class WaveUpgradeUI : MonoBehaviour
    {
        [SerializeField] private Sprite cardFrame;
        [SerializeField] private Sprite[] icons;
        private GameObject overlay;
        private CanvasGroup group;
        private TextMeshProUGUI subtitle;
        private Button confirmButton;
        private RectTransform window, content;
        private readonly Button[] cards = new Button[3];
        private readonly Image[] cardIcons = new Image[3];
        private readonly TextMeshProUGUI[] titles = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] descriptions = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] footers = new TextMeshProUGUI[3];
        private readonly Outline[] selectionBorders = new Outline[3];
        private RunUpgradeManager manager;
        private int selected = -1;
        private Coroutine reveal;
        private readonly Image[] arrows = new Image[3];
        private readonly TextMeshProUGUI[] stacks = new TextMeshProUGUI[3];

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
            Image shade = Fill("UpgradeOverlay", transform, ModalShade, true);
            overlay = shade.gameObject;
            group = overlay.AddComponent<CanvasGroup>();
            RectTransform layout = Fit("UpgradeLayout", shade.transform);
            window = Window("Choices", layout, 0, 0, 1080, 552).rectTransform;
            content = Rect("Content", window, 0, 0, 1080, 552);
            Box("Accent", content, -453, 274, 85, 6, Gold);
            Icon("check", content, -158, 216, 22, Gold);
            subtitle = Label("Cleared", content, "", 16, 216, 320, 30, 17, Gold);
            subtitle.characterSpacing = 5;
            var heading = Label("Heading", content, "Chọn một nâng cấp", 0, 168, 1000, 62, 44, White);
            heading.characterSpacing = -2;

            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                Image background = Frame("UpgradeCard_" + (i + 1), content, 0, -60, 318, 347,
                    Hex("1A3B47"), Hex("476871"), true);
                if (background.sprite == null && cardFrame != null) background.sprite = cardFrame;
                RectTransform card = background.rectTransform;
                Button button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = background;
                button.onClick.AddListener(() => Select(index));
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                ColorBlock colors = button.colors;
                colors.colorMultiplier = 1.35f;
                colors.normalColor = new Color(0.74f, 0.74f, 0.74f);
                colors.highlightedColor = Color.white;
                colors.pressedColor = new Color(0.59f, 0.59f, 0.59f);
                button.colors = colors;
                cards[i] = button;
                selectionBorders[i] = card.gameObject.AddComponent<Outline>();
                selectionBorders[i].effectColor = Gold;
                selectionBorders[i].effectDistance = new Vector2(2f, -2f);
                selectionBorders[i].enabled = false;
                cardIcons[i] = Pic("Icon", card, null, 0, 82, 122, 122);
                titles[i] = Label("Title", card, "", 0, -21, 278, 39, 26, White);
                descriptions[i] = Label("Description", card, "", 0, -80, 278, 60, 21, Hex("BED4D9"), bold: false);
                footers[i] = Label("Selection", card, "Chọn", -16, -137, 104, 34, 20, Gold);
                arrows[i] = Icon("arrow", card, 33, -137, 21, Gold);
                stacks[i] = Label("Stacks", card, "", 109, 142, 76, 31, 18, Mint);
            }

            // Keep the original confirmation step without an inactive button below the choices.
            confirmButton = Btn("Confirm", window, "Xác nhận", 0, -252, 312, 65, Confirm, true, 25);
            overlay.SetActive(false);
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
            confirmButton.gameObject.SetActive(false);
            window.sizeDelta = new Vector2(1080, 552);
            content.anchoredPosition = Vector2.zero;
            transform.SetAsLastSibling();
            Backdrop(overlay);
            overlay.SetActive(true);
            // WaveSpawner signals a clear count, not a bonus payment. Display actual credits.
            string balance = EconomyManager.Instance != null
                ? $"  ·  {EconomyManager.Instance.CurrentCredits:N0} TÍN DỤNG" : "";
            subtitle.text = $"ĐÃ QUA ĐỢT {manager.RewardWave:00}{balance}";
            int count = manager.Choices.Count;
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].gameObject.SetActive(i < count);
                if (i >= count) continue;
                // Some stages have fewer than three eligible upgrades.
                ((RectTransform)cards[i].transform).anchoredPosition =
                    new Vector2((i - (count - 1) * 0.5f) * 338f, -60f);
                RunUpgradeKind kind = manager.Choices[i];
                int id = (int)kind;
                string title = RunUpgradeManager.Titles[id];
                titles[i].text = title.Substring(0, 1) + title.Substring(1).ToLowerInvariant();
                descriptions[i].text = kind switch
                {
                    RunUpgradeKind.Credits => "Nhận ngay 200 tín dụng.",
                    RunUpgradeKind.Repair => "Hồi 20% máu nhà chính.",
                    RunUpgradeKind.SkillCooldown => "Giảm 10% thời gian hồi kỹ năng.",
                    _ => RunUpgradeManager.Descriptions[id]
                };
                cardIcons[i].sprite = icons != null && id < icons.Length && icons[id] != null
                    ? icons[id] : Art("bolt");
                int earned = manager.StackCount(kind);
                stacks[i].text = earned > 0 ? $"×{earned}" : "";
                footers[i].text = "Chọn";
                footers[i].color = Gold;
                arrows[i].sprite = Art("arrow");
                arrows[i].color = Gold;
                arrows[i].rectTransform.anchoredPosition = new Vector2(33, -137);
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
            window.sizeDelta = new Vector2(1080, 626);
            content.anchoredPosition = new Vector2(0, 37);
            confirmButton.gameObject.SetActive(true);
            for (int i = 0; i < manager.Choices.Count; i++)
            {
                bool chosen = i == index;
                selectionBorders[i].enabled = chosen;
                cards[i].transform.localScale = Vector3.one * (chosen ? 1.025f : 1f);
                footers[i].text = chosen ? "Đã chọn" : "Chọn";
                footers[i].color = chosen ? Mint : Gold;
                arrows[i].sprite = Art(chosen ? "check" : "arrow");
                arrows[i].color = footers[i].color;
                arrows[i].rectTransform.anchoredPosition = new Vector2(chosen ? 46 : 33, -137);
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
