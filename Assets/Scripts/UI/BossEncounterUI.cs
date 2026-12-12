using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using AnutoTD.Core;
using AnutoTD.Data;
using AnutoTD.Enemies;

namespace AnutoTD.UI
{
    public sealed class BossEncounterUI : MonoBehaviour
    {
        private readonly List<EnemyController> bosses = new List<EnemyController>();
        private RectTransform healthPanel;
        private RectTransform healthFill;
        private TextMeshProUGUI healthLabel;
        private Image warningFlash;
        private TextMeshProUGUI warningLabel;
        private Coroutine warningRoutine;
        private RectTransform warningBanner;
        private CanvasGroup bannerGroup;
        private RectTransform damageTrail;
        private float displayedHealth = 1f;

        private void Awake()
        {
            Transform parent = transform;
            Sprite panelSprite = Resources.Load<Sprite>("Abilities/boss_panel");
            healthPanel = Rect("BossHealth", parent, new Vector2(780f, 150f));
            healthPanel.anchorMin = healthPanel.anchorMax = new Vector2(0.5f, 1f);
            healthPanel.pivot = new Vector2(0.5f, 1f);
            healthPanel.anchoredPosition = new Vector2(0f, -92f);
            Paint(healthPanel, Color.white).sprite = panelSprite;
            RectTransform track = Rect("Track", healthPanel, new Vector2(620f, 16f));
            track.anchoredPosition = new Vector2(0f, -13f);
            Paint(track, new Color(0.22f, 0.035f, 0.055f));
            damageTrail = Rect("DamageTrail", track, Vector2.zero);
            damageTrail.anchorMin = Vector2.zero;
            damageTrail.anchorMax = Vector2.one;
            Paint(damageTrail, new Color(1f, 0.55f, 0.22f));
            healthFill = Rect("RedFill", track, Vector2.zero);
            healthFill.anchorMin = Vector2.zero;
            healthFill.anchorMax = Vector2.one;
            Paint(healthFill, new Color(0.95f, 0.08f, 0.15f));
            RectTransform shine = Rect("Highlight", healthFill, Vector2.zero);
            shine.anchorMin = new Vector2(0f, 0.7f);
            shine.anchorMax = Vector2.one;
            Paint(shine, new Color(1f, 0.75f, 0.75f, 0.45f));
            healthLabel = Label("BossName", healthPanel, new Vector2(632f, 25f), 19f);
            healthLabel.rectTransform.anchoredPosition = new Vector2(0f, 12f);
            healthPanel.gameObject.SetActive(false);

            RectTransform flash = Rect("BossWarningFlash", parent, Vector2.zero);
            flash.anchorMin = Vector2.zero;
            flash.anchorMax = Vector2.one;
            warningFlash = Paint(flash, Color.clear);
            warningBanner = Rect("WarningBanner", flash, new Vector2(1100f, 300f));
            Paint(warningBanner, Color.white).sprite = panelSprite;
            bannerGroup = warningBanner.gameObject.AddComponent<CanvasGroup>();
            bannerGroup.blocksRaycasts = false;
            warningLabel = Label("Warning", warningBanner, new Vector2(880f, 135f), 64f);
            warningLabel.text = "<cspace=12>WARNING</cspace>\n<size=24><cspace=5>BOSS INCOMING</cspace></size>";
            warningLabel.color = new Color(1f, 0.3f, 0.28f);
            flash.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            WaveSpawner.OnBossWaveStarted += ShowWarning;
            EnemyController.OnAnyEnemySpawned += TrackBoss;
        }

        private void OnDisable()
        {
            WaveSpawner.OnBossWaveStarted -= ShowWarning;
            EnemyController.OnAnyEnemySpawned -= TrackBoss;
            if (warningRoutine != null) StopCoroutine(warningRoutine);
            if (warningFlash != null) warningFlash.gameObject.SetActive(false);
        }

        private void TrackBoss(EnemyController enemy)
        {
            if (enemy.Data != null &&
                (enemy.Data.enemyType == EnemyType.Boss || enemy.Data.enemyType == EnemyType.WitchBoss))
            {
                if (bosses.Count == 0) displayedHealth = 1f;
                bosses.Add(enemy);
            }
        }

        private void LateUpdate()
        {
            bosses.RemoveAll(b => b == null || b.IsDead);
            healthPanel.gameObject.SetActive(bosses.Count > 0);
            if (bosses.Count == 0) return;
            float current = 0f, maximum = 0f;
            foreach (EnemyController boss in bosses)
            {
                current += Mathf.Max(0f, boss.CurrentHealth);
                maximum += boss.MaxHealth;
            }
            float ratio = maximum > 0f ? Mathf.Clamp01(current / maximum) : 0f;
            healthFill.anchorMax = new Vector2(ratio, 1f);
            displayedHealth = ratio > displayedHealth ? ratio
                : Mathf.MoveTowards(displayedHealth, ratio, Time.unscaledDeltaTime * 0.35f);
            damageTrail.anchorMax = new Vector2(displayedHealth, 1f);
            string name = bosses.Count == 1 ? bosses[0].Data.enemyName : $"BOSS ×{bosses.Count}";
            healthLabel.text = $"{name.ToUpperInvariant()}   {Mathf.CeilToInt(current)} / {Mathf.CeilToInt(maximum)}";
        }

        private void ShowWarning()
        {
            if (warningRoutine != null) StopCoroutine(warningRoutine);
            warningRoutine = StartCoroutine(Warning());
        }

        private IEnumerator Warning()
        {
            warningFlash.gameObject.SetActive(true);
            for (float elapsed = 0f; elapsed < 3.2f; elapsed += Time.unscaledDeltaTime)
            {
                float pulse = 0.5f + 0.5f * Mathf.Cos(elapsed * Mathf.PI * 3f);
                float enter = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 0.3f));
                float fade = Mathf.Clamp01((3.2f - elapsed) / 0.5f);
                bannerGroup.alpha = enter * fade;
                warningBanner.localScale = Vector3.one * Mathf.Lerp(0.88f, 1f, enter);
                warningFlash.color = new Color(0.8f, 0f, 0.025f, (0.04f + pulse * 0.17f) * fade);
                warningLabel.alpha = (0.45f + pulse * 0.55f) * fade;
                yield return null;
            }
            warningFlash.gameObject.SetActive(false);
            warningRoutine = null;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 size)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            return rect;
        }

        private static Image Paint(RectTransform rect, Color color)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI Label(string name, Transform parent, Vector2 size, float fontSize)
        {
            TextMeshProUGUI text = Rect(name, parent, size).gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }
    }
}
