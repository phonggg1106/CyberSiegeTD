using System.Collections.Generic;
using UnityEngine;
using AnutoTD.Enemies;
using AnutoTD.Data;

namespace AnutoTD.Combat
{
    [RequireComponent(typeof(CircleCollider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class Projectile : MonoBehaviour
    {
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

        [Header("Phân loại sát thương")]
        public DamageType damageType = DamageType.Physical;

        [Header("Cơ chế Mìn")]
        [Tooltip("Mìn dưới đất không thể tác động lên quái bay")]
        public bool isMine = false;

        [Header("Cơ chế Laser (Kéo dài Asset, Xuyên thấu)")]
        public bool isLaser = false;
        [Tooltip("Thời gian tia laser hiển thị trên màn hình trước khi biến mất")]
        public float laserDuration = 0.12f;
        [Tooltip("Tầm bắn xuyên thấu tối đa của tia laser (tính theo đơn vị Unity)")]
        public float laserRange = 10f;
        [Tooltip("Độ rộng vùng quét trúng mục tiêu của tia laser")]
        public float laserHitWidth = 0.25f;
        [Tooltip("Trục chiều dài của ảnh Laser trong Asset (Y nếu ảnh dọc, X nếu ảnh ngang)")]
        public bool assetPointsUp = true;

        [Header("Cơ chế Bouncing Laser")]
        public bool isBouncingLaser = false;
        [Min(1)] public int maxBounceTargets = 4;
        [Min(0.1f)] public float bounceRange = 2.5f;
        [Range(0.1f, 1f)] public float bounceDamageMultiplier = 0.8f;

        [Header("Cơ chế Teleporter")]
        public bool isTeleporter = false;
        [Min(0.1f)] public float teleportBackDistance = 3f;

        private Transform targetEnemy;
        private float damage = 25f;
        private float speed = 12f;
        private Vector3 moveDirection = Vector3.right;
        private bool hasHit = false;

        // Biến phục vụ hiệu ứng mờ dần của Asset Laser
        private float laserTimer = 0f;
        private SpriteRenderer laserSpriteRenderer;
        private Vector3 initialLaserScale;
        private Color initialLaserColor;

        private readonly HashSet<EnemyController> bouncedEnemies =
            new HashSet<EnemyController>();
        private int bounceHitCount = 0;

        public void Initialize(Transform target, float dmg, float spd)
        {
            targetEnemy = target;
            damage = dmg;
            speed = (spd > 0) ? spd : 12f;

            if (target != null)
            {
                moveDirection = (target.position - transform.position).normalized;
            }

            // Nếu là Laser: Kéo dài Asset và xử lý xuyên thấu tức thì
            if (isLaser)
            {
                Collider2D col = GetComponent<Collider2D>();
                if (col != null) col.enabled = false;

                FireLaser();
                Destroy(gameObject, laserDuration);
                return;
            }

            Destroy(gameObject, 4f);
        }

        private void Update()
        {
            if (isLaser)
            {
                UpdateLaserFade();
                return;
            }

            if (hasHit) return;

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

        private void FireLaser()
        {
            // 1. Lưu điểm xuất phát tại nòng súng để quét sát thương
            Vector3 muzzlePos = transform.position;

            // 2. Xoay Asset theo hướng bắn
            float angle = Mathf.Atan2(moveDirection.y, moveDirection.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, 0, angle + rotationOffset);

            // 3. Kéo dài Sprite Asset và dịch tâm ra phía trước để không bị giãn ngược về sau
            laserSpriteRenderer = GetComponent<SpriteRenderer>();
            if (laserSpriteRenderer != null && laserSpriteRenderer.sprite != null)
            {
                laserSpriteRenderer.enabled = true;
                initialLaserColor = laserSpriteRenderer.color;

                Vector2 spriteSize = laserSpriteRenderer.sprite.bounds.size;
                Vector3 currentScale = transform.localScale;

                if (assetPointsUp)
                {
                    float scaleY = (spriteSize.y > 0) ? (laserRange / spriteSize.y) : laserRange;
                    transform.localScale = new Vector3(currentScale.x, scaleY, currentScale.z);
                }
                else
                {
                    float scaleX = (spriteSize.x > 0) ? (laserRange / spriteSize.x) : laserRange;
                    transform.localScale = new Vector3(scaleX, currentScale.y, currentScale.z);
                }

                // Dịch chuyển vị trí tia laser tiến lên nửa đoạn đường (bù trừ cho Pivot nằm ở Center)
                transform.position = muzzlePos + moveDirection * (laserRange * 0.5f);

                initialLaserScale = transform.localScale;
            }

            // 4. Quét xuyên thấu bắt đầu từ đúng nòng súng (muzzlePos)
            RaycastHit2D[] hits = Physics2D.CircleCastAll(muzzlePos, laserHitWidth * 0.5f, moveDirection, laserRange);
            HashSet<EnemyController> hitEnemies = new HashSet<EnemyController>();

            foreach (var hit in hits)
            {
                if (hit.collider == null) continue;

                EnemyController enemy = hit.collider.GetComponent<EnemyController>();
                if (enemy != null && !enemy.IsDead && hitEnemies.Add(enemy))
                {
                    enemy.TakeDamage(damage, damageType);

                    if (isGlue)
                    {
                        enemy.ApplySlow(slowPercent, slowDuration);
                    }

                    if (hitEffectPrefab != null)
                    {
                        Instantiate(hitEffectPrefab, hit.point, Quaternion.identity);
                    }
                }
            }
        }

        private void UpdateLaserFade()
        {
            if (laserSpriteRenderer == null) return;

            laserTimer += Time.deltaTime;
            float progress = Mathf.Clamp01(laserTimer / laserDuration);

            // Thu hẹp bề ngang của Asset (giữ nguyên chiều dài laserRange) và mờ dần Alpha
            Vector3 newScale = initialLaserScale;
            if (assetPointsUp)
                newScale.x = Mathf.Lerp(initialLaserScale.x, 0f, progress);
            else
                newScale.y = Mathf.Lerp(initialLaserScale.y, 0f, progress);

            transform.localScale = newScale;

            Color fadeColor = initialLaserColor;
            fadeColor.a = Mathf.Lerp(initialLaserColor.a, 0f, progress);
            laserSpriteRenderer.color = fadeColor;
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (isLaser || hasHit) return;

            EnemyController enemy = collision.GetComponentInParent<EnemyController>();
            if (enemy != null)
            {
                if (isMine && enemy.IsFlying) return;
                if (isBouncingLaser && bouncedEnemies.Contains(enemy)) return;
                HitTarget(enemy);
            }
        }

        private void HitTarget(EnemyController directTarget)
        {
            if (isBouncingLaser)
            {
                HitBouncingTarget(directTarget);
                return;
            }

            if (hasHit) return;
            hasHit = true;

            if (hitEffectPrefab != null)
            {
                Instantiate(hitEffectPrefab, transform.position, Quaternion.identity);
            }

            if (isAOE)
            {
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
                        directTarget.ApplySlow(slowPercent, slowDuration);
                    }

                    if (isTeleporter && !directTarget.IsDead)
                    {
                        directTarget.TeleportBack(teleportBackDistance);
                    }
                }
            }

            Destroy(gameObject);
        }

        private void HitBouncingTarget(EnemyController directTarget)
        {
            if (hasHit || directTarget == null || directTarget.IsDead)
            {
                return;
            }

            if (!bouncedEnemies.Add(directTarget))
            {
                return;
            }

            Vector3 impactPosition = directTarget.transform.position;

            if (hitEffectPrefab != null)
            {
                Instantiate(hitEffectPrefab, impactPosition, Quaternion.identity);
            }

            directTarget.TakeDamage(damage, damageType);
            bounceHitCount++;

            if (bounceHitCount >= maxBounceTargets)
            {
                hasHit = true;
                Destroy(gameObject);
                return;
            }

            EnemyController nextTarget = FindNearestBounceTarget(impactPosition);
            if (nextTarget == null)
            {
                hasHit = true;
                Destroy(gameObject);
                return;
            }

            transform.position = impactPosition;
            damage *= bounceDamageMultiplier;
            targetEnemy = nextTarget.transform;
            moveDirection = (targetEnemy.position - transform.position).normalized;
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

                if (enemy == null || enemy.IsDead || bouncedEnemies.Contains(enemy))
                {
                    continue;
                }

                float sqrDistance = (
                    enemy.transform.position - origin
                ).sqrMagnitude;

                if (sqrDistance < nearestSqrDistance)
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
