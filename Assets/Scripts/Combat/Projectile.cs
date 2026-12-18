using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using AnutoTD.Enemies;
using AnutoTD.Data;

namespace AnutoTD.Combat
{
    [RequireComponent(typeof(CircleCollider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class Projectile : MonoBehaviour
    {
        private static readonly HashSet<Projectile> ActiveMines = new HashSet<Projectile>();
        private static readonly HashSet<Projectile> ActiveGluePatches = new HashSet<Projectile>();
        public static int ActiveMineCount => ActiveMines.Count;
        public static int ActiveGlueCount => ActiveGluePatches.Count;
        public static bool IsMineNear(Vector3 position, float radius)
        {
            foreach (Projectile mine in ActiveMines)
                if (mine != null && Vector2.Distance(mine.mineLandingPosition, position) < radius)
                    return true;
            return false;
        }
        public static bool IsGlueNear(Vector3 position, float radius)
        {
            foreach (Projectile patch in ActiveGluePatches)
                if (patch != null && Vector2.Distance(patch.mineLandingPosition, position) < radius)
                    return true;
            return false;
        }
        [Header("Góc bù trừ nòng đạn")]
        public float rotationOffset = -90f;

        [Header("Hiệu ứng va chạm (Tùy chọn)")]
        [SerializeField] private GameObject hitEffectPrefab;

        [Header("Cơ chế Nổ Lan Diện Rộng (Mortar)")]
        public bool isAOE = false;
        public float aoeRadius = 1.5f;

        [Header("Cơ chế Làm Chậm (Glue Gun)")]
        public bool isGlue = false;
        [Range(0.1f, 0.9f)] public float slowPercent = 0.5f;
        public float slowDuration = 2.5f;
        private float EffectiveSlowDuration => slowDuration * (AnutoTD.Core.RunUpgradeManager.Instance != null
            ? AnutoTD.Core.RunUpgradeManager.Instance.GlueDurationMultiplier : 1f);

        [Header("Phân loại sát thương")]
        public DamageType damageType = DamageType.Physical;

        [Header("Cơ chế Mìn")]
        [Tooltip("Mìn dưới đất không thể tác động lên quái bay")]
        public bool isMine = false;
        public bool isGroundGlue = false;
        [Min(0.1f)] public float glueLifetime = 5f;

        [Header("Cơ chế Laser (Kéo dài Asset, Xuyên thấu)")]
        public bool isLaser = false;
        [Tooltip("Thời gian tia laser hiển thị trên màn hình trước khi biến mất")]
        public float laserDuration = 0.12f;
        [Tooltip("Tầm bắn xuyên thấu tối đa của tia laser (tính theo đơn vị Unity)")]
        public float laserRange = 10f;
        [Tooltip("Độ rộng vùng quét trúng mục tiêu của tia laser")]
        public float laserHitWidth = 0.25f;
        [SerializeField, Min(0.01f)] private float beamHeight = 0.12f;

        [Header("Cơ chế Bouncing Laser")]
        public bool isBouncingLaser = false;
        [Min(1)] public int maxBounceTargets = 4;
        [Min(0.1f)] public float bounceRange = 2.5f;
        [Range(0.1f, 1f)] public float bounceDamageMultiplier = 0.8f;

        [Header("Cơ chế Teleporter")]
        public bool isTeleporter = false;
        [Min(0.1f)] public float teleportBackDistance = 3f;

        private Transform targetEnemy;
        private Vector3 sourceTowerPosition;
        private float damage = 25f;
        private float speed = 12f;
        private Vector3 moveDirection = Vector3.right;
        private bool hasHit = false;

        private float laserTimer;
        private SpriteRenderer[] beamSegments;
        private readonly HashSet<EnemyController> bouncedEnemies = new HashSet<EnemyController>();
        private Vector3 mineLandingPosition;
        private bool mineLanded;

        public void LaunchMine(Vector3 landingPosition, float dmg, float delay)
        {
            LaunchGround(landingPosition, dmg, delay, false);
        }

        public void LaunchGlue(Vector3 landingPosition, float delay)
        {
            LaunchGround(landingPosition, 0f, delay, true);
        }

        private void LaunchGround(Vector3 landingPosition, float dmg, float delay, bool glue)
        {
            damage = dmg;
            hasHit = false;
            mineLanded = false;
            mineLandingPosition = landingPosition;
            if (glue) ActiveGluePatches.Add(this);
            else ActiveMines.Add(this);
            CircleCollider2D collider = GetComponent<CircleCollider2D>();
            if (collider != null) collider.enabled = false;
            StartCoroutine(ScatterMine(delay));
        }

        private IEnumerator ScatterMine(float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            Vector3 start = transform.position;
            const float travelTime = 0.45f;
            float elapsed = 0f;
            while (elapsed < travelTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / travelTime);
                transform.position = Vector3.Lerp(start, mineLandingPosition, t) +
                    Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.65f);
                yield return null;
            }

            transform.position = mineLandingPosition;
            mineLanded = true;
            if (isGroundGlue)
            {
                SpriteRenderer visual = GetComponent<SpriteRenderer>();
                if (visual != null)
                {
                    Color color = visual.color;
                    color.a = 0.55f;
                    visual.color = color;
                    visual.sortingOrder = 2;
                }
                Destroy(gameObject, glueLifetime);
            }
            CircleCollider2D collider = GetComponent<CircleCollider2D>();
            if (collider != null) collider.enabled = true;
        }

        private void OnDestroy()
        {
            ActiveMines.Remove(this);
            ActiveGluePatches.Remove(this);
        }

        public void Initialize(Transform target, float dmg, float spd, Vector3 towerPosition, float towerRange)
        {
            targetEnemy = target;
            sourceTowerPosition = towerPosition;
            damage = dmg;
            speed = (spd > 0) ? spd : 12f;

            if (target != null)
            {
                moveDirection = (target.position - transform.position).normalized;
            }

            if (isLaser || isBouncingLaser)
            {
                GetComponent<CircleCollider2D>().enabled = false;
                var sprite = GetComponent<SpriteRenderer>();
                if (sprite != null) sprite.enabled = false;
                if (target == null) { Destroy(gameObject); return; }

                var points = new List<Vector3> { transform.position };
                if (isBouncingLaser)
                    FireChain(target.GetComponentInParent<EnemyController>(), points);
                else
                    FireLaser(points, towerRange);

                if (points.Count < 2) { Destroy(gameObject); return; }
                if (sprite == null || sprite.sprite == null) { Destroy(gameObject); return; }
                transform.localScale = Vector3.one;
                transform.rotation = Quaternion.identity;
                beamSegments = new SpriteRenderer[points.Count - 1];
                for (int i = 0; i < beamSegments.Length; i++)
                    beamSegments[i] = CreateBeam(sprite, points[i], points[i + 1]);
                UpdateLaserFade();
                Destroy(gameObject, laserDuration);
                return;
            }

            if (!isMine && !isGroundGlue) Destroy(gameObject, 4f);
        }

        private void Update()
        {
            if (isMine || isGroundGlue) return;
            if (isLaser || isBouncingLaser)
            {
                UpdateLaserFade();
                return;
            }

            if (hasHit) return;

            if (isTeleporter && (targetEnemy == null ||
                targetEnemy.GetComponentInParent<EnemyController>()?.IsBeingTeleported == true))
            {
                Destroy(gameObject);
                return;
            }

            if (targetEnemy != null)
            {
                moveDirection = (targetEnemy.position - transform.position).normalized;

                if (Vector2.Distance(transform.position, targetEnemy.position) < 0.25f)
                {
                    HitTarget(targetEnemy.GetComponentInParent<EnemyController>());
                    return;
                }
            }

            transform.position += moveDirection * speed * Time.deltaTime;

            float angle = Mathf.Atan2(moveDirection.y, moveDirection.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, 0, angle + rotationOffset);
        }

        private void FireLaser(List<Vector3> points, float towerRange)
        {
            Vector2 origin = transform.position;
            Vector2 direction = ((Vector2)targetEnemy.position - origin).normalized;
            if (direction == Vector2.zero) direction = Vector2.right;
            // Intersect the muzzle ray with the tower's current range circle, including fog.
            Vector2 offset = origin - (Vector2)sourceTowerPosition;
            float along = Vector2.Dot(offset, direction);
            float edge = Mathf.Sqrt(Mathf.Max(0f, along * along + towerRange * towerRange - offset.sqrMagnitude)) - along;
            float reach = Mathf.Clamp(edge, 0f, laserRange);
            float end = 0f;
            foreach (var hit in Physics2D.CircleCastAll(origin, laserHitWidth * 0.5f, direction, reach))
            {
                var enemy = hit.collider.GetComponentInParent<EnemyController>();
                if (enemy == null || enemy.IsDead || enemy.IsBeingTeleported) continue;
                Vector2 center = enemy.transform.position;
                float distance = Vector2.Dot(center - origin, direction);
                if (distance < 0f || Vector2.Distance(center, sourceTowerPosition) > towerRange ||
                    !bouncedEnemies.Add(enemy)) continue;
                end = Mathf.Max(end, Mathf.Min(distance, reach));
                enemy.TakeDamage(damage, damageType);
                if (isGlue) enemy.ApplySlow(slowPercent, EffectiveSlowDuration);
            }
            if (end > 0f) points.Add(origin + direction * end);
        }

        private void FireChain(EnemyController enemy, List<Vector3> points)
        {
            for (int i = 0; i < maxBounceTargets && enemy != null; i++)
            {
                if (enemy.IsDead || enemy.IsBeingTeleported || !bouncedEnemies.Add(enemy)) break;
                Vector3 impact = enemy.transform.position;
                points.Add(impact);
                enemy.TakeDamage(damage, damageType);
                if (i + 1 >= maxBounceTargets) break;
                damage *= bounceDamageMultiplier;
                enemy = FindNearestBounceTarget(impact);
            }
        }

        private SpriteRenderer CreateBeam(SpriteRenderer source, Vector3 start, Vector3 end)
        {
            var segment = new GameObject("LaserSegment").AddComponent<SpriteRenderer>();
            segment.sprite = source.sprite;
            segment.sharedMaterial = source.sharedMaterial;
            segment.sortingLayerID = source.sortingLayerID;
            segment.sortingOrder = source.sortingOrder;
            Vector2 delta = end - start;
            Vector2 size = source.sprite.bounds.size;
            var layer = segment.transform;
            layer.SetParent(transform, false);
            layer.position = (start + end) * 0.5f;
            layer.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            layer.localScale = new Vector3(delta.magnitude / size.x, beamHeight / size.y, 1f);
            return segment;
        }

        private void UpdateLaserFade()
        {
            if (beamSegments == null) return;
            float t = Mathf.Clamp01(laserTimer / Mathf.Max(0.01f, laserDuration));
            laserTimer += Time.deltaTime;
            float strength = Mathf.SmoothStep(0.08f, 1f, t / 0.22f) *
                (1f - Mathf.SmoothStep(0f, 1f, (t - 0.38f) / 0.62f));
            foreach (var segment in beamSegments)
                segment.color = new Color(1f, 1f, 1f, 0.78f * strength);
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (isLaser || isBouncingLaser || hasHit || ((isMine || isGroundGlue) && !mineLanded)) return;

            EnemyController enemy = collision.GetComponentInParent<EnemyController>();
            if (enemy != null)
            {
                if (isGroundGlue)
                {
                    if (!enemy.IsDead && !enemy.IsFlying) enemy.ApplySlow(slowPercent, EffectiveSlowDuration);
                    return;
                }
                if (isTeleporter && enemy.transform != targetEnemy) return;
                if (isTeleporter && enemy.IsBeingTeleported)
                {
                    Destroy(gameObject);
                    return;
                }
                if (isMine && enemy.IsFlying) return;
                HitTarget(enemy);
            }
        }

        private void HitTarget(EnemyController directTarget)
        {
            if (hasHit) return;
            hasHit = true;

            if (isAOE) AnutoTD.Core.GameAudio.PlayEffect(11, 0.45f);

            if (isTeleporter)
            {
                // Unity chỉ hủy object ở cuối frame; tắt hình và collider ngay lúc trúng.
                SpriteRenderer visual = GetComponent<SpriteRenderer>();
                if (visual != null) visual.enabled = false;
                Collider2D collider = GetComponent<Collider2D>();
                if (collider != null) collider.enabled = false;
            }

            if (!isTeleporter)
            {
                SpawnHitEffect(isAOE ? null : directTarget, transform.position);
            }

            if (isAOE)
            {
                BlastRadiusEffect.Show(transform.position, aoeRadius);
                Collider2D[] hitColliders = Physics2D.OverlapCircleAll(transform.position, aoeRadius);
                foreach (var col in hitColliders)
                {
                    EnemyController enemy = col.GetComponent<EnemyController>();
                    if (enemy == null) continue;
                    if (isMine && enemy.IsFlying) continue;
                    enemy.TakeDamage(damage, damageType);
                }
            }
            else
            {
                if (directTarget != null)
                {
                    directTarget.TakeDamage(damage, damageType);
                    if (isGlue)
                    {
                        directTarget.ApplySlow(slowPercent, EffectiveSlowDuration);
                    }

                    if (isTeleporter && !directTarget.IsDead)
                    {
                        directTarget.PullToTowerAndReturn(sourceTowerPosition, 0.65f);
                    }
                }
            }

            Destroy(gameObject);
        }

        private void SpawnHitEffect(EnemyController enemy, Vector3 fallbackPosition)
        {
            if (hitEffectPrefab == null) return;

            SpriteRenderer enemyVisual = enemy != null
                ? enemy.GetComponentInChildren<SpriteRenderer>()
                : null;
            Vector3 impactPosition = enemyVisual != null
                ? enemyVisual.bounds.center
                : enemy != null ? enemy.transform.position : fallbackPosition;

            GameObject effect = Instantiate(hitEffectPrefab, impactPosition, Quaternion.identity);
            HitSparkEffect spark = effect.GetComponent<HitSparkEffect>();
            if (spark != null && enemyVisual != null)
                spark.AttachToEnemy(enemyVisual);
        }

        private EnemyController FindNearestBounceTarget(Vector3 origin)
        {
            Collider2D[] nearbyColliders = Physics2D.OverlapCircleAll(
                origin,
                bounceRange
            );

            EnemyController nearestEnemy = null;
            float nearestSqrDistance = float.MaxValue;

            foreach (Collider2D nearbyCollider in nearbyColliders)
            {
                if (nearbyCollider == null) continue;

                EnemyController enemy =
                    nearbyCollider.GetComponentInParent<EnemyController>();

                if (enemy == null || enemy.IsDead || enemy.IsBeingTeleported || bouncedEnemies.Contains(enemy))
                {
                    continue;
                }

                float sqrDistance = (
                    enemy.transform.position - origin
                ).sqrMagnitude;

                if (sqrDistance <= bounceRange * bounceRange && sqrDistance < nearestSqrDistance)
                {
                    nearestSqrDistance = sqrDistance;
                    nearestEnemy = enemy;
                }
            }

            return nearestEnemy;
        }

        private void OnDrawGizmosSelected()
        {
            if (isAOE)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(transform.position, aoeRadius);
            }

            if (isLaser)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawRay(transform.position, moveDirection * laserRange);
            }

            if (isBouncingLaser)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawWireSphere(transform.position, bounceRange);
            }
        }
    }
}
