using UnityEngine;
using UnityEngine.UI;

namespace VesperTwilightCourier
{
    public sealed partial class PostOffice
    {
        SealButton mailbox, vigil;
        readonly SealButton[] rematch = new SealButton[3];
        readonly FolioPicture[] cards = new FolioPicture[3];
        readonly Text[] times = new Text[3], stamps = new Text[3];
        Text vigilTime;

        void Title()
        {
            var panel = Page(ui.titlePanel, GameState.Title, false);
            var dust = Paint<LetterDust>(Stretch(ui.titlePanel.transform, "Starlight"), Color.white);
            dust.transform.SetSiblingIndex(panel.GetSiblingIndex());
            Label(panel, "VESPER", 64, 67, 478, 137, 119, Paper, TextAnchor.MiddleCenter, false);
            Label(panel, "T W I L I G H T    C O U R I E R", 64, 180, 478, 48, 24, Gold, TextAnchor.MiddleCenter);
            Rule(panel, 126, 249, 151);
            Rule(panel, 329, 249, 151);
            Icon(panel, "Loom", 283, 229, 40, 40);

            ui.startRunButton = Action(panel, "Play", 119, 292, 368, 54, () => Game.ShowLevelSelect(), true, 32);
            mailbox = Action(panel, "Letters", 119, 351, 368, 51, () => Game.ShowJournal(), true, 29);
            ui.titleTutorialButton = Action(panel, "How to play", 119, 406, 368, 51,
                () => Game.OpenTutorialFromTitle(), true, 29);
            ui.titleStoryButton = Action(panel, "Prologue", 119, 461, 368, 51, () => Game.ShowLoreScreen(), true, 29);
            ui.titleSettingsButton = Action(panel, "Settings", 119, 516, 368, 51, () => Game.OpenSettings(), true, 29);
#if !UNITY_WEBGL || UNITY_EDITOR
            ui.titleQuitButton = Action(panel, "Quit", 119, 571, 368, 51, () => Game.QuitGame(), true, 29);
#endif
        }

        void Chapters()
        {
            var page = Page(ui.levelSelectPanel, GameState.LevelSelect);
            Header(page, "Choose a level", "T H E   N I G H T   P O S T");
            ui.levelButtons = new Button[3];
            ui.levelLabels = new Text[3];
            for (int i = 0; i < 3; ++i)
            {
                int level = i;
                float x = 80 + 380 * i;
                var b = Action(page, Campaign.Title(i), x, 151, 360, 349, () => Game.EnterLevel(level));
                ui.levelButtons[i] = b;
                var plate = b.transform;
                cards[i] = Paint<FolioPicture>(Area(plate, "District", 4, 4, 352, 236), Color.white);
                Shade(Area(plate, "Mist", 4, 4, 352, 236), Ink, Alpha(Ink, .94f), ClearInk, .23f, true);
                ui.levelLabels[i] = Label(plate, "", 19, 172, 318, 35, 20, Gold, TextAnchor.MiddleCenter);
                Label(plate, Campaign.Title(level), 12, 203, 336, 52, 36, Paper, TextAnchor.MiddleCenter, false);
                Rule(plate, 32, 265, 296);
                times[i] = Label(plate, "", 15, 275, 330, 34, 22, Ice, TextAnchor.MiddleCenter);
                stamps[i] = Label(plate, "", 15, 307, 330, 32, 21, Whisper, TextAnchor.MiddleCenter);
                b.caption.gameObject.SetActive(false);
                b.gem.rectTransform.anchoredPosition = new Vector2(180, -265);
                b.gem.transform.SetAsLastSibling();
                rematch[i] = Action(page, "Practice   ·   " + Names[i], x, 512, 360, 48, () => Game.PracticeBoss(level), false, 22);
            }
            Rule(page, 80, 593, 1120);
            Action(page, "Back", 80, 624, 158, 50, () => Game.CloseSubScreen());
            Action(page, "Letters", 254, 624, 172, 50, () => Game.ShowJournal());
            vigilTime = Label(page, "", 444, 621, 392, 54, 21, Whisper, TextAnchor.MiddleRight);
            vigil = Action(page, "The Vigil   ·   Boss rush", 860, 624, 340, 50, () => Game.StartVigil());
        }

        void RefreshChapters()
        {
            paintings[GameState.LevelSelect].SetArt("Noctis");
            int completed = Campaign.CompletedLevels;
            for (int i = 0; i < 3; ++i)
            {
                var b = ui.levelButtons[i];
                bool enter = Campaign.CanEnter(i);
                b.interactable = enter;
                string status = completed > i ? "COMPLETE" : enter ? "OPEN" : "LOCKED";
                ui.levelLabels[i].text = Numbers[i] + "    /    " + status;
                cards[i].SetArt(Views[i], i == 0 ? .25f : .58f);
                cards[i].color = enter ? Color.white : new Color(.49f, .55f, .67f, 1);
                int best = DeliveryRecord.Best(i);
                times[i].text = best > 0 ? "Best   " + DeliveryRecord.TimeText(best) :
                    enter ? "Ready for delivery" : i > 0 ? "Finish " + Campaign.Title(i - 1) : "Unavailable";
                stamps[i].text = $"Letters   {Letters.Recovered(i)} / 3" + (DeliveryRecord.Clean(i) ? "    ·    No hits" : "");
                rematch[i].interactable = Campaign.SeenBoss(i);
                rematch[i].caption.text = rematch[i].interactable ? "Practice   ·   " + Names[i] : "Reach the boss to practice";
            }
            first[GameState.LevelSelect] = ui.levelButtons[Mathf.Min(2, completed)];
            vigil.interactable = completed >= Campaign.LevelCount;
            int time = CourierSave.GetInt(DeliveryRecord.VigilKey);
            vigilTime.text = !vigil.interactable ? "Finish all three levels to unlock" :
                time > 0 ? "One life   ·   Best   " + DeliveryRecord.TimeText(time) : "Three bosses   ·   One life";
        }

        void Intro()
        {
            var page = Page(ui.storyIntroPanel, GameState.StoryIntro, false);
            ui.lorePanel.SetActive(false);
            ui.storyPageIndicatorText = Label(page, "", 94, 126, 500, 45, 22, Gold);
            Rule(page, 96, 182, 415);
            ui.storyStepTitleText = Label(page, "", 90, 193, 580, 95, 57, Paper, TextAnchor.MiddleLeft, false, true);
            ui.storyStepBodyText = Label(page, "", 96, 305, 483, 240, 30, Paper, TextAnchor.UpperLeft, false, true);
            ui.storyBackButton = Action(page, "Back", 96, 563, 122, 51, ui.PreviousStoryIntro);
            var next = Action(page, "Next", 230, 563, 157, 51, ui.AdvanceStoryIntro);
            ui.storyNextButton = next;
            ui.storyNextButtonText = next.caption;
            ui.storySkipButton = Action(page, "Skip", 398, 563, 116, 51, () => Game.Back());
            first[GameState.StoryIntro] = next;
        }

        public void SetIntro(int i)
        {
            if (i == 2) AudioManager.Instance?.PlayKnocks();
            paintings[GameState.StoryIntro].SetArt(i == 0 ? "Noctis" : i == 1 ? "Chain" : "Oath", i == 0 ? .4f : .63f);
            ui.storyPageIndicatorText.text = $"P R O L O G U E      /      0{i + 1}    —    03";
            ui.storyNextButtonText.text = i < 2 ? "Next" : Game.CurrentState == GameState.Lore ? "Close" : "Play";
            ui.storySkipButton.gameObject.SetActive(i < 2);
        }
    }
}
