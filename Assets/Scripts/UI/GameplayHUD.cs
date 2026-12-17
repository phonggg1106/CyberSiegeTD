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
        // Keep the serialized SampleScene references intact. The fitted HUD replaces
        // the old labels and the two-sprite health bar only while the scene is running.
        [SerializeField] private TextMeshProUGUI healthText;
        [SerializeField] private TextMeshProUGUI creditsText;
        [SerializeField] private TextMeshProUGUI waveText;
        [SerializeField] private Sprite healthFrameSprite;
        [SerializeField] private Sprite healthFillSprite;

        private readonly RectTransform[] healthSegments = new RectTransform[10];
        private TextMeshProUGUI objectiveTitle, objectiveText, progressHint, waveStatus, eventText, launchText, countText, speedText;
        private Image objectiveIcon;
        private RectTransform eventCard, countGroup, progress;
        private Button launchButton;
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
            Transform oldStrip = transform.Find("Top_HUD");
            if (oldStrip != null) oldStrip.gameObject.SetActive(false);
            if (healthText != null) healthText.gameObject.SetActive(false);
            if (creditsText != null) creditsText.gameObject.SetActive(false);
            if (waveText != null) waveText.gameObject.SetActive(false);

            RectTransform hud = SiegeUI.Fit("BattleHUD", transform);
            hud.SetAsFirstSibling();
            SiegeUI.FitBattleCamera(hud);
            SettingsUI settings = SettingsUI.Create(transform);
            settings.SetEntryButtonVisible(false);
            WaveUpgradeUI.Create(transform);

            BuildHeader(hud, settings);
            BuildDock(hud);
            hud.gameObject.AddComponent<SupportAbilityController>();
            hud.gameObject.AddComponent<BossEncounterUI>();

            if (BaseHealth.Instance != null)
                UpdateHealthDisplay(BaseHealth.Instance.CurrentHealth, BaseHealth.Instance.MaxHealth);
            if (EconomyManager.Instance != null)
                UpdateCreditsDisplay(EconomyManager.Instance.CurrentCredits);
        }

        private void BuildHeader(RectTransform hud, SettingsUI settings)
        {
            StageConfigSO stage = StageManager.Instance != null ? StageManager.Instance.CurrentStage : null;
            SiegeUI.Gradient("TopShade", hud, 0, 356, 1600, 18, SiegeUI.Hex("00000060"), Color.clear, true);
            RectTransform bar = SiegeUI.Box("Status", hud, 0, 407.5f, 1600, 85, SiegeUI.Hex("0c242d"), true).rectTransform;
            SiegeUI.Box("Rim", bar, 0, -41.5f, 1600, 2, SiegeUI.Hex("59737b"));
            SiegeUI.Box("Accent", bar, -768, 0, 5, 51, SiegeUI.Gold);
            SiegeUI.Label("Zone", bar, stage != null ? SiegeUI.Region(stage.mapIndex) : "THỬ NGHIỆM",
                -677, 16, 156, 22, 16, SiegeUI.Gold, TextAlignmentOptions.Left).characterSpacing = 5;
            SiegeUI.Label("Stage", bar, stage != null ? $"Màn {stage.stageIndex:00}" : "Phòng thủ",
                -677, -11, 156, 34, 26, SiegeUI.White, TextAlignmentOptions.Left);
            foreach (float x in new float[] { -571, -312, -108, 172 })
                SiegeUI.Box("Divider", bar, x, 0, 1, 52, SiegeUI.Hex("41606a"));

            SiegeUI.Icon("shield", bar, -518, 1, 41, SiegeUI.Mint);
            healthText = SiegeUI.Label("Health", bar, "", -408, 8, 148, 34, 25,
                SiegeUI.White, TextAlignmentOptions.Left);
            for (int i = 0; i < healthSegments.Length; i++)
            {
                Image track = SiegeUI.Box("Segment", bar, -476 + 12.5f * i, -17, 10.5f, 11, SiegeUI.Hex("344b54"));
                healthSegments[i] = SiegeUI.Fill("HP", track.transform, SiegeUI.Hex("6be3bb")).rectTransform;
            }
            SiegeUI.Icon("coin", bar, -261, 1, 35, SiegeUI.Gold);
            creditsText = SiegeUI.Label("Credits", bar, "", -181, 1, 106, 45, 31,
                SiegeUI.Gold, TextAlignmentOptions.Left);
            SiegeUI.Icon("wave", bar, -59, 1, 34, SiegeUI.Hex("82c7da"));
            waveText = SiegeUI.Label("Wave", bar, "", 71, 11, 198, 35, 25, SiegeUI.White, TextAlignmentOptions.Left);
            waveStatus = SiegeUI.Label("WaveStatus", bar, "", 71, -16, 198, 24, 17,
                SiegeUI.Hex("a9dbe6"), TextAlignmentOptions.Left, weight: 600);

            objectiveIcon = SiegeUI.Icon("goal", bar, 213, 1, 29, SiegeUI.Gold);
            objectiveTitle = SiegeUI.Label("ObjectiveStatus", bar, "ĐIỀU KIỆN THẮNG", 422, 16, 360, 24, 15,
                SiegeUI.Gold, TextAlignmentOptions.Left);
            objectiveTitle.characterSpacing = 4;
            objectiveText = SiegeUI.Label("Objective", bar, StageBriefingUI.Challenge(stage), 422, -12, 360, 33, 20,
                SiegeUI.White, TextAlignmentOptions.Left, weight: 600);
            progressHint = SiegeUI.Label("ChallengeProgress", bar, "", 422, 16, 360, 24, 16,
                SiegeUI.Gold, TextAlignmentOptions.Left);
            progressHint.gameObject.SetActive(false);
            Button speed = SiegeUI.Btn("Speed", bar, "", 667.5f, 1, 69, 55, ToggleSpeed, size: 25);
            speed.navigation = new Navigation { mode = Navigation.Mode.None };
            speedText = speed.GetComponentInChildren<TextMeshProUGUI>();
            speedText.text = "1×";
            Button pause = SiegeUI.Btn("Pause", bar, "", 743.5f, 1, 55, 55, settings.Open);
            pause.navigation = new Navigation { mode = Navigation.Mode.None };
            SiegeUI.Icon("pause", pause.transform, 0, 0, 27, SiegeUI.White);

            // Keep the detailed, potentially multiline event list available on hover.
            // Newly started events also show automatically, including on touch devices.
            eventCard = SiegeUI.Card("WaveEvents", hud, -537, 320, 486, 70, SiegeUI.Hex("0c242df5")).rectTransform;
            eventText = SiegeUI.Label("Details", eventCard, "", 0, 0, 464, 58, 17, SiegeUI.White);
            eventCard.gameObject.SetActive(false);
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

        private void BuildDock(RectTransform hud)
        {
            SiegeUI.Gradient("DockShade", hud, 0, -305, 1600, 18, Color.clear, SiegeUI.Hex("00000060"), true);
            RectTransform dock = SiegeUI.Box("Dock", hud, 0, -382, 1600, 136, SiegeUI.Hex("0c242d"), true).rectTransform;
            SiegeUI.Box("Rim", dock, 0, 67, 1600, 2, SiegeUI.Hex("628088"));
            SiegeUI.Box("Divider", dock, 65.5f, 0, 1, 104, SiegeUI.Hex("446069"));
            SiegeUI.Box("Divider", dock, 482.5f, 0, 1, 104, SiegeUI.Hex("446069"));
            RectTransform tray = transform.Find("Tower_Tray") as RectTransform;
            if (tray != null)
            {
                // Preserve each TowerCardUI, its drag handlers, ScriptableObject and prefab.
                foreach (LayoutGroup layout in tray.GetComponents<LayoutGroup>()) layout.enabled = false;
                tray.SetParent(dock, false);
                tray.anchorMin = tray.anchorMax = tray.pivot = new Vector2(0.5f, 0.5f);
                tray.localScale = Vector3.one;
                tray.anchoredPosition = new Vector2(-369, 0);
                tray.sizeDelta = new Vector2(812, 104);
                TowerCardUI[] cards = tray.GetComponentsInChildren<TowerCardUI>(true);
                System.Array.Sort(cards, (a, b) => System.Nullable.Compare(a.Data?.towerType, b.Data?.towerType));
                for (int i = 0; i < cards.Length; i++) StyleTower(cards[i], i);
                SiegeBuildInput.Attach(hud, cards);
            }
            launchButton = SiegeUI.Btn("Launch", dock, "", 643, 0, 264, 101, Launch, true);
            launchButton.navigation = new Navigation { mode = Navigation.Mode.None };
            SiegeUI.Icon("play", launchButton.transform, -95, 0, 30, SiegeUI.Ink);
            launchText = SiegeUI.Label("Call", launchButton.transform, "", -22, 0, 121, 38, 24, SiegeUI.Ink);
            SiegeUI.Frame("KeyCap", launchButton.transform, 80, -1, 63, 27, SiegeUI.Hex("ffce60"), SiegeUI.Hex("926f2b"));
            SiegeUI.Label("Shortcut", launchButton.transform, "Space", 80, -1, 60, 24, 15, SiegeUI.Hex("493c1f"), weight: 700);
            countGroup = SiegeUI.Rect("Remaining", dock, 644, 0, 242, 56);
            SiegeUI.Icon("enemy", countGroup, -103, 11, 27, SiegeUI.Red);
            SiegeUI.Label("Caption", countGroup, "Còn lại", -41, 9, 81, 28, 19,
                SiegeUI.Hex("ffcfac"), TextAlignmentOptions.Left, weight: 700);
            countText = SiegeUI.Label("Count", countGroup, "", 60, 9, 111, 30, 22,
                SiegeUI.Hex("fff2da"), TextAlignmentOptions.Right);
            Image track = SiegeUI.Box("Track", countGroup, 0, -20, 232, 10, SiegeUI.Hex("344b54"));
            progress = SiegeUI.Fill("Cleared", track.transform, SiegeUI.Hex("ffb944")).rectTransform;
            countGroup.gameObject.SetActive(false);
        }

        private static void StyleTower(TowerCardUI card, int index)
        {
            RectTransform slot = (RectTransform)card.transform;
            slot.localScale = Vector3.one;
            slot.anchorMin = slot.anchorMax = slot.pivot = new Vector2(0.5f, 0.5f);
            slot.anchoredPosition = new Vector2(-309 + index * 206, 0);
            slot.sizeDelta = new Vector2(194, 104);
            TowerDataSO data = card.Data;
            if (data == null) return;
            bool allowed = StageManager.Instance == null || StageManager.Instance.IsTowerAllowed(data.towerType);
            Image frame = card.GetComponent<Image>();
            frame.sprite = SiegeUI.Art("TowerSlot");
            frame.type = Image.Type.Sliced;
            frame.preserveAspect = false;
            frame.color = allowed ? Color.white : SiegeUI.Hex("adafb0");
            frame.raycastTarget = true;
            Shadow underside = slot.gameObject.AddComponent<Shadow>();
            underside.effectColor = SiegeUI.Hex("071a20");
            underside.effectDistance = new Vector2(0, -4);
            Sprite icon = SiegeUI.Art("Tower" + (int)data.towerType);
            Image portrait = SiegeUI.Pic("Tower", slot, icon != null ? icon : data.gunSprite, -40, 0, 83, 83);
            if (!allowed)
            {
                // The stage lock is distinct from a temporary shortage of credits.
                var shader = Resources.Load<Shader>("Siege/LockedPortrait");
                if (shader != null)
                {
                    if (lockedPortrait == null) lockedPortrait = new Material(shader);
                    portrait.material = lockedPortrait;
                }
            }
            AddShortcut(slot, (index + 1).ToString(), 194);
            string name = data.towerType == TowerType.GlueGun ? "Glue" : data.towerName;
            SiegeUI.Label("Name", slot, name, 47, 16, 80, 31, 22, SiegeUI.White, TextAlignmentOptions.Left);
            if (allowed)
            {
                SiegeUI.Icon("coin", slot, 18, -17, 21, SiegeUI.Gold);
                SiegeUI.Label("Price", slot, data.cost.ToString(), 61, -17, 55, 30, 21,
                    SiegeUI.Gold, TextAlignmentOptions.Left);
            }
            else SiegeUI.Icon("lock", slot, 18, -17, 21, SiegeUI.Muted);
        }

        private static Material lockedPortrait;

        internal static void AddShortcut(Transform slot, string key, float width)
        {
            float left = -width / 2 + 17;
            SiegeUI.Frame("KeyCap", slot, left, 35, 24, 24, SiegeUI.Hex("0b222c"), SiegeUI.Hex("49646d"));
            SiegeUI.Label("Key", slot, key, left, 35, 21, 21, 15, SiegeUI.Hex("c0d5d5"), weight: 700);
        }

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
