using UnityEngine;
using UnityEngine.UI;

namespace VesperTwilightCourier
{
    public sealed partial class PostOffice
    {
        Text mailCount, split, swingCue;
        RectTransform signal;
        RectTransform counter;
        float counterUntil;
        Image threadMeter;
        int stampMask = -1;
        public Text ChaseClock { get; private set; }

        static RectTransform Corner(Transform parent, string name, Vector2 anchor, float x, float y, float w, float h)
        {
            var r = Child(parent, name);
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = new Vector2(x, y);
            return r;
        }

        static Shadow Legible(Graphic type)
        {
            var shadow = type.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.012f, .015f, .065f, .95f);
            shadow.effectDistance = new Vector2(1, -2);
            return shadow;
        }

        static Image Tile(Transform parent, Sprite sprite, float x, float y, float size)
        {
            var icon = Box(parent, "Emblem", x, y, size, size, Color.white);
            icon.sprite = sprite;
            icon.preserveAspect = true;
            return icon;
        }

        static Image Meter(Transform parent, string name, Sprite sprite, Color color)
        {
            var bar = Paint<Image>(Stretch(parent, name), color);
            bar.sprite = sprite;
            bar.type = Image.Type.Filled;
            bar.fillMethod = Image.FillMethod.Horizontal;
            bar.fillOrigin = 0;
            return bar;
        }

        void Instruments()
        {
            var hud = ui.hudPanel.transform;
            Sprite portrait = hud.Find("VesperPortrait").GetComponent<Image>().sprite;
            Sprite bolt = hud.Find("LightningAmmoPill/HudLightningIcon").GetComponent<Image>().sprite;
            Sprite shard = hud.Find("HudShardIcon").GetComponent<Image>().sprite;
            Sprite ward = ui.bossWardIcons[0].sprite;
            Sprite life = ui.lifeIcons[0].sprite;
            Sprite cap = ui.glideBadgeBackground.sprite;
            Sprite bar = ui.sanctumProgressFill.sprite;
            for (int i = hud.childCount - 1; i >= 0; --i)
            {
                var old = hud.GetChild(i).gameObject;
                old.SetActive(false);
                Object.Destroy(old);
            }
            section = GameState.Playing;
            var topLeft = new Vector2(0, 1);
            var top = new Vector2(.5f, 1);
            var topRight = Vector2.one;
            var bottom = new Vector2(.5f, 0);
            var sky = Stretch(hud, "Twilight");
            sky.anchorMin = new Vector2(0, 1);
            sky.anchorMax = Vector2.one;
            sky.pivot = top;
            sky.sizeDelta = new Vector2(0, 158);
            sky.anchoredPosition = Vector2.zero;
            Shade(sky, ClearInk, Alpha(Ink, .76f), Alpha(Ink, .98f), .46f, true);
            var left = Corner(hud, "Courier", topLeft, 0, 0, 366, 130);
            Tile(left, portrait, 14, 13, 78);
            var rail = Box(left, "Vitality", 101, 21, 217, 15, new Color(.17f, .19f, .29f));
            ui.hpTrailFillImage = Meter(rail.transform, "Damage", bar, Gold);
            ui.hpFillImage = Meter(rail.transform, "Health", bar, Ice);
            Gem(left, 101, 28.5f, 10, Gold);
            Gem(left, 318, 28.5f, 10, Gold);
            ui.hpValueText = Label(left, "", 229, 38, 90, 32, 20, Paper, TextAnchor.MiddleRight);
            ui.lifeIcons = new Image[5];
            ui.heartIcons = ui.lifeIcons;
            for (int i = 0; i < 5; ++i) ui.lifeIcons[i] = Tile(left, life, 92 + 25 * i, 41, 23);
            ui.emptyLifeColor = new Color(.50f, .53f, .68f, .57f);
            Tile(left, bolt, 23, 90, 22);
            ui.lightningAmmoText = Label(left, "3", 50, 85, 53, 33, 23, Ice);
            ui.lightningBadgeBackground = null;
            ui.aetherLightBadgeText = null;
            Tile(left, shard, 111, 88, 25);
            ui.shardCounterText = Label(left, "", 140, 85, 80, 33, 22, Gold);
            Icon(left, "Postmark", 221, 88, 45, 23);
            mailCount = Label(left, "0/3", 270, 85, 62, 33, 22, Paper);

            var goal = Corner(hud, "Route", top, 0, 0, 558, 140);
            ui.districtObjectiveText = Label(goal, "", 4, 5, 550, 35, 22, Paper, TextAnchor.MiddleCenter, true, true);
            var progress = Box(goal, "Progress", 107, 48, 295, 6, new Color(.19f, .24f, .35f));
            ui.sanctumProgressFill = Paint<Image>(Stretch(progress.transform, "Travelled"), Ice);
            Gem(goal, 105, 51, 7, Gold);
            Gem(goal, 404, 51, 7, Gold);
            ui.sanctumProgressPercentText = Label(goal, "", 409, 33, 60, 34, 18, Gold, TextAnchor.MiddleCenter);
            var banner = Box(goal, "Dispatch", -10, 73, 578, 41, Alpha(Ink, .95f));
            ui.bannerContainer = banner.gameObject;
            Gem(banner.transform, 0, 20, 8, Gold);
            Gem(banner.transform, 578, 20, 8, Gold);
            ui.bannerText = Label(banner.transform, "", 13, 1, 552, 39, 21, Paper, TextAnchor.MiddleCenter, true, true);
            banner.gameObject.SetActive(false);
            ChaseClock = Label(goal, "", 75, 114, 408, 37, 23, Gold, TextAnchor.MiddleCenter);
            Legible(ChaseClock);
            ChaseClock.gameObject.SetActive(false);

            var right = Corner(hud, "Flight clock", topRight, -16, -15, 299, 114);
            ui.timerText = Label(right, "00:00", 0, -2, 112, 40, 24, Paper, TextAnchor.MiddleCenter);
            Legible(ui.timerText);
            var mute = Action(right, "Audio", 117, 0, 85, 37, ui.OnToggleMuteClicked, false, 18);
            mute.caption.rectTransform.sizeDelta = new Vector2(75, 37);
            mute.caption.rectTransform.anchoredPosition = new Vector2(5, 1);
            ui.hudMuteButton = mute;
            ui.hudMuteButtonText = mute.caption;
            ui.hudPauseButton = Action(right, "Pause", 211, 0, 88, 37, () => Game.TogglePause(), false, 18);
            split = Label(right, "", 0, 41, 298, 37, 21, Ice, TextAnchor.MiddleRight);
            Legible(split);

            ui.glideBadgeBackground = Paint<Image>(Corner(hud, "Cloak", Vector2.zero, 16, 14, 171, 35), Color.white);
            ui.glideBadgeBackground.sprite = cap;
            ui.glideBadgeText = Label(ui.glideBadgeBackground.transform, "GLIDE", 6, 0, 159, 35, 18, Paper, TextAnchor.MiddleCenter);

            Legible(ui.lightningAmmoText);
            Legible(ui.shardCounterText);
            Legible(mailCount);
            // Keep the cue clear of the arc, the next ring and the upper objective at every aspect ratio.
            signal = Corner(hud, "Silk cue", bottom, 0, 32, 396, 54);
            Box(signal, "Indigo", 0, 0, 396, 54, Alpha(Ink, .95f));
            Icon(signal, "Loom", 9, 3, 45, 45);
            swingCue = Label(signal, "", 55, 0, 325, 47, 23, Gold, TextAnchor.MiddleCenter, true, true);
            var line = Box(signal, "Arc", 0, 51, 396, 3, Border);
            threadMeter = Meter(line.transform, "Release", bar, Ice);
            Gem(signal, 0, 51, 7, Gold);
            Gem(signal, 396, 51, 7, Gold);
            signal.gameObject.SetActive(false);

            var boss = Corner(hud, "Keeper", bottom, 0, 7, 760, 98);
            ui.bossHudContainer = boss.gameObject;
            Shade(Stretch(boss, "Shade"), Alpha(Ink, .98f), Alpha(Ink, .95f), Alpha(Ink, .82f), .63f, true);
            ui.bossNameText = Label(boss, "", 22, 3, 488, 35, 22, Paper, TextAnchor.MiddleLeft, true, true);
            ui.bossPhaseText = Label(boss, "", 482, 3, 111, 35, 19, Gold, TextAnchor.MiddleRight, true, true);
            ui.bossWardIcons = new Image[5];
            for (int i = 0; i < 5; ++i) ui.bossWardIcons[i] = Tile(boss, ward, 610 + 26 * i, 8, 23);
            var health = Box(boss, "Remaining", 23, 44, 714, 10, new Color(.215f, .19f, .27f));
            ui.bossHealthTrailFill = Meter(health.transform, "Wound", bar, Gold);
            ui.bossHealthFill = Meter(health.transform, "Keeper health", bar, EclipseArt.Rose);
            Gem(boss, 21, 49, 9, Gold);
            Gem(boss, 739, 49, 9, Gold);
            ui.bossStateText = Label(boss, "", 15, 58, 730, 34, 22, Paper, TextAnchor.MiddleCenter, true, true);
            boss.gameObject.SetActive(false);
        }

        public void SwingSignal(SilkSwing silk, bool visible)
        {
            visible &= !Game.IsArenaRun && (!counter || !counter.gameObject.activeSelf);
            if (signal.gameObject.activeSelf != visible) signal.gameObject.SetActive(visible);
            if (!visible) return;
            swingCue.text = !silk.Attached ? silk.MustRearm ? "LET GO  ·  HOLD AGAIN" : "HOLD  C / LB  TO SWING" :
                silk.StrongRelease ? "RELEASE TO LAUNCH" : "HOLD THROUGH THE ARC";
            swingCue.color = silk.StrongRelease ? Ice : Gold;
            threadMeter.fillAmount = silk.Attached ? Mathf.InverseLerp(-1.25f, .52f, silk.Angle) : 0;
        }

        // The route objective uses the top banner at both lesson sites. Keep the
        // technique visible independently, in the same space as a swing cue.
        public void ShowCounter(bool ray)
        {
            if (!counter)
            {
                counter = Corner(ui.hudPanel.transform, "Enemy lesson", new Vector2(.5f, 0), 0, 24, 506, 77);
                Box(counter, "Ink", 0, 0, 506, 77, Alpha(Ink, .96f));
                Icon(counter, ray ? "StormRay" : "Bookmite", 14, 13, 79, 51);
                Label(counter, ray ? "STORM RAY   ·   RETURN TO SENDER" : "BOOKMITE   ·   STAMP DIVE",
                    104, 6, 390, 30, 21, Gold, TextAnchor.MiddleLeft, true, true);
                Label(counter, ray ? "Parry the pink star with Q or pad Y." : "Jump above it, then tap S or D-pad Down.",
                    104, 34, 390, 33, 21, Paper, TextAnchor.MiddleLeft, false, true);
                Rule(counter, 0, 76, 506);
            }
            counter.gameObject.SetActive(true);
            counterUntil = Time.time + 3.4f;
        }

        public void RefreshRun(float seconds)
        {
            if (counter && counter.gameObject.activeSelf && Time.time >= counterUntil)
                counter.gameObject.SetActive(false);
            if (stampMask != Letters.Mask)
            {
                stampMask = Letters.Mask;
                mailCount.text = $"{Letters.Recovered(Game.CurrentLevel)}/3";
            }
            var run = Game.Record;
            if (Game.IsArenaRun) split.text = Game.IsVigil ? $"VIGIL   ·   {Game.CurrentLevel + 1} / 3" : "PRACTICE";
            else if (run != null && run.SplitText != null && seconds < run.SplitAt + 4)
                split.text = "SPLIT    " + run.SplitText;
            else split.text = CourierOptions.Echo && run != null && run.HasEcho && !run.Fighting ? "RACING YOUR BEST" : "";
        }
    }
}
