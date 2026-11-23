using UnityEngine;

namespace AnutoTD.Combat
{
    public class HitSparkEffect : MonoBehaviour
    {
        [SerializeField] private Sprite impactSprite;
        [SerializeField, Min(0.1f)] private float duration = 0.34f;

        private SpriteRenderer flash;
        private SpriteRenderer afterglow;
        private SpriteRenderer[] ringSparks;
        private SpriteRenderer targetVisual;
        private float elapsed;
        private float effectScale = 0.035f;
        private float ringRadius;

        public void AttachToEnemy(SpriteRenderer visual)
        {
            targetVisual = visual;
            if (targetVisual == null) return;

            Bounds bounds = targetVisual.bounds;
            transform.position = bounds.center;
            transform.SetParent(targetVisual.transform, true);
            ringRadius = Mathf.Min(bounds.size.x, bounds.size.y) * 0.38f;
            if (impactSprite != null && impactSprite.bounds.size.x > 0f)
            {
                float width = Mathf.Clamp(bounds.size.x * 0.45f, 0.22f, 0.6f);
                effectScale = width / impactSprite.bounds.size.x;
            }

            flash.enabled = false;
            afterglow.enabled = false;
            ringSparks = new SpriteRenderer[6];
            for (int i = 0; i < ringSparks.Length; i++)
                ringSparks[i] = CreateLayer("RingSpark" + i, 101);

            ParticleSystem particles = GetComponent<ParticleSystem>();
            if (particles != null)
            {
                ParticleSystem.ShapeModule shape = particles.shape;
                shape.radius = ringRadius;
                shape.radiusThickness = 0f;
            }
        }

        public void DetachFromEnemy()
        {
            transform.SetParent(null, true);
            targetVisual = null;
        }

        private void Awake()
        {
            ConfigureParticles();
            flash = CreateLayer("Flash", 101);
            afterglow = CreateLayer("Afterglow", 100);
            flash.transform.localScale = Vector3.one * effectScale * 0.6f;
            afterglow.transform.localScale = Vector3.one * effectScale * 0.7f;
            afterglow.color = new Color(0.45f, 0.85f, 1f, 0.28f);
            Destroy(gameObject, duration + 0.03f);
        }

        private void Start()
        {
            ParticleSystem particles = GetComponent<ParticleSystem>();
            if (particles != null) particles.Play();
        }

        private void ConfigureParticles()
        {
            ParticleSystem particles = GetComponent<ParticleSystem>();
            if (particles == null) return;

            ParticleSystem.MainModule main = particles.main;
            main.stopAction = ParticleSystemStopAction.None;
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.26f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.045f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.35f, 0.87f, 1f), new Color(1f, 0.7f, 0.25f));
            main.maxParticles = 18;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 14) });

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.04f;

            ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
            if (renderer != null) renderer.sortingOrder = 102;
        }

        private SpriteRenderer CreateLayer(string name, int order)
        {
            GameObject layer = new GameObject(name);
            layer.transform.SetParent(transform, false);
            layer.transform.position = transform.position;
            layer.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            SpriteRenderer renderer = layer.AddComponent<SpriteRenderer>();
            renderer.sprite = impactSprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            if (flash != null)
            {
                flash.transform.localScale = Vector3.one * effectScale * Mathf.Lerp(0.6f, 1f, t);
                flash.color = new Color(1f, 1f, 1f, (1f - t) * (1f - t));
            }
            if (afterglow != null)
            {
                afterglow.transform.localScale = Vector3.one * effectScale * Mathf.Lerp(0.7f, 1.1f, t);
                afterglow.color = new Color(0.45f, 0.85f, 1f, 0.28f * (1f - t));
            }
            if (ringSparks != null)
            {
                for (int i = 0; i < ringSparks.Length; i++)
                {
                    SpriteRenderer spark = ringSparks[i];
                    float angle = (i + 0.5f) * Mathf.PI * 2f / ringSparks.Length;
                    float radius = ringRadius * Mathf.Lerp(0.8f, 1.35f, t);
                    spark.transform.localPosition = new Vector3(
                        Mathf.Cos(angle) * radius,
                        Mathf.Sin(angle) * radius,
                        0f);
                    spark.transform.localScale = Vector3.one * effectScale * Mathf.Lerp(0.38f, 0.18f, t);
                    spark.color = new Color(0.65f, 0.92f, 1f, (1f - t) * (1f - t));
                }
            }
        }

    }
}
