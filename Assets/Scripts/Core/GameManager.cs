using UnityEngine;

namespace AnutoTD.Core
{
    public enum GameState
    {
        Preparing,  // Đang chuẩn bị (đặt tháp trước khi gọi quái)
        Playing,    // Đang chiến đấu
        Won,        // Thắng
        Lost        // Thua
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        private GameState currentState = GameState.Preparing;
        public GameState CurrentState => currentState;
        public string FailureReason { get; private set; } = "Nhà chính đã bị phá hủy";
        public bool FailedStageChallenge { get; private set; }

        public static event System.Action<GameState> OnGameStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (GetComponent<RunUpgradeManager>() == null) gameObject.AddComponent<RunUpgradeManager>();
            if (GetComponent<StageChallengeManager>() == null) gameObject.AddComponent<StageChallengeManager>();
        }

        private void OnEnable()
        {
            BaseHealth.OnBaseDead += HandleBaseDead;
            WaveSpawner.OnAllWavesCleared += HandleAllWavesCleared;
        }

        private void OnDisable()
        {
            BaseHealth.OnBaseDead -= HandleBaseDead;
            WaveSpawner.OnAllWavesCleared -= HandleAllWavesCleared;
        }

        private void Start()
        {
            ChangeState(GameState.Preparing);
        }

        // Người chơi bấm nút "Gọi Wave" hoặc "Bắt đầu"
        public void StartNextWave()
        {
            if (AnutoTD.UI.SettingsUI.IsOpen) return;
            if (RunUpgradeManager.Instance != null && RunUpgradeManager.Instance.IsChoosing) return;
            if (currentState == GameState.Won || currentState == GameState.Lost) return;

            if (currentState == GameState.Preparing)
            {
                ChangeState(GameState.Playing);
            }

            if (WaveSpawner.Instance != null)
            {
                WaveSpawner.Instance.SpawnNextWave();
            }
        }

        private void HandleBaseDead()
        {
            FailureReason = "Nhà chính đã bị phá hủy";
            ChangeState(GameState.Lost);
        }

        private void HandleAllWavesCleared()
        {
            if (currentState == GameState.Lost || currentState == GameState.Won) return;
            StageChallengeManager challenge = StageChallengeManager.Instance;
            if (challenge != null && !challenge.IsSatisfied)
            {
                FailedStageChallenge = true;
                FailureReason = StageChallengeManager.Description(challenge.Stage) + "\n" + challenge.Progress;
                ChangeState(GameState.Lost);
                return;
            }
            ChangeState(GameState.Won);
        }

        private void ChangeState(GameState newState)
        {
            currentState = newState;
            OnGameStateChanged?.Invoke(newState);
            Debug.Log($"[Game] Trạng thái: {newState}");
        }
    }
}
