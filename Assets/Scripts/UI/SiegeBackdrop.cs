using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace AnutoTD.UI
{
    // Capture the previous view once, only while a modal pauses the game.
    // The capture stays in GPU memory and is released as soon as the modal closes.
    public sealed class SiegeBackdrop : MonoBehaviour
    {
        private CanvasGroup group;
        private RawImage preview;
        private RenderTexture reduced;
        private float originalAlpha;

        private void OnEnable()
        {
            if (Application.isBatchMode) return;
            if (group == null)
            {
                var container = MenuUIFactory.Stretch("FrostedGlass", transform.parent);
                container.SetSiblingIndex(transform.GetSiblingIndex());
                preview = container.gameObject.AddComponent<RawImage>();
                preview.raycastTarget = false;
                preview.color = Color.white;
                if (SystemInfo.graphicsUVStartsAtTop) preview.uvRect = new Rect(0, 1, 1, -1);
                group = GetComponent<CanvasGroup>();
                if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            }
            preview.gameObject.SetActive(false);
            originalAlpha = group.alpha;
            group.alpha = 0;
            StartCoroutine(Capture());
        }

        private IEnumerator Capture()
        {
            yield return new WaitForEndOfFrame();
            if (Screen.width <= 0 || Screen.height <= 0) { group.alpha = originalAlpha; yield break; }
            var source = RenderTexture.GetTemporary(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
            int height = Mathf.Clamp(Screen.height / 12, 60, 90);
            int width = Mathf.Max(1, height * Screen.width / Screen.height);
            var half = RenderTexture.GetTemporary(width * 2, height * 2, 0);
            var previous = RenderTexture.active;
            try
            {
                source.filterMode = half.filterMode = FilterMode.Bilinear;
                ScreenCapture.CaptureScreenshotIntoRenderTexture(source);
                reduced = RenderTexture.GetTemporary(width, height, 0);
                reduced.filterMode = FilterMode.Bilinear;
                Graphics.Blit(source, half);
                Graphics.Blit(half, reduced);
                // Alternating 2:1 bilinear passes smooth text and fine edges behind the panel.
                for (int i = 0; i < 3; i++)
                {
                    Graphics.Blit(reduced, half);
                    Graphics.Blit(half, reduced);
                }
                preview.texture = reduced;
                preview.gameObject.SetActive(true);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(half);
                RenderTexture.ReleaseTemporary(source);
                group.alpha = originalAlpha;
            }
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (group != null) group.alpha = originalAlpha;
            if (preview != null)
            {
                preview.texture = null;
                preview.gameObject.SetActive(false);
            }
            if (reduced != null) RenderTexture.ReleaseTemporary(reduced);
            reduced = null;
        }

        private void OnDestroy()
        {
            if (preview != null) Destroy(preview.gameObject);
        }
    }
}
