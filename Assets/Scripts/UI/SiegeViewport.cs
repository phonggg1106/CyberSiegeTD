using UnityEngine;
using UnityEngine.EventSystems;

namespace AnutoTD.UI
{
    // Uniform fit within any existing overlay CanvasScaler, including the 1920 x 1080 battle canvas.
    [DisallowMultipleComponent]
    public sealed class SiegeViewport : UIBehaviour
    {
        protected override void OnEnable()
        {
            base.OnEnable();
            // CanvasScaler applies the final canvas size just before rendering. Our fixed
            // 1600 x 900 rect can keep its dimensions even when its parent changes size.
            Canvas.preWillRenderCanvases += Resize;
            Resize();
        }

        protected override void OnDisable()
        {
            Canvas.preWillRenderCanvases -= Resize;
            base.OnDisable();
        }

        private void Resize()
        {
            if (!(transform.parent is RectTransform parent)) return;
            Rect bounds = parent.rect;
            float scale = Mathf.Min(bounds.width / 1600f, bounds.height / 900f);
            if (scale > 0 && !Mathf.Approximately(transform.localScale.x, scale))
                transform.localScale = Vector3.one * scale;
        }
    }
}
