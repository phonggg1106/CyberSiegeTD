using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using AnutoTD.Core;

namespace AnutoTD.UI
{
    public partial class StageResultUI : MonoBehaviour
    {
        [Header("Popup")]
        [SerializeField] private GameObject resultOverlay;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI resultMessageText;

        [Header("Stars")]
        [SerializeField] private Image[] starImages;
        [SerializeField] private Sprite filledStarSprite;
        [SerializeField] private Sprite emptyStarSprite;

        [Header("Star Fill Animation")]
        [SerializeField] private float firstStarDelay = 0.3f;
        [SerializeField] private float delayBetweenStars = 0.25f;
        [SerializeField] private float starPopDuration = 0.3f;
        [SerializeField] private float starPopScale = 1.35f;

        [Header("Ngưỡng tính sao")]
        [SerializeField, Range(0f, 1f)]
        private float threeStarThreshold = 0.8f;

        [SerializeField, Range(0f, 1f)]
        private float twoStarThreshold = 0.5f;

        [Header("Buttons")]
        [SerializeField] private Button retryButton;
        [SerializeField] private Button nextButton;

        private Vector3[] starOriginalScales;
        private Coroutine starAnimationCoroutine;
        private Button levelSelectButton;

        private void Awake()
        {
            // Đảm bảo game chạy bình thường khi Scene được mở.
            Time.timeScale = 1f;

            BuildResultLayout();

            // Lưu kích thước ban đầu của từng ngôi sao.
            starOriginalScales = new Vector3[starImages.Length];

            for (int i = 0; i < starImages.Length; i++)
            {
                if (starImages[i] != null)
                {
                    starOriginalScales[i] =
                        starImages[i].transform.localScale;
                }
            }

            // Ẩn popup khi bắt đầu trận.
            resultOverlay.SetActive(false);

            retryButton.onClick.AddListener(RestartStage);
            nextButton.onClick.AddListener(GoToNextStage);

            levelSelectButton.onClick.AddListener(ReturnToLevelSelect);
        }

        private void OnEnable()
        {
            GameManager.OnGameStateChanged +=
                HandleGameStateChanged;
        }

        private void OnDisable()
        {
            GameManager.OnGameStateChanged -=
                HandleGameStateChanged;
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;

            if (retryButton != null)
            {
                retryButton.onClick.RemoveListener(RestartStage);
            }

            if (nextButton != null)
            {
                nextButton.onClick.RemoveListener(GoToNextStage);
            }

            if (levelSelectButton != null)
            {
                levelSelectButton.onClick.RemoveListener(ReturnToLevelSelect);
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            switch (state)
            {
                case GameState.Won:
                    ShowWin();
                    break;

                case GameState.Lost:
                    ShowLose();
                    break;
            }
        }

        private void ShowWin()
        {
            int currentHealth = 0;
            int maxHealth = 1;

            if (BaseHealth.Instance != null)
            {
                currentHealth =
                    BaseHealth.Instance.CurrentHealth;

                maxHealth =
                    BaseHealth.Instance.MaxHealth;
            }

            int earnedStars =
                CalculateStars(currentHealth, maxHealth);

            if (StageManager.Instance != null)
            {
                SaveSystem.RecordWin(StageManager.Instance.CurrentStageIndex, earnedStars);
            }

            titleText.text = "CHIẾN THẮNG";

            resultMessageText.text =
                $"Máu nhà còn lại: {currentHealth}/{maxHealth}";
            if (StageChallengeManager.Instance != null && StageChallengeManager.Instance.HasChallenge)
                resultMessageText.text += "\n<size=20><color=#8DE6C0>ĐÃ ĐẠT THỬ THÁCH BẮT BUỘC</color></size>";

            // Ban đầu cho cả ba sao ở trạng thái chưa fill.
            SetStars(0);
            ResetStarScales();

            nextButton.gameObject.SetActive(StageManager.Instance != null && StageManager.Instance.HasNextStage);

            OpenPopup();

            if (starAnimationCoroutine != null)
            {
                StopCoroutine(starAnimationCoroutine);
            }

            starAnimationCoroutine = StartCoroutine(
                PlayStarFillAnimation(earnedStars)
            );
        }

        private void ShowLose()
        {
            if (starAnimationCoroutine != null)
            {
                StopCoroutine(starAnimationCoroutine);
                starAnimationCoroutine = null;
            }

            titleText.text = GameManager.Instance != null && GameManager.Instance.FailedStageChallenge
                ? "THỬ THÁCH THẤT BẠI" : "THẤT BẠI";

            resultMessageText.text = GameManager.Instance != null
                ? GameManager.Instance.FailureReason : "Nhà chính đã bị phá hủy";

            // Thua nên cả ba sao đều chưa fill.
            SetStars(0);
            ResetStarScales();

            nextButton.gameObject.SetActive(false);

            OpenPopup();
        }

        private void OpenPopup()
        {
            resultOverlay.transform.SetAsLastSibling();
            resultOverlay.SetActive(true);
            LayoutResultButtons();


            // Dừng quái, tháp, đạn và WaveSpawner.
            Time.timeScale = 0f;
        }

        private int CalculateStars(
            int currentHealth,
            int maxHealth
        )
        {
            if (maxHealth <= 0)
            {
                return 1;
            }

            float healthPercent =
                (float)currentHealth / maxHealth;

            if (healthPercent >= threeStarThreshold)
            {
                return 3;
            }

            if (healthPercent >= twoStarThreshold)
            {
                return 2;
            }

            return 1;
        }

        private void SetStars(int earnedStars)
        {
            for (int i = 0; i < starImages.Length; i++)
            {
                if (starImages[i] == null)
                {
                    continue;
                }

                bool isFilled = i < earnedStars;

                starImages[i].sprite = isFilled
                    ? filledStarSprite
                    : emptyStarSprite;
            }
        }

        private void ResetStarScales()
        {
            for (int i = 0; i < starImages.Length; i++)
            {
                if (starImages[i] == null)
                {
                    continue;
                }

                starImages[i].transform.localScale =
                    starOriginalScales[i];
            }
        }

        private IEnumerator PlayStarFillAnimation(
            int earnedStars
        )
        {
            // Chờ một chút sau khi popup xuất hiện.
            yield return new WaitForSecondsRealtime(
                firstStarDelay
            );

            int starsToFill = Mathf.Min(
                earnedStars,
                starImages.Length
            );

            for (int i = 0; i < starsToFill; i++)
            {
                Image star = starImages[i];

                if (star == null)
                {
                    continue;
                }

                Vector3 originalScale =
                    starOriginalScales[i];

                // Đổi sprite sang trạng thái đã fill.
                star.sprite = filledStarSprite;

                // Bắt đầu với kích thước nhỏ.
                star.transform.localScale =
                    originalScale * 0.25f;

                float elapsed = 0f;

                while (elapsed < starPopDuration)
                {
                    // Dùng unscaledDeltaTime vì game đang pause.
                    elapsed += Time.unscaledDeltaTime;

                    float progress = Mathf.Clamp01(
                        elapsed / starPopDuration
                    );

                    float scaleMultiplier;

                    if (progress < 0.6f)
                    {
                        // Phóng từ 25% lên 135%.
                        float growProgress =
                            progress / 0.6f;

                        scaleMultiplier = Mathf.Lerp(
                            0.25f,
                            starPopScale,
                            growProgress
                        );
                    }
                    else
                    {
                        // Thu từ 135% về 100%.
                        float settleProgress =
                            (progress - 0.6f) / 0.4f;

                        scaleMultiplier = Mathf.Lerp(
                            starPopScale,
                            1f,
                            settleProgress
                        );
                    }

                    star.transform.localScale =
                        originalScale * scaleMultiplier;

                    yield return null;
                }

                // Đảm bảo sao trở về đúng kích thước.
                star.transform.localScale =
                    originalScale;

                yield return new WaitForSecondsRealtime(
                    delayBetweenStars
                );
            }

            starAnimationCoroutine = null;
        }

        private void RestartStage()
        {
            Time.timeScale = 1f;

            if (StageManager.Instance != null)
                StageManager.LaunchStage(StageManager.Instance.CurrentStageIndex);
            else
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void GoToNextStage()
        {
            if (StageManager.Instance != null) StageManager.Instance.LoadNextStage();
        }

        private void ReturnToLevelSelect()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("LevelSelect");
        }
    }
}
