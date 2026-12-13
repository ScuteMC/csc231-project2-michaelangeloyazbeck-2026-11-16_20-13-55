using UnityEngine;

namespace VesperTwilightCourier
{
    [RequireComponent(typeof(Collider2D), typeof(SpriteRenderer))]
    public class StormRelay : MonoBehaviour
    {
        public GameObject gate;
        public GameObject poweredCurrent;
        public string message = "RELAY CHARGED";

        public bool IsCharged { get; private set; }

        public bool TryCharge()
        {
            if (IsCharged) return false;

            IsCharged = true;
            if (GameManager.Instance) GameManager.Instance.sky?.Ripple(transform.position);
            GetComponent<SpriteRenderer>().color = new Color(0.62f, 1f, 0.84f);
            if (gate != null) gate.SetActive(false);
            if (poweredCurrent != null) poweredCurrent.SetActive(true);
            AudioManager.Instance?.PlayCheckpoint();
            UIManager.Instance?.ShowBanner(message, 2.4f);
            return true;
        }
    }
}
