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
            healthPanel = SiegeUI.Card("BossHealth", transform, 400, 340, 530, 40, SiegeUI.Hex("0c242df5")).rectTransform;
            SiegeUI.Icon("enemy", healthPanel, -232, 0, 31, SiegeUI.Red);
            RectTransform track = SiegeUI.Box("Track", healthPanel, 18, -11, 444, 6, SiegeUI.Hex("53272d")).rectTransform;
            damageTrail = SiegeUI.Fill("DamageTrail", track, SiegeUI.Hex("ff9c53")).rectTransform;
            healthFill = SiegeUI.Fill("RedFill", track, SiegeUI.Red).rectTransform;
            healthLabel = SiegeUI.Label("BossName", healthPanel, "", 18, 6, 444, 24, 18, SiegeUI.White);
            healthPanel.gameObject.SetActive(false);

            warningFlash = SiegeUI.Box("BossWarningFlash", transform, 0, 25.5f, 1600, 679, Color.clear);
            warningBanner = SiegeUI.Card("Warning", warningFlash.transform, 0, 0, 494, 84,
                SiegeUI.Hex("1c2229ed")).rectTransform;
            SiegeUI.Box("Top", warningBanner, 0, 41, 478, 2, SiegeUI.Red);
            SiegeUI.Box("Bottom", warningBanner, 0, -41, 478, 2, SiegeUI.Red);
            bannerGroup = warningBanner.gameObject.AddComponent<CanvasGroup>();
            bannerGroup.blocksRaycasts = false;
            SiegeUI.Icon("enemy", warningBanner, -199, 0, 44, SiegeUI.Red);
            warningLabel = SiegeUI.Label("WarningText", warningBanner, "BOSS XUẤT HIỆN",
                25, 0, 374, 63, 36, SiegeUI.White);
            warningFlash.gameObject.SetActive(false);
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
    }
}
