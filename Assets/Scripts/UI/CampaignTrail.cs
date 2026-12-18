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
    public sealed class CampaignTrail : Graphic
    {
        private Vector2[] points;
        private bool[] cleared;

        internal void SetPath(Vector2[] positions, int first)
        {
            raycastTarget = false;
            points = positions;
            cleared = new bool[points.Length - 1];
            for (int i = 0; i < cleared.Length; i++) cleared[i] = SaveSystem.GetBestStars(first + i) > 0;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (points == null) return;
            Color edge = Hex("061B22AD"), dash = Hex("FFF7DE"), shade = Hex("06202970");
            Vector2 drop = new Vector2(0, -3);
            float phase = 0;
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector2 a = points[i], b = points[i + 1], dir = (b - a).normalized;
                float length = (b - a).magnitude;
                Stroke(mesh, a + drop, b + drop, 13, shade);
                Stroke(mesh, a, b, 11, edge);
                if (cleared[i]) Stroke(mesh, a, b, 5, Hex("FFBE3F"));
                else for (float d = 34 - phase; d < length - 30; d += 17)
                {
                    Vector2 start = a + d * dir, end = start + 5 * dir;
                    Stroke(mesh, start, end, 4, dash);
                    RoundEnd(mesh, start, dir, dash);
                    RoundEnd(mesh, end, -dir, dash);
                }
                phase = (phase + length) % 17;
            }
        }

        private static void RoundEnd(VertexHelper mesh, Vector2 center, Vector2 direction, Color tint)
        {
            int n = mesh.currentVertCount;
            mesh.AddVert(center, tint, Vector2.zero);
            for (int i = 0; i <= 6; i++)
            {
                float angle = i * Mathf.PI / 6;
                Vector2 offset = Vector2.Perpendicular(direction) * Mathf.Cos(angle) + direction * Mathf.Sin(angle);
                mesh.AddVert(center - offset * 2, tint, Vector2.zero);
                if (i > 0) mesh.AddTriangle(n, n + i, n + i + 1);
            }
        }

        private static void Stroke(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color tint)
        {
            Vector2 offset = Vector2.Perpendicular((b - a).normalized) * (width / 2);
            int n = mesh.currentVertCount;
            mesh.AddVert(a + offset, tint, Vector2.zero);
            mesh.AddVert(b + offset, tint, Vector2.zero);
            mesh.AddVert(b - offset, tint, Vector2.zero);
            mesh.AddVert(a - offset, tint, Vector2.zero);
            mesh.AddTriangle(n, n + 1, n + 2);
            mesh.AddTriangle(n, n + 2, n + 3);
        }
    }
}
