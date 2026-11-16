using System.Collections;
using UnityEngine;
using AnutoTD.Towers;

namespace AnutoTD.Enemies
{
    [RequireComponent(typeof(EnemyController))]
    public class WitchStormAbility : MonoBehaviour
    {
        [SerializeField] private float initialDelay = 4f;
        [SerializeField] private float stormInterval = 9f;
        [SerializeField] private float towerDisableDuration = 2f;

        private IEnumerator Start()
        {
            yield return new WaitForSeconds(initialDelay);

            while (true)
            {
                CastStorm();
                yield return new WaitForSeconds(stormInterval);
            }
        }

        private void CastStorm()
        {
            TowerController[] towers = FindObjectsByType<TowerController>(FindObjectsSortMode.None);
            foreach (TowerController tower in towers)
            {
                tower.DisableFor(towerDisableDuration);
            }
        }
    }
}
