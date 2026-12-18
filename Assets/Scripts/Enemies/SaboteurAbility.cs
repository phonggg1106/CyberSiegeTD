using UnityEngine;
using AnutoTD.Towers;

namespace AnutoTD.Enemies
{
    [RequireComponent(typeof(EnemyController))]
    public class SaboteurAbility : MonoBehaviour
    {
        [SerializeField] private float sabotageRadius = 1.8f;
        [SerializeField] private float disableDuration = 1.5f;
        [SerializeField] private float abilityCooldown = 7f;

        private float cooldown;

        private void Update()
        {
            cooldown -= Time.deltaTime;
            if (cooldown > 0f) return;

            TowerController target = FindClosestTower();
            if (target == null) return;

            target.DisableFor(disableDuration);
            cooldown = abilityCooldown;
        }

        private TowerController FindClosestTower()
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, sabotageRadius);
            TowerController closest = null;
            float closestDistance = float.MaxValue;

            foreach (Collider2D hit in hits)
            {
                TowerController tower = hit.GetComponent<TowerController>();
                if (tower == null) continue;

                float distance = Vector2.SqrMagnitude(tower.transform.position - transform.position);
                if (distance >= closestDistance) continue;

                closest = tower;
                closestDistance = distance;
            }

            return closest;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, sabotageRadius);
        }
    }
}
