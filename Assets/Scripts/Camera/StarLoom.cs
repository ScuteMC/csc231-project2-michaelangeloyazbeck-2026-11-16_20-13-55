using UnityEngine;

namespace VesperTwilightCourier
{
    [DefaultExecutionOrder(150)]
    public sealed class StarLoom : MonoBehaviour
    {
        Camera view;
        Material sky;
        Sprite quad;
        Transform plane;
        HollowSun boss;
        GameManager game;
        float elapsed, align, sunrise, wave = 1;
        Vector3 waveOrigin;
        bool warm;
        readonly Transform[] flames = new Transform[36];
        Vector3 eruption;
        float release = -1;

        void Start()
        {
            game = GameManager.Instance;
            view = GetComponent<Camera>();
            var shader = Resources.Load<Shader>("StarLoom");
            if (!shader || !shader.isSupported) { enabled = false; return; }
            sky = new Material(shader);
            if (game.CurrentLevel == 0)
            {
                sky.SetTexture("_Vista", Resources.Load<Texture2D>("Visions/Noctis"));
            }
            else if (game.CurrentLevel > 0)
            {
                string district = game.CurrentLevel == 1 ? "Archive" : "Crown";
                sky.SetTexture("_Vista", Resources.Load<Texture2D>("Visions/" + district));
                sky.SetTexture("_Ascent", Resources.Load<Texture2D>(game.CurrentLevel==1 ? "Visions/Ledger" : "Visions/Choir"));
                sky.SetTexture("_Arena", Resources.Load<Texture2D>(game.CurrentLevel==1 ? "Visions/Vault" : "Visions/Zenith"));
                sky.SetFloat("_District", game.CurrentLevel);
            }
            var white = Texture2D.whiteTexture;
            quad = Sprite.Create(white, new Rect(0,0,white.width,white.height),
                new Vector2(.5f,.5f), white.width, 0, SpriteMeshType.FullRect);
            var layer = new GameObject("Celestial silk").AddComponent<SpriteRenderer>();
            plane = layer.transform;
            plane.SetParent(transform, false);
            plane.localPosition = Vector3.forward * 10;
            layer.sprite = quad;
            layer.sharedMaterial = sky;
            layer.sortingOrder = -26;
            boss = FindAnyObjectByType<HollowSun>();
            sky.SetColor("_Silk", game.CurrentLevel switch
            {
                1 => new Color(.15f,1,.76f),
                2 => new Color(1,.24f,.58f),
                _ => new Color(.36f,.55f,1)
            });
        }

        public void Ripple(Vector3 origin, bool gold = false)
        {
            if (CourierOptions.Calm) return;
            wave = 0;
            waveOrigin = origin;
            warm = gold;
        }

        public void FreeFlames(Vector3 origin)
        {
            if (!enabled || !boss) return;
            release = 0;
            eruption = origin;
            Ripple(origin, true);
            for (int i = 0; i < flames.Length; i++)
            {
                var spark = EclipseArt.Layer(boss.transform, boss.diamond, Vector2.zero,
                    .18f + .07f * (i%3), Color.white, 9);
                flames[i] = spark.transform;
                flames[i].position = origin;
                EclipseArt.Layer(flames[i], boss.glow, Vector2.zero, boss.diamond.bounds.size.x * 6,
                    i%3 == 0 ? EclipseArt.Ice : EclipseArt.Gold, 8);
            }
        }

        void LateUpdate()
        {
            if (!sky || !game) return;
            float dt = game.IsPlaying ? Time.deltaTime :
                game.CurrentState == GameState.Paused || game.CurrentState == GameState.Settings ? 0 : Time.unscaledDeltaTime;
            elapsed += CourierOptions.Calm ? dt * .17f : dt;
            wave = Mathf.Min(1, wave + dt*1.25f);
            float height = view.orthographicSize*2;
            plane.localScale = new Vector3(height*Mathf.Max(3,view.aspect),height*1.05f,1);
            Vector3 center = new Vector3(.76f - .045f*Mathf.Sin(transform.position.x*.013f), .704f);
            align = Mathf.MoveTowards(align, boss && boss.Fighting ? 1 : 0, dt*.85f);
            if (boss && align > 0 && release < 0)
                center = Vector3.Lerp(center, view.WorldToViewportPoint(boss.HeartPosition), Mathf.SmoothStep(0,1,align));

            if (release >= 0)
            {
                release += dt;
                sunrise = Mathf.SmoothStep(0,1,release/3);
                center = Vector3.Lerp(view.WorldToViewportPoint(eruption), new Vector3(.67f,.62f), sunrise);
                for (int i = 0; i < flames.Length; i++)
                {
                    if (!flames[i]) continue;
                    float k = Mathf.Clamp01((release - i*.024f)/2.7f);
                    float angle = 2.4f*i + k*5.2f;
                    float spread = Mathf.Sin(k*Mathf.PI)*(3+i%9);
                    var end = boss.beacon.transform.position + Vector3.up*2;
                    flames[i].position = Vector3.Lerp(eruption,end,k*k) +
                        new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)*.55f) * spread;
                    if (k >= 1) Destroy(flames[i].gameObject);
                }
            }
            Vector3 pulse = view.WorldToViewportPoint(waveOrigin);
            sky.SetFloat("_Route", Mathf.InverseLerp(game.levelStartX,game.levelGoalX-54,transform.position.x));
            sky.SetFloat("_Focus", Mathf.SmoothStep(0,1,Mathf.InverseLerp(game.levelGoalX-84,game.levelGoalX-36,transform.position.x)));
            sky.SetVector("_Pulse", new Vector4(wave,pulse.x,pulse.y,warm ? 1 : 0));
            sky.SetVector("_Sky", new Vector4(elapsed,transform.position.y,transform.position.x*.004f,sunrise));
            sky.SetVector("_Sun", new Vector4(center.x,center.y,.105f+.018f*game.CurrentLevel+.043f*align,game.CurrentLevel==1 ? 0 : game.CurrentLevel==2 ? .15f+.85f*align+sunrise : 1));
        }

        void OnDestroy()
        {
            if (sky) Destroy(sky);
            if (quad) Destroy(quad);
        }
    }
}
