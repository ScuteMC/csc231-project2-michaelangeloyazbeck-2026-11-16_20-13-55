using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace VesperTwilightCourier
{
    public sealed class DawnEnding : MonoBehaviour
    {
        public SpriteRenderer horizonGlow;
        public Light2D sceneLight;

        public void Reveal()
        {
            StartCoroutine(FadeInDawn());
        }

        private IEnumerator FadeInDawn()
        {
            const float duration = 2.4f;
            Color initialLight = sceneLight.color;
            float initialIntensity = sceneLight.intensity;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed = Mathf.Min(duration, elapsed + Time.unscaledDeltaTime);
                float blend = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                horizonGlow.color = new Color(1f, 0.61f, 0.29f, blend * 0.8f);
                sceneLight.color = Color.Lerp(initialLight, new Color(1f, 0.82f, 0.61f), blend);
                sceneLight.intensity = Mathf.Lerp(initialIntensity, 1.35f, blend);
                yield return null;
            }
        }
    }
}
