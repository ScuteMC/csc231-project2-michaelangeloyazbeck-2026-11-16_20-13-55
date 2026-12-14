using UnityEngine;
using UnityEngine.UI;

namespace VesperTwilightCourier
{
    // A one-dimensional wash keeps text legible over any crop of the illustration.
    public sealed class InkWash : RawImage
    {
        const int Length = 128;
        Texture2D strip;
        public void SetStops(Color start, Color middle, Color end, float stop, bool vertical)
        {
            strip = new Texture2D(vertical ? 1 : Length, vertical ? Length : 1, TextureFormat.RGBA32, false)
                { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[Length];
            for (int i = 0; i < Length; ++i)
            {
                float f = i / (float)(Length - 1);
                pixels[i] = f < stop ? Color.Lerp(start, middle, f / stop) :
                    Color.Lerp(middle, end, (f - stop) / (1 - stop));
            }
            strip.SetPixels32(pixels);
            strip.Apply(false, true);
            texture = strip;
        }
        protected override void OnDestroy()
        {
            if (strip) Destroy(strip);
            base.OnDestroy();
        }
    }
}
