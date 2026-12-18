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
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CampaignPin : Graphic, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] internal TextMeshProUGUI number;
        [SerializeField] internal bool cleared;
        [SerializeField] internal GameObject hoverBadge;
        private bool chosen, hovered;

        internal void Bind(int stage, UnityEngine.Events.UnityAction action)
        {
            number = transform.Find("Number").GetComponent<TextMeshProUGUI>();
            number.text=stage.ToString("00");
            int stars=SaveSystem.GetBestStars(stage);
            cleared=stars>0;
            bool unlocked=SaveSystem.IsStageUnlocked(stage);
            var button=GetComponent<Button>();
            button.interactable=unlocked;
            button.onClick.RemoveAllListeners();button.onClick.AddListener(action);
            transform.Find("Locked").gameObject.SetActive(!unlocked);
            transform.Find("lock").gameObject.SetActive(!unlocked);
            var row=transform.Find("Stars");row.gameObject.SetActive(unlocked&&stars>0);
            int i=0;foreach(var star in row.GetComponentsInChildren<Image>(true))
                if(star.name=="star")star.color=i++<stars?Gold:Hex("38505B");
            var data=Resources.Load<StageConfigSO>($"Stages/StageConfig_{stage:00}");
            bool boss=data!=null&&data.waves.Exists(StageBriefingUI.HasBoss);
            var badge=transform.Find("Boss");
            badge.gameObject.SetActive(unlocked&&boss&&stage%10==0&&stars==0);
            badge.GetComponent<RectTransform>().anchoredPosition=stars>0?new Vector2(33,30):new Vector2(0,-34);
            hoverBadge=unlocked&&boss&&(stars>0||stage%10!=0)?badge.gameObject:null;
            SelectPin(false);SetVerticesDirty();
        }

        internal void SelectPin(bool selected)
        {
            if (chosen == selected) return;
            chosen = selected;
            number.color = chosen ? Hex("10232C") : Hex("ECEDE0");
            SetVerticesDirty();
        }

        public void OnPointerEnter(PointerEventData data)
        {
            if (!GetComponent<Button>().interactable) return;
            SetHover(true);
        }

        public void OnPointerExit(PointerEventData data) => SetHover(false);

        private void SetHover(bool value)
        {
            hovered = value;
            transform.localScale = Vector3.one * (value ? 1.08f : 1);
            if (hoverBadge != null) hoverBadge.SetActive(value);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (chosen)
            {
                for (int i = 0; i < 2; i++)
                {
                    int n = mesh.currentVertCount;
                    float y = i == 0 ? 75 : 78;
                    Color tint = i == 0 ? Hex("071822B0") : Gold;
                    mesh.AddVert(new Vector2(-14, y), tint, Vector2.zero);
                    mesh.AddVert(new Vector2(14, y), tint, Vector2.zero);
                    mesh.AddVert(new Vector2(0, y - 17), tint, Vector2.zero);
                    mesh.AddTriangle(n, n + 1, n + 2);
                }
                Disc(mesh, 52, 0, Hex("112B35"));
                Disc(mesh, 48, 0, Gold);
            }
            else Disc(mesh, 44, -7, Hex("07182266"));
            Disc(mesh, chosen ? 42 : 41, -4, chosen ? Hex("10232C") : Hex("081C23"));
            Disc(mesh, 38, 0, hovered ? Color.white : cleared || chosen ? Hex("FFF3CD") : Hex("9AACAA"));
            Disc(mesh, 34, 0, chosen ? Hex("E89022") : Hex("071820"));
            Disc(mesh, 31, 3, chosen ? Hex("FFB929") : cleared ? Hex("174249") : Hex("102732"));
        }

        private static void Disc(VertexHelper mesh, float r, float y, Color tint)
        {
            int n = mesh.currentVertCount;
            mesh.AddVert(new Vector2(0, y), tint, Vector2.zero);
            for (int i = 0; i <= 64; i++)
            {
                float a = -2 * Mathf.PI * i / 64;
                mesh.AddVert(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r + y), tint, Vector2.zero);
                if (i > 0) mesh.AddTriangle(n, n + i, n + i + 1);
            }
        }
    }
}
