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
            panel = (RectTransform)canvas.Find("Briefing");
            SiegeUI.BindFonts(panel);
            page = (RectTransform)panel.Find("Stage");
            summary = (RectTransform)page.Find("Summary");
            details = page.Find("Forecast") as RectTransform;
            page.Find("Play").GetComponent<Button>().onClick.AddListener(Play);
            summary.Find("Details").GetComponent<Button>().onClick.AddListener(ShowDetails);
        }

        private void NewPage()
        {
            if(details!=null){Destroy(details.gameObject);details=null;}
            selectedStage=null;
            summary.gameObject.SetActive(true);
        }

        internal void ShowLocked(int firstStage)
        {
            NewPage();
            page.Find("Title").GetComponent<TextMeshProUGUI>().text="Khu vực chưa mở";
            summary.gameObject.SetActive(false);
            page.Find("Play").gameObject.SetActive(false);
        }

        public void Show(int stageIndex)
        {
            if(!SaveSystem.IsStageUnlocked(stageIndex))return;
            NewPage();
            selectedStage=Resources.Load<StageConfigSO>($"Stages/StageConfig_{stageIndex:00}");
            if(selectedStage==null)return;
            var s=selectedStage;
            page.Find("Title").GetComponent<TextMeshProUGUI>().text=$"Màn {stageIndex:00}";
            page.Find("Play").gameObject.SetActive(true);
            int earned=SaveSystem.GetBestStars(stageIndex),star=0;
            foreach(Transform child in page)if(child.name=="star")child.GetComponent<Image>().color=star++<earned?Gold:Hex("38505B");
            summary.Find("Health").GetComponent<TextMeshProUGUI>().text=$"{s.baseHealth} HP";
            summary.Find("Credits").GetComponent<TextMeshProUGUI>().text=s.startingCredits.ToString();
            summary.Find("Waves").GetComponent<TextMeshProUGUI>().text=$"{s.waves.Count} đợt";
            summary.Find("Challenge").GetComponent<TextMeshProUGUI>().text=Challenge(s);
            summary.Find("Details/MapPreview").GetComponent<Image>().sprite=SpriteAt(mapSprites,s.mapIndex);
            BindUnits(true,s.allowedTowers.ConvertAll(x=>(int)x),-127);
            BindUnits(false,s.enemyPreviews.ConvertAll(x=>(int)x.enemyType),-243);
        }

        private void BindUnits(bool tower,System.Collections.Generic.List<int> ids,float y)
        {
            var slots=new System.Collections.Generic.List<Transform>();
            foreach(Transform child in summary)
                if(child.name.StartsWith(tower?"Tower":"Enemy"))slots.Add(child);
            float width=Mathf.Min(78,(466f+5)/Mathf.Max(1,ids.Count)-5);
            for(int i=0;i<slots.Count;i++){
                var slot=slots[i];slot.gameObject.SetActive(i<ids.Count);if(i>=ids.Count)continue;
                int id=ids[i];var rect=(RectTransform)slot;
                rect.anchoredPosition=new Vector2(-232+width/2+i*(width+5),y);rect.sizeDelta=new Vector2(width,72);
                var icon=slot.Find("Unit").GetComponent<Image>();icon.sprite=UnitArt(tower,id);
                SiegeUI.StyleUnit(icon);icon.rectTransform.sizeDelta=Vector2.one*Mathf.Min(width-2,tower?68:ids.Count>=8?46:61);
                var button=slot.GetComponent<Button>();button.onClick.RemoveAllListeners();
                button.onClick.AddListener(()=>SiegeBook.Open(bookParent,tower,id));
            }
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


}
