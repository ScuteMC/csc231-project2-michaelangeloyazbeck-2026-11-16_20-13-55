# Playtest Notes — Vesper: Twilight Courier

## Public release and download recovery · December 15, 2026

The [public profile](https://scurtle.itch.io/) listed [Vesper](https://scurtle.itch.io/vesper-twilight-courier) with **Play in browser** in a signed-out session. The link led to **Run game** without a password, login or payment prompt. The browser version is `VesperTwilightCourier-WebGL-Resume.zip` (88,457,725 bytes). The earlier file is hidden on itch.io.

### Live itch.io check

The signed-out player reconnected at 51% and advanced to 52% without a reload. The first download took about eight and a half minutes on this connection. All three prologue pages displayed. Level 1 was available, with the two later levels locked. In Noctis Reach the player moved right, collected two shards, paused, resumed, jumped and defeated an enemy with a bolt. The HUD showed 2/45 shards and the bolt count dropped from 5 to 4. Restarting returned the player to the opening checkpoint with 0/45.

The test browser declined fullscreen inside the embed. The launcher showed its temporary fallback, and the player could still return to the level, move and collect a shard. The audio context resumed after input. The browser logged an optional URP upscaling shader warning. This check covered the start of the game. The full campaign runs below used Unity Play Mode.

### Download and display tests

On the first release, network errors interrupted the 77 MB game data request and forced the entire file to restart.

The revised ZIP contains 88 files. Its 74 data pieces and 9 WebAssembly pieces matched their SHA-256 hashes. Reassembling both streams reproduced the original Unity files byte for byte. The framework, loader, launcher art and font license were unchanged.

A local test server returned HTTP 503 once for one piece and four times for another. Chrome retried the first automatically and displayed **Resume download** for the second. The request log showed only those two pieces were fetched more than once. After resuming, the title, level picker, story and Noctis Reach rendered successfully.

A second test used the final ZIP. The server sent a piece containing incorrect bytes, a truncated WebAssembly piece and four HTTP 503 responses for a third piece. The browser fetched those pieces 2, 2 and 5 times respectively. Every other request ran once. The game reached the title and the movement, combat and enemy guides opened. Their bindings matched the public instructions.

The final launcher handled two outcomes in local tests. One browser switched the game from 1280 × 720 to 1536 × 960 and back. When desktop Chrome declined fullscreen, the launcher showed a temporary message and the menu remained usable. **Hold to fire** survived a reload in Chrome. These tests used the release player over localhost.

Run `python -B -m unittest discover -s Tools/web` to check the packager with small fixtures. The tests cover split files, hashes, files that require HTTP encoding headers, nested exports and preserving an earlier release when packaging fails.

## WebGL release · December 15, 2026

Unity Cloud built revision `e6fbf40` with the project linked to Unity Version Control. The 85,776,058-byte download matched Unity’s checksum. The [itch.io packager](Tools/web/package.py) verified the player file checksums and retained the Crimson Text license. All three Brotli streams decoded successfully. The initial upload contained seven files, including the launcher at the ZIP root.

The upload ZIP was served over loopback to Chrome without extracting it. The title, level select, opening story and Noctis Reach rendered. A fresh save showed Levels 2 and 3 locked. Movement, pause, resume and collecting the first shard worked. The HUD changed from 0/45 to 1/45. Chrome logged a warning about the optional URP upscaling shader and messages about audio metadata while sounds loaded. No JavaScript errors appeared in this test.

Separate launcher fixtures tested 800 × 600, 1240 × 510 and 640 × 360 windows, plus recovery UI for a missing loader. ZIP fixtures covered flat and nested Unity exports, missing WebAssembly, invalid paths and preservation of the last good package.

## Stamp and Star · December 15, 2026

The standard run used a fresh test save and the original moves. It crossed all 18 lanterns in order, unlocked the three routes, defeated all bosses and ended with the golden dash. The second run started in the Archive, used the stamp dive during a flood and returned stars in the Wind Chapel and the final arena. These Unity Play Mode runs used a scripted player with knowledge of the map at 50 simulated frames per second.

| Route | Standard run | Lives lost | With the new counters | Lives lost |
| --- | ---: | ---: | ---: | ---: |
| Noctis Reach | 1:13.0 | 1 | — | — |
| Floodgate Archive | 2:41.2 | 3 | 2:15.5 | 2 |
| Eclipse Crown | 3:18.7 | 3 | 3:09.4 | 4 |

- Run Unity in batch mode with `-executeMethod Project3RouteProbe.Run -fullCampaign` for the standard run. Replace `-fullCampaign` with `-counterRoute` for the second route. The test verifies five Bookmites in the Archive, three in the Crown and six Storm Rays including the one at the last two seals. One earlier run exceeded the test's death limit after repeated attempts at the second flood. The game now shows how to stop the ink as you approach each flood's Bookmite.
- A separate `-fullCampaign -withLetters` run recovered all nine letters with 13 swings. The driver used the original route controls between swings.
- `-executeMethod MenuProbe.Run` staged a dive, a dash cancel, a moving Bookmite and the first two stars with simulated keyboard and controller input. The dive restored a dash and a bolt. The 1.5-second ink freeze survived pause and ended on schedule. The first star did no damage. The next star returned on Y and awarded two bolts.
- The Windows build passed the scene and combat checks and launched under Direct3D 11. All 201 files in the ZIP matched the build. Human timing, physical controller testing and hosted browser play remain separate checks.

## Night Post · December 14, 2026

The final Unity Play Mode check used the normal scene starts and crossed all 18 lanterns in order. It recovered all nine letters using 13 swings, unlocked all three levels, defeated each keeper and performed the final rescue dash. The test clock ran at 50 simulated frames per second. The driver could read the map and enemy positions. These times cannot establish the first-time player target.

| Level | Active game time | Lanterns | Letters | Lives lost |
| --- | ---: | ---: | ---: | ---: |
| Noctis Reach | 1:12.4 | 5 | 3 | 0 |
| Floodgate Archive | 1:50.2 | 6 | 3 | 0 |
| Eclipse Crown | 2:15.0 | 7 | 3 | 1 |

The triple swing originally allowed Vesper to fly above the fifth Crown lantern. Removing the upper limit made that crossing count at 49.6 seconds. The regression test now checks for skipped lanterns and requires the final one before victory. Run Unity with the project path and **-batchmode -nographics -executeMethod Project3RouteProbe.Run -fullCampaign -withLetters**. Leave out **-quit** because the test closes the editor after Play Mode.

Earlier checks covered a standard route without silk shortcuts, the one-life Vigil, individual letter approaches at 30, 50 and 120 simulated frames per second, and keyboard, mouse and controller menu input. MenuProbe uses synthetic results for screen transitions and checks that practice leaves the record intact. The campaign driver uses actual movement and combat. Batch saves stay inside the editor test session. A fresh human timing pass and hosted WebGL test remain outstanding.

## Project 3 · Starfall revision · December 13, 2026

The Starfall Unity Play Mode run started with only Level 1 complete. A scripted driver used movement, jump, glide, dash and fire through both levels. It knew the geometry and could read target positions. It used no teleports during the timed runs. The route checks observed the completion save reach two and then three. The test restored the editor's previous completion value on exit.

| Route | In-game time | Checkpoints | Respawns | Game overs |
| --- | ---: | ---: | ---: | ---: |
| Floodgate Archive | 1:53.4 | 6 | 1 | 0 |
| Eclipse Crown | 2:15.5 | 7 | 1 | 0 |

- The Archive driver fell between shelves, returned to the Bindery, drained both stacks, defeated the Archivist and continued into the Crown.
- The Crown driver lost a life at two hits remaining, resumed phase three with six hits and two seals, dashed through the golden heart and unlocked the final beacon.
- Both runs ended with one dash badge and one parry badge. The camera check sampled the courier's position on every active gameplay frame. All samples stayed in the viewport. The four score clips loaded and played as each area and encounter started.
- Separate staged checks placed an idle courier in the first flood and the first eclipse. Both returned the courier to the start with 70 HP. A subsequent missed airborne lock returned her with 40 HP. Leaving either boss encounter reset its entrance, exit and combat state. The field guide was checked from pause.
- Unity's release checks validated the encounter objects, traversal gates and audio resources, exercised Level 1 combat and built the Windows player. The player started under Direct3D 11. The release ZIP passed the CRC check on 201 files.

The two-to-five-minute target is for first-time players. A scripted driver cannot establish that timing or judge the difficulty curve. The Archive driver finished 6.6 seconds under two minutes. Remaining checks include new-player timing, gamepad use and a hosted WebGL session. The Project 3 images in the README come from the timed Play Mode run.

## Historical results before the route redesign

### Hollow Sun revision

The first combat pass allowed the scripted driver to burn through the last boss in roughly 12 seconds. Each volley now opens the heart for two hits at most. A player can recover bolts at a Watch wisp when carrying fewer than five. Missed jumps high in the city now return to the last lantern sooner.

| Route | Scripted completion | Checkpoints | Respawns | Game overs |
| :--- | ---: | ---: | ---: | ---: |
| Floodgate Archive | 2:11.6 | 8 | 1 | 0 |
| Eclipse Crown | 2:50.3 | 9 | 1 | 0 |

Unity Play Mode used simulated movement, jump, glide and fire inputs through both routes. The driver took every checkpoint, broke all 24 locks, fought through three phases and reached the last beacon. It knew the geometry and target positions. These timings predate the new optional parry and sky treatment. They do not measure first-time human difficulty.

A second headless run on the revised code cleared the Archive in 2:11.7 with one respawn. The Crown took 5:01.3 with six respawns and one game over, including four attempts at the final boss. The driver never pressed parry. This is slightly over the five-minute target. Test the difficulty with first-time players before claiming the pacing target is met.

Separate Play Mode probes placed Vesper near a Sun Hunter and the last arena. A direct damage call during Shadow Stitch left health unchanged and granted two bolts. A subsequent lethal hit outside the parry reset the entrance and kept the exit sealed. Preview captures use these staged positions. The Level 1 batch check exercises Malakor and projectile collisions directly.

For a human session, time each level separately, note the first missed relay, and check whether the player recognizes the blue opening without coaching. Try a controller and a narrow window. Browser play still needs a WebGL build.

### Earlier route checks

An initial scripted input run crossed the early Archive in under a minute and reached its last gate before landing a clean hit on the relay. The revised route adds the Pressure Yard, Turbine Bay, Overflow, and Sluice Vault. The Crown route now climbs through the High Belfry and Glass Canopy before the final relay-powered crossings. Uncharged relays now participate in the player's existing aim assist. Taller checkpoint triggers catch players who glide past the lanterns.

| Route | Scripted completion | Respawns | Game overs |
| :--- | ---: | ---: | ---: |
| Floodgate Archive | 1:32.8 | 0 | 0 |
| Eclipse Crown | 1:23.6 | 0 | 0 |

The script used normal jump, glide, movement, and firing inputs through Unity physics. It used the known route and took every checkpoint. These are reference runs for route geometry and progression. First-time human timing, Level 1's complete run, and the itch.io browser build still need verification.

### Earlier release checks

- Unity built a Windows player containing all three campaign scenes. The standalone executable started successfully with Direct3D 11.
- The Level 1 editor check defeated all three of Malakor's phases, verified swept hits against the enemy colliders, and confirmed the first beacon unsealed. It exercised the boss logic directly.
- The finale Play Mode check triggered the last beacon, verified the dawn transition and completion save, and replayed the Crown. It also confirmed that changing the two audio sliders produces independent values that survive a scene reload.
- A ZIP fixture verified the browser package layout, archive replacement, and recovery from an incomplete export. Web Build Support and a hosted itch.io run are still required for browser verification.

## Project 2 — Original Level 1 playtests

**Testers**: Michaelangelo Yazbeck (author, keyboard & mouse playtests across Districts I–VI) plus two peer playthroughs during iterative tuning.

## What Went Wrong During Playtesting
1. **Aqueduct Overhang Softlock (`Roof_2_RelicPerch`)**: Beneath the first elevated Relic platform in District II, clearance (`1.60u`) nearly matched Vesper's collider height (`~1.61u`), blocking horizontal movement along the deck.
2. **Updraft-While-Gliding & Fair Boss Entry Bugs**: Entering thermal updrafts while already holding Glide dropped vertical lift, and cross-triggering the Sanctum Boss early allowed hits before entering the arena while rapid bolt clicks bypassed Ward shield pacing.
3. **Level Pacing (< 1:30) & Flat First-Pass Feedback**: Initial 4-district layout took under 90 seconds with forgiving 100 HP boss tuning, generic flat UI boxes, and mono audio.

## What Was Changed After Testing
1. **Relic Ledges & Headroom Validation (`LevelBuilder.cs`)**: Replaced `2.0u` elevated Relic blocks with `0.85u` carved ledges (`2.35u–3.55u` clearance) and added an automated `>= 2.10u` headroom check alongside overlap validation (`45` footprints, `0` issues).
2. **Updraft Physics & Fair Boss Duel (`PlayerController.cs`, `FinalBossAI.cs`)**: Zeroed downward gravity inside updrafts, added Checkpoint 5 safe Sanctum Vestibule + closing `BossArenaGate`, raised Malakor to `220 HP` across 5 attacks with `0.36s` Ward hit ICD (`3 -> 4 -> 5` pips), and added floor telegraphs.
3. **3-Minute 6-District Expansion & Polish (`LevelBuilder.cs`, `Assets/Art/UI/`, `Assets/Audio/`)**: Expanded to 6 districts (`45` Shards, `5` Checkpoints), upgraded to sculpted Gothic UI + bottom-center Boss Bar, stereo DSP SFX/music (`158 BPM` boss theme), hit-stop, and *Celeste* jump forgiveness.
