using UnityEngine;
using UnityEngine.InputSystem;

namespace VesperTwilightCourier
{
    // Reel in the cloak, swing around the pin and convert the tangent into a launch.
    // The solver only sets velocity. The character still collides with actual walls and hazards.
    public sealed class SilkSwing : MonoBehaviour
    {
        public const float GripHeight = .85f;
        const float MinimumRadius = 2.75f;
        const float ReleaseAngle = 1.38f;
        Rigidbody2D body;
        PlayerController motor;
        PostRoad road;
        Vector2 pivot;
        float heading, angle, radius, speed;
        float recovery, liftTime, pressBuffer, catchGrace;
        bool held, rearm;
        int ring = -1, previous = -1, nearest = -1;

        public bool Attached => ring >= 0;
        public bool Flying => liftTime > 0;
        public bool MustRearm => rearm && held;
        public bool StrongRelease => Attached && angle >= .52f;
        public float Angle => angle;
        public int Target => Attached ? ring : nearest;
        public Vector2 Grip => body.position + Vector2.up * GripHeight;

        public void Prepare(PlayerController player, int level)
        {
            motor = player;
            body = GetComponent<Rigidbody2D>();
            road = new GameObject("The night post").AddComponent<PostRoad>();
            road.Build(this, level);
        }

        public void ReadButton()
        {
            bool down = Keyboard.current?.cKey.isPressed == true || Gamepad.current?.leftShoulder.isPressed == true;
#if UNITY_EDITOR
            if (PlayerController.DemoInputOverrideActive) down = PlayerController.DemoSilkHeld;
#endif
            if (!down) rearm = false;
            if (down && !held) pressBuffer = .145f;
            held = down;
        }

        public void BreakThread(bool respawn = false)
        {
            if (Attached) previous = ring;
            nearest = ring = -1;
            rearm = held;
            pressBuffer = catchGrace = liftTime = 0;
            recovery = .22f;
            if (respawn)
            {
                previous = -1;
                rearm = false;
                road.ForgetTrail();
            }
        }

        // Called once per motor physics step, after stun/dash and before jump/gravity.
        public bool Simulate(float input, bool grounded)
        {
            float dt = Time.fixedDeltaTime;
            liftTime = grounded ? 0 : Mathf.Max(0, liftTime - dt);
            recovery = Mathf.Max(0, recovery - dt);
            if (!Attached)
            {
                if (grounded && recovery <= 0) previous = -1;
                float facing = Mathf.Abs(input) > .25f ? Mathf.Sign(input) : motor.FacingDirection;
                int target = road.FindRing(Grip, facing, previous);
                if (target >= 0)
                {
                    nearest = target;
                    catchGrace = .095f;
                }
                else if ((catchGrace -= dt) <= 0) nearest = -1;

                bool buffered = pressBuffer > 0;
                pressBuffer = Mathf.Max(0, pressBuffer - dt);
                if (nearest < 0 || rearm || (!held && !buffered)) return false;

                ring = nearest;
                pivot = road.Pin(ring);
                Vector2 offset = Grip - pivot;
                heading = facing;
                radius = Mathf.Clamp(offset.magnitude, MinimumRadius, 8.5f);
                angle = Mathf.Clamp(Mathf.Atan2(offset.x * heading, -offset.y), -1.34f, .85f);
                Vector2 tangent = new Vector2(heading * Mathf.Cos(angle), Mathf.Sin(angle));
                speed = Mathf.Clamp(Vector2.Dot(body.linearVelocity, tangent), 8.5f, 13);
                pressBuffer = liftTime = 0;
                AudioManager.Instance?.PlayLatch();
                road.Burst(pivot, false);
            }

            // Pull high into the arc. Gravity accelerates the descent and brakes the climb.
            float steering = Mathf.Clamp01(input * heading);
            speed = Mathf.Clamp(speed + (2 + 4.4f * steering - 19 * Mathf.Sin(angle)) * dt, 7.8f, 14);
            radius = Mathf.MoveTowards(radius, MinimumRadius, 12 * dt);
            angle += speed * dt / radius;
            body.gravityScale = 0;
            if (!held || angle >= ReleaseAngle)
            {
                // A deliberate early release has more reach, a late one has more height.
                float vx = 9 + 6 * Mathf.Cos(angle);
                float vy = 8.35f + Mathf.Sin(angle) * 8.4f;
                body.linearVelocity = new Vector2(heading * vx, Mathf.Max(5.6f, vy));
                bool strong = StrongRelease;
                BreakThread();
                liftTime = .65f;
                if (strong)
                {
                    motor.RechargeDash();
                    CameraController.Instance?.TriggerZoomPunch(.38f, .32f);
                }
                AudioManager.Instance?.PlaySurge();
                road.Burst(Grip, strong);
                return true;
            }

            Vector2 end = pivot + new Vector2(heading * Mathf.Sin(angle), -Mathf.Cos(angle)) * radius;
            body.linearVelocity = Vector2.ClampMagnitude((end - Grip) / dt, 22);
            return true;
        }

        public float AirAcceleration(float input, float normal)
        {
            // Preserve momentum during the first third of a second, but allow an immediate turn.
            return liftTime > .33f && input * heading > .15f ? 6 : normal;
        }
    }
}
