using System.Collections.Generic;
using UnityEngine;
using static VesperTwilightCourier.EclipseArt;

namespace VesperTwilightCourier
{
    // Origin is the middle of the altar at floor height. Each broken seal releases one flame.
    public sealed class HollowSun : MonoBehaviour
    {
        public Sprite seal, orb, spear, glow, white, diamond;
        public LevelGoal beacon;
        public GameObject entrance, exit, vent;
        public ParticleSystem burst;
        public Vector3 HeartPosition => core ? core.transform.position : Origin;
        public bool Fighting { get; private set; }
        public int Phase { get; private set; }
        public int Health { get; private set; }
        public int Remaining { get; private set; }
        readonly List<SunRay> rays = new List<SunRay>();
        readonly List<Transform> feathers = new List<Transform>();
        readonly List<Transform> sparks = new List<Transform>();
        readonly CircleCollider2D[] locks = new CircleCollider2D[2];
        CircleCollider2D core;
        SpriteRenderer halo, iris, haloBack, corona;
        Collider2D player;
        float clock, attackIn, immunity, transition;
        int pattern, openingHits;
        bool defeated;
        const int Life = 18;
        Vector3 Origin => transform.position;

        void Start()
        {
            Transform eye = Child("Heart of the eclipse", new Vector2(0, 6));
            core = Receiver(eye, 1.28f, StrikeHeart);
            corona = Layer(eye, glow, Vector2.zero, 15, Gold, -4);
            haloBack = Layer(eye, seal, Vector2.zero, 8.6f, Rose, -2);
            halo = Layer(eye, seal, Vector2.zero, 5.6f, Color.white, 1);
            iris = Layer(eye, orb, Vector2.zero, 3.1f, Color.white, 2);
            for (int i = 0; i < 18; i++)
            {
                feathers.Add(Layer(eye, spear, Vector2.zero, .69f, i % 2 == 0 ? Gold : Rose, -1).transform);
                sparks.Add(Layer(eye, diamond, Vector2.zero, .32f, Ice, 3).transform);
            }
            for (int i = 0; i < 2; i++)
            {
                int index = i;
                Transform node = Child("Sun lock", new Vector2(i == 0 ? -8 : 8, 1.45f));
                locks[i] = Receiver(node, .92f, () => StrikeLock(index));
                Layer(node, glow, Vector2.zero, 5, Ice, 4);
                Layer(node, seal, Vector2.zero, 2.5f, Color.white, 5);
                Layer(node, diamond, Vector2.zero, .94f, Ice, 6);
            }
            StandDown();
        }

        Transform Child(string label, Vector2 local)
        {
            var child = new GameObject(label).transform;
            child.SetParent(transform, false);
            child.localPosition = local;
            return child;
        }

        void StandDown()
        {
            Fighting = false;
            entrance.SetActive(false);
            vent.SetActive(false);
            core.enabled = false;
            foreach (var node in locks) node.gameObject.SetActive(false);
            foreach (var ray in rays) ray.Clear();
            rays.Clear();
            if (Phase > 0)
            {
                CameraController.Instance?.SetBossArenaCamera(false, Vector2.zero);
                AudioManager.Instance?.PlayLevelMusic();
                UIManager.Instance?.UpdateBossHud(false, 0, Life, 0, 2, 1, "");
            }
            Phase = 0;
        }

        void BeginPhase(int phase)
        {
            Phase = phase;
            Remaining = phase == 1 ? 1 : 2;
            pattern = phase == 3 ? 3 : 0;
            openingHits = 0;
            locks[1].transform.localPosition = new Vector2(8, phase > 1 ? 3.15f : 1.45f);
            transition = 1.55f;
            attackIn = 1.8f;
            core.enabled = false;
            vent.SetActive(false);
            foreach (var ray in rays) ray.Clear();
            rays.Clear();
            for (int i = 0; i < 2; i++) locks[i].gameObject.SetActive(i < Remaining);
            AudioManager.Instance?.PlayBossMusic(phase);
            AudioManager.Instance?.PlayBossRoar();
            UIManager.Instance?.ShowBanner(phase switch {
                1 => "“ANOTHER COURIER. ANOTHER FLAME.”",
                2 => "“I KEPT THEM SAFE FROM THE COLD.”",
                _ => "“WITHOUT THEM, WHAT AM I?”"
            }, 2.65f);
            UpdateHud();
        }

        void UpdateHud()
        {
            string action = Remaining > 0 ? "SHOOT THE BLUE SEALS" :
                !core.enabled ? "DODGE THE RAYS  ·  WAIT FOR BLUE" :
                Phase == 3 ? "GLIDE IN THE VENT  ·  SHOOT THE SUN" : "SHOOT THE EXPOSED HEART";
            UIManager.Instance?.UpdateBossHud(true, Health, Life, Remaining, Phase == 1 ? 1 : 2, Phase, action);
        }

        bool StrikeLock(int index)
        {
            if (!Fighting || !locks[index].gameObject.activeSelf) return false;
            GameManager.Instance.sky?.Ripple(locks[index].transform.position, true);
            locks[index].gameObject.SetActive(false);
            AudioManager.Instance?.PlayWardShatter();
            CameraController.Instance?.TriggerShake(.2f, .24f);
            if (--Remaining == 0)
            {
                vent.SetActive(Phase == 3);
                UIManager.Instance?.ShowBanner(Phase == 3 ? "JUMP + GLIDE IN THE CENTRAL VENT" : "DODGE THE RAYS  ·  FIRE ON BLUE", 2);
            }
            UpdateHud();
            return true;
        }

        bool StrikeHeart()
        {
            if (!Fighting || Remaining > 0 || immunity > 0 || defeated) return false;
            immunity = .31f;
            Health--;
            if (++openingHits == 2) core.enabled = false;
            AudioManager.Instance?.PlayZap();
            CameraController.Instance?.TriggerShake(.11f, .13f);
            if (Health == 0)
            {
                defeated = true;
                GameManager.Instance.sky?.FreeFlames(HeartPosition);
                StandDown();
                exit.SetActive(false);
                burst.transform.position = core.transform.position;
                burst.Play();
                AudioManager.Instance?.PlayWardShatter();
                CameraController.Instance?.TriggerZoomPunch(-.85f, .65f);
                UIManager.Instance?.ShowBanner("CARRY THE FLAMES HOME", 3);
                UIManager.Instance?.UpdateObjective("FIRST LIGHT", "LIGHT THE BEACON");
                beacon.UnlockBeacon();
            }
            else if (Health % 6 == 0) BeginPhase(Phase + 1);
            else UpdateHud();
            return true;
        }

        void Cast(Vector2 offset, Vector2 size, float delay)
        {
            rays.Add(new SunRay(transform, white, (Vector2)Origin + offset, size, delay, 15 + Phase * 3));
        }

        void Attack(float x)
        {
            AudioManager.Instance?.PlayBossTelegraph();
            if (core.enabled)
            {
                core.enabled = false;
                UpdateHud();
            }
            int move = pattern++ % (Phase + 1);
            if (move == 0)
                Cast(new Vector2(0, .68f), new Vector2(26, 1.3f), 1.16f - Phase * .09f);
            else if (move == 1)
            {
                for (int i = 1 - Phase; i < Phase; i++)
                {
                    float lane = x + i * 5.6f;
                    if (Mathf.Abs(lane) < 13) Cast(new Vector2(lane, 6), new Vector2(2.25f, 13), 1f);
                }
            }
            else if (move == 2)
            {
                // Alternating bars leave a clear path along the floor, then force a jump.
                Cast(new Vector2(0, 3.8f), new Vector2(26, 1.6f), .92f);
                Cast(new Vector2(0, .55f), new Vector2(26, 1.05f), 1.86f);
            }
            else
            {
                for (int i = 0; i < 5; i++)
                    Cast(new Vector2((i-2)*5.3f, 6), new Vector2(2.7f, 13), .82f + i * .26f);
            }
            attackIn = (move >= 2 ? 4.65f : 3.95f) - Phase * .18f;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (!gm || !gm.IsPlaying) return;
            if (defeated)
            {
                core.transform.localScale = Vector3.MoveTowards(core.transform.localScale, Vector3.zero, Time.deltaTime * 1.45f);
                core.transform.Rotate(0, 0, 220 * Time.deltaTime);
                if (core.transform.localScale == Vector3.zero) enabled = false;
                return;
            }
            if (!player) player = gm.playerController.GetComponent<Collider2D>();
            float x = player.transform.position.x - Origin.x;
            if (!Fighting && x < -11.5f)
            {
                if (x > -30) { clock += Time.deltaTime; AnimateSun(); }
                return;
            }
            if (gm.playerHealth.IsDead || x < -13.5f)
            {
                if (Fighting) StandDown();
                return;
            }
            if (!Fighting)
            {
                Fighting = true;
                Health = Life;
                UIManager.Instance?.UpdateObjective("THE HOLLOW SUN", string.Empty);
                clock = 0;
                entrance.SetActive(true);
                CameraController.Instance?.SetBossArenaCamera(true, Origin + Vector3.up * 3.6f, 8.95f);
                BeginPhase(1);
            }
            clock += Time.deltaTime;
            immunity -= Time.deltaTime;
            transition -= Time.deltaTime;
            AnimateSun();
            if ((attackIn -= Time.deltaTime) <= 0) Attack(x);
            bool casting = rays.Count > 0;
            for (int i = rays.Count - 1; i >= 0; i--)
                if (rays[i].Tick(player, gm.playerHealth)) rays.RemoveAt(i);
            if (casting && rays.Count == 0 && Remaining == 0)
            {
                openingHits = 0;
                core.enabled = true;
                AudioManager.Instance?.PlayCollect();
                UpdateHud();
            }
        }

        void AnimateSun()
        {
            float height = !Fighting || Remaining > 0 ? 6.6f : Phase == 3 ? 7.4f : Phase == 2 ? 3.55f : 2.35f;
            float drift = Mathf.Sin(clock * (.62f + .2f * Phase)) * (Phase == 3 ? 5 : Phase * 1.9f);
            core.transform.localPosition = Vector3.Lerp(core.transform.localPosition,
                new Vector3(drift, height + .46f * Mathf.Sin(clock * 2), 0), 3 * Time.deltaTime);
            halo.transform.Rotate(0, 0, 38 * Time.deltaTime);
            haloBack.transform.Rotate(0, 0, -24 * Time.deltaTime);
            corona.color = immunity > .18f ? Color.white : core.enabled ? Ice : Rose;
            iris.color = !core.enabled ? new Color(.26f, .1f, .25f) : Ice;
            foreach (var node in locks) node.transform.Rotate(0, 0, -48 * Time.deltaTime);
            for (int i = 0; i < feathers.Count; i++)
            {
                float angle = i * 20 + clock * (12 + Phase * 8);
                var turn = Quaternion.Euler(0, 0, angle);
                feathers[i].localRotation = turn;
                feathers[i].localPosition = turn * Vector3.up *
                    (3.55f + .56f * Mathf.Sin(clock * 3 + i * 2) + Mathf.Max(0, transition));
                sparks[i].gameObject.SetActive(i < Health);
                sparks[i].localPosition = Quaternion.Inverse(turn) * Vector3.up * 2.15f;
            }
        }
    }
}
