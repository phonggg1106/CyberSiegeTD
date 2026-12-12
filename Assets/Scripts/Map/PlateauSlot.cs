using UnityEngine;
using AnutoTD.Towers;

namespace AnutoTD.Map
{
    [RequireComponent(typeof(CircleCollider2D))]
    public class PlateauSlot : MonoBehaviour
    {
        [Header("Trạng thái")]
        public bool isOccupied = false;
        public GameObject currentTower = null;
        public bool IsEventLocked { get; private set; }
        private GameObject lockMarker;
        private Material lockMaterial;

        public void SetEventLocked(bool locked)
        {
            IsEventLocked = locked;
            if (currentTower != null)
            {
                TowerController tower = currentTower.GetComponent<TowerController>();
                if (tower != null) tower.RefreshOperationalVisual();
            }
            if (locked && lockMarker == null)
            {
                lockMarker = new GameObject("WaveLockMarker");
                lockMarker.transform.SetParent(transform, false);
                lockMaterial = new Material(Shader.Find("Sprites/Default"));
                for (int i = 0; i < 3; i++)
                {
                    var part = new GameObject(i == 0 ? "Ring" : "Cross");
                    part.transform.SetParent(lockMarker.transform, false);
                    var line = part.AddComponent<LineRenderer>();
                    line.useWorldSpace = false;
                    line.sharedMaterial = lockMaterial;
                    line.sortingOrder = 25;
                    line.startWidth = line.endWidth = 0.045f;
                    line.startColor = line.endColor = new Color(1f, 0.35f, 0.2f, 0.85f);
                    line.loop = i == 0;
                    line.positionCount = i == 0 ? 32 : 2;
                    for (int p = 0; p < line.positionCount; p++)
                    {
                        float angle = p * Mathf.PI * 2f / 32f;
                        line.SetPosition(p, i == 0
                            ? new Vector3(Mathf.Cos(angle) * 0.36f, Mathf.Sin(angle) * 0.36f, -0.1f)
                            : new Vector3(p == 0 ? -0.21f : 0.21f,
                                (p == 0 ? -0.21f : 0.21f) * (i == 1 ? 1f : -1f), -0.1f));
                    }
                }
            }
            if (lockMarker != null) lockMarker.SetActive(locked);
        }

        private void OnDestroy()
        {
            if (lockMaterial != null) Destroy(lockMaterial);
        }

        private void Awake()
        {
            CircleCollider2D col = GetComponent<CircleCollider2D>();
            if (col != null) col.isTrigger = true;
        }

        public void PlaceTower(GameObject tower)
        {
            if (tower == null) return;

            currentTower = tower;
            isOccupied = true;
            tower.transform.position = transform.position;

            // Báo cho tháp biết nó đang đứng trên bệ này
            TowerController tc = tower.GetComponent<TowerController>();
            if (tc != null) tc.SetPlateau(this);
        }

        public void ReplaceTower(GameObject upgradedTower)
        {
            PlaceTower(upgradedTower);
        }

        public void ClearTower()
        {
            currentTower = null;
            isOccupied = false;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = isOccupied ? Color.red : Color.cyan;
            Gizmos.DrawWireSphere(transform.position, 0.4f);
        }
    }
}
