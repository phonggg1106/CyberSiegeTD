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
            frameRect.SetParent(hud, false);
            frameRect.anchorMin = frameRect.anchorMax = new Vector2(0f, 1f);
            frameRect.pivot = new Vector2(0f, 1f);
            frameRect.anchoredPosition = new Vector2(72f, -14f);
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
                creditsText.text = $" Credits: {credits}$";
            }
        }

        private void UpdateWaveDisplay(int currentWave, int totalWaves)
        {
            if (waveText != null)
            {
                waveText.text = $" Wave: {currentWave} / {totalWaves}";
            }
        }
    }
}
