using System;
using UnityEngine;
using AnutoTD.Enemies;

namespace AnutoTD.UI
{
    public class EmpLockEffect : MonoBehaviour
    {
        private static Sprite[] frames;
        private SpriteRenderer visual;
        private float elapsed;
        private float duration;

        public static void Attach(EnemyController enemy, float duration)
        {
            if (enemy == null) return;
            if (frames == null)
            {
                frames = Resources.LoadAll<Sprite>("Abilities/teleport_effect");
                Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
            }
            if (frames.Length == 0) return;

            SpriteRenderer enemyVisual = enemy.GetComponentInChildren<SpriteRenderer>();
            if (enemyVisual == null) return;
            EmpLockEffect existing = enemy.GetComponentInChildren<EmpLockEffect>();
            if (existing != null)
            {
                existing.elapsed = 0f;
                existing.duration = duration;
                return;
            }

            GameObject go = new GameObject("EMP_Lock");
            go.transform.position = enemyVisual.bounds.center;
            go.transform.SetParent(enemyVisual.transform, true);
            EmpLockEffect effect = go.AddComponent<EmpLockEffect>();
            effect.duration = duration;
            effect.visual = go.AddComponent<SpriteRenderer>();
            effect.visual.sprite = frames[0];
            effect.visual.sortingOrder = 108;
            float size = Mathf.Clamp(enemyVisual.bounds.size.x * 1.15f, 0.75f, 1.55f);
            go.transform.localScale = Vector3.one * (size / frames[0].bounds.size.x);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= duration)
            {
                Destroy(gameObject);
                return;
            }
            visual.sprite = frames[(int)(elapsed * 10f) % frames.Length];
            float alpha = 0.7f + Mathf.Sin(elapsed * 12f) * 0.15f;
            visual.color = new Color(0.65f, 0.9f, 1f, alpha);
            transform.Rotate(0f, 0f, 35f * Time.deltaTime);
        }
    }
}
