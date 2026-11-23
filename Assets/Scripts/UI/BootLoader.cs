using UnityEngine;
using UnityEngine.SceneManagement;
using AnutoTD.Core;

namespace AnutoTD.UI
{
    public class BootLoader : MonoBehaviour
    {
        private void Start()
        {
            Time.timeScale = 1f;
            int unlockedStage = SaveSystem.HighestUnlockedStage;
            Debug.Log($"[Boot] Đã nạp tiến độ: mở đến màn {unlockedStage}.");
            SceneManager.LoadScene("LevelSelect");
        }
    }
}
