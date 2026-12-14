using System.Collections.Generic;
using UnityEngine;
using static VesperTwilightCourier.EclipseArt;

namespace VesperTwilightCourier
{
    // Every strike has a warning, a live interval and a matching silhouette.
    // Positions are measured from the altar floor, not the scene origin.
    internal sealed class SolarVolley
    {
        sealed class Strike
        {
            public readonly Transform root;
            public readonly SpriteRenderer hot, field, glow, tip, echo;
            public readonly SpriteRenderer[] marks = new SpriteRenderer[6];
            public Vector2 start, end, size;
            public float delay, duration, wait;
            public bool fired, moving, spent, sampled, tracking;
            public Vector2 lastPos;

            public Strike(HollowSun sun)
            {
                root = new GameObject("Sun thread").transform;
                root.SetParent(sun.transform, false);
                field = Layer(root, sun.white, Vector2.zero, 1, Rose, 5);
                hot = Layer(root, sun.white, Vector2.zero, 1, Gold, 6);
                glow = Layer(root, sun.glow, Vector2.zero, 1, Rose, 4);
                tip = Layer(root, sun.diamond, Vector2.zero, .52f, Gold, 7);
                echo = new GameObject("Courier echo").AddComponent<SpriteRenderer>();
                echo.transform.SetParent(root, false);
                echo.sortingOrder = 7;
                echo.color = new Color(1,.5f,.28f,.8f);
                for (int n = 0; n < marks.Length; n++)
                    marks[n] = Layer(root, sun.diamond, Vector2.zero, .27f, Gold, 7);
                root.gameObject.SetActive(false);
            }

            public void Begin(Vector2 from, Vector2 to, Vector2 dimensions, float windup, float hold, float offset, bool follow)
            {
                start = from;
                end = to;
                size = dimensions;
                moving = from != to;
                tracking = follow;
                delay = windup;
                duration = hold;
                wait = offset;
                sampled = spent = fired = false;
                echo.enabled = false;
            }

            static void Stretch(SpriteRenderer image, Vector2 box)
            {
                var spriteSize = image.sprite.bounds.size;
                image.transform.localScale = new Vector3(box.x / spriteSize.x, box.y / spriteSize.y, 1);
            }

            public bool Tick(float clock, Collider2D player, ref bool impact)
            {
                float age = clock - wait;
                if (age < 0) return false;
                if (!sampled)
                {
                    sampled = true;
                    root.gameObject.SetActive(true);
                    if (tracking)
                    {
                        // Freeze a silhouette and its column where Vesper actually was on this beat.
                        start.x = end.x = player.bounds.center.x - root.parent.position.x;
                        var actor = player.GetComponent<SpriteRenderer>();
                        echo.enabled = true;
                        echo.sprite = actor.sprite;
                        echo.flipX = actor.flipX;
                        echo.transform.localScale = actor.transform.lossyScale;
                        echo.transform.localPosition = new Vector2(0, actor.transform.position.y - root.parent.position.y - start.y);
                    }
                    lastPos = start;
                }
                if (age >= delay && !fired)
                {
                    fired = impact = true;
                    echo.enabled = false;
                }

                float charge = Mathf.Clamp01(age / delay);
                float travel = Mathf.Clamp01((age - delay) / duration);
                Vector2 center = Vector2.Lerp(start, end, travel);
                root.localPosition = center;
                bool vertical = size.y > size.x;
                Vector2 axis = vertical ? Vector2.up : Vector2.right;
                Vector2 cross = vertical ? Vector2.right : Vector2.up;
                float length = Vector2.Dot(size, axis);
                float width = Vector2.Dot(size, cross);
                var color = fired ? new Color(1,.08f,.24f,.74f) : new Color(1,.29f,.16f,.10f + .16f * charge);
                field.color = color;
                Stretch(field, size);
                glow.color = fired ? new Color(1,.15f,.38f,.8f) : new Color(1,.34f,.08f,.3f * charge);
                Stretch(glow, axis * (length + 2) + cross * (width * 3));
                hot.color = fired ? new Color(1,.94f,.69f,.96f) : new Color(1,.69f,.22f,.9f);
                // A bright fuse burns down towards the floor on pillars, and to the centre on tides.
                float fuse = fired ? 1 : 1 - charge;
                Stretch(hot, axis * (length * fuse) + cross * (fired ? width * .28f : .075f));
                hot.transform.localPosition = vertical ? axis * ((fuse - 1) * length * .5f) : Vector2.zero;
                tip.transform.localPosition = vertical ? axis * ((fuse - .5f) * length) : axis * (length * fuse * .5f);
                tip.transform.Rotate(0,0,Time.deltaTime * 245);
                tip.color = fired ? Color.white : Gold;
                for (int n = 0; n < marks.Length; n++)
                {
                    var mark = marks[n];
                    float t = n / (float)(marks.Length - 1);
                    // Moving strikes preview the path with a stream of sparks out in front.
                    if (moving)
                        mark.transform.localPosition = (end-center) * Mathf.Repeat(t*.88f + age*.78f, 1);
                    else
                        mark.transform.localPosition = axis * ((t-.5f) * length) +
                            cross * ((n%2 == 0 ? 1 : -1) * width * .5f);
                    mark.color = fired ? Color.white : Gold;
                }
                if (!fired || spent) return false;

                // All moving paths are axis-aligned. Include the previous step so a slow frame
                // cannot skip over a standing courier. Parrying consumes this entire strike.
                var sweep = new Bounds((Vector2)root.parent.position + center, size);
                sweep.Encapsulate(new Bounds((Vector2)root.parent.position + lastPos, size));
                lastPos = center;
                if (!sweep.Intersects(player.bounds)) return false;
                spent = true;
                return true;
            }
        }

        readonly HollowSun owner;
        readonly SpriteRenderer passage;
        readonly List<Strike> pool = new List<Strike>();
        int count;
        float time, finish, nextSound, gapLow, gapHigh;
        public string Name { get; private set; }
        public string Hint { get; private set; }
        public bool Active => count > 0;
        public float WarningTime
        {
            get
            {
                float next = float.PositiveInfinity;
                for (int i = 0; i < count; i++)
                {
                    Strike s = pool[i];
                    if (!s.fired) next = Mathf.Min(next, s.wait + s.delay - time);
                }
                return float.IsInfinity(next) ? 0 : Mathf.Max(0,next);
            }
        }

        public SolarVolley(HollowSun sun)
        {
            owner = sun;
            passage = Layer(owner.transform, sun.diamond, Vector2.zero, .67f, Ice, 7);
            Layer(passage.transform, sun.glow, Vector2.zero, sun.diamond.bounds.size.x * 5, Ice, 6);
            passage.gameObject.SetActive(false);
        }

        void Line(Vector2 pos, Vector2 size, float warning, float hold, float offset = 0,
            float? destinationX = null, bool follow = false)
        {
            if (pool.Count == count) pool.Add(new Strike(owner));
            var dest = new Vector2(destinationX ?? pos.x, pos.y);
            pool[count++].Begin(pos, dest, size, warning, hold, offset, follow);
            finish = Mathf.Max(finish, offset + warning + hold);
        }

        void Echo(float offset)
        {
            Line(new Vector2(0,6), new Vector2(2.65f,12), .84f, .28f, offset, follow:true);
        }

        void Clasp(float offset, float y)
        {
            for (int side = -1; side <= 1; side += 2)
                Line(new Vector2(side * 12.25f, y), new Vector2(1.45f, 1.5f), .87f, 1.15f, offset, 0);
        }

        void Passage(float side, float low, float high, float seconds)
        {
            // A single wall with an actual opening. Its two pieces share one clock and velocity.
            Line(new Vector2(12.3f*side, low*.5f), new Vector2(1.28f, low), .94f, seconds, 0, -12.3f*side);
            Line(new Vector2(12.3f*side, (high+12)*.5f), new Vector2(1.28f,12-high), .94f, seconds, 0, -12.3f*side);
            gapLow = low;
            gapHigh = high;
            passage.gameObject.SetActive(true);
        }

        void CheckPassage(Collider2D player)
        {
            // The diamond moves on the same clock as the two sides of the wall.
            float x = pool[0].root.localPosition.x;
            passage.transform.localPosition = new Vector2(x, (gapLow+gapHigh)*.5f);
            passage.transform.Rotate(0,0,Time.deltaTime*110);
            var game = GameManager.Instance;
            if (!pool[0].fired || !game.playerController.IsDashing) return;
            var floor = owner.transform.position;
            var box = player.bounds;
            if (Mathf.Abs(box.center.x - floor.x - x) > 1.15f ||
                box.min.y < floor.y+gapLow || box.max.y > floor.y+gapHigh) return;
            passage.gameObject.SetActive(false);
            game.playerController.RechargeDash();
            game.GrantArenaLightning(2, 0);
            game.sky?.Ripple(box.center);
            AudioManager.Instance?.PlayResonance();
            UIManager.Instance?.ShowBanner("PERFECT THREAD  ·  DASH RESTORED  ·  +2", 1.4f);
        }

        public void Cast(int phase, int index, float playerX, bool lift)
        {
            Clear();
            int variation = index % 3;
            float side = playerX < 0 ? 1 : -1;
            switch (phase)
            {
                case 1 when variation == 0:
                    Name = "HIGH WATER";
                    Hint = "JUMP THE CLOSING WAVES";
                    Clasp(0,.78f);
                    break;
                case 1 when variation == 1:
                    Name = "GILDED CAGE";
                    Hint = "STEP BETWEEN THE COLUMNS";
                    for (int i = -5; i <= 5; i++)
                    {
                        float x = playerX + 5.2f * i;
                        if (Mathf.Abs(x) <= 13) Line(new Vector2(x,6), new Vector2(2.61f,12), 1.05f,.38f);
                    }
                    break;
                case 1:
                    Name = "SECOND TOLL";
                    Hint = "STAY LOW THEN JUMP";
                    Line(new Vector2(0,3.86f), new Vector2(26,2.8f), .9f,.28f);
                    Line(new Vector2(0,.7f), new Vector2(26,1.4f), .97f,.3f,.95f);
                    break;
                case 2 when variation == 0:
                    Name = "CARBON COPY";
                    Hint = "RUN FROM FOUR ECHOES";
                    Echo(0); Echo(.42f); Echo(.84f); Echo(1.26f);
                    break;
                case 2 when variation == 1:
                    Name = "NEEDLE’S EYE";
                    Hint = "DASH THROUGH THE DIAMOND";
                    Passage(side,1.85f,5.35f,1.78f);
                    break;
                case 2:
                    Name = "COUNTERPOINT";
                    Hint = "DODGE TWO MARKS THEN GLIDE";
                    Echo(0); Echo(.42f);
                    Clasp(.51f,.78f);
                    break;
                case 3 when !lift:
                    Name = "LAST LEDGER";
                    Hint = "EVADE THE ECHOES AND FREE THE WIND";
                    Echo(0); Echo(.43f); Echo(.86f); Echo(1.29f);
                    break;
                case 3 when variation == 0:
                    Name = "RED TIDE";
                    Hint = "RISE  ·  SLIP SIDEWAYS FROM THE ECHO";
                    Line(new Vector2(0,1.94f), new Vector2(26,3.88f), 1.90f, .78f);
                    Echo(.92f);
                    break;
                case 3 when variation == 1:
                    Name = "BLACK MERIDIAN";
                    Hint = "RISE  ·  DASH AWAY FROM THE MARK";
                    Passage(side,4.65f,9.1f,1.74f);
                    // Mark the takeoff lane before the gap reaches the central vent.
                    Echo(.85f);
                    break;
                default:
                    Name = "EXTINCTION";
                    Hint = "SLIP BETWEEN ECHOES THEN RISE";
                    Echo(0); Echo(.48f); Echo(1.0f);
                    Line(new Vector2(0,1.7f), new Vector2(26,3.4f), 1.72f, .52f,.82f);
                    break;
            }
            AudioManager.Instance?.PlayWarning();
        }

        public bool Tick(Collider2D player, PlayerHealth health)
        {
            time += Time.deltaTime;
            bool impact = false;
            for (int i = 0; i < count; i++)
            {
                var s = pool[i];
                if (s.fired && time > s.wait + s.delay + s.duration)
                {
                    if (s.root.gameObject.activeSelf) s.root.gameObject.SetActive(false);
                    continue;
                }
                if (!s.Tick(time, player, ref impact)) continue;
                health.TakeDamage(18 + owner.Phase * 4, s.root.position);
                if (health.IsDead || player.transform.position.x < owner.transform.position.x - 13.5f)
                    return false;
            }
            if (passage.gameObject.activeSelf) CheckPassage(player);
            if (impact && time >= nextSound)
            {
                nextSound = time+.2f;
                AudioManager.Instance?.PlayZap();
                CameraController.Instance?.TriggerShake(.13f,.105f);
            }
            if (time < finish) return false;
            Clear();
            return true;
        }

        public void Clear()
        {
            passage.gameObject.SetActive(false);
            for (int i = 0; i < count; i++) pool[i].root.gameObject.SetActive(false);
            count = 0;
            time = nextSound = finish = 0;
            Name = Hint = string.Empty;
        }
    }
}
