using AnutoTD.Core;
using AnutoTD.Data;
using AnutoTD.Enemies;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AnutoTD.UI
{
    public class GameplayHUD : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI healthText;
        [SerializeField] private TextMeshProUGUI creditsText;
        [SerializeField] private TextMeshProUGUI waveText;
        [SerializeField] private RectTransform[] healthSegments = new RectTransform[10];
        [SerializeField] private TextMeshProUGUI objectiveTitle, objectiveText, progressHint, waveStatus, eventText, launchText, countText, speedText;
        [SerializeField] private Image objectiveIcon;
        [SerializeField] private RectTransform eventCard, countGroup, progress;
        [SerializeField] private Button launchButton;
        private int challengeRevision = -1, eventRevision = -1;
        private int waveEnemies, remaining;
        private float noticeUntil;
        private bool wasSpawning, wasReady, refreshWave = true;
        private bool fast;

        private void OnEnable()
        {
            BaseHealth.OnHealthChanged += UpdateHealthDisplay;
            EconomyManager.OnCreditsChanged += UpdateCreditsDisplay;
            WaveSpawner.OnWaveChanged += WaveChanged;
            EnemyController.OnAnyEnemyRemoved += EnemyRemoved;
        }

        private void OnDisable()
        {
            BaseHealth.OnHealthChanged -= UpdateHealthDisplay;
            EconomyManager.OnCreditsChanged -= UpdateCreditsDisplay;
            WaveSpawner.OnWaveChanged -= WaveChanged;
            EnemyController.OnAnyEnemyRemoved -= EnemyRemoved;
            if (fast && Time.timeScale > 0f) Time.timeScale = 1f;
            fast = false;
            if (speedText != null) speedText.text = "1×";
        }

        private void Start()
        {
            SiegeUI.BindFonts(this);
            var hud = (RectTransform)transform;
            SiegeUI.FitBattleCamera(hud);
            var settings = SettingsUI.Create(transform.parent);
            settings.SetEntryButtonVisible(false);
            WaveUpgradeUI.Create(transform.parent);
            var stage = StageManager.Instance != null ? StageManager.Instance.CurrentStage : null;
            var bar = transform.Find("Status");
            bar.Find("Zone").GetComponent<TextMeshProUGUI>().text = stage != null ? SiegeUI.Region(stage.mapIndex) : "THỬ NGHIỆM";
            bar.Find("Stage").GetComponent<TextMeshProUGUI>().text = stage != null ? $"Màn {stage.stageIndex:00}" : "Phòng thủ";
            objectiveText.text = StageBriefingUI.Challenge(stage);
            bar.Find("Speed").GetComponent<Button>().onClick.AddListener(ToggleSpeed);
            bar.Find("Pause").GetComponent<Button>().onClick.AddListener(settings.Open);
            launchButton.onClick.AddListener(Launch);
            var cards = GetComponentsInChildren<TowerCardUI>(true);
            System.Array.Sort(cards, (a, b) => System.Nullable.Compare(a.Data?.towerType, b.Data?.towerType));
            foreach (var card in cards) BindCard(card);
            SiegeBuildInput.Attach(hud, cards);
            gameObject.AddComponent<BossEncounterUI>();

            if (BaseHealth.Instance != null)
                UpdateHealthDisplay(BaseHealth.Instance.CurrentHealth, BaseHealth.Instance.MaxHealth);
            if (EconomyManager.Instance != null)
                UpdateCreditsDisplay(EconomyManager.Instance.CurrentCredits);
        }

        private void ToggleSpeed()
        {
            if (Time.timeScale <= 0f || SettingsUI.IsOpen ||
                (RunUpgradeManager.Instance != null && RunUpgradeManager.Instance.IsChoosing)) return;
            fast = !fast;
            Time.timeScale = fast ? 2f : 1f;
            speedText.text = fast ? "2×" : "1×";
            speedText.color = fast ? SiegeUI.Gold : SiegeUI.White;
        }

        private static void BindCard(TowerCardUI card)
        {
            var data = card.Data;
            if (data == null) return;
            var slot = card.transform;
            bool allowed = StageManager.Instance == null || StageManager.Instance.IsTowerAllowed(data.towerType);
            var portrait = slot.Find("Tower").GetComponent<Image>();
            portrait.sprite = data.gunSprite;
            SiegeUI.StyleUnit(portrait);
            slot.Find("Price").GetComponent<TextMeshProUGUI>().text = data.cost.ToString();
            slot.Find("Name").GetComponent<TextMeshProUGUI>().text = data.towerType == TowerType.GlueGun ? "Glue" : data.towerName;
            slot.Find("Price").gameObject.SetActive(allowed);
            slot.Find("coin").gameObject.SetActive(allowed);
            slot.Find("lock").gameObject.SetActive(!allowed);
            if (allowed) return;
            card.GetComponent<Image>().color = SiegeUI.Hex("adafb0");
            var shader = Resources.Load<Shader>("Siege/LockedPortrait");
            if (shader == null) return;
            if (lockedPortrait == null) lockedPortrait = new Material(shader);
            portrait.material = lockedPortrait;
        }

        private static Material lockedPortrait;

        private static void Launch()
        {
            // Space is already bound by TestWaveButton. Ignore a simultaneous UI Submit.
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) return;
            SiegeBuildInput.CancelPick();
            if (GameManager.Instance != null) GameManager.Instance.StartNextWave();
        }

        private void UpdateHealthDisplay(int current, int maximum)
        {
            if (healthText == null) return;
            healthText.text = $"{current} <size=80%><color=#c1d4d5>/ {maximum}</color></size>";
            float units = maximum > 0 ? current * healthSegments.Length / (float)maximum : 0;
            for (int i = 0; i < healthSegments.Length; i++)
                if (healthSegments[i] != null)
                    healthSegments[i].anchorMax = new Vector2(Mathf.Clamp01(units - i), 1);
        }

        private void UpdateCreditsDisplay(int credits)
        {
            if (creditsText != null) creditsText.text = credits.ToString("N0");
        }

        private void WaveChanged(int wave, int total)
        {
            if (wave > 0) SiegeBuildInput.CancelPick();
            refreshWave = true;
            if (wave == 0 || remaining <= 0) waveEnemies = remaining = 0;
            StageConfigSO stage = StageManager.Instance != null ? StageManager.Instance.CurrentStage : null;
            if (wave <= 0 || stage == null || wave > stage.waves.Count) return;
            // Subsequent waves can be called while enemies from older waves are alive.
            int incoming = stage.waves[wave - 1].enemies.Count;
            waveEnemies += incoming;
            remaining += incoming;
            RefreshCount();
        }

        private void EnemyRemoved()
        {
            remaining = Mathf.Max(0, remaining - 1);
            RefreshCount();
        }

        private void RefreshCount()
        {
            if (countText == null) return;
            countText.text = waveEnemies > 0 ? $"{remaining} / {waveEnemies}" : "…";
            progress.anchorMax = new Vector2(waveEnemies > 0 ? 1f - remaining / (float)waveEnemies : 0, 1);
        }

        private void LateUpdate()
        {
            UpdateObjective();
            WaveSpawner waves = WaveSpawner.Instance;
            if (waves == null) return;
            GameState state = GameManager.Instance != null ? GameManager.Instance.CurrentState : GameState.Preparing;
            bool ended = state == GameState.Won || state == GameState.Lost;
            if (ended)
            {
                launchButton.gameObject.SetActive(false);
                eventCard.gameObject.SetActive(false);
                return;
            }
            if (refreshWave || eventRevision != waves.EventRevision ||
                wasReady != waves.CanRelocateTowers || wasSpawning != waves.IsSpawning)
                RefreshWave(waves);

            bool hover = Mouse.current != null &&
                (RectTransformUtility.RectangleContainsScreenPoint(waveStatus.rectTransform, Mouse.current.position.ReadValue()) ||
                 RectTransformUtility.RectangleContainsScreenPoint(waveText.rectTransform, Mouse.current.position.ReadValue()));
            bool notice = !TowerInfoPanel.IsInspecting && !SiegeBuildInput.IsPicking &&
                !SupportAbilityController.IsAiming && !string.IsNullOrEmpty(eventText.text) &&
                (Time.time < noticeUntil || hover);
            if (notice != eventCard.gameObject.activeSelf) eventCard.gameObject.SetActive(notice);
        }

        private void UpdateObjective()
        {
            StageChallengeManager challenge = StageChallengeManager.Instance;
            if (challenge == null || !challenge.HasChallenge) return;
            bool hover = !SettingsUI.IsOpen && Mouse.current != null &&
                (RectTransformUtility.RectangleContainsScreenPoint(objectiveTitle.rectTransform, Mouse.current.position.ReadValue()) ||
                 RectTransformUtility.RectangleContainsScreenPoint(objectiveText.rectTransform, Mouse.current.position.ReadValue()));
            if (progressHint.gameObject.activeSelf != hover)
            {
                progressHint.gameObject.SetActive(hover);
                objectiveTitle.enabled = !hover;
            }
            if (challenge.Revision == challengeRevision) return;
            challengeRevision = challenge.Revision;
            bool ok = challenge.IsSatisfied;
            objectiveIcon.color = objectiveTitle.color = progressHint.color = ok ? SiegeUI.Gold : SiegeUI.Red;
            progressHint.text = challenge.Progress.Replace("skill", "kỹ năng");
            objectiveTitle.text = ok ? "ĐIỀU KIỆN THẮNG" : "ĐÃ VI PHẠM";
            objectiveText.text = StageBriefingUI.Challenge(challenge.Stage);
        }

        private void RefreshWave(WaveSpawner waves)
        {
            refreshWave = false;
            wasReady = waves.CanRelocateTowers;
            wasSpawning = waves.IsSpawning;
            int current = waves.CurrentWaveIndex;
            int total = waves.TotalWaves;
            bool canLaunch = !wasSpawning && current < total;
            bool showCount = !canLaunch || remaining > 0;
            launchButton.gameObject.SetActive(canLaunch);
            countGroup.gameObject.SetActive(showCount);
            // As soon as spawning stops, keep a smaller button alongside the count.
            RectTransform launch = (RectTransform)launchButton.transform;
            launch.sizeDelta = new Vector2(264, showCount ? 53 : 101);
            launch.anchoredPosition = new Vector2(643, showCount ? 29 : 0);
            countGroup.anchoredPosition = new Vector2(644, canLaunch ? -28 : 0);
            launchText.text = $"Gọi đợt {current + 1}";
            RefreshCount();

            int shown = wasReady ? current + 1 : current;
            waveText.text = $"Đợt {shown:00} <size=80%><color=#c1d4d5>/ {total:00}</color></size>";
            string status = waves.EventStatus;
            bool active = !string.IsNullOrEmpty(status);
            int stage = StageManager.Instance != null ? StageManager.Instance.CurrentStageIndex : 1;
            WaveEventType next = current < total ? WaveSpawner.EventForWave(stage, current + 1) : WaveEventType.None;
            if (!active)
            {
                status = next == WaveEventType.Fog ? "Sương mù • Tầm bắn của tháp giảm 20%" :
                    next == WaveEventType.Haste ? "Cuồng tốc • Quái di chuyển nhanh hơn 25%" :
                    next == WaveEventType.BlockedPlateaus ? "Nhiễu bệ • Khóa 25% bệ có tháp" : "";
            }
            string eventName = status.Contains("\n") ? "Nhiều biến cố" :
                status.Contains("SƯƠNG MÙ") || status.Contains("Sương mù") ? "Sương mù" :
                status.Contains("CUỒNG TỐC") || status.Contains("Cuồng tốc") ? "Cuồng tốc" :
                status.Length > 0 ? "Nhiễu bệ" : "";
            waveStatus.text = eventName.Length == 0 ? (wasReady ? "Chuẩn bị" : "Đang tấn công") :
                active || wasReady ? eventName : "Sắp tới · " + eventName;
            if (eventRevision == waves.EventRevision) return;
            eventRevision = waves.EventRevision;
            string heading = active ? "BIẾN CỐ ĐẾN KHI HẾT ĐỢT" : "BIẾN CỐ ĐỢT TIẾP THEO";
            status = status.Replace("WAVE ", "ĐỢT ").Replace("trong wave", "trong đợt");
            eventText.text = status.Length == 0 ? "" : $"<color=#ffcf90>{heading}</color>\n{status}";
            float height = 43 + 25 * status.Split('\n').Length;
            eventCard.sizeDelta = new Vector2(486, height);
            eventCard.anchoredPosition = new Vector2(-537, 351 - height / 2);
            eventText.rectTransform.sizeDelta = new Vector2(464, height - 8);
            noticeUntil = Time.time + 2.5f;
        }
    }
}
