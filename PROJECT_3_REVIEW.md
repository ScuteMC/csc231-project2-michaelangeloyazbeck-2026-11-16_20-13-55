# CSC 231 Project 3 review

December 14, 2026 · Vesper: Twilight Courier

### December 15 follow-up

The December 14 version remains at [99e0461](https://github.com/ScuteMC/csc231-project2-michaelangeloyazbeck-2026-11-16_20-13-55/commit/99e04611235fe2d2f75005cc9cc594926f079c36). The follow-up adds [eight Bookmites and six Storm Rays](Assets/Scripts/Level/RouteEncounters.cs) to Levels 2 and 3. The Archive teaches a [stamp dive](Assets/Scripts/Level/Bookmite.cs) that turns an enemy into a springboard and buys time in a flood. In the Crown, [returning a star](Assets/Scripts/Level/StormRay.cs) refills the dash. The same move opens one seal in the last fight. See the [playtest notes](PLAYTEST_NOTES.md) for checks on this revision.

### Browser build status

The Windows package is playable. A hosted WebGL build and an itch.io link remain outstanding. Unity's [free plan](https://docs.unity.com/en-us/devops/pricing/free-plan) is a possible route once the [Dashboard](https://cloud.unity.com/) is signed in and the organization shows unused free build time with no paid overages.

For a one-time cloud build, use the [public Git repository](https://github.com/ScuteMC/csc231-project2-michaelangeloyazbeck-2026-11-16_20-13-55) and branch `codex/final-difficulty`. Keep Git LFS enabled. Use the repository root, Unity `6000.5.1f1`, WebGL, a standard Windows builder and manual triggering. The branch enables [decompression fallback](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PlayerSettings.WebGL-decompressionFallback.html) in Player Settings so a cloud build uses it even when the custom editor menu is skipped. Check that the [itch.io ZIP](https://itch.io/docs/creators/html5) opens directly to `index.html` and its supporting folders.

## Evidence against the brief

| Requirement | Evidence and limits |
| --- | --- |
| Keep the original character and improve Level 1 | Noctis Reach keeps Vesper, the eclipse story, Malakor and the shadow cloak. The improved level adds silk swings, parry, optional letters, sky effects and lanterns that register overhead crossings. Idle, run, jump, glide, fall and hurt clips are in [Animations](Assets/Animations). |
| Three hand-built levels | The [build settings](ProjectSettings/EditorBuildSettings.asset) enable SampleScene, FloodgateArchive and EclipseCrown in that order. The builders use fixed coordinates. The game never generates a random route. |
| Hazards, collectibles and checkpoints | Sentinels, swooping hunters, casters, spikes and moving hazards. The HUD tracks shards, ammunition, health, lives and letters. There are 5, 6 and 7 lanterns respectively. |
| A new mechanic per new level and increasing challenge | The Archive introduces air dash, locks and two timed climbs with a reversal. The Crown adds wind, bells, dash resets, two pursuit sequences and narrower chains of openings. A player must combine movement, timing and aiming at speed. First-time difficulty and the requested 2–5 minutes per stage still need player observation. |
| Finale and ending | The last approach combines wind, dash and pursuit. The Hollow Sun uses telegraphs, seals, lightning, the central updraft, gliding and a final rescue dash. Reaching the unlocked beacon completes the campaign. The nine-letter reply is optional. |
| Saved progression and level select | Completion unlocks the next card. The level picker shows locked, open and completed routes. Normal games save to PlayerPrefs. Checkpoint locations are for the current attempt. Practice and the Vigil have separate rules. |
| Navigation and settings | Title, guide, story, HUD, pause, victory, defeat, journal and settings. Pause gives resume, restart, level select and exit. Victory offers replay and level select, plus continue where applicable. Defeat offers a retry. Music and effects are independent. See [MenuProbe](Assets/Editor/MenuProbe.cs) for the input and scene transition checks. |
| Existing repository and daily pushes | The local origin/main reflog records pushes every day from December 10 through 14, Beirut time. The previous recorded push was November 26. Earlier coverage of the two-week assignment cannot be inferred from these five days. |
| Browser release | **Open.** The required itch.io game must launch in a browser. A Windows download cannot satisfy this requirement. The installed editor lacks Web Build Support. No working itch.io URL has been verified. |

## Explain the implementation

Use the game and code together. Trace each example before describing it in your own words.

1. **Why can Vesper jump a moment after leaving a ledge?** [PlayerController](Assets/Scripts/Player/PlayerController.cs) remembers recent ground contact and recent jump presses with separate timers. One forgives a late press after a ledge and the other forgives an early press before landing. Input is read each rendered frame. The physics step consumes it.
2. **Why can a fast player collect a letter between frames?** [PostRoad](Assets/Scripts/Level/PostRoad.cs) projects the envelope onto the line segment from the previous grip to the new grip. It clamps the projection to the segment, then compares the closest point with the pickup radius. A teleport resets that history.
3. **How does a swing feel different from a jump?** [SilkSwing](Assets/Scripts/Player/SilkSwing.cs) projects velocity onto a tangent, shortens the radius and advances the angle. It supplies a Rigidbody2D velocity, so collisions still apply. A later release trades horizontal reach for height.
4. **What actually opens a gate?** A bolt strikes a [StormRelay](Assets/Scripts/Level/StormRelay.cs), which remembers it was charged and disables the barrier. Some relays also activate wind. A [PrismLock](Assets/Scripts/Level/PrismLock.cs) instead checks a dash through a moving opening.
5. **Why can replaying Level 1 never unlock Level 3 early?** [Campaign](Assets/Scripts/Core/Campaign.cs) stores a count of consecutive clears. The level index must equal that count to advance it. After the first clear the count is one, so repeating index zero does nothing.
6. **What makes the last hit different?** [HollowSun](Assets/Scripts/Level/HollowSun.cs) stops ordinary damage at the last opening. Its physics step checks both the dash state and distance from the heart before unlocking the beacon. [LevelGoal](Assets/Scripts/Level/LevelGoal.cs) guards against duplicate completion.
7. **Which data persists?** [Letters](Assets/Scripts/Core/Letters.cs) uses one bit per letter. [DeliveryRecord](Assets/Scripts/Core/DeliveryRecord.cs) saves splits and a compact motion trace together with a better time. [CourierSave](Assets/Scripts/Core/CourierSave.cs) isolates editor batch tests from personal saves.

## Remaining grading checks

- Observe a new player without coaching. Record active play time, falls and retries for each stage. A scripted driver knows the coordinates and cannot establish first-time pacing.
- Build with Unity 6000.5.1f1 Web Build Support using **Vesper → Build itch.io Web ZIP**. Upload the archive as a browser game. Test the hosted page signed out, start Level 1, clear it, refresh and verify that Level 2 is still open. Check sound after the first click, pause, retry, fullscreen and the ending. Provide the repository and playable URL together, including access details if restricted.
- The brief allows AI help and reserves ideas, level design and decisions for the student. The original character and first level predate this expansion. Codex contributed substantial Project 3 design decisions, layouts, story, code, artwork direction, music and automated testing. Document the division accurately and check how the instructor will assess delegated design. A walkthrough cannot establish personal authorship.
