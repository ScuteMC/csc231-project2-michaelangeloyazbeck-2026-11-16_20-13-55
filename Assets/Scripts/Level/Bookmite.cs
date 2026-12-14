using UnityEngine;
using static VesperTwilightCourier.EclipseArt;

namespace VesperTwilightCourier
{
    // Read the descending feet before the motor resolves a ground landing.
    [DefaultExecutionOrder(-20)]
    public sealed class Bookmite : MonoBehaviour
    {
        GameManager game;
        PlayerController player;
        Rigidbody2D body;
        SpriteRenderer shell, shine;
        readonly Transform[] arrows = new Transform[2];
        float left, right, floor, clock, rest, windup, rush, stunned, facing = -1;
        bool lesson, introduced;
        public bool Broken { get; private set; }
        public Undertow Flood { get; internal set; }
        public float Floor => floor;

        public void Prepare(GameManager manager, Sprite icon, PrismLock art,
            float start, float end, float y, bool teach)
        {
            game = manager;
            player = game.playerController;
            body = player.GetComponent<Rigidbody2D>();
            left = start;
            right = end;
            floor = y;
            lesson = teach;
            transform.position = new Vector2((left + right) * .5f, floor);
            shell = Layer(transform, icon, Vector2.zero, 2.06f, Color.white, 6);
            shine = Layer(transform, art.gleam, Vector2.up * .74f, 3.4f, Gold, 4);
            for (int i = 0; i < 2; ++i)
            {
                int side = i * 2 - 1;
                var bar = Layer(transform, art.white, new Vector2(.19f * side, 1.7f), .5f, Gold, 8);
                bar.transform.localScale = new Vector3(.52f / art.white.bounds.size.x, .085f / art.white.bounds.size.y, 1);
                bar.transform.localRotation = Quaternion.Euler(0, 0, side * 34);
                arrows[i] = bar.transform;
            }
        }

        void FixedUpdate()
        {
            if (!game || !game.IsPlaying || game.IsArenaRun || Broken) return;
            Vector2 foot = body.position;
            float dx = foot.x - transform.position.x, height = foot.y - floor;
            if (game.playerHealth.IsDead || Mathf.Abs(dx) > 19 || Mathf.Abs(height) > 9)
            {
                rush = windup = 0;
                return;
            }
            if (lesson && !introduced && dx > -8 && height < 4)
            {
                introduced = true;
                UIManager.Instance?.Office?.ShowCounter(false);
            }
            if (!introduced && Flood && Flood.Running && dx > -13 && dx < -2 && height < 6)
            {
                introduced = true;
                UIManager.Instance?.ShowBanner("STAMP THE BOOKMITE TO FREEZE THE INK", 1.8f);
            }
            float dt = Time.fixedDeltaTime;
            clock += dt;
            rest -= dt;
            stunned -= dt;
            // A flash of red precedes the charge. The first mite stays tame.
            if (windup > 0)
            {
                windup -= dt;
                if (windup <= 0) rush = .56f;
            }
            else if (!lesson && rest <= 0 && stunned <= 0 && rush <= 0 && Mathf.Abs(dx) < 6.5f && height < 4)
            {
                facing = Mathf.Sign(dx);
                windup = .48f;
                rest = 2.3f;
            }
            if (stunned <= 0 && windup <= 0)
            {
                float speed = rush > 0 ? 7.4f : lesson ? .85f : 1.6f;
                float x = Mathf.Clamp(transform.position.x + facing * speed * dt, left, right);
                transform.position = new Vector2(x, floor);
                rush -= dt;
                if (x == right || x == left) { facing = x == left ? 1 : -1; rush = 0; }
            }
            shell.flipX = facing > 0;
            shell.transform.localRotation = Quaternion.Euler(0, 0, stunned > 0 ? 0 : Mathf.Sin(clock * 18) * 2);
            shell.transform.localScale = new Vector3(2.06f, stunned > 0 ? 1.38f : windup > 0 ? 1.77f : 2.06f, 1);
            shell.color = stunned > 0 ? Ice : Color.white;
            shine.color = windup > 0 || rush > 0 ? Rose : stunned > 0 ? Ice : Gold;
            for (int i = 0; i < 2; ++i)
                arrows[i].localPosition = new Vector2((i * 2 - 1) * .19f, 1.65f + .12f * Mathf.Sin(clock * 7));

            float distance = Mathf.Abs(foot.x - transform.position.x);
            if (height < -.25f || height > 1.25f || distance > 1.18f || player.IsDashing) return;
            if (player.IsStamping)
            {
                Broken = true;
                player.FinishStamp(true);
                game.GrantArenaLightning(1, 0);
                if (Flood) Flood.FreezeInk();
                if (!game.playerHealth.IsInvulnerable) game.playerHealth.GrantBriefInvulnerability(.32f);
                GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up, "STAMP JUMP", Gold);
                AudioManager.Instance?.PlayRupture();
                CameraController.Instance?.TriggerShake(.08f, .14f);
                gameObject.SetActive(false);
                return;
            }
            if (stunned > 0 || distance > 1.01f) return;
            if (height >= .68f && body.linearVelocity.y <= 0)
            {
                player.Bounce(11.5f);
                AudioManager.Instance?.PlayLatch();
            }
            else if (!lesson && height < .68f)
                game.playerHealth.TakeDamage(16, transform.position);
            else return;
            stunned = 1.25f;
            rush = windup = 0;
        }
    }
}
