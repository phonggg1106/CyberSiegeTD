using UnityEngine;

namespace AnutoTD.Combat
{
    // World-space rings show the same radius used by the explosion's damage query.
    public sealed class BlastRadiusEffect : MonoBehaviour
    {
        private const float Duration = 0.4f;
        private const int Segments = 64;
        private LineRenderer boundary;
        private LineRenderer pulse;
        private Material material;
        private float radius;
        private float elapsed;

        public static void Show(Vector3 position, float blastRadius)
        {
            if (blastRadius <= 0f) return;
            var effect = new GameObject("BlastRadius").AddComponent<BlastRadiusEffect>();
            effect.transform.position = position;
            effect.radius = blastRadius;
            effect.material = new Material(Shader.Find("Sprites/Default"));
            effect.boundary = effect.CreateRing("Boundary", 0.018f, 4);
            effect.pulse = effect.CreateRing("Shockwave", 0.04f, 5);
            effect.UpdateRings(0f);
        }

        private LineRenderer CreateRing(string name, float width, int order)
        {
            var layer = new GameObject(name);
            layer.transform.SetParent(transform, false);
            var ring = layer.AddComponent<LineRenderer>();
            ring.sharedMaterial = material;
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.positionCount = Segments;
            ring.startWidth = ring.endWidth = width;
            ring.sortingOrder = order;
            ring.numCornerVertices = 2;
            for (int i = 0; i < Segments; i++)
            {
                float angle = i * Mathf.PI * 2f / Segments;
                ring.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f));
            }
            return ring;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Duration);
            UpdateRings(t);
            if (elapsed >= Duration) Destroy(gameObject);
        }

        private void UpdateRings(float t)
        {
            float fade = 1f - t;
            boundary.transform.localScale = Vector3.one * radius;
            boundary.startColor = boundary.endColor = new Color(1f, 0.73f, 0.3f, 0.3f * fade);
            float expansion = 1f - (1f - t) * (1f - t);
            pulse.transform.localScale = Vector3.one * radius * Mathf.Lerp(0.15f, 1f, expansion);
            pulse.startColor = pulse.endColor = new Color(1f, 0.8f, 0.4f, 0.65f * fade * fade);
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}
