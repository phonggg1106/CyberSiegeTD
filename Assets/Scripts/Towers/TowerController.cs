using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using AnutoTD.Data;
using AnutoTD.Combat;
using AnutoTD.Enemies;
using AnutoTD.Map;
using AnutoTD.Core;

namespace AnutoTD.Towers
{
    [RequireComponent(typeof(CircleCollider2D))]
    public class TowerController : MonoBehaviour
    {
        [Header("Cấu hình tháp")]
        [SerializeField] private TowerDataSO towerData;

        [Header("Nòng súng & Điểm bắn")]
        [SerializeField] private SpriteRenderer gunRenderer;
        [SerializeField] private Transform firePoint;

        [Header("Góc bù trừ nòng súng")]
        public float rotationOffset = -90f;

        // Chỉ số có thể nâng cấp
        private int currentLevel = 1;
        private float currentDamage;
        private float currentRange;
        private float currentFireRate;
        private TargetStrategy currentStrategy = TargetStrategy.First;

        private PlateauSlot parentPlateau;
        private Transform currentTarget;
        private float fireCooldown = 0f;
        private LineRenderer selectionRangeCircle;
        private bool isDisabled;
        private Coroutine disableCoroutine;
        private Coroutine burstCoroutine;
        private Color normalGunColor = Color.white;
        private float mineCooldown;
        private float glueCooldown;
        private float overdriveUntil;
        private float overdriveMultiplier = 1f;
        private const float MineScatterCooldown = 6f;
        private const float GlueScatterCooldown = 5f;
        private const int MaxMinesOnField = 6;
        private const int MaxGlueOnField = 6;

        public TowerDataSO Data => towerData;
        public int Level => currentLevel;
        public float Damage => currentDamage * (RunUpgradeManager.Instance != null && towerData != null
            ? RunUpgradeManager.Instance.DamageMultiplier(towerData.towerType) : 1f);
        public float Range => currentRange * (WaveSpawner.Instance != null ? WaveSpawner.Instance.RangeMultiplier : 1f);
        public float FireRate => currentFireRate * (RunUpgradeManager.Instance != null && towerData != null
            ? RunUpgradeManager.Instance.FireRateMultiplier(towerData.towerType) : 1f);
        public TargetStrategy Strategy => currentStrategy;
        public bool IsDisabled => isDisabled || (parentPlateau != null && parentPlateau.IsEventLocked);
        public PlateauSlot Plateau => parentPlateau;
        public bool IsOverdriven => Time.time < overdriveUntil;
        public bool CanUpgrade =>
            towerData != null &&
            towerData.nextUpgradeData != null;

        public static event System.Action<TowerController> OnTowerSelected;
        public static event System.Action OnTowerDeselected;

        private void Awake()
        {
            if (gunRenderer == null) gunRenderer = GetComponentInChildren<SpriteRenderer>();
            if (gunRenderer != null) normalGunColor = gunRenderer.color;

            if (firePoint == null)
            {
                if (gunRenderer != null) firePoint = gunRenderer.transform.Find("FirePoint");
                if (firePoint == null) firePoint = transform.Find("FirePoint");
            }

            // Đảm bảo Collider có Trigger để nhận diện click
            CircleCollider2D col = GetComponent<CircleCollider2D>();
            if (col != null) col.isTrigger = true;

            CreateRangeCircle();
        }

        private void Start()
        {
            InitializeRuntimeStats();
            if (towerData != null && towerData.towerType == TowerType.MineLayer)
            {
                DeployMines(3);
                mineCooldown = MineScatterCooldown;
            }
            if (IsGroundGlueTower)
            {
                DeployGroundProjectiles(3, true);
                glueCooldown = GlueScatterCooldown;
            }
        }

        private bool IsGroundGlueTower => towerData != null &&
            (towerData.towerType == TowerType.GlueGun || towerData.towerType == TowerType.GlueTower);

        private void InitializeRuntimeStats()
        {
            if (towerData == null) return;

            currentLevel = 1;
            currentDamage = towerData.damage;
            currentRange = towerData.attackRange;
            currentFireRate = towerData.fireRate;

            if (gunRenderer != null && towerData.gunSprite != null)
            {
                gunRenderer.sprite = towerData.gunSprite;
            }

            DrawRangeCircle(Range);
        }

        public void SetPlateau(PlateauSlot plateau)
        {
            parentPlateau = plateau;
            RefreshOperationalVisual();
        }

        public void RefreshOperationalVisual()
        {
            if (gunRenderer == null) return;
            gunRenderer.color = IsDisabled ? new Color(0.35f, 0.65f, 0.85f, 1f) :
                IsOverdriven ? new Color(0.65f, 1f, 1f, 1f) : normalGunColor;
            if (IsDisabled) currentTarget = null;
        }

        public void DisableFor(float duration)
        {
            if (duration <= 0f) return;

            if (disableCoroutine != null)
            {
                StopCoroutine(disableCoroutine);
            }

            disableCoroutine = StartCoroutine(DisableCoroutine(duration));
        }

        public void OverdriveFor(float duration, float fireRateMultiplier)
        {
            if (duration <= 0f) return;
            overdriveUntil = Mathf.Max(overdriveUntil, Time.time + duration);
            overdriveMultiplier = Mathf.Max(1f, fireRateMultiplier);
            fireCooldown = Mathf.Min(fireCooldown,
                1f / (Mathf.Max(0.1f, FireRate) * overdriveMultiplier));
            mineCooldown = Mathf.Min(mineCooldown, MineScatterCooldown / overdriveMultiplier);
            glueCooldown = Mathf.Min(glueCooldown, GlueScatterCooldown / overdriveMultiplier);
            RefreshOperationalVisual();
        }

        private IEnumerator DisableCoroutine(float duration)
        {
            isDisabled = true;
            currentTarget = null;

            RefreshOperationalVisual();

            yield return new WaitForSeconds(duration);

            isDisabled = false;
            disableCoroutine = null;

            RefreshOperationalVisual();
        }

        private void Update()
        {
            if (AnutoTD.UI.SettingsUI.IsOpen) return;
            if (RunUpgradeManager.Instance != null && RunUpgradeManager.Instance.IsChoosing) return;
            if (towerData == null) return;
            if (selectionRangeCircle != null && selectionRangeCircle.enabled) DrawRangeCircle(Range);
            if (overdriveMultiplier > 1f && !IsOverdriven)
            {
                overdriveMultiplier = 1f;
                RefreshOperationalVisual();
            }
            if (IsDisabled) return;

            if (towerData.towerType == TowerType.MineLayer)
            {
                mineCooldown -= Time.deltaTime;
                if (mineCooldown <= 0f && Projectile.ActiveMineCount < MaxMinesOnField)
                {
                    DeployMines(3);
                    mineCooldown = MineScatterCooldown / overdriveMultiplier;
                }
                return;
            }
            if (IsGroundGlueTower)
            {
                glueCooldown -= Time.deltaTime;
                if (glueCooldown <= 0f && Projectile.ActiveGlueCount < MaxGlueOnField)
                {
                    DeployGroundProjectiles(3, true);
                    glueCooldown = GlueScatterCooldown / overdriveMultiplier;
                }
                return;
            }

            if (currentTarget == null || !IsTargetInRange(currentTarget))
            {
                currentTarget = FindBestTarget();
            }

            if (currentTarget != null)
            {
                RotateGunTowards(currentTarget.position);

                fireCooldown -= Time.deltaTime;
                if (fireCooldown <= 0f && burstCoroutine == null)
                {
                    burstCoroutine = StartCoroutine(ShootBurst());
                    fireCooldown = 1f / (FireRate * overdriveMultiplier);
                }
            }
        }

        private void RotateGunTowards(Vector3 targetPos)
        {
            if (gunRenderer == null) return;
            Vector3 dir = targetPos - gunRenderer.transform.position;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            gunRenderer.transform.rotation = Quaternion.Euler(0, 0, angle + rotationOffset);
        }

        private void Shoot()
        {
            if (IsDisabled) return;
            if (towerData.projectilePrefab == null) return;

            Vector3 spawnPos = (firePoint != null) ? firePoint.position : transform.position;
            GameObject projObj = Instantiate(towerData.projectilePrefab, spawnPos, Quaternion.identity);
            GameAudio.PlayShot(towerData.towerType);

            Projectile proj = projObj.GetComponent<Projectile>();
            if (proj != null)
            {
                proj.Initialize(currentTarget, Damage, towerData.projectileSpeed, transform.position, Range);
            }
        }

        private IEnumerator ShootBurst()
        {
            int projectileCount = Mathf.Max(1, towerData.projectilesPerBurst);

            for (int i = 0; i < projectileCount; i++)
            {
                if (IsDisabled) break;

                if (currentTarget == null || !IsTargetInRange(currentTarget))
                {
                    currentTarget = FindBestTarget();
                }

                if (currentTarget == null) break;

                Shoot();

                if (i < projectileCount - 1 && towerData.burstInterval > 0f)
                {
                    yield return new WaitForSeconds(towerData.burstInterval);
                }
            }

            burstCoroutine = null;
        }

        // CHỌN MỤC TIÊU THEO 5 CHIẾN THUẬT (First, Last, Closest, Strongest, Weakest)
        private Transform FindBestTarget()
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, Range);
            Transform bestTarget = null;
            float bestValue = 0f;

            foreach (var hit in hits)
            {
                EnemyController enemy = hit.GetComponent<EnemyController>();
                if (enemy == null || enemy.IsDead || enemy.IsBeingTeleported) continue;

                float dist = Vector2.Distance(transform.position, enemy.transform.position);

                switch (currentStrategy)
                {
                    case TargetStrategy.Closest:
                        if (bestTarget == null || dist < bestValue)
                        {
                            bestValue = dist;
                            bestTarget = enemy.transform;
                        }
                        break;

                    case TargetStrategy.Strongest:
                        if (bestTarget == null || enemy.CurrentHealth > bestValue)
                        {
                            bestValue = enemy.CurrentHealth;
                            bestTarget = enemy.transform;
                        }
                        break;

                    case TargetStrategy.Weakest:
                        if (bestTarget == null || enemy.CurrentHealth < bestValue)
                        {
                            bestValue = enemy.CurrentHealth;
                            bestTarget = enemy.transform;
                        }
                        break;

                    case TargetStrategy.First:
                    default:
                        // Tạm thời ưu tiên con đầu tiên tìm thấy trong tầm
                        if (bestTarget == null) bestTarget = enemy.transform;
                        break;
                }
            }
            return bestTarget;
        }

        private bool IsTargetInRange(Transform target)
        {
            if (target == null) return false;
            EnemyController enemy = target.GetComponent<EnemyController>();
            if (enemy != null && (enemy.IsDead || enemy.IsBeingTeleported)) return false;
            return Vector2.Distance(transform.position, target.position) <= Range;
        }

        // ========== CÁC HÀM TƯƠNG TÁC (CLICK, ENHANCE, SELL, TARGET) ==========

        // Khi người chơi click chuột vào tháp
        private void OnMouseDown()
        {
            if (TowerPlacementManager.Instance != null && TowerPlacementManager.Instance.IsRelocating) return;
            if (AnutoTD.UI.SettingsUI.IsOpen) return;
            if (RunUpgradeManager.Instance != null && RunUpgradeManager.Instance.IsChoosing) return;
            SelectThisTower();
        }

        public void SelectThisTower()
        {
            ShowRangeCircle(true);
            OnTowerSelected?.Invoke(this);
        }

        public void DeselectThisTower()
        {
            ShowRangeCircle(false);
            OnTowerDeselected?.Invoke();
        }

        // Cường hóa tăng chỉ số
        public bool Enhance()
        {
            int cost = GetEnhanceCost();
            if (EconomyManager.Instance != null && EconomyManager.Instance.SpendCredits(cost))
            {
                currentLevel++;
                GameAudio.PlayEffect(4, 0.4f, 1.2f);
                currentDamage *= 1.25f; // Tăng 25% sát thương
                currentRange += 0.2f;   // Tăng nhẹ tầm bắn
                DrawRangeCircle(Range);
                Debug.Log($"<color=green>[Cường hóa]</color> {towerData.towerName} lên Lv.{currentLevel}!");
                return true;
            }
            return false;
        }

        public int GetEnhanceCost() => (int)(towerData.cost * 0.5f * currentLevel);

        public int GetUpgradeCost()
        {
            return CanUpgrade ? Mathf.Max(0, towerData.upgradeCost) : 0;
        }

        public TowerController Upgrade()
        {
            if (!CanUpgrade || EconomyManager.Instance == null)
            {
                return null;
            }

            int upgradeCost = GetUpgradeCost();
            if (!EconomyManager.Instance.SpendCredits(upgradeCost))
            {
                return null;
            }

            TowerDataSO previousData = towerData;
            GameObject upgradeTemplate = previousData.nextUpgradePrefab;

            if (burstCoroutine != null)
            {
                StopCoroutine(burstCoroutine);
                burstCoroutine = null;
            }

            ApplyUpgradeTemplate(upgradeTemplate);
            towerData = previousData.nextUpgradeData;
            GameAudio.PlayEffect(5, 0.45f, 1.1f);
            currentTarget = null;
            fireCooldown = 0f;
            InitializeRuntimeStats();
            if (towerData.towerType == TowerType.MineLayer)
            {
                DeployMines(3);
                mineCooldown = MineScatterCooldown;
            }
            if (IsGroundGlueTower)
            {
                DeployGroundProjectiles(3, true);
                glueCooldown = GlueScatterCooldown;
            }
            SelectThisTower();

            Debug.Log(
                $"<color=cyan>[Nâng cấp]</color> " +
                $"{previousData.towerName} → {towerData.towerName}"
            );

            return this;
        }

        private void DeployMines(int count)
        {
            DeployGroundProjectiles(count, false);
        }

        private void DeployGroundProjectiles(int count, bool glue)
        {
            if (IsDisabled) return;
            if (towerData.projectilePrefab == null || WaveSpawner.Instance == null ||
                WaveSpawner.Instance.CurrentMapData == null) return;
            List<Vector2> path = WaveSpawner.Instance.CurrentMapData.waypointPath;
            if (path == null || path.Count < 2) return;

            // Tìm điểm trên đường đi gần tháp nhất, rồi rải đều theo chiều đường.
            float nearestDistance = float.MaxValue;
            float nearestPathDistance = 0f;
            float traversed = 0f;
            for (int i = 1; i < path.Count; i++)
            {
                Vector2 a = path[i - 1];
                Vector2 b = path[i];
                Vector2 segment = b - a;
                float length = segment.magnitude;
                if (length < 0.001f) continue;
                float t = Mathf.Clamp01(Vector2.Dot((Vector2)transform.position - a, segment) / segment.sqrMagnitude);
                float sqrDistance = ((Vector2)transform.position - (a + segment * t)).sqrMagnitude;
                if (sqrDistance < nearestDistance)
                {
                    nearestDistance = sqrDistance;
                    nearestPathDistance = traversed + length * t;
                }
                traversed += length;
            }

            if (nearestDistance > Range * Range) return;

            int deployed = 0;
            for (int i = 0; i < 12 && deployed < count &&
                (glue ? Projectile.ActiveGlueCount < MaxGlueOnField : Projectile.ActiveMineCount < MaxMinesOnField); i++)
            {
                float offset = (i == 0 ? 0f : (i % 2 == 1 ? 1f : -1f) * ((i + 1) / 2) * 0.8f);
                Vector3 position = PointAlongPath(path, Mathf.Clamp(nearestPathDistance + offset, 0f, traversed));
                if (Vector2.Distance(position, transform.position) > Range ||
                    (glue ? Projectile.IsGlueNear(position, 0.55f) : Projectile.IsMineNear(position, 0.55f))) continue;
                Vector3 launchPosition = firePoint != null ? firePoint.position : transform.position;
                GameObject mine = Instantiate(towerData.projectilePrefab, launchPosition, Quaternion.identity);
                Projectile projectile = mine.GetComponent<Projectile>();
                if (projectile != null)
                {
                    if (glue) projectile.LaunchGlue(position, deployed * 0.14f);
                    else projectile.LaunchMine(position, Damage, deployed * 0.14f);
                    deployed++;
                    GameAudio.PlayShot(towerData.towerType);
                }
                else Destroy(mine);
            }
        }

        private static Vector3 PointAlongPath(List<Vector2> path, float distance)
        {
            for (int i = 1; i < path.Count; i++)
            {
                Vector3 a = path[i - 1];
                Vector3 b = path[i];
                float length = Vector3.Distance(a, b);
                if (distance <= length) return Vector3.Lerp(a, b, length > 0f ? distance / length : 0f);
                distance -= length;
            }
            return path[path.Count - 1];
        }

        private void ApplyUpgradeTemplate(GameObject upgradeTemplate)
        {
            if (upgradeTemplate == null) return;

            transform.localScale = upgradeTemplate.transform.localScale;

            TowerController templateController =
                upgradeTemplate.GetComponent<TowerController>();

            if (templateController != null)
            {
                rotationOffset = templateController.rotationOffset;

                if (firePoint != null && templateController.firePoint != null)
                {
                    firePoint.localPosition =
                        templateController.firePoint.localPosition;
                }

                if (gunRenderer != null && templateController.gunRenderer != null)
                {
                    gunRenderer.sortingLayerID =
                        templateController.gunRenderer.sortingLayerID;
                    gunRenderer.sortingOrder =
                        templateController.gunRenderer.sortingOrder;
                }
            }

            CircleCollider2D currentCollider = GetComponent<CircleCollider2D>();
            CircleCollider2D templateCollider =
                upgradeTemplate.GetComponent<CircleCollider2D>();

            if (currentCollider != null && templateCollider != null)
            {
                currentCollider.offset = templateCollider.offset;
                currentCollider.radius = templateCollider.radius;
                currentCollider.isTrigger = true;
            }
        }

        // Bán tháp
        public void Sell()
        {
            if (StageChallengeManager.Instance != null) StageChallengeManager.Instance.RecordTowerSold();
            GameAudio.PlayEffect(1, 0.3f, 1.4f);
            int refund = (int)(towerData.cost * 0.7f);
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddCredits(refund);
            }

            if (parentPlateau != null)
            {
                parentPlateau.ClearTower();
            }

            DeselectThisTower();
            Destroy(gameObject);
        }

        // Đổi chế độ bắn
        public void CycleStrategy()
        {
            currentStrategy = (TargetStrategy)(((int)currentStrategy + 1) % 4); // Chuyển vòng tròn 4 chế độ
            currentTarget = null;
        }

        // Vòng tròn tầm bắn khi được chọn
        private void CreateRangeCircle()
        {
            selectionRangeCircle = gameObject.AddComponent<LineRenderer>();
            selectionRangeCircle.useWorldSpace = false;
            selectionRangeCircle.loop = true;
            selectionRangeCircle.positionCount = 60;
            selectionRangeCircle.startWidth = 0.05f;
            selectionRangeCircle.endWidth = 0.05f;
            selectionRangeCircle.material = new Material(Shader.Find("Sprites/Default"));
            selectionRangeCircle.startColor = new Color(0f, 0.9f, 1f, 0.6f);
            selectionRangeCircle.endColor = new Color(0f, 0.9f, 1f, 0.6f);
            DrawRangeCircle(currentRange > 0 ? Range : 3.5f);
            selectionRangeCircle.enabled = false;
        }

        private void DrawRangeCircle(float radius)
        {
            float deltaTheta = (2f * Mathf.PI) / 60;
            float theta = 0f;
            for (int i = 0; i < 60; i++)
            {
                float x = radius * Mathf.Cos(theta);
                float y = radius * Mathf.Sin(theta);
                selectionRangeCircle.SetPosition(i, new Vector3(x, y, 0));
                theta += deltaTheta;
            }
        }

        public void ShowRangeCircle(bool show)
        {
            if (selectionRangeCircle != null)
            {
                if (show) DrawRangeCircle(Range);
                selectionRangeCircle.enabled = show;
            }
        }
    }
}
