using UnityEngine;
using static VesperTwilightCourier.EclipseArt;

namespace VesperTwilightCourier
{
    // A real wall until the dash passes through its eye. In flight it also restores the next dash.
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class PrismLock : MonoBehaviour
    {
        public Sprite gleam, facet, seal, white;
        public float halfWindow = 1.7f;
        public float drift;
        public float frequency = 1.65f;
        public bool relay, overAbyss;
        public float EyeY { get; private set; }
        public bool Broken { get; private set; }
        Transform eye;
        Transform[] rails;
        SpriteRenderer[] stones;
        float time, fade, messageIn;
        BoxCollider2D wall;

        void Awake()
        {
            // Narrow both the rendered rails and the collision test, leaving the introductory gate intact.
            if (transform.position.x > 25f) halfWindow *= relay ? .84f : .91f;
            // Keep the first static gates still. Later moving eyes sweep a little faster.
            if (drift > 0) frequency *= relay ? 1.10f : 1.06f;
            wall = GetComponent<BoxCollider2D>();
            EyeY = transform.position.y;
            rails = new Transform[2];
            for (int i = 0; i < rails.Length; i++)
            {
                var bar = Layer(transform, white, Vector2.zero, .18f, Rose, 5);
                rails[i] = bar.transform;
            }
            eye = new GameObject("Dash window").transform;
            eye.SetParent(transform,false);
            Color tint = relay ? Ice : Gold;
            Layer(eye, gleam, Vector2.zero, 4.2f, tint*.85f, 4);
            Layer(eye, seal, Vector2.zero, 1.65f, tint, 6);
            Layer(eye, facet, Vector2.zero, .71f, Color.white, 7);
            stones = new SpriteRenderer[16];
            for (int i=0; i<stones.Length;i++)
            {
                float side = i%2==0 ? 1 : -1;
                stones[i] = Layer(eye,facet, new Vector2(0,side*(halfWindow + i/2*.77f)),
                    .36f, i<2?tint:Rose,7);
            }
            SetRails();
        }

        void SetRails()
        {
            for (int i=0;i<2;i++)
            {
                float side = i==0 ? 1 : -1;
                float y = eye.localPosition.y + side*halfWindow;
                float end = wall.offset.y + side*wall.size.y*.5f;
                rails[i].localPosition = new Vector3(0,(y+end)*.5f);
                rails[i].localScale = new Vector3(.11f/white.bounds.size.x, Mathf.Abs(end-y)/white.bounds.size.y, 1);
            }
        }

        void FixedUpdate()
        {
            var gm = GameManager.Instance;
            if (!gm || !gm.IsPlaying || Broken) return;
            var pc = gm.playerController;
            Vector2 delta = pc.transform.position-transform.position;
            if (Mathf.Abs(delta.x)>32) return;
            time += Time.fixedDeltaTime;
            messageIn -= Time.fixedDeltaTime;
            eye.localPosition = new Vector2(0,drift*Mathf.Sin(time*frequency));
            EyeY = eye.position.y;
            SetRails();
            eye.GetChild(1).Rotate(0,0,Time.fixedDeltaTime*63);
            if (Mathf.Abs(delta.x) > 1.14f || Mathf.Abs(delta.y+.78f-wall.offset.y)>wall.size.y*.5f) return;

            // In a wind corridor there is no floor under the eye. Once the runner is
            // below its lowest travel, even a fresh horizontal dash cannot reach it.
            if (relay && delta.y+.78f < -drift-halfWindow-.55f && !pc.IsGrounded &&
                overAbyss && !pc.IsDashing && pc.GetComponent<Rigidbody2D>().linearVelocity.y <= 0)
            {
                gm.playerHealth.HandleAbyssFall();
                UIManager.Instance?.ShowBanner("MISSED THE EYE  ·  JUMP FROM THE EDGE", 1.8f);
                return;
            }
            bool aligned = Mathf.Abs(pc.transform.position.y+.78f-EyeY)<=halfWindow;
            if (pc.IsDashing && aligned)
            {
                wall.enabled = false;
                Broken = true;
                AudioManager.Instance?.PlayResonance();
                CameraController.Instance?.TriggerShake(.12f,.14f);
                gm.sky?.Ripple(eye.position,!relay);
                foreach (var rail in rails) rail.gameObject.SetActive(false);
                if (relay) pc.RechargeDash();
            }
            else if (messageIn<=0 && Mathf.Abs(delta.x)<.68f)
            {
                messageIn=2.2f;
                UIManager.Instance?.ShowBanner(!pc.CanDash && !pc.IsDashing ? "LAND TO REFILL YOUR DASH" : aligned ? "DASH THROUGH  ·  X / B" : "LINE UP WITH THE DIAMOND", 1.5f);
            }
        }

        void Update()
        {
            if (!Broken) return;
            if (fade < 1)
            {
                fade += Time.deltaTime*2.6f;
                eye.localScale = Vector3.one*Mathf.Max(.01f,1-fade*.72f);
                for(int i=0;i<stones.Length;i++)
                {
                    var a = Quaternion.Euler(0,0,137.5f*i);
                    stones[i].transform.localPosition = a*Vector3.right*fade*(i%4+3);
                    stones[i].color = new Color(.45f,1,.96f,1-fade);
                }
                if(fade<1) return;
                eye.gameObject.SetActive(false);
                if(!relay) { enabled=false; return; }
            }
            // On a failed flight, restore the locks ahead of the respawn point.
            var gm=GameManager.Instance;
            if(!gm || !gm.IsPlaying || gm.playerController.transform.position.x>transform.position.x-8) return;
            Broken=false;
            fade=0;
            wall.enabled=true;
            foreach (var rail in rails) rail.gameObject.SetActive(true);
            eye.localScale=Vector3.one;
            eye.gameObject.SetActive(true);
            for(int i=0;i<stones.Length;i++)
            {
                float side=i%2==0?1:-1;
                stones[i].transform.localPosition=new Vector2(0,side*(halfWindow+i/2*.77f));
                stones[i].color=i<2?Ice:Rose;
            }
        }
    }
}
