using UnityEngine;
using UnityEngine.SceneManagement;
using AnutoTD.Data;
using AnutoTD.Map;

namespace AnutoTD.Core
{
    public class StageManager : MonoBehaviour
    {
        public static StageManager Instance { get; private set; }
        private static int requestedStage;

        [SerializeField] private MapDataSO[] maps = new MapDataSO[5];
        [SerializeField, Range(1, 50)] private int editorStartingStage = 1;
        [SerializeField] private bool resumeSavedStage = true;

        public StageConfigSO CurrentStage { get; private set; }
        public int CurrentStageIndex => CurrentStage != null ? CurrentStage.stageIndex : 0;
        public bool HasNextStage => CurrentStageIndex > 0 && CurrentStageIndex < SaveSystem.MaxStage;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRequestedStage()
        {
            requestedStage = 0;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            int startingStage = resumeSavedStage && editorStartingStage == 1
                ? SaveSystem.HighestUnlockedStage
                : editorStartingStage;
            int index = Mathf.Clamp(requestedStage > 0 ? requestedStage : startingStage, 1, SaveSystem.MaxStage);
            CurrentStage = Resources.Load<StageConfigSO>($"Stages/StageConfig_{index:00}");
            if (CurrentStage == null)
                Debug.LogError($"[StageManager] Thiếu StageConfig_{index:00} trong Resources/Stages.");
        }

        private void Start()
        {
            if (CurrentStage == null) return;
            MapDataSO map = null;
            if (maps != null && CurrentStage.mapIndex >= 0 && CurrentStage.mapIndex < maps.Length)
                map = maps[CurrentStage.mapIndex];
            if (map == null && maps != null && maps.Length > 0) map = maps[0];
            if (map == null)
            {
                Debug.LogError("[StageManager] Chưa gán map Outpost trong Inspector.");
                return;
            }

            if (MapManager.Instance != null) MapManager.Instance.LoadMap(map);
            WaveSpawner.Instance.SetWaves(CurrentStage.waves, map);
            EconomyManager.Instance.SetStartingCredits(CurrentStage.startingCredits);
            BaseHealth.Instance.SetMaxHealth(CurrentStage.baseHealth);
            if (StageChallengeManager.Instance != null) StageChallengeManager.Instance.Configure(CurrentStage);
            Debug.Log($"[StageManager] Màn {CurrentStageIndex}: {CurrentStage.waves.Count} wave, map {map.mapId}");
        }

        public bool IsTowerAllowed(TowerType type)
        {
            return CurrentStage == null || CurrentStage.allowedTowers.Contains(type);
        }

        public void LoadNextStage()
        {
            if (!HasNextStage) return;
            LoadStage(CurrentStageIndex + 1);
        }

        public void LoadStage(int stageIndex)
        {
            LaunchStage(stageIndex);
        }

        public static void LaunchStage(int stageIndex)
        {
            if (!SaveSystem.IsStageUnlocked(stageIndex)) return;
            requestedStage = stageIndex;
            Time.timeScale = 1f;
            SceneManager.LoadScene("SampleScene");
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
