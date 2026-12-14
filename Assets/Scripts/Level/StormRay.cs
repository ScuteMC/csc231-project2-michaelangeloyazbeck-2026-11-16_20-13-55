using UnityEngine;
using static VesperTwilightCourier.EclipseArt;

namespace VesperTwilightCourier
{
    // A ray draws the path, locks its aim, then releases a single star.
    // The outbound star cannot turn. Only a successful parry sends it home.
    public sealed class StormRay : MonoBehaviour
    {
        enum Flight { Waiting, Marking, Outbound, Returning }
        Flight state;
        GameManager game;
        HollowSun sentinel;
        Rigidbody2D runner;
        Transform portrait;
        SpriteRenderer eye, star, halo;
        readonly SpriteRenderer[] trail = new SpriteRenderer[11];
        Vector2 home, direction;
        float clock, timer, distance;
        bool lesson, introduced, harmless, restingUntilRetry;
        public bool Returned { get; private set; }
        public bool Outbound => state == Flight.Outbound;
        public Vector2 StarPosition => star.transform.position;

        public void Prepare(GameManager manager, Sprite icon, PrismLock art, Vector2 center,
            bool teach, HollowSun boss)
        {
            game = manager;
            runner = game.playerController.GetComponent<Rigidbody2D>();
            sentinel = boss;
            lesson = harmless = teach;
            home = center;
            transform.position = center;
            portrait = Layer(transform, icon, Vector2.zero, 3.55f, Color.white, 6).transform;
            eye = Layer(transform, art.gleam, Vector2.zero, 1.5f, Rose, 7);
            star = Layer(transform, art.facet, Vector2.zero, .68f, Color.white, 12);
            halo = Layer(transform, art.gleam, Vector2.zero, 2.5f, Rose, 10);
            for (int i = 0; i < trail.Length; ++i)
                trail[i] = Layer(transform, art.facet, Vector2.zero, .14f, Gold, 10);
            Rest(.15f);
            if (boss)
            {
                portrait.gameObject.SetActive(false);
                eye.enabled = false;
            }
        }

        void Rest(float delay)
        {
            state = Flight.Waiting;
            timer = delay;
            star.enabled = halo.enabled = false;
            foreach (var spark in trail) spark.enabled = false;
        }

        void Reflect()
        {
            state = Flight.Returning;
            game.playerController.RechargeDash();
            game.sky?.Ripple(StarPosition, true);
            UIManager.Instance?.ShowBanner("RETURN TO SENDER  ·  DASH RESTORED", 1.6f);
        }

        void Update()
        {
            if (!game) return;
            if (sentinel)
            {
                if (!sentinel.Fighting) restingUntilRetry = false;
                bool awake = !restingUntilRetry && sentinel.Fighting && sentinel.Phase == 3 && sentinel.Remaining > 0;
                if (awake != portrait.gameObject.activeSelf)
                {
                    portrait.gameObject.SetActive(awake);
                    eye.enabled = awake;
                    Rest(.3f);
                }
                if (!awake) return;
            }
            if (game.playerHealth.IsDead || game.CurrentState == GameState.GameOver)
            {
                if (state != Flight.Waiting) Rest(.35f);
                return;
            }
            if (!game.IsPlaying || (!sentinel && game.IsArenaRun)) return;
            Vector2 player = runner.position + Vector2.up * .82f;
            Vector2 delta = player - home;
            if (Mathf.Abs(delta.x) > 20 || Mathf.Abs(delta.y) > 14)
            {
                if (state != Flight.Waiting) Rest(.35f);
                return;
            }
            float dt = Time.deltaTime;
            clock += dt;
            timer -= dt;
            float beat = Mathf.Sin(clock * 3.6f);
            portrait.localRotation = Quaternion.Euler(0, 0, beat * 5);
            portrait.localScale = new Vector3(3.55f, 3.4f + .26f * beat, 1);
            if (state == Flight.Waiting)
            {
                transform.position = home + new Vector2(.54f * Mathf.Sin(clock * 1.6f), .35f * beat);
                eye.color = Gold;
                if (timer > 0 || (!sentinel && (delta.x < -11.5f || delta.x > 3 || delta.y < -6))) return;
                if (lesson && !introduced)
                {
                    introduced = true;
                    UIManager.Instance?.Office?.ShowCounter(true);
                }
                state = Flight.Marking;
                timer = lesson ? 1.08f : .78f;
                foreach (var spark in trail) spark.enabled = true;
                AudioManager.Instance?.PlayWarning();
            }
            Vector2 origin = transform.position;
            if (state == Flight.Marking)
            {
                // Freeze the dotted sight line before launch to leave a dodge window.
                if (timer > .26f)
                {
                    Vector2 aim = player + Vector2.right * Mathf.Clamp(runner.linearVelocity.x * .45f, -4, 4);
                    direction = (aim - origin).normalized;
                    if (direction.sqrMagnitude < .01f) direction = Vector2.down;
                    distance = Mathf.Max(2, Vector2.Distance(aim, origin));
                }
                eye.color = timer > .26f ? Gold : Rose;
                for (int i = 0; i < trail.Length; ++i)
                {
                    float t = (i + 1f) / trail.Length;
                    trail[i].transform.position = origin + direction * distance * t;
                    trail[i].color = eye.color;
                    trail[i].transform.localScale = Vector3.one * ((i == trail.Length-1 ? .42f : .15f) / trail[i].sprite.bounds.size.x);
                }
                if (timer > 0) return;
                star.enabled = halo.enabled = true;
                star.transform.position = origin;
                state = Flight.Outbound;
                timer = 1.28f;
                AudioManager.Instance?.PlayZap();
            }
            Vector2 before = StarPosition;
            if (Outbound)
            {
                Vector2 segment = direction * ((lesson ? 9.5f : 13.5f) * dt);
                star.transform.position = before + segment;
                float t = Mathf.Clamp01(Vector2.Dot(player-before, segment) / Mathf.Max(.00001f, segment.sqrMagnitude));
                Vector2 separation = player - (before + segment * t);
                if (Mathf.Abs(separation.x) <= .72f && Mathf.Abs(separation.y) <= 1.04f)
                {
                    game.playerHealth.TakeDamage(harmless ? 0 : 18, origin, Reflect);
                    if (Outbound) { harmless = false; Rest(1.52f); return; }
                }
                else if (timer <= 0) { harmless = false; Rest(1.52f); return; }
            }
            else
            {
                direction = (origin - before).normalized;
                star.transform.position = Vector2.MoveTowards(before, origin, 24 * dt);
                if ((StarPosition - origin).sqrMagnitude < .09f)
                {
                    Returned = true;
                    game.sky?.Ripple(origin, true);
                    AudioManager.Instance?.PlayWardShatter();
                    GameFeelManager.Instance?.SpawnFloatingText(origin, "RETURNED", Ice);
                    if (sentinel)
                    {
                        restingUntilRetry = true;
                        sentinel.ReturnStar();
                        Rest(0);
                    }
                    else gameObject.SetActive(false);
                    return;
                }
            }
            Color tint = Outbound ? Rose : Ice;
            halo.transform.position = StarPosition;
            halo.color = tint;
            star.color = Color.Lerp(tint, Color.white, .48f);
            star.transform.Rotate(0, 0, 340 * dt);
            for (int i = 0; i < trail.Length; ++i)
            {
                float t = (i+1f) / trail.Length;
                trail[i].transform.position = StarPosition - direction * t * 1.45f;
                trail[i].transform.localScale = Vector3.one * (.4f * (1-t) / trail[i].sprite.bounds.size.x);
                trail[i].color = tint;
            }
        }
    }
}
