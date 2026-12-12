using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AnutoTD.Enemies
{
    [RequireComponent(typeof(EnemyController))]
    public class WitchStormAbility : MonoBehaviour
    {
        [SerializeField] private float initialDelay = 4f;
        [SerializeField] private float jumpDistance = 15f;
        private EnemyController witch;
        private SpriteRenderer body;
        private Animator animator;
        private Sprite originalSprite;
        private bool animatorWasEnabled;
        private bool casting;
        private Sprite[] castFrames;

        private IEnumerator Start()
        {
            witch = GetComponent<EnemyController>();
            body = GetComponentInChildren<SpriteRenderer>();
            animator = GetComponentInChildren<Animator>();
            castFrames = LoadFrames("witch_cast");
            yield return new WaitForSeconds(initialDelay);
            while (!witch.IsDead && witch.IsBeingTeleported) yield return null;
            if (witch.IsDead || !witch.TryGetPortalExit(jumpDistance, out _, out _)) yield break;
            yield return Cast();
            if (!witch.IsDead && !witch.IsBeingTeleported &&
                witch.TryGetPortalExit(jumpDistance, out Vector2 exit, out int waypoint))
            {
                GameObject pair = new GameObject("WitchPortalPair");
                pair.AddComponent<WitchPortalPair>().Initialize(witch, transform.position,
                    exit, waypoint, body);
            }
        }

        private IEnumerator Cast()
        {
            casting = true;
            witch.IsCastingPortal = true;
            originalSprite = body != null ? body.sprite : null;
            animatorWasEnabled = animator != null && animator.enabled;
            if (animator != null) animator.enabled = false;
            foreach (Sprite frame in castFrames)
            {
                if (witch.IsDead || witch.IsBeingTeleported) break;
                if (body != null) body.sprite = frame;
                yield return new WaitForSeconds(0.14f);
            }
            RestoreBody();
        }

        private void RestoreBody()
        {
            if (!casting) return;
            casting = false;
            if (witch != null) witch.IsCastingPortal = false;
            if (body != null) body.sprite = originalSprite;
            if (animator != null) animator.enabled = animatorWasEnabled;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            RestoreBody();
        }

        internal static Sprite[] LoadFrames(string folder)
        {
            Sprite[] frames = Resources.LoadAll<Sprite>("WitchPortal/" + folder);
            Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
            return frames;
        }
    }

    public class WitchPortalPair : MonoBehaviour
    {
        private sealed class PortalVisual
        {
            public SpriteRenderer frame;
            public SpriteRenderer energy;
            public SpriteRenderer ripple;
            public SpriteRenderer halo;
            public SpriteRenderer[] motes;
            public Vector3 center;
            public Vector2 orbitRadius;
            public Vector3 haloScale;
            public Sprite[] frames;
            public Color tint;
            public float rippleStarted = -10f;
        }

        private EnemyController source;
        private Vector2 entrance;
        private Vector2 exit;
        private Vector2 entranceDirection;
        private int nextWaypoint;
        private AnutoTD.Core.WaveSpawner.WaveRuntime wave;
        private IReadOnlyList<Vector2> portalPath;
        private float closingAt = float.PositiveInfinity;
        private float elapsed;
        private float scanAt;
        private bool waitingForCaster;
        private PortalVisual input;
        private PortalVisual output;
        private readonly HashSet<EnemyController> transported = new HashSet<EnemyController>();
        private const float OpeningTime = 0.65f;
        private const float ClosingTime = 0.5f;
        private const float PortalScale = 0.46f;

        public void Initialize(EnemyController owner, Vector2 from, Vector2 to, int waypoint,
            SpriteRenderer body)
        {
            source = owner;
            entrance = from;
            exit = to;
            nextWaypoint = waypoint;
            wave = owner.SpawnWave;
            portalPath = owner.PortalPath;
            entranceDirection = owner.GetPathDirection(from);
            input = MakePortal("Entrance", from, entranceDirection, body, new Color(0.8f, 0.45f, 1f));
            output = MakePortal("Exit", to, owner.GetPathDirection(to, waypoint), body,
                new Color(0.35f, 1f, 1f));
            if (input == null || output == null)
            {
                Debug.LogError("Missing Witch Boss layered portal assets.");
                Destroy(gameObject);
                return;
            }
            source.IsCastingPortal = true;
            AnutoTD.Core.GameAudio.PlayEffect(8, 0.5f, 0.75f);
            waitingForCaster = true;
        }

        private PortalVisual MakePortal(string name, Vector2 position, Vector2 direction,
            SpriteRenderer body, Color tint)
        {
            // Use authored views so the top of the upright gate always stays above its feet.
            int view = Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
                ? (direction.x > 0f ? 1 : 3) : (direction.y > 0f ? 2 : 0);
            Sprite frameSprite = Resources.Load<Sprite>("WitchPortal/layered/frame_" + view);
            Sprite[] energyFrames = WitchStormAbility.LoadFrames("layered/energy_" + view);
            if (frameSprite == null || energyFrames.Length != 6) return null;

            GameObject root = new GameObject(name);
            root.transform.SetParent(transform, false);
            root.transform.position = position;
            // Widen the edge view slightly so its animated aperture remains readable.
            float widthScale = view == 1 || view == 3 ? 1.45f : 1f;
            root.transform.localScale = new Vector3(PortalScale * widthScale, PortalScale, PortalScale);
            int order = body != null ? body.sortingOrder + 2 : 12;
            PortalVisual visual = new PortalVisual();
            visual.tint = tint;
            visual.frames = energyFrames;
            bool sideView = view == 1 || view == 3;
            visual.center = sideView ? Vector3.zero : new Vector3(0f, 0.72f, 0f);
            visual.orbitRadius = sideView ? new Vector2(0.2f, 0.85f) : new Vector2(0.8f, 0.67f);
            visual.energy = MakeLayer("Energy", root.transform, energyFrames[0], body, order);
            visual.frame = MakeLayer("Frame", root.transform, frameSprite, body, order + 1);
            visual.ripple = MakeLayer("PassageRipple", root.transform, energyFrames[0], body, order + 2);
            visual.ripple.color = Color.clear;
            Sprite mote = Resources.Load<Sprite>("WitchPortal/portal_mote");
            if (mote != null)
            {
                visual.halo = MakeLayer("Aura", root.transform, mote, body, order - 1);
                visual.halo.transform.localPosition = visual.center;
                visual.haloScale = new Vector3(visual.orbitRadius.x * 4f / mote.bounds.size.x,
                    visual.orbitRadius.y * 4f / mote.bounds.size.y, 1f);
                visual.motes = new SpriteRenderer[10];
                for (int i = 0; i < visual.motes.Length; i++)
                    visual.motes[i] = MakeLayer("OrbitMote_" + i, root.transform, mote, body, order + 3);
            }
            Animate(visual, 0f, false);
            return visual;
        }

        private static SpriteRenderer MakeLayer(string name, Transform parent, Sprite sprite,
            SpriteRenderer body, int order)
        {
            GameObject layer = new GameObject(name, typeof(SpriteRenderer));
            layer.transform.SetParent(parent, false);
            SpriteRenderer renderer = layer.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            if (body != null) renderer.sortingLayerID = body.sortingLayerID;
            return renderer;
        }

        private void Update()
        {
            if (input == null || output == null) return;
            elapsed += float.IsPositiveInfinity(closingAt) ? Time.deltaTime : Time.unscaledDeltaTime;
            bool finished = wave != null ? wave.IsComplete : !HasEnemiesOnPath();
            AnutoTD.Core.GameManager manager = AnutoTD.Core.GameManager.Instance;
            if (manager != null && (manager.CurrentState == AnutoTD.Core.GameState.Won ||
                manager.CurrentState == AnutoTD.Core.GameState.Lost)) finished = true;
            if (finished && float.IsPositiveInfinity(closingAt)) closingAt = elapsed;
            if (elapsed >= closingAt + ClosingTime)
            {
                Destroy(gameObject);
                return;
            }
            bool closing = elapsed >= closingAt;
            float openness = closing ? 1f - (elapsed - closingAt) / ClosingTime
                : Mathf.Clamp01(elapsed / OpeningTime);
            Animate(input, openness, closing);
            Animate(output, openness, closing);
            if (elapsed < OpeningTime || closing || Time.time < scanAt) return;
            if (waitingForCaster)
            {
                ReleaseCaster();
                if (source != null && Vector2.Distance(source.transform.position, entrance) <= 0.35f &&
                    source.UsePortal(portalPath, exit, nextWaypoint, OnEnemyArrived))
                {
                    transported.Add(source);
                    input.rippleStarted = elapsed;
                }
            }
            scanAt = Time.time + 0.04f;
            foreach (EnemyController enemy in FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
            {
                Vector2 offset = (Vector2)enemy.transform.position - entrance;
                float along = Vector2.Dot(offset, entranceDirection);
                float across = Vector2.Dot(offset, new Vector2(-entranceDirection.y, entranceDirection.x));
                if (transported.Contains(enemy) || Mathf.Abs(along) > 0.3f || Mathf.Abs(across) > 0.5f)
                    continue;
                if (enemy.UsePortal(portalPath, exit, nextWaypoint, OnEnemyArrived))
                {
                    transported.Add(enemy);
                    input.rippleStarted = elapsed;
                }
            }
        }

        private bool HasEnemiesOnPath()
        {
            foreach (EnemyController enemy in FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
                if (!enemy.IsDead && ReferenceEquals(enemy.PortalPath, portalPath)) return true;
            return false;
        }

        private void OnEnemyArrived()
        {
            if (this != null && output != null)
            {
                output.rippleStarted = elapsed;
                AnutoTD.Core.GameAudio.PlayEffect(7, 0.3f, 1.2f);
            }
        }

        private void ReleaseCaster()
        {
            if (!waitingForCaster) return;
            waitingForCaster = false;
            if (source != null) source.IsCastingPortal = false;
        }

        private void OnDestroy()
        {
            ReleaseCaster();
        }

        private void Animate(PortalVisual visual, float openness, bool closing)
        {
            float smooth = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(openness));
            int index = (int)(elapsed * 12f) % visual.frames.Length;
            visual.energy.sprite = visual.frames[index];
            visual.energy.transform.localScale = new Vector3(Mathf.Max(0.015f, smooth), 1f, 1f);
            Color tint = visual.tint;
            tint.a = smooth * (0.82f + 0.06f * Mathf.Sin(elapsed * 5f));
            visual.energy.color = tint;
            visual.frame.color = new Color(1f, 1f, 1f,
                closing ? Mathf.Clamp01(openness * 2f) : Mathf.Clamp01(openness * 4f));
            float ripple = Mathf.Clamp01((elapsed - visual.rippleStarted) / 0.35f);
            visual.ripple.sprite = visual.frames[index];
            visual.ripple.transform.localScale = Vector3.one * Mathf.Lerp(0.8f, 1.06f, ripple);
            visual.ripple.color = new Color(tint.r, tint.g, tint.b, (1f - ripple) * 0.35f * smooth);
            AnimateSurroundings(visual, smooth, 1f - ripple);
        }

        private void AnimateSurroundings(PortalVisual visual, float openness, float passage)
        {
            if (visual.halo == null) return;
            float pulse = 1f + Mathf.Sin(elapsed * 4f) * 0.08f;
            visual.halo.transform.localScale = visual.haloScale * (pulse + passage * 0.2f);
            Color color = visual.tint;
            visual.halo.color = new Color(color.r, color.g, color.b,
                openness * (0.15f + passage * 0.16f));
            for (int i = 0; i < visual.motes.Length; i++)
            {
                SpriteRenderer mote = visual.motes[i];
                float phase = i * Mathf.PI * 2f / visual.motes.Length;
                float angle = phase + elapsed * (0.8f + (i % 3) * 0.17f);
                float spread = 1.05f + Mathf.Sin(elapsed * 2f + phase) * 0.1f + passage * 0.3f;
                mote.transform.localPosition = visual.center + new Vector3(
                    Mathf.Cos(angle) * visual.orbitRadius.x * spread,
                    Mathf.Sin(angle) * visual.orbitRadius.y * spread, 0f);
                // Stretch alternating motes into short tangential sparks during passage.
                float size = 0.035f + 0.012f * Mathf.Sin(elapsed * 5f + phase);
                mote.transform.localScale = new Vector3(size * (1f + passage * 2.5f), size, 1f);
                mote.transform.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg + 90f);
                mote.color = new Color(color.r, color.g, color.b,
                    openness * (0.5f + 0.3f * Mathf.Sin(elapsed * 6f + phase)));
            }
        }
    }
}
