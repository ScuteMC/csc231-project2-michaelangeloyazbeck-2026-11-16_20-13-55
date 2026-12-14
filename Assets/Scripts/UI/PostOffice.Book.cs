using UnityEngine;
using UnityEngine.UI;

namespace VesperTwilightCourier
{
    public sealed partial class PostOffice
    {
        readonly SealButton[] notes = new SealButton[Letters.Count];
        readonly RawImage[] seals = new RawImage[Letters.Count];
        Text letterTitle, sender, contents, count, unlock;
        SealButton reply;
        int currentNote = -1;
        bool sawReply;

        void Book()
        {
            var page = Page(Journal, GameState.Journal);
            Header(page, "Lost letters", "");
            count = Label(page, "", 651, 54, 547, 45, 23, Gold, TextAnchor.MiddleRight);
            for (int l = 0; l < 3; ++l)
            {
                int y = 144 + 142 * l;
                Label(page, Numbers[l] + "   ·   " + Campaign.Title(l), 81, y, 446, 32, 24, Paper);
                for (int i = 0; i < 3; ++i)
                {
                    int id = l * 3 + i;
                    var b = Action(page, "Letter " + (id + 1), 80 + i * 146, y + 42, 130, 82, () => Read(id));
                    b.onFocus = () => Read(id);
                    notes[id] = b;
                    seals[id] = Icon(b.transform, "Postmark", 24, 12, 82, 41);
                    b.caption.rectTransform.anchoredPosition = new Vector2(18, -50);
                    b.caption.rectTransform.sizeDelta = new Vector2(94, 25);
                    b.caption.fontSize = b.caption.resizeTextMaxSize = 18;
                    b.caption.text = $"0{id + 1}";
                }
            }
            Box(page, "Binding", 554, 162, 1, 394, Border);
            Gem(page, 554, 163, 6, Gold);
            Gem(page, 554, 554, 6, Gold);
            sender = Label(page, "", 609, 153, 585, 41, 23, Gold);
            letterTitle = Label(page, "", 606, 194, 591, 73, 47, Paper, TextAnchor.MiddleLeft, false, true);
            Rule(page, 610, 275, 581);
            contents = Label(page, "", 611, 295, 576, 273, 27, Paper, TextAnchor.UpperLeft, false, true);
            Rule(page, 80, 593, 1120);
            Action(page, "Back", 80, 624, 158, 50, () => Game.Back());
            unlock = Label(page, "", 248, 620, 654, 58, 22, Whisper, TextAnchor.MiddleRight);
            reply = Action(page, "Pip’s reply", 926, 624, 274, 50, () =>
            {
                sawReply = true;
                Game.ShowReply();
            });

            var end = Page(ReplyPage, GameState.Reply, false);
            Label(end, "W I N D O W    1 4     /     M O R N I N G", 86, 86, 534, 44, 20, Gold);
            Label(end, "Pip’s reply", 82, 127, 533, 92, 65, Paper, TextAnchor.MiddleLeft, false);
            Rule(end, 87, 226, 448);
            Label(end, Letters.Reply, 87, 249, 468, 305, 28, Paper, TextAnchor.UpperLeft, false, true);
            Action(end, "Back to letters", 87, 590, 249, 56, () => Game.Back());
        }

        void RefreshBook()
        {
            paintings[GameState.Journal].SetArt("Noctis");
            count.text = $"{Letters.Recovered()}   /   9      R E C O V E R E D";
            for (int i = 0; i < notes.Length; ++i)
            {
                bool found = Letters.Found(i);
                seals[i].color = found ? Color.white : new Color(.46f, .54f, .75f, .55f);
            }
            reply.interactable = Letters.Recovered() == Letters.Count && Campaign.CompletedLevels == Campaign.LevelCount;
            unlock.text = reply.interactable ? "A letter arrived for you." : "Find all nine letters and finish the story.";
            Read(Letters.Last);
            first[GameState.Journal] = sawReply && reply.interactable ? reply : notes[currentNote];
            sawReply = false;
        }

        void Read(int id)
        {
            var note = Letters.All[id];
            if (currentNote >= 0)
            {
                notes[currentNote].chosen = false;
                notes[currentNote].Refresh();
            }
            currentNote = id;
            notes[id].chosen = true;
            notes[id].Refresh();
            bool found = Letters.Found(id);
            sender.text = found ? note.Sender : $"MISSING   /   0{id + 1}";
            letterTitle.text = found ? note.Title : Campaign.Title(id / 3);
            contents.text = found ? note.Body : note.Hint +
                "\n\nHold C or LB near a brass star. Ride the thread up, then let go. For the next star, press again.";
            contents.color = found ? Paper : Whisper;
        }
    }
}
