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

        bool prompted;
        float waiting;

        void Update()
        {
            var game = GameManager.Instance;
            if (IsCharged || !game || !game.IsPlaying || !gate) return;
            // The last three-star flight often lands between the seal and the chain.
            // Give the player a moment to turn and fire before offering help.
            var feet = game.playerController.transform.position;
            float gap = gate.transform.position.x - feet.x;
            if (gap < 0 || gap > 2.8f || Mathf.Abs(feet.y + 1 - transform.position.y) > 1.7f)
            {
                waiting = 0;
                prompted = false;
                return;
            }
            if (prompted || (waiting += Time.deltaTime) < .65f) return;
            prompted = true;
            float distance = feet.x - transform.position.x;
            string cue = distance > 18 ? "GO LEFT  ·  FIND THE RED SEAL" :
                game.LightningAmmo <= 0 ? "COLLECT THE BLUE WISP FOR LIGHTNING" :
                distance > 1 ? "TURN LEFT  ·  SHOOT THE RED SEAL" : "SHOOT THE RED SEAL";
            UIManager.Instance?.ShowBanner(cue, 2.6f);
        }

        public bool TryCharge()
        {
            if (IsCharged) return false;

            IsCharged = true;
            if (GameManager.Instance) GameManager.Instance.sky?.Ripple(transform.position);
            GetComponent<SpriteRenderer>().color = new Color(0.62f, 1f, 0.84f);
            if (gate != null) gate.SetActive(false);
            if (poweredCurrent != null) poweredCurrent.SetActive(true);
            AudioManager.Instance?.PlayResonance();
            UIManager.Instance?.ShowBanner(message, 2.4f);
            return true;
        }
    }
}
