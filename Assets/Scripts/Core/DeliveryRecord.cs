using System;
using System.Collections.Generic;
using UnityEngine;

namespace VesperTwilightCourier
{
    // A local record includes the checkpoint times and the exact path from that same trip.
    public sealed class DeliveryRecord
    {
        public const string VigilKey = "Vesper.Vigil";
        const int Rate = 12, Bytes = 5, MaxSamples = Rate * 60 * 16;
        const string Prefix = "Vesper.Route.1.";
        readonly Dictionary<int, int> splits = new();
        readonly List<byte> recording = new(24000);
        readonly AnimationClip[] clips = new AnimationClip[6];
        readonly PlayerController player;
        readonly Rigidbody2D body;
        readonly string key;
        readonly bool normal;
        SpriteRenderer ghost;
        byte[] replay;
        int lastClip = -1;
        int frame = -1;
        Vector2 lastPosition;
        float lastTime;
        public bool NewBest { get; private set; }
        public bool Flawless { get; private set; }
        public int DamageEvents { get; private set; }
        public bool Fighting { get; private set; }
        public bool HasEcho => replay != null;
        public string SplitText { get; private set; }
        public float SplitAt { get; private set; }

        public DeliveryRecord(PlayerController controller, int level, bool ranked)
        {
            player = controller;
            body = player.GetComponent<Rigidbody2D>();
            normal = ranked;
            key = Prefix + level;
            if (!normal) return;
            string path = CourierSave.GetString(key + ".echo");
            if (path.Length == 0 || path.Length > (MaxSamples * Bytes + 2) / 3 * 4) return;
            try
            {
                var data = Convert.FromBase64String(path);
                if (data.Length >= Bytes && data.Length % Bytes == 0) replay = data;
            }
            catch (FormatException)
            {
                // A damaged pose file does not invalidate progress or the recorded time.
            }
        }

        public static int Best(int level) => CourierSave.GetInt(Prefix + level);
        public static bool Clean(int level) => CourierSave.GetInt(Prefix + level + ".clean") == 1;
        public static int Milliseconds(float seconds) => Mathf.Max(1, Mathf.RoundToInt(seconds * 1000));
        public static string TimeText(int ms) => ms <= 0 ? "—" : $"{ms / 60000:00}:{ms / 1000 % 60:00}.{ms % 1000 / 10:00}";

        public void Hit() => DamageEvents++;

        public void Boss(int level)
        {
            Fighting = true;
            if (ghost) ghost.enabled = false;
            Campaign.RememberBoss(level);
        }

        public void Split(int index, float seconds)
        {
            if (!normal || splits.ContainsKey(index)) return;
            int now = Milliseconds(seconds);
            splits.Add(index, now);
            int best = CourierSave.GetInt(key + ".gate." + index);
            if (best <= 0) return;
            int diff = now - best;
            SplitText = $"{(diff > 0 ? "+" : diff < 0 ? "−" : "±")}{Mathf.Abs(diff) * .001f:0.00} s";
            SplitAt = seconds;
        }

        public void Finish(float seconds)
        {
            Flawless = DamageEvents == 0;
            if (!normal) return;
            int ms = Milliseconds(seconds);
            int previous = CourierSave.GetInt(key);
            if (Flawless) CourierSave.SetInt(key + ".clean", 1);
            if (previous <= 0 || ms < previous)
            {
                NewBest = true;
                CourierSave.SetInt(key, ms);
                for (int i = 1; i <= 12; ++i)
                    CourierSave.SetInt(key + ".gate." + i, splits.TryGetValue(i, out int time) ? time : 0);
                // A very long playthrough gets a time, without a partial ghost that vanishes mid-trip.
                string encoded = seconds * Rate >= MaxSamples ? "" : Convert.ToBase64String(recording.ToArray());
                CourierSave.SetString(key + ".echo", encoded);
            }
            CourierSave.Save();
        }

        // Quantize positions to 1/64 of a world unit. One byte holds the pose, facing and a teleport bit.
        void Sample(Vector2 p, byte pose)
        {
            int x = Mathf.Clamp(Mathf.RoundToInt((p.x + 64) * 64), 0, 65535);
            int y = Mathf.Clamp(Mathf.RoundToInt((p.y + 64) * 64), 0, 65535);
            recording.Add((byte)x);
            recording.Add((byte)(x >> 8));
            recording.Add((byte)y);
            recording.Add((byte)(y >> 8));
            recording.Add(pose);
        }

        public void Tick(float seconds)
        {
            if (!normal) return;
            Vector2 p = player.transform.position;
            int now = Mathf.FloorToInt(seconds * Rate);
            if (frame < now && now < MaxSamples)
            {
                Vector2 velocity = body.linearVelocity;
                int pose = player.IsGliding ? 3 : !player.IsGrounded ? velocity.y > 0 ? 2 : 4 :
                    Mathf.Abs(velocity.x) > .9f ? 1 : 0;
                if (player.FacingDirection < 0) pose |= 8;
                bool snapped = frame < 0 || (lastPosition - p).sqrMagnitude > 36;
                while (frame < now)
                {
                    ++frame;
                    float progress = Mathf.InverseLerp(lastTime, seconds, (float)frame / Rate);
                    Sample(snapped ? p : Vector2.Lerp(lastPosition, p, progress), (byte)(pose | (snapped ? 16 : 0)));
                }
            }
            lastTime = seconds;
            lastPosition = p;
            if (!CourierOptions.Echo || Fighting || replay == null || (now + 1) * Bytes > replay.Length)
            {
                if (ghost) ghost.enabled = false;
                return;
            }
            ShowEcho(p, now, seconds);
        }

        Vector2 ReadPoint(int offset) =>
            new((replay[offset] | replay[offset + 1] << 8) / 64f - 64,
                (replay[offset + 2] | replay[offset + 3] << 8) / 64f - 64);

        void ShowEcho(Vector2 p, int now, float time)
        {
            int offset = now * Bytes;
            var position = ReadPoint(offset);
            if (offset + 2 * Bytes <= replay.Length && (replay[offset + Bytes + 4] & 16) == 0)
                position = Vector2.Lerp(position, ReadPoint(offset + Bytes), time * Rate - now);
            if ((position - p).sqrMagnitude > 500)
            {
                if (ghost) ghost.enabled = false;
                return;
            }
            if (!ghost)
            {
                ghost = new GameObject("Your fastest delivery").AddComponent<SpriteRenderer>();
                var actor = player.GetComponent<SpriteRenderer>();
                ghost.sprite = actor.sprite;
                ghost.sortingOrder = actor.sortingOrder - 1;
                var names = new[] { "Vesper_Idle", "Vesper_Run", "Vesper_Jump", "Vesper_Glide", "Vesper_Fall", "Vesper_Hurt" };
                foreach (var clip in player.GetComponent<Animator>().runtimeAnimatorController.animationClips)
                {
                    int i = Array.IndexOf(names, clip.name);
                    if (i >= 0) clips[i] = clip;
                }
            }
            ghost.enabled = true;
            byte pose = replay[offset + 4];
            if (lastClip != now)
            {
                var clip = clips[Mathf.Min(pose & 7, clips.Length - 1)];
                if (clip && clip.length > 0) clip.SampleAnimation(ghost.gameObject, time % clip.length);
                lastClip = now;
            }
            ghost.transform.position = position;
            ghost.flipX = (pose & 8) != 0;
            ghost.color = new Color(.46f, .99f, 1, Mathf.Lerp(.06f, .47f, Vector2.Distance(p, position) / 2));
        }
    }
}
