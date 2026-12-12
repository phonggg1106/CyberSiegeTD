using UnityEngine;

namespace AnutoTD.Enemies
{
    [DisallowMultipleComponent]
    public sealed class EnemyHealthBar : MonoBehaviour
    {
        private static Sprite barSprite;
        private EnemyController enemy;
        private SpriteRenderer body;
        private Transform bar;
        private Transform fill;
        private SpriteRenderer frameRenderer;
        private SpriteRenderer fillRenderer;

        private void Awake()
        {
            enemy = GetComponent<EnemyController>();
            body = GetComponentInChildren<SpriteRenderer>();

            if (barSprite == null)
            {
                // A shared solid sprite keeps all health bars crisp at any size.
                barSprite = Sprite.Create(Texture2D.whiteTexture,
                    new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
                    new Vector2(0f, 0.5f), Texture2D.whiteTexture.width);
                barSprite.name = "EnemyHealthBarSolid";
            }

            bar = new GameObject("EnemyHealthBar").transform;
            bar.SetParent(transform, false);
            frameRenderer = CreateStrip("Frame", bar, new Color(0.08f, 0.025f, 0.03f));
            frameRenderer.transform.localPosition = new Vector3(-0.38f, 0f, 0f);
            frameRenderer.transform.localScale = new Vector3(0.76f, 0.12f, 1f);

            fillRenderer = CreateStrip("RedFill", bar, new Color(0.95f, 0.08f, 0.12f));
            fill = fillRenderer.transform;
            fill.localPosition = new Vector3(-0.35f, 0f, -0.01f);
        }

        private static SpriteRenderer CreateStrip(string name, Transform parent, Color color)
        {
            GameObject strip = new GameObject(name, typeof(SpriteRenderer));
            strip.transform.SetParent(parent, false);
            SpriteRenderer renderer = strip.GetComponent<SpriteRenderer>();
            renderer.sprite = barSprite;
            renderer.color = color;
            return renderer;
        }

        private void LateUpdate()
        {
            bool visible = AnutoTD.Core.GamePreferences.ShowEnemyHealth &&
                enemy != null && !enemy.IsDead && enemy.MaxHealth > 0f;
            bar.gameObject.SetActive(visible);
            if (!visible) return;

            // Keep the bar horizontal and at a steady world size while the enemy
            // rotates, flashes, changes scale, or is pulled by a teleport tower.
            bar.rotation = Quaternion.identity;
            Vector3 scale = transform.lossyScale;
            bar.localScale = new Vector3(
                1f / Mathf.Max(0.001f, Mathf.Abs(scale.x)),
                1f / Mathf.Max(0.001f, Mathf.Abs(scale.y)), 1f);
            bar.position = body != null
                ? new Vector3(body.bounds.center.x, body.bounds.max.y + 0.14f, transform.position.z)
                : transform.position + Vector3.up * 0.6f;

            float ratio = Mathf.Clamp01(enemy.CurrentHealth / enemy.MaxHealth);
            fill.localScale = new Vector3(0.7f * ratio, 0.065f, 1f);
            if (body != null)
            {
                frameRenderer.sortingLayerID = fillRenderer.sortingLayerID = body.sortingLayerID;
                frameRenderer.sortingOrder = body.sortingOrder + 100;
                fillRenderer.sortingOrder = frameRenderer.sortingOrder + 1;
            }
        }
    }
}
