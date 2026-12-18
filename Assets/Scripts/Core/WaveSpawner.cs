using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using AnutoTD.Data;
using AnutoTD.Enemies;

namespace AnutoTD.Core
{
    public enum WaveEventType { None, Fog, Haste, BlockedPlateaus }

    public class WaveSpawner : MonoBehaviour
    {
        public static WaveSpawner Instance { get; private set; }

        [Header("Bản đồ hiện tại")]
        [SerializeField] private MapDataSO currentMapData;

        [Header("Danh sách Prefab và Data quái")]
        [SerializeField] private List<EnemyPrefabEntry> enemyPrefabs = new List<EnemyPrefabEntry>();

        [Header("Cấu hình test (Nếu chưa có StageConfig)")]
        [Tooltip("Số quái thả trong 1 wave test")]
        public int testEnemyCountPerWave = 5;
        [Tooltip("Khoảng cách giữa mỗi con")]
        public float testSpawnDelay = 1.2f;

        private List<WaveData> waveList = new List<WaveData>();
        private int currentWaveIndex = 0;
        private int enemiesAliveCount = 0;
        private bool isSpawning = false;
        private readonly List<WaveRuntime> activeWaves = new List<WaveRuntime>();
        private int clearedWaveCount;
        private bool victoryReported;
        public int EventRevision { get; private set; }
        public string EventStatus { get; private set; } = "";
        public float RangeMultiplier => activeWaves.Exists(w => w.eventType == WaveEventType.Fog) ? 0.8f : 1f;

        public int CurrentWaveIndex => currentWaveIndex;
        public bool IsSpawning => isSpawning;
        public int TotalWaves => waveList.Count;
        public bool CanRelocateTowers => !isSpawning && enemiesAliveCount == 0 &&
            activeWaves.Count == 0 && currentWaveIndex < waveList.Count;
        public MapDataSO CurrentMapData => currentMapData;

        public static event System.Action<int, int> OnWaveChanged;
        public static event System.Action OnAllWavesCleared;
        public static event System.Action OnBossWaveStarted;
        public static event System.Action<bool> OnWaveStarted;
        public static event System.Action<int> OnWaveCleared;

        public sealed class WaveRuntime
        {
            internal WaveEventType eventType;
            internal int number;
            internal readonly List<AnutoTD.Map.PlateauSlot> blockedSlots = new List<AnutoTD.Map.PlateauSlot>();
            public float SpeedMultiplier => eventType == WaveEventType.Haste ? 1.25f : 1f;
            internal readonly List<EnemyController> enemies = new List<EnemyController>();
            internal bool spawningFinished;
            public bool IsComplete => spawningFinished &&
                !enemies.Exists(enemy => enemy != null && !enemy.IsDead);
        }

        [System.Serializable]
        public class EnemyPrefabEntry
        {
            public EnemyType type;
            public GameObject prefab;
            public EnemyDataSO data;
        }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        private void Start()
        {
            // Fallback waves also provide a reward checkpoint after the third wave.
            if (waveList == null || waveList.Count == 0)
            {
                CreateDefaultTestWaves();
            }
        }

        private void OnEnable()
        {
            EnemyController.OnAnyEnemyRemoved += HandleEnemyRemoved;
            GameManager.OnGameStateChanged += HandleGameState;
        }

        private void OnDisable()
        {
            EnemyController.OnAnyEnemyRemoved -= HandleEnemyRemoved;
            GameManager.OnGameStateChanged -= HandleGameState;
            ResetEvents();
        }

        // Wave test riêng cho cảnh báo và thanh máu boss.
        private void CreateDefaultTestWaves()
        {
            waveList = new List<WaveData>();

            EnemyType[][] testGroups =
            {
                new[] { EnemyType.Boss },
                new[] { EnemyType.WitchBoss },
                new[] { EnemyType.Boss, EnemyType.WitchBoss }
            };

            for (int w = 1; w <= 6; w++)
            {
                WaveData sampleWave = new WaveData();
                sampleWave.waveNumber = w;
                sampleWave.bonusCredits = 50 * w;

                EnemyType[] group = testGroups[(w - 1) % testGroups.Length];
                for (int i = 0; i < group.Length; i++)
                {
                    EnemySpawnInfo info = new EnemySpawnInfo();
                    info.enemyType = group[i];
                    info.delayBeforeSpawn = (i == 0) ? 0.2f : testSpawnDelay;
                    sampleWave.enemies.Add(info);
                }
                waveList.Add(sampleWave);
            }
            Debug.Log($"<color=green>[WaveSpawner]</color> Đã tự động tạo sẵn {waveList.Count} wave mẫu để test!");
        }

        public void SetWaves(List<WaveData> waves, MapDataSO mapData)
        {
            waveList = waves;
            currentMapData = mapData;
            currentWaveIndex = 0;
            enemiesAliveCount = 0;
            ResetEvents();
            activeWaves.Clear();
            clearedWaveCount = 0;
            victoryReported = false;
            OnWaveChanged?.Invoke(0, waveList.Count);
        }

        public void SpawnNextWave()
        {
            if (AnutoTD.UI.SettingsUI.IsOpen) return;
            if (RunUpgradeManager.Instance != null && RunUpgradeManager.Instance.IsChoosing) return;
            if (isSpawning)
            {
                Debug.LogWarning("<color=yellow>[WaveSpawner]</color> Đang trong quá trình thả quái của wave hiện tại, vui lòng chờ!");
                return;
            }

            if (currentWaveIndex >= waveList.Count)
            {
                Debug.Log("<color=yellow>[WaveSpawner]</color> Đã hết toàn bộ các đợt wave của màn chơi!");
                return;
            }

            WaveData wave = waveList[currentWaveIndex];
            isSpawning = true;
            if (AnutoTD.Towers.TowerPlacementManager.Instance != null)
                AnutoTD.Towers.TowerPlacementManager.Instance.CancelRelocation();
            currentWaveIndex++;
            OnWaveChanged?.Invoke(currentWaveIndex, waveList.Count);
            bool hasBoss = wave.enemies.Exists(e => e.enemyType == EnemyType.Boss || e.enemyType == EnemyType.WitchBoss);
            OnWaveStarted?.Invoke(hasBoss);
            if (hasBoss)
                OnBossWaveStarted?.Invoke();
            Debug.Log($"<color=cyan>[WaveSpawner]</color> === BẮT ĐẦU WAVE {currentWaveIndex}/{waveList.Count} ({wave.enemies.Count} quái) ===");

            StartCoroutine(SpawnWaveCoroutine(wave));
        }

        private IEnumerator SpawnWaveCoroutine(WaveData wave)
        {
            WaveRuntime runtime = new WaveRuntime();
            runtime.number = currentWaveIndex;
            activeWaves.Add(runtime);
            BeginEvent(runtime);

            for (int i = 0; i < wave.enemies.Count; i++)
            {
                EnemySpawnInfo spawnInfo = wave.enemies[i];
                if (spawnInfo.delayBeforeSpawn > 0)
                {
                    yield return new WaitForSeconds(spawnInfo.delayBeforeSpawn);
                }

                SpawnSingleEnemy(spawnInfo.enemyType, i + 1, wave.enemies.Count, runtime);
            }

            isSpawning = false;
            runtime.spawningFinished = true;
            Debug.Log($"<color=cyan>[WaveSpawner]</color> Đã thả xong tất cả quái của Wave {currentWaveIndex}!");
        }

        private void SpawnSingleEnemy(EnemyType type, int enemyIndex, int totalInWave, WaveRuntime runtime)
        {
            EnemyPrefabEntry entry = enemyPrefabs.Find(e => e.type == type);

            if (entry == null || entry.prefab == null || entry.data == null)
            {
                Debug.LogError($"<color=red>[WaveSpawner Lỗi]</color> Mục 'Enemy Prefabs' trên Inspector chưa kéo Prefab hoặc Data cho loại quái: {type}!");
                return;
            }

            if (currentMapData == null || currentMapData.waypointPath == null || currentMapData.waypointPath.Count == 0)
            {
                Debug.LogError("<color=red>[WaveSpawner Lỗi]</color> Ô 'Current Map Data' trên Inspector đang trống hoặc chưa có Waypoints!");
                return;
            }

            GameObject enemyObj = Instantiate(entry.prefab);
            EnemyController controller = enemyObj.GetComponent<EnemyController>();
            if (controller != null)
            {
                controller.SpawnWave = runtime;
                runtime.enemies.Add(controller);
                controller.Initialize(entry.data, currentMapData.waypointPath);
                Debug.Log($"<color=white>[WaveSpawner]</color> Ra quái {enemyIndex}/{totalInWave}: {entry.data.enemyName}");
            }

            enemiesAliveCount++;
        }

        private void HandleEnemyRemoved()
        {
            enemiesAliveCount--;
            enemiesAliveCount = Mathf.Max(0, enemiesAliveCount);
            Debug.Log($"[Quái trên sân] Còn lại: {enemiesAliveCount} con");

        }

        private void LateUpdate()
        {
            GameManager game = GameManager.Instance;
            if (game == null || game.CurrentState != GameState.Playing) return;
            for (int i = activeWaves.Count - 1; i >= 0; i--)
            {
                if (!activeWaves[i].IsComplete) continue;
                ReleaseEvent(activeWaves[i]);
                activeWaves.RemoveAt(i);
                RefreshEventStatus();
                clearedWaveCount++;
                OnWaveCleared?.Invoke(clearedWaveCount);
            }
            if (!victoryReported && currentWaveIndex >= waveList.Count &&
                activeWaves.Count == 0 && enemiesAliveCount <= 0 && !isSpawning)
            {
                victoryReported = true;
                Debug.Log("<color=green>[CHIẾN THẮNG!] Đã tiêu diệt sạch toàn bộ các đợt wave!</color>");
                OnAllWavesCleared?.Invoke();
            }
        }

        // Deterministic per stage/wave, including when the player calls overlapping waves.
        public static WaveEventType EventForWave(int stage, int wave)
        {
            return wave <= 1 ? WaveEventType.None : (WaveEventType)(1 + (Mathf.Max(1, stage) + wave - 3) % 3);
        }

        private void BeginEvent(WaveRuntime runtime)
        {
            int stage = StageManager.Instance != null ? StageManager.Instance.CurrentStageIndex : 1;
            runtime.eventType = EventForWave(stage, runtime.number);
            if (runtime.eventType == WaveEventType.BlockedPlateaus)
            {
                var slots = new List<AnutoTD.Map.PlateauSlot>();
                foreach (var slot in FindObjectsByType<AnutoTD.Map.PlateauSlot>(FindObjectsSortMode.None))
                    if (slot.isOccupied && slot.currentTower != null && !slot.IsEventLocked) slots.Add(slot);
                slots.Sort((a, b) => {
                    int x = a.transform.position.x.CompareTo(b.transform.position.x);
                    return x != 0 ? x : a.transform.position.y.CompareTo(b.transform.position.y);
                });
                int count = Mathf.CeilToInt(slots.Count * 0.25f);
                // Spread the selected slots along the map instead of blocking one entire corner.
                for (int i = 0; i < count; i++)
                {
                    var slot = slots[(i * slots.Count / count + stage + runtime.number) % slots.Count];
                    slot.SetEventLocked(true);
                    runtime.blockedSlots.Add(slot);
                }
                if (count == 0) runtime.eventType = WaveEventType.None;
            }
            RefreshEventStatus();
        }

        private void ReleaseEvent(WaveRuntime runtime)
        {
            foreach (var slot in runtime.blockedSlots)
                if (slot != null) slot.SetEventLocked(false);
            runtime.blockedSlots.Clear();
            runtime.eventType = WaveEventType.None;
        }

        private void ResetEvents()
        {
            foreach (var runtime in activeWaves) ReleaseEvent(runtime);
            RefreshEventStatus();
        }

        private void HandleGameState(GameState state)
        {
            if (state == GameState.Won || state == GameState.Lost) ResetEvents();
        }

        private void RefreshEventStatus()
        {
            var lines = new List<string>();
            foreach (var runtime in activeWaves)
            {
                string description = runtime.eventType == WaveEventType.Fog ? "SƯƠNG MÙ • Tầm bắn tháp −20%" :
                    runtime.eventType == WaveEventType.Haste ? "CUỒNG TỐC • Quái trong wave di chuyển +25%" :
                    runtime.eventType == WaveEventType.BlockedPlateaus ? $"NHIỄU BỆ • {runtime.blockedSlots.Count} tháp tạm ngừng hoạt động" : "";
                if (description.Length > 0) lines.Add($"<color=#FFD18A>WAVE {runtime.number:00}</color>  {description}");
            }
            EventStatus = string.Join("\n", lines);
            EventRevision++;
        }
    }
}
