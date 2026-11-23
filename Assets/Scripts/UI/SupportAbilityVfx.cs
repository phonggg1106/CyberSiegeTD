using System;
using UnityEngine;

namespace AnutoTD.UI
{
    public class SupportAbilityVfx : MonoBehaviour
    {
        private LineRenderer outer;
        private LineRenderer inner;
        private LineRenderer descent;
        private SpriteRenderer missile;
        private SpriteRenderer explosionSprite;
        private static Sprite[] rocketFrames;
        private static Sprite[] explosionFrames;
        private float radius;
        private float duration;
        private float elapsed;
        private bool persistent;
        private bool marker;
        private bool explosion;
        private Color color;

        public static SupportAbilityVfx Create(Vector3 position, float radius, Color color,
            float duration, bool persistent = false, bool marker = false, Transform parent = null)
        {
            GameObject go = new GameObject("SupportAbilityEffect");
            go.transform.position = position;
            if (parent != null) go.transform.SetParent(parent, true);
            SupportAbilityVfx effect = go.AddComponent<SupportAbilityVfx>();
            effect.radius = radius;
            effect.color = color;
            effect.duration = duration;
            effect.persistent = persistent;
            effect.marker = marker;
            effect.outer = effect.MakeRing("OuterRing", 0.065f);
            effect.inner = effect.MakeRing("InnerRing", 0.025f);
            if (marker)
            {
                effect.descent = effect.MakeDescent();
                effect.missile = effect.MakeMissile();
            }
            effect.Draw(0f);
            return effect;
        }

        public static SupportAbilityVfx CreateExplosion(Vector3 position, float radius,
            Color color, float duration)
        {
            SupportAbilityVfx effect = Create(position, radius, color, duration);
            effect.explosion = true;
            effect.explosionSprite = effect.MakeExplosionSprite();
            effect.Draw(0f);
            return effect;
        }

        private SpriteRenderer MakeExplosionSprite()
        {
            if (explosionFrames == null)
            {
                explosionFrames = Resources.LoadAll<Sprite>("Abilities/AirstrikeExplosion");
                Array.Sort(explosionFrames,
                    (a, b) => string.CompareOrdinal(a.name, b.name));
            }
            if (explosionFrames.Length == 0) return null;

            GameObject go = new GameObject("AirstrikeImpact");
            go.transform.SetParent(transform, false);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = explosionFrames[0];
            renderer.sortingOrder = 107;
            return renderer;
        }

        private LineRenderer MakeRing(string name, float width)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            LineRenderer line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 48;
            line.widthMultiplier = width;
            line.material = new Material(Shader.Find("Sprites/Default"));
            line.sortingOrder = 105;
            return line;
        }

        private LineRenderer MakeDescent()
        {
            GameObject go = new GameObject("IncomingStrike");
            go.transform.SetParent(transform, false);
            LineRenderer line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = 2;
            line.widthMultiplier = 0.14f;
            line.material = new Material(Shader.Find("Sprites/Default"));
            line.sortingOrder = 106;
            return line;
        }

        private SpriteRenderer MakeMissile()
        {
            if (rocketFrames == null)
            {
                rocketFrames = Resources.LoadAll<Sprite>("Abilities/rocket");
                Array.Sort(rocketFrames, (a, b) => string.CompareOrdinal(a.name, b.name));
            }
            if (rocketFrames.Length == 0) return null;
            GameObject go = new GameObject("AirstrikeRocket");
            go.transform.SetParent(transform, false);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            go.transform.localScale = Vector3.one *
                (0.4f / rocketFrames[0].bounds.size.x);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = rocketFrames[0];
            renderer.sortingOrder = 107;
            return renderer;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= duration)
            {
                Destroy(gameObject);
                return;
            }
            Draw(Mathf.Clamp01(elapsed / duration));
        }

        private void Draw(float t)
        {
            float scale = marker || persistent ? 1f : Mathf.Lerp(0.12f, 1f, t);
            float pulse = persistent ? 1f + Mathf.Sin(elapsed * 8f) * 0.07f : 1f;
            float alpha = persistent || marker ? 0.7f : (1f - t) * 0.95f;
            SetRing(outer, radius * scale * pulse, new Color(color.r, color.g, color.b, alpha));
            SetRing(inner, radius * scale * pulse * 0.78f,
                new Color(1f, 1f, 1f, alpha * 0.45f));
            if (descent != null)
            {
                float height = Mathf.Lerp(3.8f, 0f, t);
                descent.SetPosition(0, new Vector3(0f, height + 0.9f, 0f));
                descent.SetPosition(1, new Vector3(0f, height + 0.25f, 0f));
                descent.startColor = new Color(1f, 0.9f, 0.45f, 1f);
                descent.endColor = color;
                if (missile != null)
                {
                    missile.transform.localPosition = new Vector3(0f, height, 0f);
                    missile.sprite = rocketFrames[(int)(elapsed * 10f) % rocketFrames.Length];
                }
            }
            if (explosion && explosionSprite != null)
            {
                int frame = Mathf.Min((int)(t * explosionFrames.Length),
                    explosionFrames.Length - 1);
                explosionSprite.sprite = explosionFrames[frame];
                explosionSprite.transform.localScale = Vector3.one *
                    (radius * 2.3f / explosionFrames[0].bounds.size.x);
                float fade = t < 0.7f ? 1f : (1f - t) / 0.3f;
                explosionSprite.color = new Color(1f, 1f, 1f, fade);
            }
        }

        private static void SetRing(LineRenderer line, float ringRadius, Color tint)
        {
            line.startColor = tint;
            line.endColor = tint;
            for (int i = 0; i < line.positionCount; i++)
            {
                float a = i * Mathf.PI * 2f / line.positionCount;
                line.SetPosition(i, new Vector3(Mathf.Cos(a) * ringRadius,
                    Mathf.Sin(a) * ringRadius, 0f));
            }
        }

        private void OnDestroy()
        {
            if (outer != null) Destroy(outer.material);
            if (inner != null) Destroy(inner.material);
            if (descent != null) Destroy(descent.material);
        }
    }
}
