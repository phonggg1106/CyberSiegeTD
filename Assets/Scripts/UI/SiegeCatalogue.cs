using AnutoTD.Data;
using UnityEngine;

namespace AnutoTD.UI
{
    // References the same data assets as the tower cards, prefabs and wave spawner.
    public sealed class SiegeCatalogue : ScriptableObject
    {
        [SerializeField] private TowerDataSO[] towers;
        [SerializeField] private EnemyDataSO[] enemies;
        [SerializeField] private string[] iconKeys;
        public int TowerCount => towers.Length;
        public int EnemyCount => enemies.Length;
        public TowerDataSO Tower(int index) => index >= 0 && index < towers.Length ? towers[index] : null;
        public EnemyDataSO Enemy(int index) => index >= 0 && index < enemies.Length ? enemies[index] : null;
        public int IconIndex(string key) => System.Array.IndexOf(iconKeys, key);
    }
}
