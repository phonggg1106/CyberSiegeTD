using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using AnutoTD.Data;
using AnutoTD.Map;
using AnutoTD.Core;

namespace AnutoTD.Towers
{
    public class TowerPlacementManager : MonoBehaviour
    {
        public static TowerPlacementManager Instance { get; private set; }

        private GameObject ghostTowerObj;
        private SpriteRenderer ghostRenderer;
        private LineRenderer rangeCircleRenderer;

        private TowerDataSO currentTowerData;
        private GameObject currentTowerPrefab;
        private PlateauSlot currentHoveredPlateau;
        private bool isDragging = false;
        private TowerController relocatingTower;
        private bool relocationActive;
        private int relocationFrame;
        public bool IsRelocating => relocationActive;

        private bool CanInteract => !AnutoTD.UI.SettingsUI.IsOpen &&
            !(RunUpgradeManager.Instance != null && RunUpgradeManager.Instance.IsChoosing) &&
            (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing ||
                GameManager.Instance.CurrentState == GameState.Preparing);

        public bool CanRelocate => CanInteract && WaveSpawner.Instance != null &&
            WaveSpawner.Instance.CanRelocateTowers;

        public bool BeginRelocation(TowerController tower)
        {
            if (!CanRelocate || tower == null || tower.Data == null || tower.IsDisabled ||
                tower.Plateau == null || tower.Plateau.currentTower != tower.gameObject) return false;
            CancelRelocation();
            isDragging = false;
            currentTowerPrefab = null;
            currentTowerData = tower.Data;
            relocatingTower = tower;
            relocationActive = true;
            relocationFrame = Time.frameCount;
            ghostRenderer.sprite = tower.Data.gunSprite;
            ghostRenderer.color = new Color(0.6f, 1f, 1f, 0.55f);
            ghostRenderer.transform.localScale = tower.transform.localScale;
            ghostTowerObj.transform.position = tower.transform.position;
            ghostTowerObj.SetActive(true);
            currentHoveredPlateau = null;
            DrawRangeCircle(tower.Range);
            SetRangeColor(new Color(1f, 0.25f, 0.25f, 0.7f));
            tower.DeselectThisTower();
            return true;
        }

        public void CancelRelocation()
        {
            relocatingTower = null;
            relocationActive = false;
            currentHoveredPlateau = null;
            if (!isDragging)
            {
                currentTowerData = null;
                if (ghostTowerObj != null) ghostTowerObj.SetActive(false);
            }
        }

        private void OnDisable() { CancelRelocation(); }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (rangeCircleRenderer != null) Destroy(rangeCircleRenderer.sharedMaterial);
            if (ghostTowerObj != null) Destroy(ghostTowerObj);
        }

        private void Update()
        {
            if (!IsRelocating) return;
            if (!CanRelocate || relocatingTower == null || relocatingTower.IsDisabled || relocatingTower.Plateau == null)
            {
                CancelRelocation();
                return;
            }
            if (Time.frameCount <= relocationFrame) return;
            if ((Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
                (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame))
            {
                CancelRelocation();
                return;
            }
            bool touch = Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed;
            Vector2 position = touch ? Touchscreen.current.primaryTouch.position.ReadValue() :
                Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
            UpdateGhostPosition(position);
            bool pressed = touch ? Touchscreen.current.primaryTouch.press.wasPressedThisFrame :
                Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            if (!pressed) return;
            if (EventSystem.current != null)
            {
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, hits);
                if (hits.Count > 0) return;
            }
            TryRelocate(currentHoveredPlateau);
        }

        public bool TryRelocate(PlateauSlot destination)
        {
            TowerController tower = relocatingTower;
            if (!CanRelocate || tower == null || tower.IsDisabled || destination == null ||
                destination.isOccupied || destination.currentTower != null || destination.IsEventLocked ||
                tower.Plateau == null || tower.Plateau.currentTower != tower.gameObject) return false;
            // Transfer the same instance: retain upgrades, buffs and cooldowns; no build/sell events.
            tower.Plateau.ClearTower();
            destination.PlaceTower(tower.gameObject);
            CancelRelocation();
            GameAudio.PlayEffect(9, 0.5f);
            tower.SelectThisTower();
            return true;
        }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);

            CreateGhostTower();
        }

        // Tự động tạo bóng ảo preview và vòng tròn tầm bắn bằng code
        private void CreateGhostTower()
        {
            ghostTowerObj = new GameObject("GhostTower_Preview");
            var visual = new GameObject("TowerVisual");
            visual.transform.SetParent(ghostTowerObj.transform, false);
            ghostRenderer = visual.AddComponent<SpriteRenderer>();
            ghostRenderer.sortingOrder = 20; // Luôn hiển thị nổi trên cùng

            // Tạo vòng tròn tầm bắn bằng LineRenderer
            rangeCircleRenderer = ghostTowerObj.AddComponent<LineRenderer>();
            rangeCircleRenderer.useWorldSpace = false;
            rangeCircleRenderer.loop = true;
            rangeCircleRenderer.positionCount = 60;
            rangeCircleRenderer.startWidth = 0.06f;
            rangeCircleRenderer.endWidth = 0.06f;
            rangeCircleRenderer.material = new Material(Shader.Find("Sprites/Default"));

            ghostTowerObj.SetActive(false);
        }

        // 1. BẮT ĐẦU KÉO TỪ THẺ SÚNG
        public void StartDragging(TowerDataSO data, GameObject towerPrefab, Vector2 screenPos)
        {
            if (IsRelocating) return;
            if (AnutoTD.UI.SettingsUI.IsOpen) return;
            if (RunUpgradeManager.Instance != null && RunUpgradeManager.Instance.IsChoosing) return;
            if (data == null || towerPrefab == null) return;

            // Kiểm tra đủ tiền không
            if (EconomyManager.Instance != null && !EconomyManager.Instance.CanAfford(data.cost))
            {
                Debug.Log("<color=red>[Đặt tháp]</color> Không đủ tiền để mua tháp này!");
                return;
            }

            currentTowerData = data;
            currentTowerPrefab = towerPrefab;
            isDragging = true;

            // Đổi hình bóng ảo sang súng đang chọn
            ghostRenderer.sprite = data.gunSprite;
            ghostRenderer.transform.localScale = Vector3.one;
            ghostRenderer.color = new Color(1f, 1f, 1f, 0.65f); // Bán trong suốt

            // Vẽ vòng tròn theo bán kính tầm bắn của súng đó
            DrawRangeCircle(data.attackRange * (WaveSpawner.Instance != null ? WaveSpawner.Instance.RangeMultiplier : 1f));

            ghostTowerObj.SetActive(true);
            UpdateGhostPosition(screenPos);
        }

        // 2. KHI ĐANG RÊ CHUỘT
        public void OnDragging(Vector2 screenPos)
        {
            if (!isDragging) return;
            UpdateGhostPosition(screenPos);
        }

        // 3. THẢ CHUỘT (CẮM THÁP)
        public void EndDragging()
        {
            if (!isDragging) return;
            isDragging = false;
            ghostTowerObj.SetActive(false);

            // Nếu đang nằm trên một bệ trống hợp lệ
            if (!AnutoTD.UI.SettingsUI.IsOpen &&
                !(RunUpgradeManager.Instance != null && RunUpgradeManager.Instance.IsChoosing) &&
                currentHoveredPlateau != null && !currentHoveredPlateau.isOccupied && !currentHoveredPlateau.IsEventLocked && currentTowerData != null &&
                (StageManager.Instance == null || StageManager.Instance.IsTowerAllowed(currentTowerData.towerType)))
            {
                // Kiểm tra và trừ tiền
                if (EconomyManager.Instance != null && EconomyManager.Instance.SpendCredits(currentTowerData.cost))
                {
                    // Cắm tháp thật lên bệ
                    GameObject realTower = Instantiate(currentTowerPrefab, currentHoveredPlateau.transform.position, Quaternion.identity);
                    currentHoveredPlateau.PlaceTower(realTower);
                    if (StageChallengeManager.Instance != null)
                        StageChallengeManager.Instance.RecordTowerBuilt(currentTowerData.towerType);
                    GameAudio.PlayEffect(9, 0.5f);
                    Debug.Log($"<color=green>[Thành công]</color> Đã đặt {currentTowerData.towerName} lên bệ!");
                }
            }

            currentHoveredPlateau = null;
            currentTowerData = null;
            currentTowerPrefab = null;
        }

        // Cập nhật vị trí bóng ảo và kiểm tra bệ
        private void UpdateGhostPosition(Vector2 screenPos)
        {
            if (Camera.main == null) return;
            if (currentTowerData != null)
                DrawRangeCircle(IsRelocating ? relocatingTower.Range :
                    currentTowerData.attackRange * (WaveSpawner.Instance != null ? WaveSpawner.Instance.RangeMultiplier : 1f));

            Vector3 worldPos = Camera.main.ScreenToWorldPoint(screenPos);
            worldPos.z = 0f;

            // Quét xem chuột có đang nằm trên PlateauSlot nào không
            currentHoveredPlateau = null;
            foreach (Collider2D hit in Physics2D.OverlapPointAll(worldPos))
            {
                PlateauSlot slot = hit.GetComponent<PlateauSlot>();
                if (slot != null && !slot.isOccupied && !slot.IsEventLocked)
                {
                    currentHoveredPlateau = slot;
                    break;
                }
            }

            // Nếu nằm trên bệ trống: Hít vào tâm bệ và đổi vòng sang màu xanh lá
            if (currentHoveredPlateau != null)
            {
                ghostTowerObj.transform.position = currentHoveredPlateau.transform.position;
                SetRangeColor(new Color(0.2f, 1f, 0.3f, 0.85f)); // Xanh lá hợp lệ
            }
            else
            {
                // Không nằm trên bệ: Đi theo chuột và đổi vòng sang màu đỏ
                ghostTowerObj.transform.position = worldPos;
                SetRangeColor(new Color(1f, 0.25f, 0.25f, 0.7f)); // Đỏ chưa hợp lệ
            }
        }

        private void DrawRangeCircle(float radius)
        {
            float deltaTheta = (2f * Mathf.PI) / 60;
            float theta = 0f;

            for (int i = 0; i < 60; i++)
            {
                float x = radius * Mathf.Cos(theta);
                float y = radius * Mathf.Sin(theta);
                rangeCircleRenderer.SetPosition(i, new Vector3(x, y, 0));
                theta += deltaTheta;
            }
        }

        private void SetRangeColor(Color c)
        {
            rangeCircleRenderer.startColor = c;
            rangeCircleRenderer.endColor = c;
        }
    }
}
