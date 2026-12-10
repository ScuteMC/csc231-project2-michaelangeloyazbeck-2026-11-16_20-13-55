using UnityEngine;

namespace VesperTwilightCourier
{
    [RequireComponent(typeof(Collider2D), typeof(SpriteRenderer))]
    public class StormRelay : MonoBehaviour
    {
        public GameObject gate;
        public GameObject poweredCurrent;
        public string message = "RELAY CHARGED";

        private bool charged;

        public bool TryCharge()
        {
            if (charged) return false;

            charged = true;
            GetComponent<SpriteRenderer>().color = new Color(0.62f, 1f, 0.84f);
            if (gate != null) gate.SetActive(false);
            if (poweredCurrent != null) poweredCurrent.SetActive(true);
            AudioManager.Instance?.PlayCheckpoint();
            UIManager.Instance?.ShowBanner(message, 2.4f);
            return true;
        }
    }
}
