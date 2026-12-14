using UnityEngine;
using UnityEngine.UI;
using static VesperTwilightCourier.EclipseArt;

namespace VesperTwilightCourier
{
    // Archive ink climbs the stack. In the Crown the same pressure arrives horizontally.
    public sealed class Undertow : MonoBehaviour
    {
        public bool horizontal;
        public float finishX, rise, duration;
        public Sprite white, foam, glow;
        public StormRelay drain;
        public bool Running { get; private set; }
        public float SecondsLeft => Mathf.Max(0,duration-age);
        float age, grace, chase, frozen;
        public bool InkFrozen => Running && frozen > 0;
        bool cleared;
        Transform front;
        Text clock;
        int lastTick;
        Material flow;

        void Start()
        {
            // Preserve a learning margin in the first race, then demand a clean reversal or dash chain.
            duration = horizontal ? (transform.position.x < 400 ? 9.35f : 9.15f)
                                  : (transform.position.x < 200 ? 13.3f : 12.4f);
            var center = new GameObject("Advancing edge");
            front = center.transform;
            front.SetParent(transform,false);
            if (horizontal) front.localRotation = Quaternion.Euler(0,0,-90);
            float width = horizontal ? 60 : finishX-transform.position.x+16;
            var pool = Layer(front,white,Vector2.down*30,width,
                horizontal ? new Color(.16f,.012f,.12f,.92f) : new Color(.035f,.025f,.14f,.88f),11);
            pool.transform.localScale = new Vector3(width/white.bounds.size.x,60/white.bounds.size.y,1);
            var shader = Resources.Load<Shader>("InkFront");
            if (shader && shader.isSupported)
            {
                // Center the glowing rim on the damage plane. Leave three units of
                // transparent headroom above it for the spray.
                pool.transform.localPosition = Vector3.down*27;
                flow = new Material(shader);
                Vector3 scale = pool.transform.localScale;
                flow.SetVector("_Size", new Vector4(scale.x,scale.y,white.bounds.center.x*scale.x,27+white.bounds.center.y*scale.y));
                flow.SetFloat("_Solar", horizontal ? 1 : 0);
                pool.sharedMaterial = flow;
            }
            else
            {
                var crest = Layer(front,foam,Vector2.zero,width,Gold,13);
                crest.drawMode=SpriteDrawMode.Tiled;
                crest.transform.localScale=Vector3.one;
                crest.size=new Vector2(width,.52f);
            }
            front.gameObject.SetActive(false);
        }

        void OnDestroy() { if (flow) Destroy(flow); }

        public void FreezeInk()
        {
            if (!Running || horizontal) return;
            frozen = 1.5f;
            lastTick = 0;
            ShowFreeze();
        }

        void ShowFreeze()
        {
            // Negative ticks distinguish tenths of frozen time from full race seconds.
            int tenths = Mathf.CeilToInt(frozen * 10);
            if (lastTick == -tenths) return;
            lastTick = -tenths;
            clock.color = Ice;
            clock.text = $"INK HELD  ·  {tenths / 10}.{tenths % 10} s";
        }

        void SetClock(int second)
        {
            if(lastTick==second) return;
            lastTick=second;
            if(!clock)
            {
                clock = UIManager.Instance.Office.ChaseClock;
            }
            clock.gameObject.SetActive(true);
            clock.color=second<=4 ? Rose : Gold;
            clock.text=(horizontal ? "ECLIPSE" : "RISING INK") + $"   ·   {second:00}";
            if(second<=3) AudioManager.Instance?.PlayWarning();
        }

        void StopRace(bool success)
        {
            if(clock) clock.gameObject.SetActive(false);
            Running=false;
            front.gameObject.SetActive(false);
            cleared=success;
            if(success && horizontal)
            {
                AudioManager.Instance?.PlayResonance();
                UIManager.Instance?.ShowBanner("OUT OF THE SHADOW",2.1f);
            }
        }

        void Update()
        {
            var gm=GameManager.Instance;
            if(cleared || !gm) return;
            if (gm.CurrentState==GameState.GameOver && Running) StopRace(false);
            if(!gm.IsPlaying) return;
            var p=gm.playerController.transform.position;
            float d=p.x-transform.position.x;
            if(!Running)
            {
                if(d<0 || p.x>=finishX || p.y<transform.position.y-2 || (drain && drain.IsCharged)) return;
                Running=true;
                age=0;
                frozen=0;
                lastTick=-1;
                grace=0;
                chase=-7;
                front.gameObject.SetActive(true);
                AudioManager.Instance?.PlayWarning();
                UIManager.Instance?.ShowBanner(horizontal ? "RUN  ·  THE ECLIPSE IS BEHIND YOU" : "RISE WITH STEAM  ·  SHOOT THE WEST SEAL",2.5f);
            }
            if(p.x>=finishX || (drain && drain.IsCharged)) {StopRace(true); return;}
            if(d < -1f || p.y<transform.position.y-6f) {StopRace(false); return;}
            float held = Mathf.Min(frozen, Time.deltaTime);
            frozen -= held;
            age += Time.deltaTime - held;
            if (InkFrozen) ShowFreeze();
            else SetClock(Mathf.CeilToInt(SecondsLeft));
            float fraction=age/duration;
            float edge=Mathf.Lerp(-7,horizontal ? finishX-transform.position.x : rise,horizontal ? fraction : fraction*fraction);
            // The leading edge stays within sight, but never gains on a stationary runner
            // any faster than the displayed deadline until the clock expires.
            if (horizontal)
            {
                chase = Mathf.Max(chase, Mathf.Max(edge, d-7.2f));
                edge = chase;
            }
            front.localPosition=horizontal ? new Vector3(edge,3) : new Vector3((finishX-transform.position.x)/2,edge);
            if (flow) flow.SetFloat("_Elapsed",age);
            bool caught=horizontal ? d<edge : p.y<transform.position.y+edge-.15f;
            grace=caught ? grace+Time.deltaTime : 0;
            if(grace>.18f || age>=duration)
            {
                StopRace(false);
                gm.playerHealth.HandleAbyssFall();
                UIManager.Instance?.ShowBanner(horizontal ? "OVERTAKEN  ·  DASH TO KEEP PACE" : "LOST TO THE INK",2);
            }
        }
    }
}
