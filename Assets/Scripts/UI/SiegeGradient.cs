using UnityEngine;
using UnityEngine.UI;

namespace AnutoTD.UI
{
    public sealed class SiegeGradient : BaseMeshEffect
    {
        [SerializeField] private Color start, end;
        [SerializeField] private bool vertical;

        public void Set(Color from, Color to, bool topDown = false)
        {
            start = from;
            end = to;
            vertical = topDown;
            graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;
            var r = graphic.rectTransform.rect;
            var vertex = new UIVertex();
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref vertex, i);
                var p = vertex.position;
                float t = vertical ? Mathf.InverseLerp(r.yMax, r.yMin, p.y) : Mathf.InverseLerp(r.xMin, r.xMax, p.x);
                vertex.color = Color.Lerp(start, end, t) * (Color)vertex.color;
                mesh.SetUIVertex(vertex, i);
            }
        }
    }
}
