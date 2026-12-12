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
        private static readonly string[] Names = { "EMP", "KHÔNG KÍCH", "QUÁ TẢI" };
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
        private readonly TextMeshProUGUI[] cooldownLabels = new TextMeshProUGUI[3];
        private int selected = -1;
        private int selectedFrame;
        private SupportAbilityVfx preview;
        private float lastCooldownMultiplier = 1f;

        private void Awake()
        {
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
                cooldownLabels[i].text = remaining > 0f ? Mathf.CeilToInt(remaining).ToString() : "";
                backgrounds[i].color = selected == i
                    ? new Color(0.7f, 1f, 1f, 1f)
                    : Color.white;
            }

            if (!canUse && selected >= 0) CancelSelection();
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
            CancelSelection();
            selected = index;
            selectedFrame = Time.frameCount;
            preview = SupportAbilityVfx.Create(Vector3.zero, Radii[index], Colors[index],
                3600f, true);
        }

        private void CancelSelection()
        {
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
            RectTransform parent = transform as RectTransform;
            if (parent == null) return;
            // Center the skill rail vertically against the right screen edge.
            const float cardSize = 180f;
            const float cardGap = 8f;
            RectTransform toolbar = Rect("SupportAbilities", parent,
                new Vector2(cardSize, cardSize * 3f + cardGap * 2f));
            toolbar.anchorMin = toolbar.anchorMax = new Vector2(1f, 0.5f);
            toolbar.pivot = new Vector2(1f, 0.5f);
            toolbar.anchoredPosition = Vector2.zero;
            Sprite cardFrame = Resources.Load<Sprite>("Abilities/skill_card_frame");

            for (int i = 0; i < 3; i++)
            {
                int index = i;
                RectTransform slot = Rect(Names[i], toolbar, new Vector2(cardSize, cardSize));
                slot.anchoredPosition = new Vector2(0f,
                    cardSize + cardGap - i * (cardSize + cardGap));
                backgrounds[i] = slot.gameObject.AddComponent<Image>();
                backgrounds[i].sprite = cardFrame;
                backgrounds[i].color = Color.white;
                buttons[i] = slot.gameObject.AddComponent<Button>();
                buttons[i].targetGraphic = backgrounds[i];
                ColorBlock colors = buttons[i].colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(0.8f, 1f, 1f);
                colors.pressedColor = new Color(0.55f, 0.8f, 0.8f);
                colors.selectedColor = Color.white;
                colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.85f);
                buttons[i].colors = colors;
                buttons[i].onClick.AddListener(() => SelectAbility(index));

                RectTransform iconRect = Rect("Icon", slot, new Vector2(108f, 108f));
                iconRect.anchoredPosition = new Vector2(0f, 17f);
                Image icon = iconRect.gameObject.AddComponent<Image>();
                icon.sprite = Resources.Load<Sprite>(IconPaths[i]);
                icon.preserveAspect = true;
                icon.raycastTarget = false;

                RectTransform labelRect = Rect("Label", slot, new Vector2(126f, 22f));
                labelRect.anchoredPosition = new Vector2(0f, -57f);
                TextMeshProUGUI label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
                label.text = Names[i];
                label.fontSize = 15f;
                label.fontStyle = FontStyles.Bold;
                label.color = new Color(0.85f, 0.94f, 1f);
                label.alignment = TextAlignmentOptions.Center;
                label.raycastTarget = false;

                RectTransform timerRect = Rect("Cooldown", slot, new Vector2(108f, 108f));
                timerRect.anchoredPosition = new Vector2(0f, 17f);
                cooldownLabels[i] = timerRect.gameObject.AddComponent<TextMeshProUGUI>();
                cooldownLabels[i].fontSize = 27f;
                cooldownLabels[i].fontStyle = FontStyles.Bold;
                cooldownLabels[i].alignment = TextAlignmentOptions.Center;
                cooldownLabels[i].color = Color.white;
                cooldownLabels[i].raycastTarget = false;
            }
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            return rect;
        }

        private void OnDestroy()
        {
            if (preview != null) Destroy(preview.gameObject);
        }
    }
}
