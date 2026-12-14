using UnityEngine;
using UnityEngine.UI;

namespace VesperTwilightCourier
{
    // One draw call for the motes blown off the letter on the title page.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LetterDust : MaskableGraphic
    {
        protected override void Awake()
        {
            useLegacyMeshGeneration = false;
            base.Awake();
        }
        float time;
        void Update()
        {
            if (CourierOptions.Calm) return;
            time += Time.unscaledDeltaTime;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            for (int i = 0; i < 56; ++i)
            {
                float a = i * 13.72f;
                float t = Mathf.Repeat(time * (.042f + .004f * (i % 12)) + .75487f * i, 1);
                float x = .55f + .44f * Mathf.Sin(a) + .045f * Mathf.Sin(t * 5 + a);
                float y = .12f + t * .87f;
                var p = Rect.NormalizedToPoint(rect, new Vector2(x, y));
                float r = 1.25f + 1.12f * Mathf.Sin(i * 8.62f);
                var tint = i % 3 == 0 ? new Color(.72f, .87f, 1) : new Color(1, .81f, .45f);
                tint.a = Mathf.Sin(t * Mathf.PI) * (.5f + .4f * Mathf.Sin(17 * t + a));
                int n = vh.currentVertCount;
                vh.AddVert(p + Vector2.up * r * 1.8f, tint, Vector2.zero);
                vh.AddVert(p + Vector2.right * r, tint, Vector2.zero);
                vh.AddVert(p - Vector2.up * r * 1.8f, tint, Vector2.zero);
                vh.AddVert(p - Vector2.right * r, tint, Vector2.zero);
                vh.AddTriangle(n, n+1, n+2);
                vh.AddTriangle(n, n+2, n+3);
            }
        }
    }
}
