using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using AnutoTD.Core;
using AnutoTD.Data;
using AnutoTD.Enemies;
using AnutoTD.Towers;

namespace AnutoTD.UI
{
    public class SupportAbilityController : MonoBehaviour
    {
        private static readonly string[] Names = { "EMP", "Không kích", "Quá tải" };
        private static readonly string[] IconPaths =
            { "Abilities/emp_icon", "Abilities/airstrike_icon", "Abilities/overdrive_icon" };
        private static readonly float[] Cooldowns = { 20f, 30f, 25f };
        private static readonly float[] Radii = { 2.8f, 2.3f, 3f };
        private const float AirstrikeDamage = 320f;
        private const float AirstrikeBlastRadius = 1.35f;
        private const float AirstrikeFallTime = 0.65f;
        private const float AirstrikeInterval = 0.28f;
        private static readonly Vector2[] AirstrikeOffsets =
        {
            Vector2.zero,
            new Vector2(-0.9f, 0.55f),
            new Vector2(0.9f, -0.45f),
            new Vector2(-0.55f, -0.95f),
            new Vector2(0.65f, 0.9f)
        };
        private static readonly Color[] Colors =
        {
            new Color(0.2f, 0.85f, 1f),
            new Color(1f, 0.48f, 0.18f),
            new Color(0.55f, 0.95f, 1f)
        };

        private readonly float[] readyAt = new float[3];
        private readonly Button[] buttons = new Button[3];
        private readonly Image[] backgrounds = new Image[3];
        private readonly Image[] icons = new Image[3];
        private readonly TextMeshProUGUI[] labels = new TextMeshProUGUI[3];
        private readonly int[] secondsShown = new int[3];
        private static readonly Color IdleBorder = SiegeUI.Hex("35515b");
        private static readonly string[] Shortcuts = { "Q", "W", "E" };
        private static SupportAbilityController active;
        public static bool IsAiming => active != null && active.selected >= 0;
        public static int CancelledAtFrame { get; private set; } = -1;

        public static void CancelAim()
        {
            if (IsAiming) active.CancelSelection();
        }
        private readonly TextMeshProUGUI[] cooldownLabels = new TextMeshProUGUI[3];
        private int selected = -1;
        private int selectedFrame;
        private SupportAbilityVfx preview;
        private float lastCooldownMultiplier = 1f;

        private void Awake()
        {
            active = this;
            BuildToolbar();
        }

        private void Update()
        {
            RunUpgradeManager upgrades = RunUpgradeManager.Instance;
            float multiplier = upgrades != null ? upgrades.SkillCooldownMultiplier : 1f;
            if (!Mathf.Approximately(multiplier, lastCooldownMultiplier))
            {
                for (int i = 0; i < readyAt.Length; i++)
                    readyAt[i] = Time.time + Mathf.Max(0f, readyAt[i] - Time.time) * multiplier / lastCooldownMultiplier;
                lastCooldownMultiplier = multiplier;
            }
            bool canUse = GameManager.Instance != null &&
                !(TowerPlacementManager.Instance != null && TowerPlacementManager.Instance.IsRelocating) &&
                GameManager.Instance.CurrentState == GameState.Playing && !SettingsUI.IsOpen &&
                !(upgrades != null && upgrades.IsChoosing);
            for (int i = 0; i < buttons.Length; i++)
            {
                float remaining = Mathf.Max(0f, readyAt[i] - Time.time);
                buttons[i].interactable = canUse && remaining <= 0f;
                int seconds = Mathf.CeilToInt(remaining);
                if (seconds != secondsShown[i])
                {
                    secondsShown[i] = seconds;
                    cooldownLabels[i].text = seconds > 0 ? $"{seconds}s" : "";
                }
                icons[i].color = new Color(1f, 1f, 1f, seconds > 0 ? 0.28f : canUse ? 1f : 0.56f);
                labels[i].color = selected == i ? SiegeUI.Gold : SiegeUI.White;
                backgrounds[i].color = selected == i ? SiegeUI.Gold : IdleBorder;
            }

            if (!canUse && selected >= 0) CancelSelection();
            var keys = Keyboard.current;
            if (canUse && SiegeUI.ShortcutsEnabled)
            {
                if (keys.qKey.wasPressedThisFrame) SelectAbility(0);
                else if (keys.wKey.wasPressedThisFrame) SelectAbility(1);
                else if (keys.eKey.wasPressedThisFrame) SelectAbility(2);
            }
            if (selected < 0 || Time.frameCount <= selectedFrame) return;

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame ||
                Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
            {
                CancelSelection();
                return;
            }

            if (Camera.main == null) return;
            bool touchPressed = Touchscreen.current != null &&
                Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
            bool mousePressed = Mouse.current != null &&
                Mouse.current.leftButton.wasPressedThisFrame;
            Vector2 pointerPosition = Touchscreen.current != null &&
                Touchscreen.current.primaryTouch.press.isPressed
                ? Touchscreen.current.primaryTouch.position.ReadValue()
                : Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
            Vector3 worldPosition = Camera.main.ScreenToWorldPoint(pointerPosition);
            worldPosition.z = 0f;
            if (preview != null) preview.transform.position = worldPosition;

            if ((!touchPressed && !mousePressed) || IsOverUi(pointerPosition)) return;

            int ability = selected;
            CancelSelection();
            readyAt[ability] = Time.time + Cooldowns[ability] * multiplier;
            Activate(ability, worldPosition);
        }

        private static bool IsOverUi(Vector2 pointerPosition)
        {
            if (EventSystem.current == null) return false;
            PointerEventData pointer = new PointerEventData(EventSystem.current)
                { position = pointerPosition };
            List<RaycastResult> hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            return hits.Count > 0;
        }

        private void SelectAbility(int index)
        {
            if (selected == index)
            {
                CancelSelection();
                return;
            }
            if (!buttons[index].interactable) return;
            SiegeBuildInput.CancelPick();
            CancelSelection();
            selected = index;
            selectedFrame = Time.frameCount;
            preview = SupportAbilityVfx.Create(Vector3.zero, Radii[index], Colors[index],
                3600f, true);
        }

        private void CancelSelection()
        {
            if (selected >= 0) CancelledAtFrame = Time.frameCount;
            selected = -1;
            if (preview != null) Destroy(preview.gameObject);
            preview = null;
        }

        private void Activate(int ability, Vector3 position)
        {
            if (StageChallengeManager.Instance != null) StageChallengeManager.Instance.RecordSkillUsed();
            switch (ability)
            {
                case 0:
                    GameAudio.PlayEffect(4, 0.6f, 0.75f);
                    SupportAbilityVfx.Create(position, Radii[0], Colors[0], 0.55f);
                    foreach (EnemyController enemy in EnemiesInRange(position, Radii[0]))
                    {
                        enemy.ApplyEmp(2.5f);
                        EmpLockEffect.Attach(enemy, 2.5f);
                    }
                    break;
                case 1:
                    StartCoroutine(Airstrike(position));
                    break;
                case 2:
                    GameAudio.PlayEffect(5, 0.6f);
                    SupportAbilityVfx.Create(position, Radii[2], Colors[2], 0.7f);
                    HashSet<TowerController> towers = new HashSet<TowerController>();
                    foreach (Collider2D hit in Physics2D.OverlapCircleAll(position, Radii[2]))
                    {
                        TowerController tower = hit.GetComponentInParent<TowerController>();
                        if (tower == null || !towers.Add(tower)) continue;
                        tower.OverdriveFor(6f, 1.8f);
                        SupportAbilityVfx.Create(tower.transform.position, 0.55f,
                            Colors[2], 6f, true, false, tower.transform);
                    }
                    break;
            }
        }

        private IEnumerator Airstrike(Vector3 position)
        {
            SupportAbilityVfx.Create(position, Radii[1], Colors[1], 2.2f, true);
            foreach (Vector2 offset in AirstrikeOffsets)
            {
                if (GameManager.Instance == null ||
                    GameManager.Instance.CurrentState != GameState.Playing) yield break;

                Vector3 plannedPosition = position + (Vector3)offset;
                EnemyController target = FindAirstrikeTarget(position, plannedPosition);
                StartCoroutine(AirstrikeMissile(plannedPosition, target));
                yield return new WaitForSeconds(AirstrikeInterval);
            }
        }

        private IEnumerator AirstrikeMissile(Vector3 plannedPosition, EnemyController target)
        {
            Vector3 impactPosition = target != null ? target.transform.position : plannedPosition;
            SupportAbilityVfx marker = SupportAbilityVfx.Create(
                impactPosition, AirstrikeBlastRadius, Colors[1],
                AirstrikeFallTime, false, true);
            float elapsed = 0f;
            while (elapsed < AirstrikeFallTime)
            {
                if (target != null && !target.IsDead)
                    impactPosition = target.transform.position;
                if (marker != null) marker.transform.position = impactPosition;
                elapsed += Time.deltaTime;
                yield return null;
            }
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState != GameState.Playing) yield break;

            SupportAbilityVfx.CreateExplosion(impactPosition, AirstrikeBlastRadius,
                Colors[1], 0.55f);
            GameAudio.PlayEffect(11, 0.65f);
            foreach (EnemyController enemy in EnemiesInRange(impactPosition, AirstrikeBlastRadius))
            {
                if (!enemy.IsBoss) enemy.TakeDamage(AirstrikeDamage, DamageType.Explosive);
            }
        }

        private static EnemyController FindAirstrikeTarget(Vector3 selectedPosition, Vector3 plannedPosition)
        {
            EnemyController closest = null;
            float closestDistance = float.MaxValue;
            foreach (EnemyController enemy in EnemiesInRange(selectedPosition, Radii[1]))
            {
                float distance = (enemy.transform.position - plannedPosition).sqrMagnitude;
                if (distance >= closestDistance) continue;
                closest = enemy;
                closestDistance = distance;
            }
            return closest;
        }

        private static HashSet<EnemyController> EnemiesInRange(Vector3 position, float radius)
        {
            HashSet<EnemyController> enemies = new HashSet<EnemyController>();
            foreach (Collider2D hit in Physics2D.OverlapCircleAll(position, radius))
            {
                EnemyController enemy = hit.GetComponentInParent<EnemyController>();
                if (enemy != null && !enemy.IsDead) enemies.Add(enemy);
            }
            return enemies;
        }

        private void BuildToolbar()
        {
            RectTransform toolbar = SiegeUI.Rect("SupportAbilities", transform, 274, -381, 353, 104);
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                backgrounds[i] = SiegeUI.Card(Names[i], toolbar, (i - 1) * 121, 0, 111, 104,
                    IdleBorder, true);
                RectTransform slot = backgrounds[i].rectTransform;
                Shadow shadow = slot.gameObject.AddComponent<Shadow>();
                shadow.effectColor = SiegeUI.Hex("071a20");
                shadow.effectDistance = new Vector2(0f, -4f);
                Image surface = SiegeUI.Card("Surface", slot, 0, 0, 107, 100, SiegeUI.Hex("132f3a"));
                Button button = buttons[i] = slot.gameObject.AddComponent<Button>();
                button.targetGraphic = surface;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                ColorBlock colors = button.colors;
                colors.highlightedColor = new Color(1.65f, 1.5f, 1.4f);
                colors.pressedColor = new Color(0.7f, 0.8f, 0.85f);
                button.colors = colors;
                button.onClick.AddListener(() => SelectAbility(index));
                icons[i] = SiegeUI.Pic("Icon", slot, Resources.Load<Sprite>(IconPaths[i]), 0, 10, 73, 73);
                labels[i] = SiegeUI.Label("Label", slot, Names[i], 0, -35, 103, 24, 16, SiegeUI.White, weight: 600);
                cooldownLabels[i] = SiegeUI.Label("Cooldown", slot, "", 0, 10, 104, 42, 26, SiegeUI.White);
                GameplayHUD.AddShortcut(slot, Shortcuts[i], 111);
            }
        }

        private void OnDestroy()
        {
            if (active == this) active = null;
            if (preview != null) Destroy(preview.gameObject);
        }
    }
}
