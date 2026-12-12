using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using AnutoTD.Data;
using AnutoTD.Combat;

namespace AnutoTD.Enemies
{
    public class EnemyController : MonoBehaviour
    {
        [Header("Dữ liệu quái")]
        [SerializeField] private EnemyDataSO enemyData;

        [Header("Góc bù trừ ảnh quái")]
        public float rotationOffset = 90f;

        [Header("Hiệu ứng khi chết (Kéo prefab nổ vào đây nếu có)")]
        [SerializeField] private GameObject deathEffectPrefab;

        private List<Vector2> waypoints = new List<Vector2>();
        private int currentWaypointIndex = 0;
        private float currentHealth;
        private float currentSpeed;
        private bool isMoving = false;
        private bool isDead = false;
        private bool isBeingTeleported;
        private float stunnedUntil;
        private float empSlowUntil;
        private float portalOpacity = 1f;
        public bool IsCastingPortal { get; set; }

        private SpriteRenderer spriteRenderer;

        public EnemyDataSO Data => enemyData;
        public float CurrentHealth => currentHealth;
        public float MaxHealth => enemyData != null ? enemyData.maxHealth : 0f;
        public bool IsFlying => enemyData != null && enemyData.isFlying;
        public bool IsDead => isDead;
        public bool IsBoss => enemyData != null &&
            (enemyData.enemyType == EnemyType.Boss || enemyData.enemyType == EnemyType.WitchBoss);
        public bool IsBeingTeleported => isBeingTeleported;
        public AnutoTD.Core.WaveSpawner.WaveRuntime SpawnWave { get; internal set; }
        internal IReadOnlyList<Vector2> PortalPath => waypoints;

        public static event System.Action<EnemyController> OnAnyEnemyDied;
        public static event System.Action<EnemyController> OnAnyEnemySpawned;
        public static event System.Action<int> OnAnyEnemyReachedGoal;
        public static event System.Action OnAnyEnemyRemoved;

        private void Awake()
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (GetComponent<EnemyHealthBar>() == null)
                gameObject.AddComponent<EnemyHealthBar>();
        }

        public void Initialize(EnemyDataSO data, List<Vector2> path)
        {
            enemyData = data;
            waypoints = path;
            currentWaypointIndex = 0;
            isDead = false;
            isBeingTeleported = false;
            empSlowUntil = 0f;

            if (enemyData != null)
            {
                currentHealth = enemyData.maxHealth;
                currentSpeed = enemyData.moveSpeed;

                if (spriteRenderer != null && enemyData.sprite != null)
                {
                    spriteRenderer.sprite = enemyData.sprite;
                    spriteRenderer.color = Color.white;
                }
            }

            transform.localScale = Vector3.one;

            if (waypoints != null && waypoints.Count > 0)
            {
                transform.position = new Vector3(waypoints[0].x, waypoints[0].y, 0);
                isMoving = true;
            }
            OnAnyEnemySpawned?.Invoke(this);
        }

        private void Update()
        {
            if (!isMoving || isDead || isBeingTeleported || waypoints == null || currentWaypointIndex >= waypoints.Count) return;
            if (Time.time < stunnedUntil || IsCastingPortal) return;

            Vector3 targetPos = new Vector3(waypoints[currentWaypointIndex].x, waypoints[currentWaypointIndex].y, 0);
            Vector3 moveDir = (targetPos - transform.position).normalized;

            float empSpeedMultiplier = Time.time < empSlowUntil ? 0.5f : 1f;
            float waveSpeedMultiplier = SpawnWave != null ? SpawnWave.SpeedMultiplier : 1f;
            float travel = currentSpeed * empSpeedMultiplier * waveSpeedMultiplier * Time.deltaTime;
            transform.position = Vector3.MoveTowards(transform.position, targetPos, travel);

            if (moveDir != Vector3.zero)
            {
                float angle = Mathf.Atan2(moveDir.y, moveDir.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0, 0, angle + rotationOffset);
            }

            if (Vector2.Distance(transform.position, targetPos) < 0.1f)
            {
                currentWaypointIndex++;
                if (currentWaypointIndex >= waypoints.Count)
                {
                    ReachGoal();
                }
            }
        }

        public void StunFor(float duration)
        {
            if (!isDead && duration > 0f)
                stunnedUntil = Mathf.Max(stunnedUntil, Time.time + duration);
        }

        public void ApplyEmp(float duration)
        {
            if (isDead || duration <= 0f) return;
            if (IsBoss)
                empSlowUntil = Mathf.Max(empSlowUntil, Time.time + duration);
            else
                StunFor(duration);
        }

        // KHI NHẬN SÁT THƯƠNG
        public void TakeDamage(float damage, DamageType damageType = DamageType.Physical)
        {
            if (isDead || enemyData == null) return;

            float armor = damageType == DamageType.Physical
                ? enemyData.physicalArmor
                : 0f;
            float finalDamage = Mathf.Max(1f, damage - armor);
            currentHealth -= finalDamage;

            // KÍCH HOẠT HIỆU ỨNG CHỚP ĐỎ & GIẬT NGƯỜI
            StopCoroutine("HitFlashCoroutine");
            StartCoroutine("HitFlashCoroutine");

            if (currentHealth <= 0)
            {
                Die();
            }
        }

        public void Heal(float amount)
        {
            if (isDead || enemyData == null || amount <= 0f) return;
            currentHealth = Mathf.Min(enemyData.maxHealth, currentHealth + amount);
        }

        private IEnumerator HitFlashCoroutine()
        {
            // Chớp đỏ rực và giật to nhẹ (1.15x)
            if (spriteRenderer != null)
            {
                spriteRenderer.color = new Color(1f, 0.25f, 0.25f, 1f);
            }
            transform.localScale = Vector3.one * 1.15f;

            yield return new WaitForSeconds(0.08f);

            // Trả về màu cũ và kích thước bình thường
            if (spriteRenderer != null && !isDead)
            {
                spriteRenderer.color = Color.white;
            }
            transform.localScale = Vector3.one;
        }

        public void ApplySlow(float slowPercent, float duration)
        {
            if (isDead) return;
            StopCoroutine("SlowCoroutine");
            StartCoroutine(SlowCoroutine(slowPercent, duration));
        }

        public bool PullToTowerAndReturn(Vector3 towerPosition, float pullDuration)
        {
            if (isDead || !isMoving || isBeingTeleported || waypoints == null || waypoints.Count == 0)
                return false;

            StartCoroutine(PullAndReturn(towerPosition, Mathf.Max(0.1f, pullDuration)));
            return true;
        }

        private IEnumerator PullAndReturn(Vector3 towerPosition, float duration)
        {
            isBeingTeleported = true;
            Vector3 start = transform.position;
            float elapsed = 0f;
            while (elapsed < duration && !isDead)
            {
                elapsed += Time.deltaTime;
                transform.position = Vector3.Lerp(start, towerPosition, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            if (!isDead)
            {
                Vector2 spawn = waypoints[0];
                transform.position = new Vector3(spawn.x, spawn.y, start.z);
                currentWaypointIndex = 0;
            }
            isBeingTeleported = false;
        }

        /// <summary>
        /// Đẩy quái lùi lại dọc theo chính tuyến đường đang đi.
        /// Trả về false nếu quái không còn di chuyển hoặc đường đi không hợp lệ.
        /// </summary>
        public Vector2 GetPathDirection(Vector2 position, int waypointIndex = -1)
        {
            int index = waypointIndex < 0 ? currentWaypointIndex : waypointIndex;
            for (int i = index; i < waypoints.Count; i++)
            {
                Vector2 direction = waypoints[i] - position;
                if (direction.sqrMagnitude > 0.0001f) return direction.normalized;
            }
            if (waypoints.Count > 1)
                return (waypoints[waypoints.Count - 1] - waypoints[waypoints.Count - 2]).normalized;
            return Vector2.down;
        }

        public bool TryGetPortalExit(float distance, out Vector2 position, out int nextWaypoint)
        {
            position = transform.position;
            nextWaypoint = currentWaypointIndex;
            if (isDead || isBeingTeleported || !isMoving || waypoints == null || waypoints.Count < 2)
                return false;

            while (nextWaypoint < waypoints.Count)
            {
                float length = Vector2.Distance(position, waypoints[nextWaypoint]);
                if (distance < length)
                {
                    position = Vector2.MoveTowards(position, waypoints[nextWaypoint], distance);
                    return true;
                }
                position = waypoints[nextWaypoint++];
                distance -= length;
            }
            // Near the exit, leave a short final walk so the portal does not skip base damage.
            if (waypoints.Count > 1)
            {
                Vector2 end = waypoints[waypoints.Count - 1];
                Vector2 previous = waypoints[waypoints.Count - 2];
                position = Vector2.MoveTowards(end, previous, Mathf.Min(0.5f, Vector2.Distance(previous, end) * 0.5f));
                nextWaypoint = waypoints.Count - 1;
                return Vector2.Distance(transform.position, position) > 0.75f;
            }
            return false;
        }

        public bool UsePortal(IReadOnlyList<Vector2> portalPath, Vector2 destination, int nextWaypoint,
            System.Action onArrived = null)
        {
            if (isDead || isBeingTeleported || !isMoving || IsCastingPortal ||
                !ReferenceEquals(waypoints, portalPath) || currentWaypointIndex > nextWaypoint)
                return false;
            StartCoroutine(TravelThroughPortal(destination, nextWaypoint, onArrived));
            return true;
        }

        private IEnumerator TravelThroughPortal(Vector2 destination, int nextWaypoint, System.Action onArrived)
        {
            isBeingTeleported = true;
            for (float t = 0f; t < 0.18f && !isDead; t += Time.deltaTime)
            {
                portalOpacity = 1f - Mathf.SmoothStep(0f, 1f, t / 0.18f);
                yield return null;
            }
            if (!isDead)
            {
                portalOpacity = 0f;
                transform.position = new Vector3(destination.x, destination.y, transform.position.z);
                currentWaypointIndex = nextWaypoint;
                onArrived?.Invoke();
                for (float t = 0f; t < 0.22f && !isDead; t += Time.deltaTime)
                {
                    portalOpacity = Mathf.SmoothStep(0f, 1f, t / 0.22f);
                    yield return null;
                }
            }
            portalOpacity = 1f;
            isBeingTeleported = false;
        }

        private void LateUpdate()
        {
            if (spriteRenderer == null) return;
            Color color = spriteRenderer.color;
            color.a = portalOpacity;
            spriteRenderer.color = color;
        }

        public bool TryPortalJump(float distance)
        {
            if (isDead || !isMoving || isBeingTeleported || Time.time < stunnedUntil || distance <= 0f)
                return false;

            Vector2 position = transform.position;
            int next = currentWaypointIndex;
            while (next < waypoints.Count)
            {
                Vector2 target = waypoints[next];
                float length = Vector2.Distance(position, target);
                if (distance < length)
                {
                    position = Vector2.MoveTowards(position, target, distance);
                    break;
                }
                position = target;
                distance -= length;
                next++;
            }
            // Let normal movement resolve the final waypoint and base damage.
            currentWaypointIndex = Mathf.Min(next, waypoints.Count - 1);
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            return true;
        }

        public bool TeleportBack(float distance)
        {
            if (isDead || !isMoving || distance <= 0f || waypoints == null || waypoints.Count < 2)
            {
                return false;
            }

            Vector2 rewoundPosition = transform.position;
            float remainingDistance = distance;

            // currentWaypointIndex là điểm quái đang tiến tới, vì vậy điểm ngay
            // phía sau nó nằm ở currentWaypointIndex - 1.
            int previousWaypointIndex = Mathf.Clamp(
                currentWaypointIndex - 1,
                0,
                waypoints.Count - 1
            );

            while (remainingDistance > 0.001f)
            {
                Vector2 previousWaypoint = waypoints[previousWaypointIndex];
                float distanceToWaypoint = Vector2.Distance(
                    rewoundPosition,
                    previousWaypoint
                );

                if (distanceToWaypoint > remainingDistance)
                {
                    rewoundPosition = Vector2.MoveTowards(
                        rewoundPosition,
                        previousWaypoint,
                        remainingDistance
                    );
                    remainingDistance = 0f;
                    break;
                }

                rewoundPosition = previousWaypoint;
                remainingDistance -= distanceToWaypoint;

                if (previousWaypointIndex == 0)
                {
                    break;
                }

                previousWaypointIndex--;
            }

            transform.position = new Vector3(
                rewoundPosition.x,
                rewoundPosition.y,
                transform.position.z
            );

            // Sau khi bị đẩy lùi, quái tiếp tục tiến về waypoint kế tiếp.
            currentWaypointIndex = Mathf.Min(
                previousWaypointIndex + 1,
                waypoints.Count - 1
            );

            return true;
        }

        private IEnumerator SlowCoroutine(float slowPercent, float duration)
        {
            currentSpeed = enemyData.moveSpeed * (1f - slowPercent);
            if (spriteRenderer != null) spriteRenderer.color = new Color(0.4f, 1f, 0.4f, 1f);

            yield return new WaitForSeconds(duration);

            currentSpeed = enemyData.moveSpeed;
            if (spriteRenderer != null && !isDead) spriteRenderer.color = Color.white;
        }

        private void Die()
        {
            if (isDead) return;
            isDead = true;
            isMoving = false;

            // Sinh hiệu ứng nổ khi chết nếu có gán prefab
            if (deathEffectPrefab != null)
            {
                Instantiate(deathEffectPrefab, transform.position, Quaternion.identity);
            }

            OnAnyEnemyDied?.Invoke(this);
            OnAnyEnemyRemoved?.Invoke();
            DetachHitEffects();
            Destroy(gameObject);
        }

        private void ReachGoal()
        {
            if (isDead) return;
            isDead = true;
            isMoving = false;

            OnAnyEnemyReachedGoal?.Invoke(enemyData.damageToBase);
            OnAnyEnemyRemoved?.Invoke();
            DetachHitEffects();
            Destroy(gameObject);
        }

        private void DetachHitEffects()
        {
            HitSparkEffect[] effects = GetComponentsInChildren<HitSparkEffect>();
            foreach (HitSparkEffect effect in effects)
                effect.DetachFromEnemy();
        }
    }
}
