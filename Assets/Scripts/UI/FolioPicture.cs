using UnityEngine;
using UnityEngine.UI;

namespace VesperTwilightCourier
{
    // Native aspect cover, including resized standalone windows. A focal point keeps the subject in view.
    public sealed class FolioPicture : RawImage
    {
        float focus;

        public void SetArt(string name, float center = .5f)
        {
            focus = center;
            texture = Resources.Load<Texture2D>("Visions/" + name);
            Fit();
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            Fit();
        }

        void Fit()
        {
            var box = rectTransform.rect;
            if (!texture || box.width <= 0 || box.height <= 0) return;
            float ratio = box.width * texture.height / (box.height * texture.width);
            float w = Mathf.Min(1, ratio), h = Mathf.Min(1, 1 / ratio);
            uvRect = new Rect(Mathf.Clamp(focus - w * .5f, 0, 1 - w), (1 - h) * .5f, w, h);
        }
    }
}
