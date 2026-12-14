using UnityEngine;
using UnityEngine.UI;

namespace VesperTwilightCourier
{
    public sealed partial class PostOffice
    {
        Text pauseContext, pauseRecord, retryContext, failure, retryHint, resultContext, best;
        SealButton pauseBook, pauseRestart, tryAgain, restart, continueToNext, replay, readReply;
        static readonly string[] Debrief = { "Chain", "Ledger", "Home" };

        void Intermission()
        {
            var page = Page(ui.pausePanel, GameState.Paused, false);
            pauseContext = Label(page, "", 84, 58, 515, 38, 22, Gold);
            Label(page, "Paused", 79, 90, 480, 92, 69, Paper, TextAnchor.MiddleLeft, false);
            pauseRecord = Label(page, "", 85, 184, 520, 43, 23, Ice);
            Rule(page, 88, 244, 417);
            ui.resumeButton = Action(page, "Resume", 84, 273, 407, 51, () => Game.ResumeGame(), true, 28);
            pauseBook = Action(page, "Letters", 84, 329, 407, 51, () => Game.ShowJournal(), true, 26);
            ui.pauseTutorialButton = Action(page, "How to play", 84, 385, 407, 51, () => Game.OpenTutorialFromPause(), true, 26);
            Action(page, "Settings", 84, 441, 407, 51, () => Game.OpenSettings(), true, 26);
            pauseRestart = Action(page, "Restart level", 84, 497, 407, 51, () => Game.RestartLevel(), true, 26);
            ui.pauseRestartButton = pauseRestart;
            Action(page, "Level select", 84, 553, 407, 51, () => Game.ReturnToLevelSelect(), true, 26);
            ui.pauseTitleButton = Action(page, "Main menu", 84, 609, 201, 48, () => Game.ReturnToTitle(), true, 23);
#if !UNITY_WEBGL || UNITY_EDITOR
            ui.pauseQuitButton = Action(page, "Quit", 294, 609, 197, 48, () => Game.QuitGame(), true, 23);
#endif
            var loss = Page(ui.gameOverPanel, GameState.GameOver, false);
            retryContext = Label(loss, "", 91, 128, 480, 48, 23, Gold);
            Rule(loss, 93, 195, 418);
            failure = Label(loss, "Light lost", 87, 214, 532, 104, 70, Paper, TextAnchor.MiddleLeft, false, true);
            retryHint = Label(loss, "", 94, 328, 455, 95, 27, Whisper, TextAnchor.UpperLeft, false, true);
            tryAgain = Action(loss, "Retry checkpoint", 93, 453, 404, 56, () => Game.RetryFromCheckpoint());
            ui.retryCheckpointButton = tryAgain;
            restart = Action(loss, "Restart level", 93, 520, 404, 53, () => Game.RestartLevel());
            ui.gameOverRestartButton = restart;
            ui.gameOverTitleButton = Action(loss, "Level select", 93, 585, 404, 53, () => Game.ReturnToLevelSelect());
        }

        void PauseDetails()
        {
            paintings[GameState.Paused].SetArt("Oath", .63f);
            string kind = Game.IsVigil ? "THE VIGIL" : Game.IsPractice ? "PRACTICE" : Campaign.Title(Game.CurrentLevel).ToUpperInvariant();
            pauseContext.text = $"{Numbers[Game.CurrentLevel]}    /    {kind}";
            pauseRecord.text = $"{DeliveryRecord.TimeText(DeliveryRecord.Milliseconds(Game.ElapsedTime))}      ·      {Game.DeathsCount} lives lost";
            pauseBook.caption.text = $"Letters     {Letters.Recovered()} / 9";
            pauseRestart.caption.text = Game.IsVigil ? "Restart the Vigil" : Game.IsPractice ? "Restart practice" : "Restart level";
        }

        void Loss()
        {
            paintings[GameState.GameOver].SetArt("Chain", .66f);
            retryContext.text = Game.IsVigil ? "THE VIGIL" : Campaign.Title(Game.CurrentLevel).ToUpperInvariant();
            failure.text = Game.IsVigil ? "Vigil broken" : "Light lost";
            retryHint.text = Game.IsVigil ? "One life for all three keepers. Light the first lantern to try again." :
                Game.IsPractice ? "The last lantern is still burning. Watch the warning before you strike." :
                Game.HighestCheckpointIndex == 0 ? "There is still a flame on the first roof. Letters you found are safe." :
                "Your lantern is still burning. Letters you found are safe.";
            tryAgain.caption.text = Game.IsVigil ? "Restart the Vigil" : "Retry checkpoint     R";
            restart.gameObject.SetActive(!Game.IsVigil);
        }

        void Closing()
        {
            var page = Page(ui.winPanel, GameState.Victory, false);
            resultContext = Label(page, "", 84, 77, 553, 42, 22, Gold);
            ui.winTitleText = Label(page, "", 80, 116, 575, 86, 62, Paper, TextAnchor.MiddleLeft, false, true);
            Rule(page, 86, 218, 465);
            ui.winEndingText = Label(page, "", 86, 246, 496, 143, 28, Paper, TextAnchor.UpperLeft, false, true);
            ui.winSummaryText = Label(page, "", 86, 401, 511, 81, 23, Ice, TextAnchor.MiddleLeft, true, true);
            best = Label(page, "", 86, 482, 520, 45, 22, Gold, TextAnchor.MiddleLeft, true, true);
            continueToNext = Action(page, "Continue", 86, 546, 465, 53, () => Game.ContinueCampaign());
            ui.winContinueButton = continueToNext;
            replay = Action(page, "Play again", 86, 613, 225, 50, () => Game.RestartLevel(), false, 23);
            ui.winPlayAgainButton = replay;
            ui.winMenuButton = Action(page, "Level select", 326, 613, 225, 50, () => Game.ReturnToLevelSelect(), false, 23);
            readReply = Action(page, "Read Pip’s reply", 86, 546, 465, 53, () => Game.ShowReply());
        }

        void Result()
        {
            int level = Game.CurrentLevel;
            var run = Game.Record;
            bool final = level == Campaign.LevelCount - 1;
            bool next = !final && !Game.IsPractice;
            bool mail = final && !Game.IsArenaRun && Letters.Recovered() == 9;
            paintings[GameState.Victory].SetArt(Debrief[level], .61f);
            continueToNext.gameObject.SetActive(next);
            readReply.gameObject.SetActive(mail);
            continueToNext.caption.text = next ? Game.IsVigil ? "Next   ·   " + Names[level + 1] : "Continue   ·   " + Campaign.Title(level + 1) : "Continue";
            replay.caption.text = Game.IsVigil ? "Restart Vigil" : Game.IsPractice ? "Practice again" : "Play again";
            first[GameState.Victory] = next ? continueToNext : mail ? readReply : ui.winMenuButton;
            resultContext.text = Game.IsVigil ? $"THE VIGIL     /     {level + 1} OF 3" :
                Game.IsPractice ? "BOSS PRACTICE" : $"DELIVERED     /     {Campaign.Title(level).ToUpperInvariant()}";
            ui.winTitleText.text = Game.IsVigil && final ? "The Vigil kept" : Game.IsPractice ? "Practice clear" :
                level == 0 ? "The warden’s key" : level == 1 ? "The missing names" : "Dawn restored";
            ui.winEndingText.text = Game.IsPractice ? Names[level] + " cleared. Practice leaves your campaign and best delivery time untouched." :
                level == 0 ? "Malakor lets the key fall. A warning is cut into the iron.\n“Find the Archive. Count the names.”" :
                level == 1 ? "A thousand couriers. A single signature. Vespera, the first to climb the Crown, has signed for them all. Even for Vesper." :
                "For the first time in a thousand winters, two couriers walk home. At window fourteen, Vesper knocks twice.";
            int ms = DeliveryRecord.Milliseconds(Game.ElapsedTime);
            string clock = DeliveryRecord.TimeText(ms);
            string mark = run != null && run.Flawless ? "No hits" : $"Lives lost   {Game.DeathsCount}";
            ui.winSummaryText.text = $"{clock}     ·     {mark}" +
                (Game.IsArenaRun ? "" : $"\nShards   {Game.CollectedShards} / {Game.totalShards}     ·     Letters   {Letters.Recovered(level)} / 3");
            best.text = Game.IsPractice ? "Practice    ·    unranked" :
                Game.IsVigil ? final ? Game.NewVigilRecord ? "New Vigil record" :
                    "Best Vigil    " + DeliveryRecord.TimeText(CourierSave.GetInt(DeliveryRecord.VigilKey)) :
                    "One life    ·    Clock paused" :
                run != null && run.NewBest ? "New personal best" :
                    "Best delivery    " + DeliveryRecord.TimeText(DeliveryRecord.Best(level));
        }
    }
}
