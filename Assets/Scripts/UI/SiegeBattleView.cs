using System.Collections.Generic;
using AnutoTD.Core;
using AnutoTD.Map;
using AnutoTD.Towers;
using UnityEngine;
using UnityEngine.UI;
using static AnutoTD.UI.SiegeUI;

namespace AnutoTD.UI
{
    // Match the whole authored map between the two HUD strips without rescaling world objects.
    public sealed class SiegeBattleView : MonoBehaviour
    {
        private const float FieldHeight = 679f;
        private const float CenterY = 25.5f;
        // The prototype fits the full 1860 x 846 artwork into 1600 x 679.
        // Use the same projection for sprites, colliders, UI guides and pointer gestures.
        private const float UnitsX = 1600f / 18.60f, UnitsY = FieldHeight / 8.46f;
        private readonly List<Image> marks = new List<Image>();
        private readonly List<SpriteRenderer> bases = new List<SpriteRenderer>();
        private Sprite occupied, focused;
        private SpriteRenderer fog;
        private readonly List<RectTransform> arrows = new List<RectTransform>();
        private readonly List<Vector2> path = new List<Vector2>();
        private readonly List<float> distances = new List<float>();
        private static readonly Color EmptySlot = Hex("e0e8da9c"), AvailableSlot = Hex("8bf6d7");
        private float pathLength;
        private Camera world;
        private int width, height;
        private PlateauSlot firstSlot;
        private RectTransform guides, route;

        private void OnEnable()
        {
            if (!TryGetComponent<SiegeUnitScale>(out _)) gameObject.AddComponent<SiegeUnitScale>();
            world = Camera.main;
            width = 0;
            PositionCamera();
            if (guides != null) return;
            // Stop target selection on gutters outside the playfield, including ultrawide displays.
            foreach (int sign in new[] { -1, 1 })
            {
                Box("Gutter", transform, sign * 2400, 0, 3200, 900, Hex("060f14"), true);
                Box("Margin", transform, 0, sign * 2050, 6400, 3200, Hex("060f14"), true);
            }
            guides = SiegeUI.Rect("BuildGuides", transform, 0, CenterY, 1600, FieldHeight);
            // Draw fog on the map surface, below towers, enemies, projectiles and pad markers.
            fog = new GameObject("MapFog").AddComponent<SpriteRenderer>();
            Texture2D white = Texture2D.whiteTexture;
            fog.sprite = Sprite.Create(white, new Rect(0, 0, white.width, white.height),
                new Vector2(.5f, .5f), white.width, 0, SpriteMeshType.FullRect);
            fog.transform.localScale = new Vector3(1600f / UnitsX, FieldHeight / UnitsY, 1);
            fog.sortingOrder = 0;
            fog.color = Hex(QualitySettings.activeColorSpace == ColorSpace.Linear ? "BBD7E608" : "CBE1EF14");
            fog.enabled = false;
        }

        private void OnDisable()
        {
            if (fog != null) fog.enabled = false;
        }

        private void OnDestroy()
        {
            foreach (var ring in bases) if (ring != null) Destroy(ring.gameObject);
            if (fog == null) return;
            Destroy(fog.sprite);
            Destroy(fog.gameObject);
        }

        private void PositionCamera()
        {
            if (world == null || !world.orthographic || Screen.height < 1 || Screen.width < 1) return;
            width = Screen.width;
            height = Screen.height;
            float fit = Mathf.Min(width / 1600f, height / 900f);
            world.aspect = width / (float)height * UnitsY / UnitsX;
            world.orthographicSize = height / (2f * fit * UnitsY);
            world.transform.position = new Vector3(0, -CenterY / UnitsY, world.transform.position.z);
        }

        private static Vector2 Project(Vector2 v) => new Vector2(v.x * UnitsX, v.y * UnitsY);

        private void BuildRoute(List<Transform> waypoints)
        {
            path.Clear();
            distances.Clear();
            arrows.Clear();
            pathLength = 0;
            route = SiegeUI.Rect("Route", guides, 0, 0, 1600, FieldHeight);
            foreach (var waypoint in waypoints)
            {
                Vector2 point = waypoint.position;
                if (path.Count > 0) pathLength += Vector2.Distance(path[path.Count - 1], point);
                path.Add(point);
                distances.Add(pathLength);
            }
            if (path.Count < 2) return;
            Pic("Entry", guides, Art("Ingress"), -800 + 42.5f * UnitsX / 100, path[0].y * UnitsY,
                85 * UnitsX / 100, 76 * UnitsY / 100, false);
            Pic("Base", guides, Art("Egress"), 800 - 46 * UnitsX / 100, path[path.Count - 1].y * UnitsY,
                92 * UnitsX / 100, 82 * UnitsY / 100, false);
            for (float d = 1.3f; d < pathLength - 1.2f; d += 2.8f)
                arrows.Add(Pic("Direction", route, Art("RouteArrow"), 0, 0, 24 * UnitsX / 100,
                    34 * UnitsY / 100, false).rectTransform);
        }

        private void AnimateRoute(bool targeting)
        {
            bool visible = !targeting && WaveSpawner.Instance != null && WaveSpawner.Instance.CanRelocateTowers;
            if (route.gameObject.activeSelf != visible) route.gameObject.SetActive(visible);
            if (!visible) return;
            float d = 1.3f + Mathf.Repeat(Time.time * 0.52f, 2.8f);
            int end = 1;
            foreach (RectTransform arrow in arrows)
            {
                bool onPath = d < pathLength - 1.2f;
                if (arrow.gameObject.activeSelf != onPath) arrow.gameObject.SetActive(onPath);
                if (!onPath) break;
                while (end < path.Count - 1 && distances[end] < d) end++;
                float t = Mathf.InverseLerp(distances[end - 1], distances[end], d);
                arrow.anchoredPosition = Project(Vector2.Lerp(path[end - 1], path[end], t));
                Vector2 direction = Project(path[end] - path[end - 1]);
                arrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
                d += 2.8f;
            }
        }

        private void LateUpdate()
        {
            if (width != Screen.width || height != Screen.height) PositionCamera();
            bool mist = WaveSpawner.Instance != null && WaveSpawner.Instance.RangeMultiplier < 1f &&
                GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing;
            if (fog.enabled != mist) fog.enabled = mist;
            MapManager map = MapManager.Instance;
            if (map == null || map.ActivePlateaus.Count == 0) return;
            var slots = map.ActivePlateaus;
            if (firstSlot != slots[0] || marks.Count != slots.Count)
            {
                foreach (Transform child in guides) Destroy(child.gameObject);
                marks.Clear();
                foreach (var ring in bases) if (ring != null) Destroy(ring.gameObject);
                bases.Clear();
                occupied = Art("Occupied");
                focused = Art("Focus");
                firstSlot = slots[0];
                foreach (var slot in slots)
                {
                    Vector2 v = Project(slot.transform.position);
                    marks.Add(Icon("plus", guides, v.x, v.y, 30, EmptySlot));
                    // The ring belongs behind the gun and must not change the tower's own transform.
                    var ring = new GameObject("TowerBase").AddComponent<SpriteRenderer>();
                    ring.transform.position = slot.transform.position;
                    ring.transform.localScale = Vector3.one / occupied.bounds.size.x;
                    ring.transform.SetParent(slot.transform, true);
                    ring.sortingOrder = 3;
                    bases.Add(ring);
                }
                BuildRoute(map.ActiveWaypoints);
            }
            bool placing = SiegeBuildInput.IsPicking ||
                (TowerPlacementManager.Instance != null && TowerPlacementManager.Instance.IsRelocating);
            AnimateRoute(placing || SupportAbilityController.IsAiming || TowerInfoPanel.IsInspecting);
            for (int i = 0; i < slots.Count; i++)
            {
                bool free = !slots[i].isOccupied && !slots[i].IsEventLocked;
                var ring = bases[i];
                if (ring.enabled != slots[i].isOccupied) ring.enabled = slots[i].isOccupied;
                if (ring.enabled)
                {
                    Sprite sprite = TowerInfoPanel.IsSelected(slots[i].currentTower) ? focused : occupied;
                    if (ring.sprite != sprite) ring.sprite = sprite;
                }
                if (marks[i].gameObject.activeSelf != free) marks[i].gameObject.SetActive(free);
                if (free) marks[i].color = placing ? AvailableSlot : EmptySlot;
            }
        }
    }
}
