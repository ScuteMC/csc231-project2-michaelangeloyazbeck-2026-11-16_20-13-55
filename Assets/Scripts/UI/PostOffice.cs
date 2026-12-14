using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace VesperTwilightCourier
{
    // The authored scenes supply fonts, paintings, the gameplay canvas and a root for each state.
    // Build a common menu at runtime so loading another district cannot change its layout or bindings.
    public sealed partial class PostOffice
    {
        public static readonly Color Paper = new(.99f, .962f, .876f);
        public static readonly Color Gold = new(1, .818f, .496f);
        public static readonly Color Ice = new(.55f, .91f, 1);
        static readonly Color Whisper = new(.72f, .79f, .91f);
        static readonly Color Ink = new(.025f, .04f, .092f);
        static readonly Color Border = new(.67f, .55f, .38f, .7f);
        static readonly Color ClearInk = new(Ink.r, Ink.g, Ink.b, 0);
        static readonly string[] Views = { "Noctis", "Archive", "Crown" };
        static readonly string[] Names = { "Malakor", "The Archivist", "The Hollow Sun" };
        static readonly string[] Numbers = { "I", "II", "III" };
        static GameManager Game => GameManager.Instance;
        readonly UIManager ui;
        readonly Font display, text;
        readonly Dictionary<GameState, Selectable> first = new();
        readonly Dictionary<GameState, RectTransform> pages = new();
        readonly Dictionary<GameState, FolioPicture> paintings = new();
        readonly List<Selectable> buttons = new();
        GameState section, state;
        int changedFrame = -1;
        Vector2 previous;
        float nextInput;
        public GameObject Journal { get; private set; }
        public GameObject ReplyPage { get; private set; }

        public PostOffice(UIManager owner)
        {
            ui = owner;
            text = ui.storyStepBodyText.font;
            display = ui.timerText.font;
            ui.GetComponent<Canvas>().pixelPerfect = true;
            if (EventSystem.current) EventSystem.current.sendNavigationEvents = false;
            Journal = Stretch(ui.transform, "Letters").gameObject;
            ReplyPage = Stretch(ui.transform, "The reply").gameObject;
            Title();
            Chapters();
            Intro();
            Book();
            Controls();
            Settings();
            Intermission();
            Closing();
            Instruments();
            foreach (var p in pages.Values) p.parent.gameObject.SetActive(false);
        }

        static RectTransform Child(Transform parent, string name)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        static RectTransform Area(Transform parent, string name, float x, float y, float w, float h)
        {
            var r = Child(parent, name);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = new Vector2(x, -y);
            return r;
        }

        static RectTransform Stretch(Transform parent, string name, float inset = 0)
        {
            var r = Child(parent, name);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.one * inset;
            r.offsetMax = -r.offsetMin;
            return r;
        }

        static T Paint<T>(RectTransform rect, Color tint) where T : Graphic
        {
            var paint = rect.gameObject.AddComponent<T>();
            paint.color = tint;
            paint.raycastTarget = false;
            return paint;
        }

        static Image Box(Transform parent, string name, float x, float y, float w, float h, Color tint) =>
            Paint<Image>(Area(parent, name, x, y, w, h), tint);

        static Image Gem(Transform parent, float x, float y, float size, Color shade)
        {
            var gem = Box(parent, "Seal", x, y, size, size, shade);
            gem.rectTransform.pivot = Vector2.one * .5f;
            gem.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            return gem;
        }

        static void Rule(Transform parent, float x, float y, float width)
        {
            Box(parent, "Filament", x, y, width, 1.5f, Border);
            Gem(parent, x, y, 5, Gold);
            Gem(parent, x + width, y, 5, Gold);
        }

        static InkWash Shade(RectTransform r, Color start, Color center, Color end, float stop, bool vertical = false)
        {
            var wash = Paint<InkWash>(r, Color.white);
            wash.SetStops(start, center, end, stop, vertical);
            return wash;
        }

        static Color Alpha(Color c, float alpha) => new(c.r, c.g, c.b, alpha);

        Text Label(Transform parent, string words, float x, float y, float w, float h, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, bool bold = true, bool fit = false)
        {
            var t = Paint<Text>(Area(parent, "Type", x, y, w, h), color);
            t.font = bold ? display : text;
            t.fontSize = size;
            t.alignment = align;
            t.text = words;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (fit)
            {
                t.verticalOverflow = VerticalWrapMode.Truncate;
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = Mathf.Max(14, size - 12);
                t.resizeTextMaxSize = size;
            }
            return t;
        }

        static RawImage Icon(Transform parent, string name, float x, float y, float w, float h)
        {
            var icon = Paint<RawImage>(Area(parent, name, x, y, w, h), Color.white);
            icon.texture = Resources.Load<Texture2D>("Visions/" + name);
            return icon;
        }

        SealButton Action(Transform parent, string words, float x, float y, float w, float h,
            Action onClick, bool quiet = false, int fontSize = 25)
        {
            Image border = Box(parent, words, x, y, w, h, Border);
            border.raycastTarget = true;
            var b = border.gameObject.AddComponent<SealButton>();
            b.transition = Selectable.Transition.None;
            b.targetGraphic = b.frame = border;
            b.plate = Paint<Image>(Stretch(border.transform, "Ink", 2), Ink);
            b.quiet = quiet;
            b.caption = Label(b.transform, words, quiet ? 39 : 18, -1, w - (quiet ? 45 : 36), h,
                fontSize, Paper, quiet ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, true, true);
            b.gem = Gem(b.transform, quiet ? 19 : 12, h / 2, 7, Gold);
            b.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayUiClick();
                onClick();
            });
            b.Refresh();
            if (!first.ContainsKey(section)) first.Add(section, b);
            buttons.Add(b);
            return b;
        }

        RectTransform Page(GameObject panel, GameState key, bool dim = true)
        {
            section = key;
            panel.SetActive(false);
            for (int i = panel.transform.childCount - 1; i >= 0; --i)
            {
                var old = panel.transform.GetChild(i).gameObject;
                old.SetActive(false);
                Object.Destroy(old);
            }
            if (panel.TryGetComponent(out Image fill)) fill.color = Ink;
            var art = Paint<FolioPicture>(Stretch(panel.transform, "Illustration"), Color.white);
            paintings.Add(key, art);
            if (dim) Paint<Image>(Stretch(panel.transform, "Vellum"), Alpha(Ink, .94f));
            else if (key == GameState.Title) Shade(AreaOf(panel, .62f), Alpha(Ink, .6f), Alpha(Ink, .52f), ClearInk, .47f);
            else Shade(AreaOf(panel, .68f), Alpha(Ink, .86f), Alpha(Ink, .81f), ClearInk, .57f);
            var content = Child(panel.transform, "Composition");
            content.sizeDelta = new Vector2(1280, 720);
            pages.Add(key, content);
            return content;
        }

        static RectTransform AreaOf(GameObject panel, float end)
        {
            var r = Stretch(panel.transform, "Shade");
            r.anchorMax = new Vector2(end, 1);
            return r;
        }

        void Header(Transform parent, string heading, string context)
        {
            Label(parent, heading, 76, 37, 850, 78, 57, Paper, TextAnchor.MiddleLeft, false);
            Label(parent, context, 747, 53, 451, 46, 21, Gold, TextAnchor.MiddleRight);
            Rule(parent, 80, 122, 1120);
        }

        public void Show(GameState next)
        {
            if (EventSystem.current) EventSystem.current.sendNavigationEvents = false;
            if (next == GameState.Lore) next = GameState.StoryIntro;
            changedFrame = Time.frameCount;
            nextInput = 0;
            previous = Vector2.zero;
            state = next;
            foreach (var pair in pages) pair.Value.parent.gameObject.SetActive(pair.Key == next);
            if (next == GameState.Playing)
            {
                if (EventSystem.current && !EventSystem.current.alreadySelecting)
                    EventSystem.current.SetSelectedGameObject(null);
                return;
            }
            switch (next)
            {
                case GameState.Title:
                    paintings[next].SetArt("NightPost", .555f);
                    mailbox.caption.text = $"Letters     {Letters.Recovered()} / 9";
                    break;
                case GameState.LevelSelect: RefreshChapters(); break;
                case GameState.Journal: RefreshBook(); break;
                case GameState.Reply: paintings[next].SetArt("Reply", .64f); break;
                case GameState.StoryIntro:
                case GameState.Lore: SetIntro(0); break;
                case GameState.Tutorial: paintings[next].SetArt("Noctis"); Help(0); break;
                case GameState.Settings: paintings[next].SetArt("Archive"); RefreshOptions(); break;
                case GameState.Paused: PauseDetails(); break;
                case GameState.GameOver: Loss(); break;
                case GameState.Victory: Result(); break;
            }
            Focus();
        }

        void Focus()
        {
            if (!EventSystem.current || EventSystem.current.alreadySelecting) return;
            if (first.TryGetValue(state, out var focus) && focus && focus.isActiveAndEnabled && focus.IsInteractable())
                focus.Select();
        }

        Selectable Selected()
        {
            var es = EventSystem.current;
            if (!es || !pages.TryGetValue(state, out var page)) return null;
            var selected = es.currentSelectedGameObject;
            if (selected && selected.transform.IsChildOf(page) && selected.TryGetComponent(out Selectable item)
                && item.IsInteractable()) return item;
            Focus();
            return first.TryGetValue(state, out var fallback) ? fallback : null;
        }

        // The UI input module handles pointing. This handles navigation and submits exactly once.
        public void ReadControls(bool confirm, bool back)
        {
            if (state == GameState.Playing || changedFrame == Time.frameCount) return;
            if (back)
            {
                Game.Back();
                return;
            }
            var current = Selected();
            if (!current) return;
            if (confirm)
            {
                if (current is Button selected && selected.isActiveAndEnabled && selected.IsInteractable())
                    selected.onClick.Invoke();
                return;
            }
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            Vector2 dir = Vector2.zero;
            if (kb != null)
            {
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) dir.x = -1;
                if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) dir.x = 1;
                if (kb.upArrowKey.isPressed || kb.wKey.isPressed) dir.y = 1;
                if (kb.downArrowKey.isPressed || kb.sKey.isPressed || kb.tabKey.isPressed) dir.y = -1;
            }
            if (pad != null)
            {
                var stick = pad.leftStick.ReadValue();
                if (stick.magnitude > .5f) dir = stick;
                if (pad.dpad.IsActuated(.2f)) dir = pad.dpad.ReadValue();
            }
            if (dir.sqrMagnitude < .2f) { previous = Vector2.zero; return; }
            dir = Mathf.Abs(dir.x) > Mathf.Abs(dir.y) ? Vector2.right * Mathf.Sign(dir.x) : Vector2.up * Mathf.Sign(dir.y);
            if (dir == previous && Time.unscaledTime < nextInput) return;
            nextInput = Time.unscaledTime + (dir == previous ? .135f : .335f);
            previous = dir;
            if (current is Slider slider && dir.x != 0)
            {
                slider.value = Mathf.Clamp01(slider.value + .05f * dir.x);
                return;
            }
            var target = Next(current, dir);
            if (!target) return;
            target.Select();
            AudioManager.Instance?.PlayUiHover();
        }

        Selectable Next(Selectable from, Vector2 dir)
        {
            RectTransform rect = (RectTransform)from.transform;
            Vector3 center = rect.TransformPoint(rect.rect.center);
            Transform basis = ui.transform;
            float score = float.MaxValue;
            Selectable best = null;
            foreach (var candidate in buttons)
            {
                if (candidate == from || !candidate.isActiveAndEnabled || !candidate.IsInteractable() ||
                    !candidate.transform.IsChildOf(pages[state])) continue;
                var r = (RectTransform)candidate.transform;
                Vector2 offset = basis.InverseTransformVector(r.TransformPoint(r.rect.center) - center);
                float forward = Vector2.Dot(dir, offset);
                if (forward < 6) continue;
                float side = Mathf.Abs(Vector2.Dot(Vector2.Perpendicular(dir), offset));
                float cost = forward + side * 2.4f + side * side / forward;
                if (cost >= score) continue;
                best = candidate;
                score = cost;
            }
            return best;
        }
    }
}
