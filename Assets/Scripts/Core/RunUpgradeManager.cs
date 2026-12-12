using System;
using System.Collections.Generic;
using UnityEngine;
using AnutoTD.Data;

namespace AnutoTD.Core
{
    public enum RunUpgradeKind { GunDamage, LaserSpeed, GlueDuration, ExplosiveDamage, Credits, Repair, SkillCooldown }

    public sealed class RunUpgradeManager : MonoBehaviour
    {
        public static RunUpgradeManager Instance { get; private set; }
        public bool IsChoosing { get; private set; }
        public IReadOnlyList<RunUpgradeKind> Choices => choices;
        public int RewardWave { get; private set; }
        public event Action ChoicesOffered;
        public event Action ChoiceFinished;
        private readonly int[] stacks = new int[7];
        private readonly List<RunUpgradeKind> choices = new List<RunUpgradeKind>();
        private readonly Queue<int> pendingRewards = new Queue<int>();
        private float previousTimeScale = 1f;

        public static readonly string[] Titles =
        { "ĐẠN XUYÊN GIÁP", "TỤ NĂNG LƯỢNG", "CHẤT KẾT DÍNH", "THUỐC NỔ MẠNH", "TIẾP VIỆN", "SỬA CHỮA", "HỖ TRỢ NHANH" };
        public static readonly string[] Descriptions =
        {
            "Tăng 15% sát thương cho toàn bộ tháp súng.",
            "Tăng 15% tốc bắn cho toàn bộ tháp laser.",
            "Tăng 20% thời gian làm chậm của tháp glue.",
            "Tăng 15% sát thương của mortar, rocket và mìn.",
            "Nhận ngay 200 tiền để xây hoặc nâng cấp tháp.",
            "Hồi 20% máu tối đa cho nhà chính.",
            "Giảm 10% thời gian hồi của cả ba skill hỗ trợ."
        };

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        private void OnEnable()
        {
            WaveSpawner.OnWaveCleared += OnWaveCleared;
            GameManager.OnGameStateChanged += OnGameStateChanged;
        }

        private void OnDisable()
        {
            WaveSpawner.OnWaveCleared -= OnWaveCleared;
            GameManager.OnGameStateChanged -= OnGameStateChanged;
            CancelChoices();
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        public int StackCount(RunUpgradeKind kind) => stacks[(int)kind];
        public float GlueDurationMultiplier => 1f + 0.2f * StackCount(RunUpgradeKind.GlueDuration);
        public float SkillCooldownMultiplier => Mathf.Pow(0.9f, StackCount(RunUpgradeKind.SkillCooldown));

        public float DamageMultiplier(TowerType type)
        {
            if (type <= TowerType.MachineGun) return 1f + 0.15f * StackCount(RunUpgradeKind.GunDamage);
            if (type >= TowerType.Mortar) return 1f + 0.15f * StackCount(RunUpgradeKind.ExplosiveDamage);
            return 1f;
        }

        public float FireRateMultiplier(TowerType type)
        {
            return type >= TowerType.SimpleLaser && type <= TowerType.BouncingLaser
                ? 1f + 0.15f * StackCount(RunUpgradeKind.LaserSpeed) : 1f;
        }

        private void OnWaveCleared(int count)
        {
            if (WaveSpawner.Instance == null || count >= WaveSpawner.Instance.TotalWaves) return;
            pendingRewards.Enqueue(count);
        }

        private void Update()
        {
            if (IsChoosing || pendingRewards.Count == 0 || AnutoTD.UI.SettingsUI.IsOpen) return;
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing) return;
            RewardWave = pendingRewards.Dequeue();
            List<RunUpgradeKind> candidates = new List<RunUpgradeKind>();
            foreach (RunUpgradeKind kind in Enum.GetValues(typeof(RunUpgradeKind)))
                if (IsRelevant(kind)) candidates.Add(kind);
            choices.Clear();
            while (choices.Count < 3 && candidates.Count > 0)
            {
                int index = UnityEngine.Random.Range(0, candidates.Count);
                choices.Add(candidates[index]);
                candidates.RemoveAt(index);
            }
            if (choices.Count == 0) return;
            previousTimeScale = Time.timeScale;
            IsChoosing = true;
            Time.timeScale = 0f;
            ChoicesOffered?.Invoke();
        }

        private static bool AllowsFamily(TowerType first, TowerType last)
        {
            if (StageChallengeManager.Instance != null && !StageChallengeManager.Instance.CanBenefitFromFamily(first)) return false;
            if (StageManager.Instance == null || StageManager.Instance.CurrentStage == null) return true;
            foreach (TowerType type in StageManager.Instance.CurrentStage.allowedTowers)
                if (type >= first && type <= last) return true;
            return false;
        }

        private bool IsRelevant(RunUpgradeKind kind)
        {
            switch (kind)
            {
                case RunUpgradeKind.GunDamage: return AllowsFamily(TowerType.Canon, TowerType.MachineGun);
                case RunUpgradeKind.LaserSpeed: return AllowsFamily(TowerType.SimpleLaser, TowerType.BouncingLaser);
                case RunUpgradeKind.GlueDuration: return AllowsFamily(TowerType.GlueGun, TowerType.GlueTower);
                case RunUpgradeKind.ExplosiveDamage: return AllowsFamily(TowerType.Mortar, TowerType.MineLayer);
                case RunUpgradeKind.Repair: return BaseHealth.Instance != null && BaseHealth.Instance.CurrentHealth < BaseHealth.Instance.MaxHealth;
                case RunUpgradeKind.SkillCooldown: return StageManager.Instance == null ||
                    StageManager.Instance.CurrentStage == null ||
                    StageManager.Instance.CurrentStage.challengeType != StageChallengeType.NoSupportSkills;
                default: return true;
            }
        }

        public bool ConfirmChoice(int index)
        {
            if (!IsChoosing || index < 0 || index >= choices.Count) return false;
            RunUpgradeKind kind = choices[index];
            stacks[(int)kind]++;
            if (kind == RunUpgradeKind.Credits && EconomyManager.Instance != null) EconomyManager.Instance.AddCredits(200);
            if (kind == RunUpgradeKind.Repair && BaseHealth.Instance != null)
                BaseHealth.Instance.Repair(Mathf.CeilToInt(BaseHealth.Instance.MaxHealth * 0.2f));
            IsChoosing = false;
            choices.Clear();
            Time.timeScale = previousTimeScale;
            GameAudio.PlayEffect(5, 0.5f, 1.2f);
            ChoiceFinished?.Invoke();
            return true;
        }

        private void OnGameStateChanged(GameState state)
        {
            if (state == GameState.Won || state == GameState.Lost) CancelChoices();
        }

        private void CancelChoices()
        {
            pendingRewards.Clear();
            if (!IsChoosing) return;
            IsChoosing = false;
            choices.Clear();
            // A result popup controls time after a terminal game state.
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
                Time.timeScale = previousTimeScale;
            ChoiceFinished?.Invoke();
        }
    }
}
