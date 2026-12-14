using UnityEngine;
using static VesperTwilightCourier.EclipseArt;

namespace VesperTwilightCourier
{
    // A bell sounds once as the courier approaches. The expanding rim is the only harmful part.
    public sealed class Cantor : MonoBehaviour
    {
        public Sprite glow, facet, white;
        public bool quick;
        readonly SpriteRenderer[] rim = new SpriteRenderer[56];
        Sprite face;
        SpriteRenderer bell, aura;
        CircleCollider2D eye;
        Vector3 home;
        float time, charge, radius, cooldown;
        bool touched;

        void Start()
        {
            home = transform.position;
            var texture = Resources.Load<Texture2D>("Visions/Cantor");
            face = Sprite.Create(texture, new Rect(0,0,texture.width,texture.height),
                new Vector2(.5f,.5f), texture.width, 0, SpriteMeshType.FullRect);
            bell = Layer(transform, face, Vector2.zero, 2.5f, Color.white, 5);
            aura = Layer(transform, glow, Vector2.zero, 5, Ice, 4);
            eye = Receiver(transform, 1.18f, Silence);
            for (int i=0; i<rim.Length; i++)
            {
                rim[i] = Layer(transform, i%4 == 0 ? facet : white, Vector2.zero, .16f, Gold, 6);
                rim[i].transform.localRotation = Quaternion.Euler(0,0,360f*i/rim.Length);
                rim[i].enabled = false;
            }
        }

        bool Silence()
        {
            if (!eye.enabled) return false;
            eye.enabled = false;
            GameManager.Instance.sky?.Ripple(transform.position,true);
            AudioManager.Instance?.PlayResonance();
            GameFeelManager.Instance?.SpawnFloatingText(transform.position+Vector3.up, "SILENCED", Ice);
            Destroy(gameObject);
            return true;
        }

        void DrawRing(float r, Color color)
        {
            foreach (var mark in rim)
            {
                mark.enabled = r>0;
                if (!mark.enabled) continue;
                var t = mark.transform;
                t.localPosition = t.right*r;
                if (mark.sprite == white)
                    t.localScale = new Vector3(.09f/white.bounds.size.x, r*.116f/white.bounds.size.y, 1);
                mark.color = color;
            }
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (!gm || !gm.IsPlaying || !eye.enabled) return;
            var courier = gm.playerController;
            Vector2 offset = courier.transform.position + Vector3.up*.85f - transform.position;
            if (gm.playerHealth.IsDead || Mathf.Abs(offset.x)>18)
            {
                if (radius>0 || charge>0)
                {
                    DrawRing(0,Ice);
                    charge = radius = cooldown = 0;
                    aura.color = Ice;
                }
                return;
            }
            float dt = Time.deltaTime;
            time += dt;
            if (courier.IsDashing && offset.sqrMagnitude < 2.56f)
            {
                courier.RechargeDash();
                Silence();
                return;
            }
            if (radius>0)
            {
                radius += dt*(quick ? 11.5f : 8.6f);
                if (!touched && Mathf.Abs(offset.magnitude-radius)<.71f)
                {
                    touched = true;
                    gm.playerHealth.TakeDamage(25, transform.position);
                }
                if (radius>8.5f)
                {
                    radius = 0;
                    cooldown = .71f;
                    aura.color = Ice;
                }
                DrawRing(radius, Rose);
                return;
            }
            if (charge>0)
            {
                float warning = quick ? .61f : .82f;
                charge += dt;
                float t = Mathf.Clamp01(charge/warning);
                bell.transform.localRotation = Quaternion.Euler(0,0,23*Mathf.Sin(t*Mathf.PI*2));
                aura.color = Color.Lerp(Gold, Rose, t);
                DrawRing(3.5f - 2.25f*t, Gold);
                if (t>=1)
                {
                    charge = 0;
                    touched = false;
                    radius = 1.25f;
                    AudioManager.Instance?.PlayResonance();
                    gm.sky?.Ripple(transform.position);
                }
                return;
            }
            transform.position = home + Vector3.up*(.45f*Mathf.Sin(time*3));
            if ((cooldown -= dt)<=0 && offset.x>=-13 && offset.x<5)
            {
                charge = .001f;
                AudioManager.Instance?.PlayWarning();
            }
        }

        void OnDestroy() { if (face) Destroy(face); }
    }
}
