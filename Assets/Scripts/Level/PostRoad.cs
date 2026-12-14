using UnityEngine;
using UnityEngine.UI;

namespace VesperTwilightCourier
{
    // Elevated routes use no invisible gates or platforms. Miss one and land back on the normal course.
    public sealed class PostRoad : MonoBehaviour
    {
        const int Slots = Letters.PerDistrict;
        const int ThreadPoints = 15;
        readonly Vector2[] pins = new Vector2[6];
        readonly SpriteRenderer[] rings = new SpriteRenderer[6], lamps = new SpriteRenderer[6];
        readonly SpriteRenderer[] mail = new SpriteRenderer[Slots];
        readonly bool[] collected = new bool[Slots];
        readonly SpriteRenderer[] motes = new SpriteRenderer[22];
        readonly Vector2[] vectors = new Vector2[22];
        LineRenderer thread, braid;
        Sprite ringArt, letterArt, pool, spark;
        Texture2D poolTexture;
        Text prompt;
        SilkSwing silk;
        CourierScarf scarf;
        int recovered;
        GameManager game;
        int start, count;
        float flare = 1;
        Vector2 origin, lastGrip;
        bool tracing;

        static Sprite Icon(string name)
        {
            Texture2D t = Resources.Load<Texture2D>("Visions/" + name);
            Sprite icon = Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one * .5f,
                t.width, 0, SpriteMeshType.FullRect);
            icon.name = name;
            return icon;
        }

        public void Build(SilkSwing swing, int level)
        {
            silk = swing;
            game = GameManager.Instance;
            start = level * Slots;
            ringArt = Icon("Loom");
            letterArt = Icon("Postmark");
            poolTexture = new Texture2D(64, 64, TextureFormat.RGBA32, false) {wrapMode = TextureWrapMode.Clamp};
            for (int y = 0; y < 64; ++y)
            for (int x = 0; x < 64; ++x)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 32;
                poolTexture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1-r), 2.1f)));
            }
            poolTexture.Apply(false, true);
            pool = Sprite.Create(poolTexture, new Rect(0, 0, 64, 64), Vector2.one * .5f, 64);
            var white = Texture2D.whiteTexture;
            spark = Sprite.Create(white, new Rect(0, 0, white.width, white.height), Vector2.one * .5f, white.width);

            for (int i = 0; i < Slots; ++i)
            {
                var letter = Letters.All[start + i];
                foreach (var pin in letter.Rings)
                {
                    pins[count] = pin;
                    lamps[count] = EclipseArt.Layer(transform, pool, pin, 3, EclipseArt.Ice, 4);
                    rings[count++] = EclipseArt.Layer(transform, ringArt, pin, 1, Color.white, 6);
                }

                mail[i] = EclipseArt.Layer(transform, letterArt, letter.Address, 1.7f, Color.white, 8);
                if (Letters.Found(start + i))
                    mail[i].color = new Color(.48f, .88f, 1, .46f);
                else
                    EclipseArt.Layer(mail[i].transform, pool, Vector2.zero, 2.3f, EclipseArt.Gold, 5);
            }

            for (int i = 0; i < motes.Length; ++i)
            {
                motes[i] = EclipseArt.Layer(transform, spark, Vector2.zero, .1f, EclipseArt.Gold, 14);
                motes[i].enabled = false;
                float a = i * 2.4f;
                vectors[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (1.3f + .47f * (i % 5));
            }
            scarf = new CourierScarf(transform, game.playerController, pool, spark, rings[0].sharedMaterial);
            recovered = Letters.Recovered();
            scarf.Animate(recovered);
            thread = Filament("Cloak thread", .06f, EclipseArt.Gold);
            braid = Filament("Moon thread", .034f, EclipseArt.Ice);
            MakePrompt();
        }

        LineRenderer Filament(string title, float width, Color color)
        {
            LineRenderer line = new GameObject(title).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = rings[0].sharedMaterial;
            line.sortingOrder = 9;
            line.positionCount = ThreadPoints;
            line.startColor = color;
            line.endColor = Color.white;
            line.startWidth = width;
            line.endWidth = width * .58f;
            line.numCornerVertices = 2;
            line.enabled = false;
            return line;
        }

        void MakePrompt()
        {
            var label = new GameObject("Swing hint", typeof(RectTransform), typeof(Canvas), typeof(Image));
            label.transform.SetParent(transform, false);
            var canvas = label.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 24;
            label.GetComponent<Image>().color = new Color(.014f, .027f, .081f, .94f);
            var rect = (RectTransform)label.transform;
            rect.sizeDelta = new Vector2(360, 48);
            rect.localScale = Vector3.one * .011f;
            prompt = new GameObject("Instruction", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            prompt.transform.SetParent(rect, false);
            prompt.rectTransform.sizeDelta = rect.sizeDelta;
            prompt.font = UIManager.Instance.timerText.font;
            prompt.fontSize = 32;
            prompt.alignment = TextAnchor.MiddleCenter;
            prompt.color = new Color(1, .9f, .59f);
            prompt.raycastTarget = false;
            label.SetActive(false);
        }

        public Vector2 Pin(int index) => pins[index];

        public int FindRing(Vector2 grip, float facing, int skip)
        {
            for (int i = 0; i < count; ++i)
            {
                if (i == skip) continue;
                Vector2 delta = pins[i] - grip;
                float forward = delta.x * facing;
                if (forward >= -1.15f && forward <= 5.4f && delta.y >= .56f &&
                    delta.sqrMagnitude <= 62) return i;
            }
            return -1;
        }

        public void ForgetTrail() => tracing = false;

        public void Burst(Vector2 p, bool gold)
        {
            flare = 0;
            origin = p;
            for (int i = 0; i < motes.Length; ++i)
            {
                motes[i].enabled = true;
                motes[i].color = i % 4 == 0 ? Color.white : gold ? EclipseArt.Gold : EclipseArt.Ice;
            }
        }

        void CheckLetters(Vector2 grip)
        {
            // Test the entire movement since the last rendered frame so a fast dash cannot skip a letter.
            Vector2 delta = grip - lastGrip;
            if (!tracing || delta.sqrMagnitude > 64)
            {
                lastGrip = grip;
                delta = Vector2.zero;
            }
            for (int i = 0; i < Slots; ++i)
            {
                if (collected[i]) continue;
                Letter letter = Letters.All[start + i];
                if (Mathf.Abs(grip.x - letter.Address.x) > 16) continue;
                float phase = i * 1.7f + Time.time * 2.5f;
                Vector2 address = letter.Address + Vector2.up * (.14f * Mathf.Sin(phase));
                mail[i].transform.position = address;
                mail[i].transform.rotation = Quaternion.Euler(0, 0, 7 * Mathf.Sin(phase * .75f));
                float t = Mathf.Clamp01(Vector2.Dot(address - lastGrip, delta) / Mathf.Max(.00001f, delta.sqrMagnitude));
                if ((address - (lastGrip + t * delta)).sqrMagnitude > 1.38f * 1.38f) continue;
                collected[i] = true;
                mail[i].gameObject.SetActive(false);
                Burst(address, true);
                game.sky?.Ripple(address, true);
                if (Letters.Stamp(start + i))
                {
                    recovered = Letters.Recovered();
                    AudioManager.Instance?.PlayLetter();
                    UIManager.Instance?.ShowBanner($"LETTER  {recovered} / 9    ·    {letter.Title.ToUpperInvariant()}", 2.3f);
                }
                else AudioManager.Instance?.PlayCollect();
                game.playerController.RechargeDash();
            }
            lastGrip = grip;
            tracing = true;
        }

        void LateUpdate()
        {
            if (!game || !game.IsPlaying || !silk) return;
            scarf.Animate(recovered);
            Vector2 grip = silk.Grip;
            if (!game.IsArenaRun) CheckLetters(grip);
            int target = silk.Target, nearby = -1;
            for (int i = 0; i < count; ++i)
            {
                float d = pins[i].x - grip.x;
                if (Mathf.Abs(d) > 20) continue;
                if (d >= -1 && d < 9 && Mathf.Abs(pins[i].y - grip.y) < 7.6f && nearby < 0) nearby = i;
                float pulse = Mathf.Sin(Time.time * 3.2f + i);
                float size = i == target ? 1.6f : 1.19f + .07f * pulse;
                rings[i].transform.localScale = Vector3.one * size;
                rings[i].transform.rotation = Quaternion.Euler(0, 0, pulse * 9);
                lamps[i].color = i == target ? EclipseArt.Gold : EclipseArt.Ice;
                lamps[i].transform.localScale = Vector3.one * (size * 2.7f);
            }

            int focus = target < 0 ? nearby : target;
            var label = prompt.transform.parent;
            label.gameObject.SetActive(focus >= 0);
            if (focus >= 0)
            {
                label.position = pins[focus] + Vector2.up * 1.23f;
                prompt.text = silk.Attached ? silk.StrongRelease ? "RELEASE" : "HOLD" :
                    silk.MustRearm ? "RELEASE & HOLD" : "HOLD  C  /  LB";
                prompt.color = silk.StrongRelease ? EclipseArt.Ice : new Color(1, .9f, .59f);
            }
            thread.enabled = braid.enabled = silk.Attached;
            if (silk.Attached)
            {
                Vector2 v = pins[target] - grip;
                Vector2 side = Vector2.Perpendicular(v).normalized;
                for (int i = 0; i < ThreadPoints; ++i)
                {
                    float t = (float)i / (ThreadPoints - 1);
                    Vector2 weave = side * (.14f * Mathf.Sin(15 * t + Time.time * 18) * Mathf.Sin(t * Mathf.PI));
                    thread.SetPosition(i, grip + v * t + weave);
                    braid.SetPosition(i, grip + v * t - weave);
                }
            }
            if (flare >= 1) return;
            flare = Mathf.Min(1, flare + Time.deltaTime * 1.8f);
            for (int i = 0; i < motes.Length; ++i)
            {
                var point = motes[i].transform;
                Vector2 v = vectors[i];
                point.position = origin + v * (1 - Mathf.Pow(1 - flare, 3)) - Vector2.up * flare * flare;
                point.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
                point.localScale = new Vector3(.38f, .066f, 1) * (1-flare);
                if (flare >= 1) motes[i].enabled = false;
            }
        }

        void OnDestroy()
        {
            Destroy(ringArt);
            Destroy(letterArt);
            Destroy(spark);
            Destroy(pool);
            Destroy(poolTexture);
        }
    }
}
