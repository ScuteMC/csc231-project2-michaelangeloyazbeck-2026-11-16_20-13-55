using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace VesperTwilightCourier
{
    // A short defensive window. Missing it costs the full recharge.
    [DefaultExecutionOrder(-50)]
    public sealed class ShadowStitch : MonoBehaviour
    {
        const float Duration = .36f;
        const float Recharge = 3.8f;
        float active, remaining, echo, trailTimer, wake;
        PlayerHealth health;
        PlayerController movement;
        SpriteRenderer actor;
        Text caption, dashCaption;
        Image badge;
        Rigidbody2D body;
        int lastLabel = -1, cursor;
        readonly SpriteRenderer[] shades = new SpriteRenderer[7];
        readonly float[] fades = new float[7];
        readonly SpriteRenderer[] stitches = new SpriteRenderer[16];
        static readonly Color Violet = new Color(.69f,.42f,1);

        void Start()
        {
            movement = GetComponent<PlayerController>();
            body = GetComponent<Rigidbody2D>();
            actor = GetComponent<SpriteRenderer>();
            health = GetComponent<PlayerHealth>();
            var ui = UIManager.Instance;
            badge = Instantiate(ui.glideBadgeBackground, ui.glideBadgeBackground.transform.parent);
            badge.name = "Shadow Stitch";
            badge.rectTransform.anchoredPosition += Vector2.up * 38;
            caption = badge.GetComponentInChildren<Text>();
            if(GameManager.Instance.CurrentLevel>0)
            {
                var dash=Instantiate(badge,badge.transform.parent);
                dash.name="Air Dash";
                dash.rectTransform.anchoredPosition+=Vector2.up*38;
                dash.color=EclipseArt.Gold;
                dashCaption=dash.GetComponentInChildren<Text>();
            }
            for (int i = 0; i < shades.Length; i++)
            {
                shades[i] = new GameObject("Silk echo").AddComponent<SpriteRenderer>();
                shades[i].sortingOrder = 6;
                shades[i].enabled = false;
            }
            for (int i = 0; i < stitches.Length; i++)
            {
                var stitch = EclipseArt.Layer(transform, movement.lightningBoltSprite, Vector2.zero,
                    .48f, EclipseArt.Ice, 12);
                stitch.enabled = false;
                stitches[i] = stitch;
            }
        }

        public void Weave()
        {
            if (remaining > 0 || health.IsDead || health.IsHurting || !GameManager.Instance.IsPlaying) return;
            active = Duration;
            remaining = Recharge;
            AudioManager.Instance?.PlayGlide();
        }

        public bool CatchHit()
        {
            if (active <= 0) return false;
            active = 0;
            echo = .57f;
            remaining = 2.25f;
            health.GrantBriefInvulnerability(.76f);
            GameManager.Instance.GrantArenaLightning(2, 0);
            GameFeelManager.Instance?.TriggerHitStop(.065f);
            CameraController.Instance?.TriggerZoomPunch(-.38f, .22f);
            GameManager.Instance.sky?.Ripple(transform.position + Vector3.up);
            AudioManager.Instance?.PlayStitch();
            UIManager.Instance?.ShowBanner("SHADOW STITCH  ·  +2 LIGHTNING", 1.4f);
            return true;
        }

        void Update()
        {
            if (!GameManager.Instance.IsPlaying) return;
            if (Keyboard.current?.qKey.wasPressedThisFrame == true ||
                Gamepad.current?.buttonNorth.wasPressedThisFrame == true) Weave();
            float dt = Time.deltaTime;
            active = Mathf.Max(0,active-dt);
            remaining = Mathf.Max(0,remaining-dt);
            echo = Mathf.Max(0,echo-dt);
            int label = active>0 ? -2 : Mathf.CeilToInt(remaining*10);
            if (label != lastLabel)
            {
                caption.text = label == -2 ? "WEAVING" : label > 0 ? $"STITCH  {label*.1f:F1}" : "Q / Y   PARRY";
                badge.color = label > 0 ? new Color(.52f,.52f,.64f) : EclipseArt.Ice;
                lastLabel = label;
            }

            if(dashCaption)
            {
                dashCaption.text=movement.IsStamping ? "STAMP" : movement.CanDash ? "X / B   DASH" : movement.IsDashing ? "DASHING" : "LAND TO FILL";
                dashCaption.color=movement.CanDash ? Color.white : EclipseArt.Gold;
            }
            if (movement.IsDashing || movement.IsStamping) wake = .21f;
            else wake = Mathf.Max(0,wake-dt);
            bool guard = active>0 || echo>0;
            for (int i = 0; i < stitches.Length; i++)
            {
                var thread = stitches[i];
                if (!guard && wake>0)
                {
                    float tDash = wake/.21f;
                    float side = i%2 == 0 ? 1 : -1;
                    float line = i/2f;
                    thread.enabled = true;
                    float offset = side*(.18f + .19f*Mathf.Sin(line*.66f + Time.time*33));
                    thread.transform.localPosition = movement.IsStamping ? new Vector3(offset, .6f+line*.36f, 0) :
                        new Vector3(-movement.FacingDirection*line*.38f, .82f + offset, 0);
                    thread.transform.localRotation = Quaternion.Euler(0,0,(movement.IsStamping ? 90 : 0)+side*8*Mathf.Sin(line+Time.time*26));
                    var hue = Color.Lerp(EclipseArt.Ice,EclipseArt.Gold,line/7.5f);
                    hue.a = tDash*(1-line*.11f);
                    thread.color = hue;
                    continue;
                }
                thread.enabled = guard;
                if (!guard) continue;
                float t = echo>0 ? 1-echo/.57f : 1-active/Duration;
                float angle = i*360f/stitches.Length + t*132;
                float radius = echo>0 ? 1+t*4.6f : 1.55f-.54f*t;
                thread.transform.localPosition = Vector3.up*.83f + Quaternion.Euler(0,0,angle)*Vector3.right*radius;
                thread.transform.localRotation = Quaternion.Euler(0,0,angle+(echo>0 ? 0 : 85));
                Color color = i%2==0 ? EclipseArt.Ice : echo>0 ? EclipseArt.Gold : Violet;
                color.a = echo>0 ? 1-t : 1;
                thread.color = color;
            }
            trailTimer -= dt;
            if (trailTimer<=0 && (guard || movement.IsDashing || movement.IsGliding && body.linearVelocity.sqrMagnitude>80))
            {
                var ghost = shades[cursor];
                ghost.transform.SetPositionAndRotation(transform.position,transform.rotation);
                ghost.transform.localScale = transform.lossyScale;
                ghost.sprite = actor.sprite;
                ghost.flipX = actor.flipX;
                ghost.enabled = true;
                fades[cursor] = guard || movement.IsDashing ? .32f : .2f;
                cursor = (cursor+1)%shades.Length;
                trailTimer = .046f;
            }
            for (int i = 0; i < shades.Length; i++)
            {
                if (fades[i]<=0) continue;
                fades[i] = Mathf.Max(0,fades[i]-dt);
                var tint = Color.Lerp(Violet,EclipseArt.Ice,fades[i]*3);
                tint.a = fades[i]*1.6f;
                shades[i].color = tint;
                shades[i].enabled = fades[i]>0;
            }
        }
    }
}
