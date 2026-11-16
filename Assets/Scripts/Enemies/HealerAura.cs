using System.Collections;
using UnityEngine;

namespace AnutoTD.Enemies
{
    [RequireComponent(typeof(EnemyController))]
    public class HealerAura : MonoBehaviour
    {
        [SerializeField] private float healRadius = 2.4f;
        [SerializeField] private float healAmount = 25f;
        [SerializeField] private float healInterval = 2f;

        private EnemyController owner;

        private void Awake()
        {
            owner = GetComponent<EnemyController>();
        }

        private void OnEnable()
        {
            StartCoroutine(HealLoop());
        }

        private IEnumerator HealLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(healInterval);

                if (owner == null || owner.IsDead) continue;

                Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, healRadius);
                foreach (Collider2D hit in hits)
                {
                    EnemyController ally = hit.GetComponent<EnemyController>();
                    if (ally == null || ally == owner || ally.IsDead) continue;
                    ally.Heal(healAmount);
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, healRadius);
        }
    }
}
