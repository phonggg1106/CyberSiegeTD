using System.Collections;
using UnityEngine;
using AnutoTD.Towers;

namespace AnutoTD.Enemies
{
    [RequireComponent(typeof(EnemyController))]
    public class BossEmpAbility : MonoBehaviour
    {
        [SerializeField] private float empRadius = 4.5f;
        [SerializeField] private float disableDuration = 2.5f;
        [SerializeField] private float initialDelay = 3f;
        [SerializeField] private float empInterval = 7f;

        private IEnumerator Start()
        {
            yield return new WaitForSeconds(initialDelay);

            while (true)
            {
                EmitEmp();
                yield return new WaitForSeconds(empInterval);
            }
        }

        private void EmitEmp()
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, empRadius);
            foreach (Collider2D hit in hits)
            {
                TowerController tower = hit.GetComponent<TowerController>();
                if (tower != null) tower.DisableFor(disableDuration);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, empRadius);
        }
    }
}
