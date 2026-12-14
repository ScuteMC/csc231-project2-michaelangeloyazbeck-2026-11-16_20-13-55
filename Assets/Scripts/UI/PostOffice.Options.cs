using UnityEngine;
using UnityEngine.UI;

namespace VesperTwilightCourier
{
    public sealed partial class PostOffice
    {
        readonly Text[] topics = new Text[5], directions = new Text[5], inputs = new Text[5];
        readonly SealButton[] sections = new SealButton[4];
        SealButton calm, hold, echo, screen;
        Text music, sound;
        static readonly (string name, string input, string tip)[][] Guide =
        {
            new (string, string, string)[]
            {
                ("Run", "A D   /   arrows   /   left stick", "Cross the roofs to the right. Lit lanterns save your place."),
                ("Jump", "Space   /   W   /   A on pad", "Tap for a short hop. Hold a little longer to clear a gap."),
                ("Glide", "Hold Shift   /   RB or RT", "Open your cloak over a gap. Glide inside blue steam to rise."),
                ("Swing", "Hold C   /   LB", "Catch a brass star. Let go on the upswing or ride it to the top. Press again for the next star."),
                ("Pause", "Esc   /   P   /   Start", "Read letters and change settings without running the clock.")
            },
            new (string, string, string)[]
            {
                ("Lightning", "E   /   F   /   click   /   pad X", "Face a foe or a red seal to aim. Shards heal you and restore shots."),
                ("Parry", "Q   /   pad Y", "Press just before a hit. A timed stitch catches the attack and gives you two bolts."),
                ("Air dash", "X   /   Ctrl   /   pad B", "From level two, jump and dash through the moving diamond. Blue locks refill your dash."),
                ("Ward", "Break every shield", "Watch for a blue opening. Dodge the red warning, then fire. Stomp Malakor when stunned."),
                ("Supplies", "Seek the wisps", "Wisps reappear in each arena. Take one to restore health and lightning.")
            },
            new (string, string, string)[]
            {
                ("Stamp", "In air   /   S or D-pad Down", "From the Archive, dive to the floor to scatter nearby ink. Dash to cancel a dive."),
                ("Bookmite", "Dive onto its red cover", "Stamp the wax seal to bounce, refill your dash and earn a bolt. Rising ink pauses for 1.5 seconds."),
                ("Storm Ray", "Watch the dotted line", "In the Crown, the line turns pink when the ray stops aiming. Move away or parry the star."),
                ("Return", "Q   /   pad Y at impact", "A parried star flies back to the ray, breaks it and refills your dash. The first star is harmless."),
                ("Last seal", "Return a star in phase III", "A return breaks one of the Hollow Sun’s seals. You can also open both with lightning.")
            },
            new (string, string, string)[]
            {
                ("Letters", "Three on each route", "Watch the sky above the brass rings. Open Letters from pause for a clue. You keep every recovery."),
                ("Faster runs", "Race your echo", "Switch on the echo in Settings to follow your fastest delivery. Lanterns show the time difference."),
                ("No hits", "Keep your health", "Clear a full route without taking damage to earn its no-hit mark. A successful parry counts as safe."),
                ("Practice", "Reach the boss first", "Choose Practice under a level to start at its last lantern. Practice has its own results."),
                ("The Vigil", "Three bosses, one life", "Finish the campaign to unlock the timed gauntlet. Each arena starts with fresh supplies.")
            }
        };

        void Controls()
        {
            var page = Page(ui.tutorialPanel, GameState.Tutorial);
            Header(page, "How to play", "C O U R I E R ’ S    G U I D E");
            var labels = new[] { "Movement", "Combat", "New enemies", "Mastery" };
            for (int i = 0; i < sections.Length; ++i)
            {
                int index = i;
                sections[i] = Action(page, labels[i], 80 + i * 284, 147, 268, 48, () => Help(index));
            }
            for (int i = 0; i < topics.Length; ++i)
            {
                float y = 206 + i * 78;
                topics[i] = Label(page, "", 83, y, 175, 78, 27, Gold);
                inputs[i] = Label(page, "", 271, y, 313, 78, 22, Ice);
                directions[i] = Label(page, "", 600, y, 600, 78, 23, Paper, TextAnchor.MiddleLeft, false, true);
                if (i < 4) Box(page, "Thread", 80, y + 78, 1120, 1, Alpha(Whisper, .18f));
            }
            Rule(page, 80, 600, 1120);
            ui.tutorialBackButton = Action(page, "Back", 80, 624, 158, 50, () => Game.Back());
            Label(page, "Arrows or stick to move     ·     Enter or A to choose     ·     Esc or B to return",
                300, 623, 900, 52, 21, Whisper, TextAnchor.MiddleRight);
        }

        void Help(int index)
        {
            for (int i = 0; i < sections.Length; ++i)
            {
                sections[i].chosen = i == index;
                sections[i].Refresh();
            }
            for (int i = 0; i < topics.Length; ++i)
            {
                (topics[i].text, inputs[i].text, directions[i].text) = Guide[index][i];
            }
        }

        Slider Volume(Transform page, string label, int y, out Text percentage)
        {
            Label(page, label, 143, y, 225, 53, 27, Paper);
            var area = Area(page, label, 388, y, 660, 53);
            var track = Paint<Image>(area, Alpha(Ink, .15f));
            track.raycastTarget = true;
            Box(area, "Groove", 0, 23, 660, 7, new Color(.19f, .25f, .38f));
            var fill = Paint<Image>(Stretch(Area(area, "Level", 0, 23, 660, 7), "Fill"), Gold);
            var pin = Paint<Image>(Child(area, "Handle"), Paper);
            pin.rectTransform.sizeDelta = new Vector2(22, -22);
            var slider = area.gameObject.AddComponent<Slider>();
            slider.targetGraphic = pin;
            slider.handleRect = pin.rectTransform;
            slider.fillRect = fill.rectTransform;
            var colors = slider.colors;
            colors.normalColor = Whisper;
            colors.highlightedColor = colors.selectedColor = Gold;
            colors.pressedColor = Ice;
            slider.colors = colors;
            percentage = Label(page, "", 1058, y, 78, 53, 23, Ice, TextAnchor.MiddleRight);
            var value = percentage;
            slider.onValueChanged.AddListener(f => value.text = Mathf.RoundToInt(f * 100) + "%");
            buttons.Add(slider);
            return slider;
        }

        void Settings()
        {
            var page = Page(ui.settingsPanel, GameState.Settings);
            Header(page, "Settings", "S O U N D    &    P L A Y");
            ui.musicVolumeSlider = Volume(page, "Music", 150, out music);
            ui.effectsVolumeSlider = Volume(page, "Effects", 217, out sound);
            Rule(page, 143, 301, 994);
            var mute = Action(page, "Mute", 143, 333, 480, 56, () =>
            {
                ui.OnToggleMuteClicked();
                RefreshOptions();
            });
            ui.settingsMuteButton = mute;
            ui.settingsMuteButtonText = mute.caption;
            screen = Action(page, "Fullscreen", 661, 333, 476, 56, () => Game.ToggleDisplay());
            hold = Action(page, "", 143, 411, 480, 56, () =>
            {
                CourierOptions.ToggleFire();
                RefreshOptions();
            });
            calm = Action(page, "", 661, 411, 476, 56, () =>
            {
                CourierOptions.ToggleCalm();
                RefreshOptions();
            });
            echo = Action(page, "", 143, 489, 480, 56, () =>
            {
                CourierOptions.ToggleEcho();
                RefreshOptions();
            });
            Label(page, "Your echo follows your fastest delivery.\nIt fades out for boss fights.",
                659, 482, 483, 72, 22, Whisper, TextAnchor.MiddleCenter, false);
            Rule(page, 80, 593, 1120);
            Action(page, "Back", 80, 624, 158, 50, () => Game.Back());
            Label(page, "Use the left and right arrows or the stick to adjust volume.",
                290, 624, 910, 50, 22, Whisper, TextAnchor.MiddleRight);
            first[GameState.Settings] = ui.musicVolumeSlider;
        }

        static string OnOff(bool value) => value ? "On" : "Off";

        void RefreshOptions()
        {
            var audio = AudioManager.Instance;
            if (audio)
            {
                music.text = Mathf.RoundToInt(audio.MusicVolume * 100) + "%";
                sound.text = Mathf.RoundToInt(audio.EffectsVolume * 100) + "%";
            }
            calm.caption.text = "Reduce motion and flashes     " + OnOff(CourierOptions.Calm);
            hold.caption.text = "Hold to fire     " + OnOff(CourierOptions.HoldFire);
            echo.caption.text = "Race my echo     " + OnOff(CourierOptions.Echo);
#if UNITY_EDITOR
            screen.caption.text = "Fullscreen   ·   In player";
            screen.interactable = false;
#elif UNITY_WEBGL
            screen.caption.text = "Toggle fullscreen";
#else
            screen.caption.text = "Toggle fullscreen   ·   F11";
#endif
        }
    }
}
