using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using AnutoTD.Core;
using AnutoTD.Data;

namespace AnutoTD.UI
{
    public class StageBriefingUI : MonoBehaviour
    {
        private static readonly string[] MapNames =
            { "OUTPOST", "INDUSTRIAL", "WASTELAND", "ENERGY", "CORE" };

        private GameObject overlay;
        private TextMeshProUGUI title;
        private TextMeshProUGUI stats;
        private TextMeshProUGUI enemyTraits;
        private TextMeshProUGUI waveEvents;
        private Image mapPreview;
        private RectTransform towerRow;
        private RectTransform enemyRow;
        private Sprite[] mapSprites;
        private Sprite[] towerSprites;
        private Sprite[] enemySprites;
        private StageConfigSO selectedStage;

        public void Initialize(RectTransform canvas, Sprite panelSprite, Sprite ribbonSprite,
            Sprite[] maps, Sprite[] towers, Sprite[] enemies)
        {
            mapSprites = maps;
            towerSprites = towers;
            enemySprites = enemies;

            RectTransform dim = MenuUIFactory.Stretch("BriefingOverlay", canvas);
            overlay = dim.gameObject;
            MenuUIFactory.Image(dim, null, new Color(0, 0.02f, 0.06f, 0.86f), true);

            RectTransform panel = MenuUIFactory.Rect("BriefingPanel", dim,
                new Vector2(1120, 855), Vector2.zero);
            MenuUIFactory.Image(panel, panelSprite, Color.white, true);

            RectTransform ribbon = MenuUIFactory.Rect("Ribbon", panel,
                new Vector2(870, 225), new Vector2(0, 350));
            MenuUIFactory.Image(ribbon, ribbonSprite, Color.white);
            title = MenuUIFactory.Text("StageTitle", panel, string.Empty,
                new Vector2(690, 65), new Vector2(0, 365), 43);

            RectTransform previewFrame = MenuUIFactory.Rect("MapPreviewFrame", panel,
                new Vector2(490, 245), new Vector2(-270, 151));
            MenuUIFactory.Image(previewFrame, null, new Color(0.03f, 0.11f, 0.22f, 0.95f));
            RectTransform preview = MenuUIFactory.Rect("MapPreview", previewFrame,
                new Vector2(470, 220), Vector2.zero);
            mapPreview = MenuUIFactory.Image(preview, null, Color.white);

            stats = MenuUIFactory.Text("StageStats", panel, string.Empty,
                new Vector2(465, 235), new Vector2(255, 150), 27, TextAlignmentOptions.MidlineLeft);
            stats.font = MenuUIFactory.HudFont;
            stats.enableAutoSizing = true;
            stats.fontSizeMin = 18f;
            stats.fontSizeMax = 27f;
            waveEvents = MenuUIFactory.Text("WaveEvents", panel, "", new Vector2(1000f, 26f),
                new Vector2(0f, 14f), 15);
            waveEvents.font = MenuUIFactory.HudFont;
            waveEvents.color = new Color(1f, 0.78f, 0.5f);
            waveEvents.enableAutoSizing = true;
            waveEvents.fontSizeMin = 11f;
            waveEvents.fontSizeMax = 15f;
            MenuUIFactory.Text("TowerHeading", panel, "SÚNG ĐƯỢC DÙNG",
                new Vector2(650, 50), new Vector2(0, -25), 30);
            towerRow = MenuUIFactory.Rect("TowerRow", panel,
                new Vector2(870, 105), new Vector2(0, -102));

            MenuUIFactory.Text("EnemyHeading", panel, "QUÁI DỰ KIẾN",
                new Vector2(650, 45), new Vector2(0, -177), 28);
            enemyRow = MenuUIFactory.Rect("EnemyRow", panel,
                new Vector2(880, 72), new Vector2(0, -235));
            enemyTraits = MenuUIFactory.Text("EnemyTraits", panel, string.Empty,
                new Vector2(940, 75), new Vector2(0, -299), 18);

            Button close = MenuUIFactory.Button("Close", panel, null, "ĐÓNG",
                new Vector2(220, 62), new Vector2(-150, -376), Hide);
            close.GetComponent<Image>().color = new Color(0.14f, 0.28f, 0.44f, 1f);
            Button play = MenuUIFactory.Button("Play", panel, null, "BẮT ĐẦU",
                new Vector2(220, 62), new Vector2(150, -376), Play);
            play.GetComponent<Image>().color = new Color(0.12f, 0.45f, 0.54f, 1f);

            overlay.SetActive(false);
        }

        public void Show(int stageIndex)
        {
            if (!SaveSystem.IsStageUnlocked(stageIndex)) return;
            selectedStage = Resources.Load<StageConfigSO>($"Stages/StageConfig_{stageIndex:00}");
            if (selectedStage == null)
            {
                Debug.LogError($"Không tìm thấy cấu hình màn {stageIndex}.");
                return;
            }

            int mapIndex = Mathf.Clamp(selectedStage.mapIndex, 0, MapNames.Length - 1);
            title.text = $"MÀN {stageIndex:00}  •  {MapNames[mapIndex]}";
            stats.text = $"TIỀN KHỞI ĐẦU: {selectedStage.startingCredits}$\n" +
                $"MÁU NHÀ: {selectedStage.baseHealth}\n" +
                $"SỐ WAVE: {selectedStage.waves.Count}\n" +
                $"SAO CAO NHẤT: {SaveSystem.GetBestStars(stageIndex)}/3";
            if (selectedStage.challengeType != StageChallengeType.None)
                stats.text += "\n\n<size=20><color=#FFE39A>ĐIỀU KIỆN THẮNG</color>\n" +
                    StageChallengeManager.Description(selectedStage) + "</size>";
            mapPreview.sprite = SpriteAt(mapSprites, mapIndex);
            var forecast = new List<string>();
            for (int wave = 2; wave <= selectedStage.waves.Count; wave++)
            {
                WaveEventType type = WaveSpawner.EventForWave(stageIndex, wave);
                string name = type == WaveEventType.Fog ? "Sương mù" :
                    type == WaveEventType.Haste ? "Cuồng tốc" : "Nhiễu bệ";
                forecast.Add($"W{wave}: {name}");
            }
            waveEvents.text = "BIẾN CỐ  •  " + string.Join("  |  ", forecast);

            ClearChildren(towerRow);
            for (int i = 0; i < selectedStage.allowedTowers.Count; i++)
            {
                TowerType type = selectedStage.allowedTowers[i];
                int iconIndex = (int)type / 3;
                float x = (i - (selectedStage.allowedTowers.Count - 1) * 0.5f) * 170;
                RectTransform icon = MenuUIFactory.Rect(type.ToString(), towerRow,
                    new Vector2(74, 74), new Vector2(x, 11));
                MenuUIFactory.Image(icon, SpriteAt(towerSprites, iconIndex), Color.white);
                MenuUIFactory.Text("Name", towerRow, TowerName(type),
                    new Vector2(158, 27), new Vector2(x, -41), 19);
            }

            ClearChildren(enemyRow);
            List<EnemyPreviewInfo> previews = selectedStage.enemyPreviews;
            StringBuilder traits = new StringBuilder();
            for (int i = 0; i < previews.Count; i++)
            {
                EnemyPreviewInfo info = previews[i];
                float x = (i - (previews.Count - 1) * 0.5f) * 84;
                RectTransform icon = MenuUIFactory.Rect(info.enemyType.ToString(), enemyRow,
                    new Vector2(63, 63), new Vector2(x, 0));
                MenuUIFactory.Image(icon, SpriteAt(enemySprites, (int)info.enemyType), Color.white);
                if (traits.Length > 0) traits.Append("    •    ");
                traits.Append(info.enemyType).Append(": ").Append(info.traitDescription);
            }
            enemyTraits.text = traits.ToString();
            overlay.SetActive(true);
        }

        private void Hide()
        {
            overlay.SetActive(false);
        }

        private void Play()
        {
            if (selectedStage != null) StageManager.LaunchStage(selectedStage.stageIndex);
        }

        private static Sprite SpriteAt(Sprite[] sprites, int index)
        {
            return sprites != null && index >= 0 && index < sprites.Length ? sprites[index] : null;
        }

        private static string TowerName(TowerType type)
        {
            switch (type)
            {
                case TowerType.Canon: return "CANON";
                case TowerType.SimpleLaser: return "LASER";
                case TowerType.GlueGun: return "GLUE";
                case TowerType.Mortar: return "MORTAR";
                default: return type.ToString().ToUpperInvariant();
            }
        }

        private static void ClearChildren(Transform parent)
        {
            foreach (Transform child in parent)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }
    }
}
