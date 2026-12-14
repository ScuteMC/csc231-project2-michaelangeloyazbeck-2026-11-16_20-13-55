using System.Collections.Generic;
using UnityEngine;
using static VesperTwilightCourier.EclipseArt;

namespace VesperTwilightCourier
{
    // The Archivist stamps the player's last position, then turns the key in its breast.
    public sealed class Archivist : MonoBehaviour
    {
        public GameObject entrance, exit;
        public Sprite glow, white, orb, diamond, seal;
        public bool Fighting { get; private set; }
        public int Health { get; private set; } = 12;
        readonly List<SunRay> rays = new List<SunRay>();
        readonly List<EnemyProjectile> drops = new List<EnemyProjectile>();
        Sprite portrait;
        Transform chest;
        SpriteRenderer owl, aura, eye, key;
        CircleCollider2D receiver;
        Collider2D player;
        float time, rest, immunity, open, death;
        int pattern;
        bool turned;
        int Phase => Health<=6 ? 2 : 1;

        void Start()
        {
            var texture=Resources.Load<Texture2D>("Visions/Custodian");
            if(texture)
                portrait=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),
                    new Vector2(.5f,.50f),texture.width,0,SpriteMeshType.FullRect);
            chest=new GameObject("Heart of the ledger").transform;
            chest.SetParent(transform,false);
            chest.localPosition=Vector3.up*5.5f;
            owl=Layer(chest,portrait ? portrait:seal,Vector2.zero,7.45f,Color.white,2);
            aura=Layer(chest,glow,Vector2.zero,10,Gold,1);
            eye=Layer(chest,glow,Vector2.up*1.23f,2,Rose,4);
            key=Layer(chest,diamond,Vector2.zero,1.22f,Ice,5);
            receiver=Receiver(chest,1.04f,Strike);
            receiver.enabled=key.enabled=false;
            entrance.SetActive(false);
        }

        void Hud(string hint) => UIManager.Instance?.UpdateBossHud(true,Health,12,0,0,Phase,hint);

        void Clean()
        {
            foreach(var ray in rays) ray.Clear();
            rays.Clear();
            foreach(var drop in drops) if(drop) Destroy(drop.gameObject);
            drops.Clear();
        }

        void EndFight()
        {
            Clean();
            Fighting=false;
            receiver.enabled=key.enabled=false;
            entrance.SetActive(false);
            UIManager.Instance?.UpdateBossHud(false,0,12,0,0,1,"");
            CameraController.Instance?.SetBossArenaCamera(false,Vector2.zero);
            AudioManager.Instance?.PlayLevelMusic();
        }

        bool Strike()
        {
            if(!Fighting || !receiver.enabled || immunity>0) return false;
            Health--;
            immunity=.28f;
            AudioManager.Instance?.PlayResonance();
            CameraController.Instance?.TriggerShake(.11f,.14f);
            if(Health==0)
            {
                EndFight();
                exit.SetActive(false);
                GameManager.Instance.sky?.Ripple(chest.position,true);
                AudioManager.Instance?.PlayRupture();
                UIManager.Instance?.ShowBanner("THE FIRST NAME  ·  VESPERA",3);
                return true;
            }
            if(Health%2==0)
            {
                receiver.enabled=key.enabled=false;
                rest=.86f;
                turned=Health<=6;
                if(Health==6)
                {
                    AudioManager.Instance?.PlayBossMusic(2);
                    UIManager.Instance?.ShowBanner("“I REMEMBER EVERY NAME.”",2);
                }
            }
            Hud(receiver.enabled ? "FIRE AT THE KEY" : "THE BOOK TURNS");
            return true;
        }

        void Cast(float x)
        {
            int next=pattern++%4;
            AudioManager.Instance?.PlayWarning();
            if(next==0 || next==2)
            {
                if(next==0)
                {
                    Hud("INK STAMP   ·   MOVE");
                    for(int i=-Phase;i<=Phase;i++)
                    {
                        float lane=x+5*i;
                        if(Mathf.Abs(lane)<13)
                            rays.Add(new SunRay(transform,white,(Vector2)transform.position+new Vector2(lane,6),new Vector2(2.95f,13),.84f,25));
                    }
                    rest=1.52f;
                }
                else
                {
                    // The second phase stamps the old lane between the two sweeps.
                    Hud(Phase == 2 ? "SPILLED INK  ·  STEP ASIDE THEN JUMP" : "SPILLED INK  ·  KEEP LOW THEN JUMP");
                    rays.Add(new SunRay(transform,white,(Vector2)transform.position+Vector2.up*3.5f,new Vector2(26,2),.94f,22));
                    if (Phase == 2)
                        rays.Add(new SunRay(transform, white, (Vector2)transform.position + new Vector2(x,6),
                            new Vector2(2.95f,13), 1.36f, 25));
                    rays.Add(new SunRay(transform,white,(Vector2)transform.position+Vector2.up*.64f,new Vector2(26,1.22f),1.89f,22));
                    rest=2.35f;
                }
            }
            else
            {
                // Fire a fan above the player's head. Its downward arc spreads out toward the floor.
                Hud("INK RAIN   ·   THREAD THE GAPS OR PARRY");
                int n=Phase==1 ? 5 : 7;
                for(int i=-n;i<=n;i++)
                {
                    float angle=i*1.12f/n;
                    var bead=new GameObject("Ink drop");
                    bead.transform.position=chest.position+Vector3.up;
                    var sr=bead.AddComponent<SpriteRenderer>();
                    sr.sortingOrder=8;
                    var hit=bead.AddComponent<CircleCollider2D>();
                    hit.isTrigger=true;
                    hit.radius=.29f;
                    var drop=bead.AddComponent<EnemyProjectile>();
                    drop.Initialize(new Vector2(Mathf.Sin(angle),-Mathf.Cos(angle))*(Phase==1 ? 7 : 8),orb,21,2.3f);
                    drops.Add(drop);
                }
                if (Phase == 2)
                {
                    Hud("INK RAIN  ·  LEAVE THE MARKED COLUMN");
                    rays.Add(new SunRay(transform, white, (Vector2)transform.position + new Vector2(x,6),
                        new Vector2(3.2f,13), .95f, 25));
                }
                rest=1.6f;
            }
        }

        void Update()
        {
            var gm=GameManager.Instance;
            if(!gm || !gm.IsPlaying) return;
            if(Health==0)
            {
                death+=Time.deltaTime;
                chest.localScale=Vector3.one*Mathf.Clamp01(1-death);
                chest.Rotate(0,0,Time.deltaTime*200);
                if(death>=1) gameObject.SetActive(false);
                return;
            }
            if(!player) player=gm.playerController.GetComponent<Collider2D>();
            float x=player.transform.position.x-transform.position.x;
            if(Fighting && (x < -13.5f || gm.playerHealth.IsDead)) EndFight();
            if(x < -31 || gm.playerHealth.IsDead) return;
            time+=Time.deltaTime;
            if(!Fighting && x>=-11.5f)
            {
                Fighting=true;
                GameManager.Instance?.Record?.Boss(1);
                Health=turned ? 6:12;
                pattern=turned ? 2:0;
                entrance.SetActive(true);
                CameraController.Instance?.SetBossArenaCamera(true,transform.position+Vector3.up*3.6f,8.95f);
                AudioManager.Instance?.PlayBossMusic(Phase);
                AudioManager.Instance?.PlayBossRoar();
                Hud("AVOID THE STAMPS  ·  FIRE AT THE BLUE KEY");
                rest=1.52f;
                open=0;
            }
            float dt=Time.deltaTime;
            immunity-=dt;
            float target=receiver.enabled ? 2.55f:5.45f;
            chest.localPosition=Vector3.Lerp(chest.localPosition,new Vector3(Mathf.Sin(time*1.2f)*(Phase+1),target+Mathf.Sin(time*2)*.3f),dt*5);
            chest.localRotation=Quaternion.Euler(0,0,3.6f*Mathf.Sin(time*2.35f));
            owl.color=immunity>.15f ? Ice : Color.white;
            eye.color=receiver.enabled ? Ice : Rose;
            aura.color=receiver.enabled ? Ice : Phase==1 ? Gold : Rose;
            key.transform.Rotate(0,0,dt*120);
            if(!Fighting) return;
            for(int i=rays.Count-1;i>=0;i--)
                if(rays[i].Tick(player,gm.playerHealth)) rays.RemoveAt(i);
            rest-=dt;
            if(receiver.enabled)
            {
                if((open-=dt)>0) return;
                receiver.enabled=key.enabled=false;
                rest=.8f;
                open=0;
                Hud("THE BOOK TURNS");
            }
            else if(rest<=0)
            {
                if(open<0)
                {
                    open=Phase==1 ? 1.95f : 1.50f;
                    receiver.enabled=key.enabled=true;
                    AudioManager.Instance?.PlayCollect();
                    Hud("FIRE AT THE BLUE KEY");
                }
                else
                {
                    Cast(x);
                    open=-1;
                }
            }
        }

        void OnDestroy() { if(portrait) Destroy(portrait); }
    }
}
