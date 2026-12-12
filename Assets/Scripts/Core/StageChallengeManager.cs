using System.Collections.Generic;
using UnityEngine;
using AnutoTD.Data;
using AnutoTD.Towers;

namespace AnutoTD.Core
{
    public sealed class StageChallengeManager : MonoBehaviour
    {
        public static StageChallengeManager Instance { get; private set; }
        public StageConfigSO Stage { get; private set; }
        public int Revision { get; private set; }
        private int baseHits;
        private int skillUses;
        private int towersBuilt;
        private int towersSold;
        private readonly HashSet<int> towerFamilies = new HashSet<int>();
        public bool HasChallenge => Stage != null && Stage.challengeType != StageChallengeType.None;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        public void Configure(StageConfigSO stage)
        {
            Stage = stage;
            baseHits = skillUses = towersBuilt = towersSold = 0;
            towerFamilies.Clear();
            foreach (TowerController tower in FindObjectsByType<TowerController>(FindObjectsSortMode.None))
                if (tower.Data != null) RecordTowerBuilt(tower.Data.towerType);
            Revision++;
        }

        public void RecordTowerBuilt(TowerType type)
        {
            towersBuilt++;
            towerFamilies.Add((int)type / 3);
            Revision++;
        }

        public void RecordSkillUsed() { skillUses++; Revision++; }
        public void RecordTowerSold() { towersSold++; Revision++; }
        public void RecordBaseHit() { baseHits++; Revision++; }

        public bool CanBenefitFromFamily(TowerType first)
        {
            return !HasChallenge || Stage.challengeType != StageChallengeType.SingleTowerFamily ||
                towerFamilies.Count == 0 || towerFamilies.Contains((int)first / 3);
        }

        public bool IsSatisfied
        {
            get
            {
                if (!HasChallenge) return true;
                switch (Stage.challengeType)
                {
                    case StageChallengeType.PerfectDefense: return baseHits == 0;
                    case StageChallengeType.NoSupportSkills: return skillUses == 0;
                    case StageChallengeType.TowerBudget: return towersBuilt <= Mathf.Max(1, Stage.challengeLimit);
                    case StageChallengeType.NoSelling: return towersSold == 0;
                    case StageChallengeType.SingleTowerFamily: return towerFamilies.Count <= 1;
                    default: return true;
                }
            }
        }

        public static string Description(StageConfigSO stage)
        {
            if (stage == null) return "";
            switch (stage.challengeType)
            {
                case StageChallengeType.PerfectDefense: return "Không để nhà chính bị đánh trúng lần nào.";
                case StageChallengeType.NoSupportSkills: return "Thắng mà không sử dụng skill hỗ trợ.";
                case StageChallengeType.TowerBudget: return $"Chỉ xây tối đa {Mathf.Max(1, stage.challengeLimit)} tháp trong cả màn.";
                case StageChallengeType.NoSelling: return "Thắng mà không bán bất kỳ tháp nào.";
                case StageChallengeType.SingleTowerFamily: return "Chỉ sử dụng một nhánh tháp trong cả màn.";
                default: return "";
            }
        }

        public string Progress
        {
            get
            {
                if (!HasChallenge) return "";
                switch (Stage.challengeType)
                {
                    case StageChallengeType.PerfectDefense: return $"Nhà bị đánh trúng {baseHits} lần";
                    case StageChallengeType.NoSupportSkills: return $"Đã dùng {skillUses} skill";
                    case StageChallengeType.TowerBudget: return $"Đã xây {towersBuilt}/{Mathf.Max(1, Stage.challengeLimit)} tháp";
                    case StageChallengeType.NoSelling: return $"Đã bán {towersSold} tháp";
                    case StageChallengeType.SingleTowerFamily: return $"Đã dùng {towerFamilies.Count}/1 nhánh";
                    default: return "";
                }
            }
        }
    }
}
