using UnityEngine;
using static VesperTwilightCourier.EclipseArt;

namespace VesperTwilightCourier
{
    // A brass lock fires a floor sweep. Its airborne counterpart marks where Vesper was standing.
    public sealed class SealKeeper : MonoBehaviour
    {
        public Sprite seal, orb, spike, glow, white, diamond;
        public GameObject barrier;
        public bool airborne;
        public int armor;
        public float floor;
        public float offset;
        SpriteRenderer dial, pupil, aura;
        SpriteRenderer[] pips;
        Collider2D player;
        SunRay ray;
        float clock, cooldown, flash;
        bool open;
        int hits;

        void Start()
        {
            aura = Layer(transform, glow, Vector2.zero, 5, Gold, 3);
            dial = Layer(transform, seal, Vector2.zero, 2.65f, Color.white, 5);
            pupil = Layer(transform, orb, Vector2.zero, 1.35f, Color.white, 6);
            for (int i = -1; i <= 1; i += 2)
            {
                var wing = Layer(transform, spike, new Vector2(i * 1.13f, .13f), .48f, Gold, 4);
                wing.transform.localRotation = Quaternion.Euler(0, 0, i * (airborne ? 65 : 28));
            }
            if (gameObject.scene.name == Campaign.SceneName(2)) armor += 2;
            else if (airborne) armor++;
            pips = new SpriteRenderer[armor];
            for (int i = 0; i < armor; i++)
                pips[i] = Layer(transform, diamond, new Vector2((i - (armor-1)*.5f)*.39f, 1.52f), .34f, Ice, 7);
            Receiver(transform, .91f, Strike);
            cooldown = offset;
        }

        bool Strike()
        {
            if (!open || flash > 0 || hits == armor) return false;
            flash = .18f;
            pips[hits++].enabled = false;
            AudioManager.Instance?.PlayZap();
            if (hits == armor)
            {
                GameManager.Instance.sky?.Ripple(transform.position, true);
                if (barrier) barrier.SetActive(false);
                AudioManager.Instance?.PlayWardShatter();
                CameraController.Instance?.TriggerShake(.18f, .2f);
                Destroy(gameObject);
            }
            return true;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (!gm || !gm.IsPlaying) return;
            if (!player) player = gm.playerController.GetComponent<Collider2D>();
            float x = transform.position.x;
            float dx = player.transform.position.x - x;
            if (ray != null && ray.Tick(player, gm.playerHealth))
            {
                ray = null;
                open = true;
                cooldown = gm.CurrentLevel == 2 ? .98f : airborne ? 1.14f : 1.38f;
            }
            if (Mathf.Abs(dx) > 13 || gm.playerHealth.IsDead) return;

            clock += Time.deltaTime;
            flash -= Time.deltaTime;
            if (airborne)
                transform.position = new Vector3(x, floor + 3.1f + 1.34f * Mathf.Sin(clock * 2.4f), 0);
            if (ray == null && (cooldown -= Time.deltaTime) <= 0)
            {
                open = false;
                AudioManager.Instance?.PlayBossTelegraph();
                ray = airborne
                    ? new SunRay(transform.parent, white, new Vector2(x + dx, floor + 5), new Vector2(3.1f, 14), .74f, 30)
                    : new SunRay(transform.parent, white, new Vector2(x - 4, floor + .57f), new Vector2(18, 1.08f), 1.02f, 24);
            }
            dial.transform.Rotate(0, 0, (open ? -40 : 128) * Time.deltaTime);
            dial.color = open ? Ice : Gold;
            aura.color = flash > 0 ? Color.white : open ? Ice : Rose;
            pupil.color = open ? Color.white : new Color(.44f, .19f, .14f);
        }
    }
}
