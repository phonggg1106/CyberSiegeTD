using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using AnutoTD.Core;
using AnutoTD.Data;
using static AnutoTD.UI.SiegeUI;

namespace AnutoTD.UI
{
    // The briefing stays beside the map. Its second page is reachable by touch as well as mouse.
    public class StageBriefingUI : MonoBehaviour
    {
        private Transform bookParent;
        private RectTransform panel, page, summary, details;
        private Sprite[] mapSprites, towerSprites, enemySprites;
        private StageConfigSO selectedStage;

        public void Initialize(RectTransform canvas, Sprite panelSprite, Sprite ribbonSprite,
            Sprite[] maps, Sprite[] towers, Sprite[] enemies)
        {
            bookParent = canvas.GetComponentInParent<Canvas>().transform;
            mapSprites = maps;
            towerSprites = towers;
            enemySprites = enemies;
            panel = Rect("Briefing", canvas, 530, -47, 540, 806);
            Pic("Panel", panel, Art("BriefWash"), 0, 0, 540, 806, false).raycastTarget = true;
            Box("Edge", panel, -269, 0, 2, 806, Hex("47606A"));
        }

        private void NewPage()
        {
            if (page != null)
            {
                page.gameObject.SetActive(false);
                Destroy(page.gameObject);
            }
            page = Rect("Stage", panel, 0, 0, 540, 806);
            selectedStage = null;
            summary = details = null;
        }

        internal void ShowLocked(int firstStage)
        {
            NewPage();
            Icon("lock", page, 0, 65, 58, Gold);
            Label("Locked", page, "Khu vực chưa mở", 0, 0, 470, 60, 31, White);
            Label("Requirement", page, $"Hoàn thành màn {firstStage - 1:00} để mở khu vực này.",
                0, -53, 470, 60, 21, Muted);
        }

        public void Show(int stageIndex)
        {
            if (!SaveSystem.IsStageUnlocked(stageIndex)) return;
            if (selectedStage != null && selectedStage.stageIndex == stageIndex)
            {
                ShowSummary();
                return;
            }
            NewPage();
            selectedStage = Resources.Load<StageConfigSO>($"Stages/StageConfig_{stageIndex:00}");
            if (selectedStage == null)
            {
                Label("Missing", page, $"Không tìm thấy dữ liệu màn {stageIndex:00}.", 0, 0, 460, 70, 23, White);
                return;
            }
            Label("Title", page, $"Màn {stageIndex:00}", -61, 356, 342, 60, 37, White, TextAlignmentOptions.Left)
                .characterSpacing = -2.7f;
            int stars = SaveSystem.GetBestStars(stageIndex);
            for (int i = 0; i < 3; i++)
                Icon("star", page, 160.5f + i * 30, 357, 27, i < stars ? Gold : Hex("38505B"));

            summary = Rect("Summary", page, 0, 0, 540, 806);
            DrawSummary(selectedStage);
            var play = Btn("Play", page, "Bắt đầu", 0, -337, 468, 74, Play, true, 26);
            play.GetComponentInChildren<TextMeshProUGUI>().rectTransform.anchoredPosition = new Vector2(21.5f, 0);
            Icon("play", play.transform, -58, 0, 30, Ink);
        }

        private void DrawSummary(StageConfigSO s)
        {
            // The map doubles as the forecast button. Keep its artwork clear until hover.
            var frame = Box("Details", summary, 1, 214, 466, 210, Hex("526871"), true);
            frame.sprite = Art("Action");
            frame.type = Image.Type.Sliced;
            frame.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            Fill("Border", frame.transform, Hex("526871"));
            var map = Pic("MapPreview", frame.transform, SpriteAt(mapSprites, s.mapIndex), 0, 0, 462, 206, false);
            var button = frame.gameObject.AddComponent<Button>();
            button.targetGraphic = map;
            button.onClick.AddListener(ShowDetails);
            var prompt = Card("Hint", frame.transform, 150, -73, 133, 40, Hex("071A22F7"));
            Icon("info", prompt.transform, -42, 0, 21, Mint);
            Label("Hint", prompt.transform, "Chi tiết", 14, 0, 90, 34, 18, White);
            frame.gameObject.AddComponent<ForecastHint>().prompt = prompt.gameObject;
            prompt.gameObject.SetActive(false);

            Icon("shield", summary, -219, 77, 26, Mint);
            Label("Health", summary, $"{s.baseHealth} HP", -145, 77, 106, 42, 23, White, TextAlignmentOptions.Left);
            Icon("coin", summary, -18, 77, 21, Gold);
            Label("Credits", summary, s.startingCredits.ToString(), 40, 77, 83, 42, 23, Gold, TextAlignmentOptions.Left);
            Icon("wave", summary, 154, 77, 25, Hex("A0C8E3"));
            Label("Waves", summary, $"{s.waves.Count} đợt", 196, 77, 76, 42, 23, White, TextAlignmentOptions.Right);
            Box("Rule", summary, 1, 44, 466, 1, Hex("35535B"));
            Icon("goal", summary, -221, 16, 22, Gold);
            Tag(summary, "ĐIỀU KIỆN THẮNG", 16, Gold, 32);
            Label("Challenge", summary, Challenge(s), 1, -17, 466, 46, 21, White, TextAlignmentOptions.Left, false);
            Box("Rule", summary, 1, -48, 466, 1, Hex("35535B"));
            Tag(summary, "THÁP KHẢ DỤNG", -76, Muted);
            for (int i = 0; i < s.allowedTowers.Count; i++)
                Unit(true, (int)s.allowedTowers[i], i, s.allowedTowers.Count, -127);
            Tag(summary, "QUÁI DỰ KIẾN", -192, Muted);
            for (int i = 0; i < s.enemyPreviews.Count; i++)
                Unit(false, (int)s.enemyPreviews[i].enemyType, i, s.enemyPreviews.Count, -243);
        }

        private void Unit(bool tower, int id, int i, int count, float y)
        {
            const float gap = 5;
            float width = Mathf.Min(78, (466 + gap) / count - gap);
            float x = -232 + width * 0.5f + i * (width + gap);
            var unit = Frame((tower ? "Tower" : "Enemy") + id, summary, x, y, width, 72,
                Hex("28454E"), Hex("54717A"), true);
            var button = unit.gameObject.AddComponent<Button>();
            button.targetGraphic = unit;
            button.onClick.AddListener(() => SiegeBook.Open(bookParent, tower, id));
            float size = Mathf.Min(width - 2, tower ? 68 : count >= 8 ? 46 : 61);
            Pic("Unit", unit.transform, UnitArt(tower, id), 0, 0, size, size);
        }

        private Sprite UnitArt(bool tower, int id)
        {
            Sprite sprite = Art((tower ? "Tower" : "Enemy") + id);
            return sprite != null ? sprite : tower ? SpriteAt(towerSprites, id / 3) : SpriteAt(enemySprites, id);
        }

        private static Sprite SpriteAt(Sprite[] sprites, int index) =>
            sprites != null && index >= 0 && index < sprites.Length ? sprites[index] : null;

        private static void Tag(Transform parent, string text, float y, Color color, float indent = 0)
        {
            var title = Label("Caption", parent, text, 1 + indent / 2, y, 466 - indent, 28, 17, color, TextAlignmentOptions.Left);
            title.characterSpacing = 7.35f;
        }

        internal static string Challenge(StageConfigSO stage)
        {
            switch (stage != null ? stage.challengeType : StageChallengeType.None)
            {
                case StageChallengeType.PerfectDefense: return "Không để nhà chính mất máu.";
                case StageChallengeType.NoSupportSkills: return "Không dùng kỹ năng hỗ trợ.";
                case StageChallengeType.TowerBudget: return $"Xây tối đa {Mathf.Max(1, stage.challengeLimit)} tháp trong cả màn.";
                case StageChallengeType.NoSelling: return "Không bán tháp trong trận.";
                case StageChallengeType.SingleTowerFamily: return "Chỉ xây một nhánh tháp.";
                default: return "Bảo vệ nhà chính qua tất cả các đợt.";
            }
        }

        private void ShowSummary()
        {
            if (details != null) details.gameObject.SetActive(false);
            summary.gameObject.SetActive(true);
        }

        private void ShowDetails()
        {
            if (SettingsUI.IsOpen) return;
            summary.gameObject.SetActive(false);
            if (details != null)
            {
                details.gameObject.SetActive(true);
                return;
            }
            details = Rect("Forecast", page, 0, 0, 540, 806);
            Tag(details, "DỰ BÁO TỪNG ĐỢT", 295, Gold);
            Btn("Summary", details, "Quay lại", 170, 295, 128, 44, ShowSummary, false, 18);
            float y = 247;
            for (int i = 0; i < selectedStage.waves.Count; i++)
            {
                WaveData wave = selectedStage.waves[i];
                var type = WaveSpawner.EventForWave(selectedStage.stageIndex, i + 1);
                string forecast = type == WaveEventType.Fog ? "Sương mù" :
                    type == WaveEventType.Haste ? "Cuồng tốc" :
                    type == WaveEventType.BlockedPlateaus ? "Nhiễu bệ" : "Bình thường";
                Label("Wave", details, $"Đợt {i + 1:00}", -185, y, 98, 30, 19, White, TextAlignmentOptions.Left);
                Label("Count", details, $"{wave.enemies.Count} quái", -76, y, 112, 30, 18, Muted, TextAlignmentOptions.Left);
                Label("Event", details, forecast, 63, y, 146, 30, 18, White, TextAlignmentOptions.Left, false);
                if (HasBoss(wave))
                {
                    Icon("enemy", details, 164, y, 23, Red);
                    Label("Boss", details, "Boss", 207, y, 55, 30, 18, Red);
                }
                y -= 34;
            }
            Box("Rule", details, 0, y + 7, 468, 1, Line);
            Tag(details, "ĐẶC TÍNH QUÁI", y - 19, Gold);
            y -= 57;
            float step = Mathf.Min(50, (y + 271) / Mathf.Max(1, selectedStage.enemyPreviews.Count - 1));
            foreach (EnemyPreviewInfo enemy in selectedStage.enemyPreviews)
            {
                int id = (int)enemy.enemyType;
                Pic("Enemy", details, UnitArt(false, id), -217, y, 32, 32);
                string name = enemy.enemyType == EnemyType.ShieldBearer ? "Shield Bearer" :
                    enemy.enemyType == EnemyType.WitchBoss ? "Witch Boss" : enemy.enemyType.ToString();
                Label("Name", details, name, -136, y, 123, 30, 17, White, TextAlignmentOptions.Left);
                Label("Trait", details, enemy.traitDescription, 83, y, 302, 31, 17, Muted, TextAlignmentOptions.Left, false);
                y -= step;
            }
        }

        internal static bool HasBoss(WaveData wave) =>
            wave.enemies.Exists(e => e.enemyType == EnemyType.Boss || e.enemyType == EnemyType.WitchBoss);

        private void Play()
        {
            if (!SettingsUI.IsOpen && !SiegeBook.IsOpen && selectedStage != null)
                StageManager.LaunchStage(selectedStage.stageIndex);
        }
    }

    internal sealed class ForecastHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        internal GameObject prompt;
        public void OnPointerEnter(PointerEventData data) => prompt.SetActive(true);
        public void OnPointerExit(PointerEventData data) => prompt.SetActive(false);
        public void OnSelect(BaseEventData data) => prompt.SetActive(true);
        public void OnDeselect(BaseEventData data) => prompt.SetActive(false);
        private void OnDisable() { if (prompt != null) prompt.SetActive(false); }
    }
}
