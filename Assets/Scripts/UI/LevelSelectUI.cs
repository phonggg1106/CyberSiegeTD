using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using AnutoTD.Core;
using AnutoTD.Data;
using static AnutoTD.UI.SiegeUI;

namespace AnutoTD.UI
{
    public class LevelSelectUI : MonoBehaviour
    {
        // Keep the LevelSelect scene's original sprite references intact.
        [Header("Menu assets")]
        [SerializeField] private Sprite backgroundSprite;
        [SerializeField] private Sprite levelTileSprite;
        [SerializeField] private Sprite panelSprite;
        [SerializeField] private Sprite ribbonSprite;
        [SerializeField] private Sprite filledStarSprite;
        [SerializeField] private Sprite emptyStarSprite;
        [SerializeField] private Sprite[] mapPreviews;
        [SerializeField] private Sprite[] towerIcons;
        [SerializeField] private Sprite[] enemyIcons;

        private const int RegionCount = 5;
        private const int PerRegion = 10;
        // The same positions drive both the route and the hit targets on the 1060 × 718 map.
        private static readonly Vector2[] Pins =
        {
            new Vector2(-376, -241), new Vector2(-210, -179), new Vector2(-18, -247),
            new Vector2(160, -164), new Vector2(33, -59), new Vector2(-164, -20),
            new Vector2(-97, 111), new Vector2(110, 78), new Vector2(262, 4), new Vector2(377, 162)
        };
        private readonly CampaignPin[] markers = new CampaignPin[PerRegion];
        private readonly int[] lastSelection = new int[RegionCount];
        [SerializeField] private RectTransform root;
        [SerializeField] private RectTransform regionView;
        [SerializeField] private StageBriefingUI briefing;
        private int region = -1;

        private void Start()
        {
            Time.timeScale = 1f;
            SiegeUI.BindFonts(root);
            var canvas = root.GetComponentInParent<Canvas>().transform;
            root.Find("MainMenuButton").GetComponent<Button>().onClick.AddListener(() => { if (!SettingsUI.IsOpen) SceneManager.LoadScene("MainMenu"); });
            root.Find("Settings").GetComponent<Button>().onClick.AddListener(() => SettingsUI.Create(canvas).Open());
            int stars=0;
            for(int n=1;n<=SaveSystem.MaxStage;n++) stars+=SaveSystem.GetBestStars(n);
            root.Find("TotalStars").GetComponent<TextMeshProUGUI>().text=stars.ToString();
            float starX=576-15*(stars.ToString().Length-1);
            ((RectTransform)root.Find("star")).anchoredPosition=new Vector2(starX,404);
            var rule=(RectTransform)root.Find("Rule");
            rule.anchoredPosition=new Vector2((starX-538)/2,404);rule.sizeDelta=new Vector2(starX+462,1);
            briefing = GetComponent<StageBriefingUI>();
            briefing.Initialize(root, panelSprite, ribbonSprite, mapPreviews, towerIcons, enemyIcons);
            for(int r=0;r<5;r++) root.Find("Region_"+r).gameObject.SetActive(false);
            region=-1;
            int saved = SaveSystem.HighestUnlockedStage;
            int savedRegion = (saved - 1) / PerRegion;
            lastSelection[savedRegion] = saved;
            OpenRegion(savedRegion);
        }

        private void Update()
        {
            if (!ShortcutsEnabled || region < 0 || SettingsUI.IsOpen || SettingsUI.ClosedAtFrame == Time.frameCount) return;
            var keys = Keyboard.current;
            int step = keys.rightArrowKey.wasPressedThisFrame ? 1 : keys.leftArrowKey.wasPressedThisFrame ? -1 : 0;
            if (step == 0) return;
            int current = lastSelection[region] == 0 ? region * PerRegion + 1 : lastSelection[region];
            int next = Mathf.Clamp(current + step, 1, SaveSystem.MaxStage);
            if (next == current || !SaveSystem.IsStageUnlocked(next)) return;
            int target = (next - 1) / PerRegion;
            if (target == region) Select(next);
            else
            {
                lastSelection[target] = next;
                OpenRegion(target);
            }
        }

        private void OpenRegion(int index)
        {
            if(SettingsUI.IsOpen || index==region) return;
            if(regionView!=null)regionView.gameObject.SetActive(false);
            region=index;
            regionView=(RectTransform)root.Find("Region_"+region);
            regionView.gameObject.SetActive(true);
            var trail=regionView.Find("Trail").GetComponent<CampaignTrail>();
            trail.SetPath(Pins,region*10+1);
            for(int i=0;i<5;i++){
                int n=i;
                var tab=regionView.Find("Tab_"+i);
                var button=tab.GetComponent<Button>();
                button.onClick.RemoveAllListeners();button.onClick.AddListener(()=>OpenRegion(n));
            }
            var pins=regionView.GetComponentsInChildren<CampaignPin>(true);
            System.Array.Sort(pins,(a,b)=>System.Array.IndexOf(Pins,((RectTransform)a.transform).anchoredPosition).CompareTo(System.Array.IndexOf(Pins,((RectTransform)b.transform).anchoredPosition)));
            for(int i=0;i<10;i++){
                int stage=region*10+i+1;
                var pin=pins[i];
                markers[i]=pin;pin.Bind(stage,()=>Select(stage));
            }
            int selected=lastSelection[region]==0?region*10+1:lastSelection[region];
            if(SaveSystem.IsStageUnlocked(selected))Select(selected);else briefing.ShowLocked(region*10+1);
        }

        private void Select(int stage)
        {
            if (SettingsUI.IsOpen || !SaveSystem.IsStageUnlocked(stage)) return;
            lastSelection[region] = stage;
            for (int i = 0; i < markers.Length; i++)
                markers[i].SelectPin(i + region * PerRegion + 1 == stage);
            briefing.Show(stage);
        }

    }
}
