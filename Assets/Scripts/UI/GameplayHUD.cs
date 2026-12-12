using UnityEngine;
using UnityEngine.UI;
using TMPro;
using AnutoTD.Core;

namespace AnutoTD.UI
{
    public class GameplayHUD : MonoBehaviour
    {
        [Header("Tham chiếu Text TextMeshPro")]
        [SerializeField] private TextMeshProUGUI healthText;
        [SerializeField] private TextMeshProUGUI creditsText;
        [SerializeField] private TextMeshProUGUI waveText;

        [Header("Thanh máu nhà chính")]
        [SerializeField] private Sprite healthFrameSprite;
        [SerializeField] private Sprite healthFillSprite;

        private Image healthFillImage;
        private RectTransform waveProgress;
        private RectTransform challengeCard;
        private TextMeshProUGUI challengeText;
        private int challengeRevision = -1;
        private RectTransform eventCard;
        private TextMeshProUGUI eventText;
        private Image fogTint;
        private int eventRevision = -1;
        private float eventNoticeUntil;

        private void OnEnable()
        {
            // Đăng ký nhận sự kiện từ các Manager
            BaseHealth.OnHealthChanged += UpdateHealthDisplay;
            EconomyManager.OnCreditsChanged += UpdateCreditsDisplay;
            WaveSpawner.OnWaveChanged += UpdateWaveDisplay;
        }

        private void OnDisable()
        {
            // Hủy đăng ký khi tắt scene để tránh rò rỉ bộ nhớ
            BaseHealth.OnHealthChanged -= UpdateHealthDisplay;
            EconomyManager.OnCreditsChanged -= UpdateCreditsDisplay;
            WaveSpawner.OnWaveChanged -= UpdateWaveDisplay;
        }

        private void Start()
        {
            BuildCounters();
            BuildChallengeHUD();
            BuildWaveEventHUD();
            SettingsUI.Create(transform);
            WaveUpgradeUI.Create(transform);
            if (GetComponent<BossEncounterUI>() == null)
                gameObject.AddComponent<BossEncounterUI>();
            if (GetComponent<SupportAbilityController>() == null)
                gameObject.AddComponent<SupportAbilityController>();
            BuildHealthBar();
            // Khởi tạo hiển thị ban đầu nếu các Manager đã sẵn sàng
            if (BaseHealth.Instance != null)
            {
                UpdateHealthDisplay(BaseHealth.Instance.CurrentHealth, BaseHealth.Instance.MaxHealth);
            }

            if (EconomyManager.Instance != null)
            {
                UpdateCreditsDisplay(EconomyManager.Instance.CurrentCredits);
            }

            if (WaveSpawner.Instance != null)
            {
                UpdateWaveDisplay(WaveSpawner.Instance.CurrentWaveIndex, WaveSpawner.Instance.TotalWaves);
            }
        }

        private void UpdateHealthDisplay(int currentHealth, int maxHealth)
        {
            if (healthFillImage != null)
                healthFillImage.fillAmount = maxHealth > 0
                    ? Mathf.Clamp01((float)currentHealth / maxHealth) : 0f;
            else if (healthText != null)
                healthText.text = $"HP: {currentHealth} / {maxHealth}";
        }

        private void BuildHealthBar()
        {
            if (healthFrameSprite == null || healthFillSprite == null) return;

            RectTransform hud = transform.Find("Top_HUD") as RectTransform;
            if (hud == null) return;

            GameObject frameObject = new GameObject("PlayerHealthBar",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform frameRect = frameObject.GetComponent<RectTransform>();
            frameRect.SetParent(transform, false);
            frameRect.anchorMin = frameRect.anchorMax = new Vector2(0f, 1f);
            frameRect.pivot = new Vector2(0f, 1f);
            frameRect.anchoredPosition = new Vector2(24f, -25f);
            frameRect.sizeDelta = new Vector2(300f, 42f);
            Image frameImage = frameObject.GetComponent<Image>();
            frameImage.sprite = healthFrameSprite;
            frameImage.raycastTarget = false;

            GameObject fillObject = new GameObject("HealthFill",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform fillRect = fillObject.GetComponent<RectTransform>();
            fillRect.SetParent(frameRect, false);
            fillRect.anchorMin = fillRect.anchorMax = new Vector2(0f, 0.5f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.anchoredPosition = new Vector2(24f, 0f);
            fillRect.sizeDelta = new Vector2(252f, 17f);
            healthFillImage = fillObject.GetComponent<Image>();
            healthFillImage.sprite = healthFillSprite;
            healthFillImage.type = Image.Type.Filled;
            healthFillImage.fillMethod = Image.FillMethod.Horizontal;
            healthFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            healthFillImage.raycastTarget = false;

            if (healthText != null) healthText.gameObject.SetActive(false);
        }

        private void UpdateCreditsDisplay(int credits)
        {
            if (creditsText != null)
            {
                creditsText.text = $"{credits:N0}<size=20> $</size>";
            }
        }

        private void UpdateWaveDisplay(int currentWave, int totalWaves)
        {
            if (waveText != null)
            {
                waveText.text = $"{currentWave:00}<size=20><color=#8CA6B8> / {totalWaves:00}</color></size>";
                if (waveProgress != null)
                    waveProgress.anchorMax = new Vector2(totalWaves > 0 ? Mathf.Clamp01((float)currentWave / totalWaves) : 0f, 1f);
            }
        }

        private void BuildCounters()
        {
            if (creditsText != null) creditsText.gameObject.SetActive(false);
            if (waveText != null) waveText.gameObject.SetActive(false);
            RectTransform oldHud = transform.Find("Top_HUD") as RectTransform;
            if (oldHud != null)
            {
                oldHud.anchorMin = new Vector2(0f, 1f);
                oldHud.anchorMax = Vector2.one;
                oldHud.pivot = new Vector2(0.5f, 1f);
                oldHud.anchoredPosition = Vector2.zero;
                oldHud.sizeDelta = new Vector2(0f, 88f);
                Image strip = oldHud.GetComponent<Image>();
                if (strip != null)
                {
                    strip.color = new Color(0.015f, 0.03f, 0.05f, 0.7f);
                    strip.raycastTarget = false;
                }
            }
            creditsText = Counter("CreditsHUD", "TÀI NGUYÊN", -142f, new Color(1f, 0.8f, 0.35f));
            waveText = Counter("WaveHUD", "ĐỢT TẤN CÔNG", 142f, new Color(0.55f, 0.92f, 1f));
            RectTransform track = MenuUIFactory.Rect("ProgressTrack", waveText.transform.parent,
                new Vector2(222f, 3f), new Vector2(0f, -26f));
            MenuUIFactory.Image(track, null, new Color(0.1f, 0.23f, 0.32f));
            waveProgress = MenuUIFactory.Stretch("Progress", track);
            MenuUIFactory.Image(waveProgress, null, new Color(0.3f, 0.85f, 1f));
        }

        private TextMeshProUGUI Counter(string name, string caption, float x, Color color)
        {
            RectTransform card = MenuUIFactory.Rect(name, transform, new Vector2(264f, 72f), new Vector2(x, -12f));
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 1f);
            card.pivot = new Vector2(0.5f, 1f);
            MenuUIFactory.StyleHudFrame(MenuUIFactory.Image(card, null, Color.white));
            TextMeshProUGUI label = MenuUIFactory.Text("Caption", card, caption,
                new Vector2(222f, 20f), new Vector2(0f, 18f), 14);
            label.font = MenuUIFactory.HudFont;
            label.characterSpacing = 2f;
            label.color = new Color(0.6f, 0.74f, 0.84f);
            TextMeshProUGUI value = MenuUIFactory.Text("Value", card, "",
                new Vector2(222f, 34f), new Vector2(0f, -7f), 30);
            value.font = MenuUIFactory.HudFont;
            value.fontStyle = FontStyles.Bold;
            value.enableAutoSizing = true;
            value.fontSizeMin = 20f;
            value.fontSizeMax = 30f;
            value.color = color;
            return value;
        }

        private void BuildChallengeHUD()
        {
            challengeCard = MenuUIFactory.Rect("MandatoryChallenge", transform,
                new Vector2(900f, 66f), new Vector2(0f, 12f));
            challengeCard.anchorMin = challengeCard.anchorMax = new Vector2(0.5f, 0f);
            challengeCard.pivot = new Vector2(0.5f, 0f);
            MenuUIFactory.StyleHudFrame(MenuUIFactory.Image(challengeCard, null, Color.white));
            challengeText = MenuUIFactory.Text("Condition", challengeCard, "",
                new Vector2(860f, 56f), Vector2.zero, 19);
            challengeText.font = MenuUIFactory.HudFont;
            challengeText.enableAutoSizing = true;
            challengeText.fontSizeMin = 16f;
            challengeText.fontSizeMax = 19f;
            challengeCard.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            UpdateWaveEventHUD();
            StageChallengeManager challenge = StageChallengeManager.Instance;
            if (challengeCard == null || challenge == null || !challenge.HasChallenge) return;
            challengeCard.gameObject.SetActive(true);
            if (challenge.Revision == challengeRevision) return;
            challengeRevision = challenge.Revision;
            string color = challenge.IsSatisfied ? "#FFE39A" : "#FF8585";
            string status = challenge.IsSatisfied ? "ĐIỀU KIỆN THẮNG" : "ĐÃ VI PHẠM ĐIỀU KIỆN THẮNG";
            challengeText.text = $"<size=14><color={color}>{status}</color></size>\n" +
                StageChallengeManager.Description(challenge.Stage) + $"  <color={color}>• {challenge.Progress}</color>";
        }

        private void BuildWaveEventHUD()
        {
            RectTransform fog = MenuUIFactory.Stretch("WaveFogTint", transform);
            fog.SetAsFirstSibling();
            fogTint = MenuUIFactory.Image(fog, null, new Color(0.55f, 0.7f, 0.8f, 0.09f));
            fog.gameObject.SetActive(false);
            eventCard = MenuUIFactory.Rect("WaveEventHUD", transform,
                new Vector2(900f, 64f), new Vector2(0f, 88f));
            eventCard.anchorMin = eventCard.anchorMax = new Vector2(0.5f, 0f);
            eventCard.pivot = new Vector2(0.5f, 0f);
            MenuUIFactory.StyleHudFrame(MenuUIFactory.Image(eventCard, null, Color.white));
            eventText = MenuUIFactory.Text("Event", eventCard, "", new Vector2(856f, 56f), Vector2.zero, 19);
            eventText.font = MenuUIFactory.HudFont;
            eventText.color = new Color(1f, 0.85f, 0.7f);
            eventCard.gameObject.SetActive(false);
        }

        private void UpdateWaveEventHUD()
        {
            WaveSpawner waves = WaveSpawner.Instance;
            if (waves == null || eventCard == null) return;
            bool ended = GameManager.Instance != null &&
                (GameManager.Instance.CurrentState == GameState.Won || GameManager.Instance.CurrentState == GameState.Lost);
            fogTint.gameObject.SetActive(!ended && waves.RangeMultiplier < 1f);
            if (ended) { eventCard.gameObject.SetActive(false); return; }
            if (eventRevision != waves.EventRevision)
            {
                eventRevision = waves.EventRevision;
                string status = waves.EventStatus;
                bool active = status.Length > 0;
                if (!active && waves.CurrentWaveIndex + 1 <= waves.TotalWaves)
                {
                    int stage = StageManager.Instance != null ? StageManager.Instance.CurrentStageIndex : 1;
                    WaveEventType next = WaveSpawner.EventForWave(stage, waves.CurrentWaveIndex + 1);
                    status = next == WaveEventType.Fog ? "Sương mù: tầm bắn tháp −20%" :
                        next == WaveEventType.Haste ? "Cuồng tốc: quái di chuyển +25%" :
                        next == WaveEventType.BlockedPlateaus ? "Nhiễu bệ: khóa 25% bệ đã có súng" : "";
                }
                eventCard.gameObject.SetActive(status.Length > 0);
                int lines = status.Split('\n').Length;
                eventCard.sizeDelta = new Vector2(900f, 40f + 24f * lines);
                eventText.rectTransform.sizeDelta = eventCard.sizeDelta - new Vector2(44f, 8f);
                string heading = active ? "BIẾN CỐ ĐANG DIỄN RA • HẾT HIỆU LỰC KHI DỌN XONG WAVE" : "BIẾN CỐ WAVE TIẾP THEO";
                eventText.text = $"<size=14><color=#FFAC70>{heading}</color></size>\n{status}";
                eventNoticeUntil = Time.time + 2.5f;
            }
            float pulse = Time.time < eventNoticeUntil ? 0.88f + 0.12f * Mathf.Sin(Time.time * 8f) : 1f;
            eventText.color = new Color(1f, 0.85f, 0.7f, pulse);
        }
    }
}
