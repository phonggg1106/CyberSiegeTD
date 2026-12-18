using System.Collections.Generic;
using AnutoTD.Data;
using AnutoTD.Enemies;
using AnutoTD.Map;
using AnutoTD.Towers;
using UnityEngine;

namespace AnutoTD.UI
{
    // Adapt only the displayed frame. World transforms, aiming, hitboxes and source sprites stay intact.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]
    public sealed class SiegeUnitScale : MonoBehaviour
    {
        private readonly struct Unit
        {
            public readonly SpriteRenderer Body;
            public readonly Texture2D Sheet;
            public readonly float PixelsPerUnit;

            public Unit(SpriteRenderer body, Texture2D sheet, float pixelsPerUnit)
            {
                Body = body;
                Sheet = sheet;
                PixelsPerUnit = pixelsPerUnit;
            }
        }

        private readonly List<Unit> units = new List<Unit>();
        private readonly Dictionary<(Sprite frame, float ppu), Sprite> frames = new Dictionary<(Sprite, float), Sprite>();
        private readonly Dictionary<Sprite, Sprite> originals = new Dictionary<Sprite, Sprite>();
        private TowerController[] occupants = System.Array.Empty<TowerController>();
        private TowerDataSO[] tiers = System.Array.Empty<TowerDataSO>();

        private void OnEnable() => EnemyController.OnAnyEnemySpawned += TrackEnemy;
        private void OnDisable() => EnemyController.OnAnyEnemySpawned -= TrackEnemy;

        private void TrackEnemy(EnemyController enemy)
        {
            if (enemy == null || enemy.Data == null) return;
            float size = enemy.IsBoss ? 134f : enemy.Data.enemyType == EnemyType.Blob ? 92f : 81f;
            Track(enemy.GetComponentInChildren<SpriteRenderer>(), enemy.Data.sprite, size);
        }

        private void Track(SpriteRenderer body, Sprite source, float size)
        {
            if (body == null || source == null || source.packed || body.drawMode != SpriteDrawMode.Simple) return;
            // The art is in horizontal strips. Frames are trimmed by Unity, so use the full
            // strip height instead of each frame's variable height to avoid animation jitter.
            float ppu = source.texture.height * Mathf.Abs(body.transform.lossyScale.y) * 100f / size;
            if (ppu <= 0f) return;
            for (int i = 0; i < units.Count; i++)
                if (units[i].Body == body)
                {
                    units[i] = new Unit(body, source.texture, ppu);
                    return;
                }
            units.Add(new Unit(body, source.texture, ppu));
        }

        private void TrackTowers()
        {
            var map = MapManager.Instance;
            if (map == null) return;
            var slots = map.ActivePlateaus;
            if (occupants.Length != slots.Count)
            {
                occupants = new TowerController[slots.Count];
                tiers = new TowerDataSO[slots.Count];
            }
            for (int i = 0; i < slots.Count; i++)
            {
                GameObject tower = slots[i].currentTower;
                var owner = occupants[i];
                if (tower == null)
                {
                    occupants[i] = null;
                    tiers[i] = null;
                    continue;
                }
                if (owner == null || owner.gameObject != tower)
                {
                    if (!tower.TryGetComponent(out owner)) continue;
                    occupants[i] = owner;
                }
                else if (tiers[i] == owner.Data) continue;
                tiers[i] = owner.Data;
                if (owner.Data == null) continue;
                Track(tower.GetComponentInChildren<SpriteRenderer>(), owner.Data.gunSprite, 128f);
            }
        }

        private void LateUpdate()
        {
            TrackTowers();
            for (int i = units.Count - 1; i >= 0; i--)
            {
                Unit unit = units[i];
                if (unit.Body == null)
                {
                    units.RemoveAt(i);
                    continue;
                }
                // The Animator may publish a new source frame each tick. Leave effects
                // from unrelated sheets (e.g. Witch Boss casting a portal) untouched.
                Sprite frame = unit.Body.sprite;
                if (frame == null || frame.packed || frame.texture != unit.Sheet || originals.ContainsKey(frame)) continue;
                var key = (frame, unit.PixelsPerUnit);
                if (!frames.TryGetValue(key, out var sprite))
                {
                    Rect rect = frame.rect;
                    Vector2 pivot = new Vector2(frame.pivot.x / rect.width, frame.pivot.y / rect.height);
                    sprite = Sprite.Create(unit.Sheet, rect, pivot, unit.PixelsPerUnit, 0, SpriteMeshType.FullRect);
                    sprite.name = frame.name;
                    frames.Add(key, sprite);
                    originals.Add(sprite, frame);
                }
                unit.Body.sprite = sprite;
            }
        }

        private void OnDestroy()
        {
            foreach (Unit unit in units)
                if (unit.Body != null && unit.Body.sprite != null && originals.TryGetValue(unit.Body.sprite, out var source))
                    unit.Body.sprite = source;
            foreach (Sprite copy in frames.Values) Destroy(copy);
        }
    }
}
