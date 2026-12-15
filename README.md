# Vesper: Twilight Courier · CSC 231 Project 3

**[Play Vesper on itch.io](https://scurtle.itch.io/vesper-twilight-courier)** · [Scurtle’s creator profile](https://scurtle.itch.io/)

Choose **Run game** in a desktop browser. The first load transfers about 84 MB. If your connection drops, keep the tab open and choose **Resume download** when it appears. No account, password or payment is required. Use **Settings → Reduce motion and flashes** before playing if needed.

A 2D Gothic action-platformer for **Unity 6000.5.1f1** (URP 2D, Unity Input System, uGUI). Project 3 expands the original Project 2 level into a three-level campaign.

![Vesper carries the final letter over Noctis Reach](Screenshots/NightPost/title.png)

[Project 3 requirements and code review](PROJECT_3_REVIEW.md) · [Design research](DESIGN_RESEARCH.md) · [Recorded tests](PLAYTEST_NOTES.md)

## Campaign

| Level | Route |
| :--- | :--- |
| **1 · Noctis Reach** | Cross the six rooftop districts, break Malakor’s Ward, and find the warning carved into his key. |
| **2 · Floodgate Archive** | Dash through glass, climb above the rising ink and double back along the upper galleries to drain each stack. Open the ledger by taking the brass key from the Archivist. |
| **3 · Eclipse Crown** | Chain dashes in a tailwind, silence the winged bells and outrun two eclipses. At the summit, find out why the first courier never returned. |

Choose **Play → Noctis Reach** to start. Each completed delivery saves automatically and unlocks the next route. Press **P** to pause, read the guide, adjust settings, restart or return to level select. Open **Letters** for clues about the nine missing envelopes. For the editor, open `Assets/Scenes/SampleScene.unity` and press Play. The older gallery and video at the end are from Project 2.

On Windows the first launch uses borderless fullscreen. Use **F11**, **Alt+Enter**, or **Settings → Fullscreen** to switch to a resizable window or back. Your choice is saved.

| Noctis Reach | Floodgate Archive |
| --- | --- |
| ![Swinging over the roofs](Screenshots/NightPost/rooftops.png) | ![Climbing above the ledger](Screenshots/NightPost/archive.png) |
| **The Archivist** | **Eclipse Crown** |
| ![Vault encounter](Screenshots/NightPost/archivist.png) | ![The eclipse chase](Screenshots/NightPost/eclipse.png) |
| **The third swing** | **The Hollow Sun** |
| ![Three stars above the bells](Screenshots/NightPost/three-stars.png) | ![At the central lift](Screenshots/NightPost/hollow-sun.png) |
| **Bookmite · Stamp dive** | **Storm Ray · Return to sender** |
| ![A Bookmite patrols the shelf under a gold arrow](Screenshots/NightPost/bookmite.png) | ![A Storm Ray launches its first pink star in the Wind Chapel](Screenshots/NightPost/storm-ray.png) |

### The Night Post

Hold **C** or **LB** near a brass star. Ride the full swing for height, or release on the upswing for reach. Release and press again to catch the next star. Each level has three lost letters. Open **Letters** from the title or pause menu for clues. The game keeps every recovered letter, even if you fall. Collect all nine and finish the story to read Pip’s reply.

Enable **Race my echo** to follow your fastest delivery. The echo fades out in boss arenas. A clear without damage earns a separate mark. Reach a boss to unlock practice from the last lantern. Finish the campaign to unlock **The Vigil**, a one-life boss rush with its own clock.

### What changes as you climb

| Challenge | Noctis Reach | Floodgate Archive | Eclipse Crown |
| --- | --- | --- | --- |
| Health per shard | 10 | 6 | 4 |
| Health per lantern | 35 | 23 | 15 |
| Time on a fragile ledge before it breaks | 0.65 seconds | About 0.59 seconds | 0.52 seconds |
| Timed sections | No chase | Drain two stacks in 13.3 and 12.4 seconds | Escape two eclipses in 9.35 and 9.15 seconds |
| Movement | Glide and ride steam | Dash through moving openings | Chain narrower openings, use wind and avoid faster bells |

### The courier’s key

From the Archive onward, jump, face the direction of travel and press **X**, **left Ctrl** or **gamepad B** to dash in the air. Gold locks consume a dash. Blue locks break and give it back. Aim at the moving diamond and dash just before you reach it. Landing also refills the dash. On long crossings, keep holding glide between diamonds.

The first flooded stack teaches a reversal. Run right along the lower shelves, glide up the steam and turn left. Shoot the red seal on the upper gallery. Once the ink drains, head right again. The next stack has a longer climb and less time.

### Bookmites and the stamp dive

From the Archive onward, tap **S**, **Down Arrow** or **D-pad Down** in the air to dive. A landing scatters ink drops within reach. Dash before landing to cancel a dive over a gap.

The first Bookmite on the Locksmith shelf is harmless. Jump onto its cover for a short bounce or dive onto its wax seal for a high rebound, a fresh dash and one bolt. A direct stamp in a flooding stack also stops the rising ink for 1.5 seconds. Watch the blue countdown and use the rebound to reach the steam. The others flash red before they charge. Five Bookmites guard the Archive, and three have made it up to the Crown.

At the vault, move clear of the Archivist’s stamps and ink drops, then shoot the blue key when the bird descends. Each opening allows up to two hits. In the second phase, step out of the marked column during **Ink Rain**. For **Spilled Ink**, stay low, move sideways out of the stamp, then jump the floor sweep.

### The bells

A gold ring contracts as a Cantor prepares to sound. Shoot its eye or dash through the bell to silence it. The expanding red rim deals damage. Use the current to get through the gates while the eclipse is chasing you. An amber wind pushes you back. On the last chase, silence the bell on approach and dash across the next two gaps. Touch down on each ledge to refill your dash.

### Return to sender

Five Storm Rays watch the Crown. At the Wind Chapel the first star is harmless. The dotted line turns pink when the ray commits to a path. Step away or press **Q** or **gamepad Y** just before impact to send the star back, defeat the ray and refill your dash. A sixth ray guards the Hollow Sun's last two seals. A returned star breaks one of them. Lightning still works on both.

The **New enemies** page under **How to play** covers both counters. Open it from pause to review the controls while the clock is stopped.

### Shadow Stitch

Press **Q** or the gamepad’s **north face button** just before an attack connects. The cloak catches the next hit within 0.36 seconds, grants two lightning bolts, and protects Vesper through the rest of the strike. A successful parry recovers in 2.25 seconds. A miss takes 3.8 seconds. Watch the badge above the glide indicator. Falling into the canal still costs health.

### The Hollow Sun

The chains close behind you at the last lantern. Face the blue seals and fire. Once the last seal breaks, dodge the next cast. The heart glows blue for up to two hits in the first two phases and one in the last. Watch the diamonds orbiting it to count the remaining hits.

1. **High Water** closes in from both sides. Jump the waves, move between the columns and stay low for the first half of Second Toll.
2. **Carbon Copy** records four positions and strikes each in turn. Run away from the echoes. In Needle’s Eye, dash through the moving diamond for two extra bolts and a fresh dash. During Counterpoint, leave both marks behind and glide over the closing waves.
3. **Black Meridian** raises the opening. Destroy both seals, then jump into the central vent and hold glide. When an echo marks your position, dash sideways through the moving diamond. Rise above the flood during Red Tide and face the heart when it turns blue. The two wisps replenish bolts and a little health.

When only one hit remains, the heart turns gold. Ride the vent and **dash right through the heart** to free Vespera. Missed the dash? Return to the central lift to refill it. Follow the flames to the last beacon.

Losing a life during either boss returns you to the lantern and preserves the phase you reached. Restarting a level starts that fight from the beginning.

### Code walkthrough

- `ShadowStitch.cs` checks the parry window before `PlayerHealth.cs` spends a shield or health. The cooldown follows game time and stops when paused.
- `RouteEncounters.cs` places each Bookmite and Storm Ray at fixed coordinates. `Bookmite.cs` checks for a downward stamp before landing. `StormRay.cs` locks its aim, checks the star's path across each frame and reverses the shot only on a successful parry.
- `StarLoom.cs` places a camera-sized plane behind the city. `StarLoom.shader` draws the aurora, eclipse and ripples using the camera aspect ratio, time and the position of the Hollow Sun.

- `Campaign.cs` tracks the highest consecutive completion in Unity's `PlayerPrefs`. `GameManager.cs` records it when a beacon is reached and controls selection, replay, and continue. `UIManager.cs` reads the same save to mark each route locked, unlocked, or complete.
- `PlayerLightningBolt.cs` detects a relay using the existing swept projectile collision. `StormRelay.cs` opens its linked gate once and can turn on a wind corridor. `PlayerController.cs` reads `GlideCurrent.cs` volumes and applies their horizontal drift and slower descent while gliding.
- `CampaignBuilder.cs` shares scene setup with `DistrictBuilder.cs`, `CrownBuilder.cs` and `SunArenaBuilder.cs`. These place each platform, checkpoint, enemy and wind volume. **Vesper → Build Campaign Scenes** rebuilds those routes and updates the campaign menus. Codex assisted with the Project 3 route design, implementation, and verification.
- `SealKeeper.cs` alternates between firing and opening its guard. `EclipseTarget.cs` connects the existing bolt sweep to these enemies and the Hollow Sun. Its SunRay uses one rectangle for warning and damage.
- `PrismLock.cs` checks dash position against the moving aperture. `Undertow.cs` drives the flood and chase fronts. `Cantor.cs` draws and tests a circular sound wave. `Archivist.cs` runs the vault encounter.
- `HollowSun.cs` counts six hits per phase. `SolarVolley.cs` choreographs ten patterns. It resets the seals, clears pending attacks, and changes the music between phases. The final dash releases the first courier and unlocks the beacon. `SunArenaBuilder.cs` places the vent, chains and ammunition sources. Codex assisted with these encounters, the new story, and scripted testing.
- `LevelGoal.cs` accepts the player's arrival at a beacon once. In Eclipse Crown it also calls `DawnEnding.cs`, which fades in a warm horizon and changes the scene lighting as the victory screen appears.

---

## Storyline & Goal

**The Falling Eclipse**: An eternal eclipse locks the rooftop citadel of **Noctis Reach** in frost. As **Vesper**, Shadow-Stitcher Courier, fly across six escalating districts (`x = -2 .. 496`, ~3-minute challenge run), gather crackling **Storm-Lightnings**, break **Malakor, The Eclipse Warden**, and ignite the **Sanctum Beacon** to recover the first flame. The Archive reveals where the other couriers went and why the Crown still shines.

---

## Original Level 1 features in Project 2

- **Sculpted Diegetic Gothic HUD & Serif Typography**:
  - Top-left floating **Vesper portrait medallion**, **5 Life Soul diamonds** (starts with `3`, plus **3 Soul-Life Relics** across Aqueduct, Foundry & Belltower), a **100 HP bar with sculpted sapphire-filigree frame and delayed trail**, Storm-Lightning bolt pill, and shard tracker (`0/45`).
  - Bare floating top-center Zone & Sanctum progress tracker (`I · COURTYARDS` -> `VI · SANCTUM`) and compact top-right Timer, Audio Mute & Pause buttons (volume slider inside `PausePanel`).
  - Bottom-center **Dark Souls / Hollow Knight Boss Health Bar** framed in custom sculpted iron & gold filigree (`UI_BossBar_Frame.png`) with Ward Diamonds (`3 -> 4 -> 5`).
- **Studio Stereo Soundscape (`44100 Hz` 2-Channel Stereo)**:
  - All 17 SFX and BGM tracks synthesized in stereo with FFT cathedral reverb, Karplus-Strong plucked strings, FM crystal chimes, formant-filtered boss roars, 32.0s Gothic rooftop theme, and a driving **158 BPM D Harmonic Minor double-kick orchestral/metal boss track (`36.5s`)**.
- **Meaningful Collectible Storm-Lightnings (`45` + Boss Arena Respawns)**:
  - Each Storm-Lightning shard heals **+10 HP** and grants **+1 Lightning Bolt** (`LMB` / `RMB` / `E` / `F` / Gamepad `X`).
  - Lightning Bolts travel rapidly across the screen (`PlayerLightningBolt.cs`), blasting flying Gargoyles, Plague Casters, Sentinels, projectile orbs, shockwaves, and **shattering Malakor's Eclipse Ward Diamonds** (`[3 -> 4 -> 5]` pips with `0.36s` Ward hit ICD) to force him into a Stunned state.
- **Shadow-Cloak Glide & Thermal Updrafts**:
  - Hold **Shift** (or **Space** after apex) to glide smoothly (`-2.2 u/s`, upgraded via Shards) and catch rising **Thermal Vents** / **Canal Steam Chimneys** cleanly mid-glide.
- **Harder 6-District Gothic Gauntlet (`~3 Minutes`, `45` Shards, `5` Checkpoints)**:
  - Progress through **I · Courtyards**, **II · Aqueduct**, **III · Foundry**, **IV · Belltower Spires** (twin chimneys, crumbling spires & 3rd Soul Relic), **V · Obsidian Viaduct** (dual pendulums, timed killbox traps, & high-speed shuttles), and **VI · Twilight Sanctum**.

---

## Level 1 Boss: Malakor, The Eclipse Warden

At the summit of District VI, past a **safe Vestibule Checkpoint (`Arch_6_SanctumApproach` & `Checkpoint 5`)**, **Malakor, The Eclipse Warden** (`FinalBossAI.cs` — **220 HP**, 6 states including aerial **Meteor Leap Slam**, dynamically escalating **158 BPM boss theme** `bgm_boss_warden.wav`, closing `BossArenaGate`, crimson Phase III flashes, and wide-framing arena camera) guards the Sanctum Beacon:

1. **Fair Arena Entry**: Malakor stands stationary across the arena until Vesper crosses `x >= 456.0`, then seals the Crimson Eclipse Gate behind her, launches Boss Battle Music, and roars (`Intro`) before attacking.
2. **Break the Escalating Eclipse Ward (`3 -> 4 -> 5` Pips, `0.36s` ICD)**: Shoot **Storm-Lightnings** (`LMB` / `E` — click-spam prevented by ICD + `0.30s` stun bolt cap), land **Armored Helm Bounces** (`6` dmg + `-1` pip safely), or outlast attacks until all Ward pips shatter (`sfx_ward_shatter.wav`), stunning him and exposing his crown.
3. **5-Attack Escalation Across Three Phases (`220 -> 149 -> 74 -> 0 HP`)**:
   - **Phase I (`220 -> 150 HP`, 3 Ward Pips)**: **Halberd Slam + Shockwave**, **Phantom Dash**, and **Sky Spear Barrage**.
   - **Phase II — Enraged (`149 -> 75 HP`, 4 Ward Pips, `1.06x` music pitch)**: Unlocks **Meteor Leap Slam** (high parabolic dive with shockwaves both ways), **Rolling Sky-Spear Storm**, and **4-way Eclipse Orb Fans**.
   - **Phase III — Nightmare (`74 -> 0 HP`, 5 Ward Pips, `1.12x` music pitch)**: Unleashes **2-attack Chains**, **Phase III Double Cross-Dash** with crimson afterimages, **5-way Eclipse Orb Fans**, and periodic crimson flash pulses. Backed by `4.2s`-respawning arena Lightning wisps (`ArenaAmmoSpawner.cs`); **Crown CRIT Stomps (`38–46 dmg`)** and **Lightning Bolts (`8–12 dmg` shielded, `10 dmg` stunned)** kill him and unseal the Sanctum Beacon.

---

## Controls

| Action | Keyboard / Mouse | Gamepad |
| :--- | :--- | :--- |
| **Move Left / Right** | `A` / `D` or `Left` / `Right` Arrow | Left Stick |
| **Jump** | `Space`, `W`, or `Up` Arrow (hold for higher jump) | South Button (`A` / Cross) |
| **Shadow-Cloak Glide** | Hold `Shift` (or `Space` after apex) | Right bumper or right trigger |
| **Air dash in Levels 2 and 3** | `X` or `Left Ctrl` in the air | East Button (`B` / Circle) |
| **Stamp dive in Levels 2 and 3** | Tap `S` or Down Arrow in the air | D-pad Down or flick the left stick down |
| **Return a star in Level 3** | Tap `Q` just before impact | North button (`Y` / Triangle) |
| **Swing** | Hold C | Hold LB |
| **Shadow Stitch** | `Q` | North Button (`Y` / Triangle) |
| **Shoot Storm-Lightning** | `Left-Click` (on playfield), `Right-Click`, `E`, or `F` | West Button (`X` / Square) |
| **Stomp Enemy / Boss Crown** | Land cleanly on top of enemies or Stunned Malakor | Land cleanly on top |
| **Pause / Retry / Confirm** | `Esc` / `P`, `R`, `Enter` | Start to pause, A to confirm, B to go back |

---

## Settings and guide

Separate music and effects sliders, mute, reduced motion and flashes, hold to fire and race echo are available from the title or pause menu. Choose **How to play** for Movement, Combat, New enemies and Mastery. Use the arrows or stick to change focus and Enter or A to select.

## Original Project 2 video and screenshots

- **Gameplay Demo Video (1:24, 1280×720 30 FPS Stereo Audio)**: [`DemoVideo/VesperTwilightCourier_Demo.mp4`](DemoVideo/VesperTwilightCourier_Demo.mp4) — showcases the **Title Screen**, District I Shadow-Cloak Glide, **Aqueduct Death & Checkpoint Respawn**, Districts II–V hazard gauntlets, the **5-Attack Malakor Boss Fight**, and the **DAWN RESTORED Win Screen**.

| Main Menu | Portrait, HP, Lives & Diegetic HUD |
| :---: | :---: |
| ![Title Screen](Screenshots/title_screen.png) | ![Gameplay Preview](Screenshots/gameplay_preview.png) |

| Zone IV: Belltower Spires & Soul Relic | Zone V: Obsidian Viaduct Gauntlet |
| :---: | :---: |
| ![Zone 4 Belltower](Screenshots/zone4_belltower_preview.png) | ![Zone 5 Viaduct](Screenshots/zone5_viaduct_preview.png) |

| District VI Boss Arena: Bottom-Center Boss Bar | Malakor Phase II Enraged: Sky Spears & Storm Bolt |
| :---: | :---: |
| ![Level Goal](Screenshots/level_goal_preview.png) | ![Boss Attack Preview](Screenshots/boss_attack_preview.png) |

| Malakor Phase III Nightmare: Stunned Crown Stomp | Dawn Restored Epilogue |
| :---: | :---: |
| ![Boss Stunned Preview](Screenshots/boss_stunned_preview.png) | ![Win Screen](Screenshots/win_screen_preview.png) |

---

## Research-Backed Game Design & Feel (`GAME_DESIGN_RULES.md`)

A deep design synthesis in [`GAME_DESIGN_RULES.md`](GAME_DESIGN_RULES.md) documents the core rules applied throughout the game:
- **Steve Swink *Game Feel* & Juice (`GameFeelManager.cs`)**: Hit-stop freeze frames (`0.032s..0.22s`), floating damage/heal popups (`-9`, `-26 CRIT!`, `WARD SHATTER!`, `+10 HP`), velocity-scaled hard landings (`sfx_hard_land.wav`), and skid turn dust.
- ***Celeste* Forgiveness (`PlayerController.cs`)**: `0.12s` coyote time & jump buffer, `0.10s` lightning fire buffer, `0.52x` halved-gravity jump apex hangtime, ceiling corner correction (`0.28u` slide), and moving-platform lift momentum storage (`0.14s`).
- **Itay Keren *Scroll Back* Camera (`CameraController.cs`)**: Horizontal dead-zone (`±0.75u`), look-ahead hysteresis (`0.16s`), vertical platform snapping, boss arena framing (`ortho = 7.7f`), and zoom punches.
- **Boss Readability & *Kishōtenketsu* Pacing (`FinalBossAI.cs`, `LevelBuilder.cs`)**: Zone 1's glide chasm is a threat-free onboarding space (*Ki*), and Malakor's attacks feature pulsing crimson floor telegraphs + audio cues (`sfx_boss_telegraph.wav`).
- **Pooled Adaptive Audio & UI Polish (`AudioManager.cs`, `UiButtonJuice.cs`, `UIManager.cs`)**: 6-voice pitched SFX pool (`sfx_footstep.wav`, `sfx_ui_hover.wav`, `sfx_ui_click.wav`), pentatonic collectible pitch ladder, BGM ducking, `CanvasGroup` panel fades, crimson hit vignette, and low-HP pulse.

---

## Builds and itch.io release

- **Windows**. Choose **Vesper → Build Windows Standalone Player**. The executable and its support files go in `Builds/Project3Windows`.
- To build locally, install **Web Build Support** for Unity 6000.5.1f1. Choose **Vesper → Build itch.io Web ZIP** for the standard Unity player.
- For the cloud build, copy the current `Assets`, `Packages` and `ProjectSettings` with Git LFS files fetched into the linked Unity Version Control workspace. Check in the snapshot, then run **Vesper WebGL** manually. GitHub pushes do not update this snapshot. All three scenes are enabled in campaign order. The project uses Unity's decompression fallback.
- To apply the [responsive launcher](Tools/web/index.html) to the downloaded WebGL ZIP, run `python Tools/web/package.py "path/to/downloaded-build.zip" Builds/VesperTwilightCourier-WebGL-Resume.zip` with Python 3.9 or later. The [packager](Tools/web/package.py) checks the Unity files and font license, then splits the large data and WebAssembly downloads into 1 MiB pieces. The browser checks each piece against its SHA-256 hash and retries missing pieces before starting Unity. Serve the ZIP contents over HTTPS or localhost so the browser can verify the hashes.
- On itch.io, select **HTML**, upload the resulting ZIP, mark it for browser play and choose **Click to launch in fullscreen**. Verify access in a signed-out browser. [HTML5 upload guide](https://itch.io/docs/creators/html5) · [Project access controls](https://itch.io/docs/creators/access-control)

---

## Tools & Credits

- **Project 3**. OpenAI Codex assisted with level design, story, scripting, artwork direction, sound design and scripted testing. The built-in OpenAI image generator created [campaign paintings and sprites](Assets/Resources/Visions). [Art prompts](Tools/ART_PROMPTS.md) record the prompts used.
- **New score**. [The synthesis script](Tools/audio/score.py) creates four original tracks, two ambience loops and ten effects. The Archive moves from *Tideglass* to *Escapement*. The Crown moves from *Above the Bells* to *Black Meridian*. Music and effects have independent volume controls.
- [Night Post music and effects](Tools/audio/night_post.py) adds the title music, Homeward, a two-knock motif and the sounds of the silk and postmark.
- [Playtest notes](PLAYTEST_NOTES.md) distinguish scripted checks from human playtesting.

- **Game Engine**: Unity `6000.5.1f1` (Universal Render Pipeline 2D `17.5.0`, Input System `1.19.0`, uGUI `2.5.0`, C#).
- **AI Tools Used (Full Disclosure)**:
  - **Google Antigravity / Gemini**: Assisted with C# gameplay/editor scripting, level architecture iteration, and PlayMode test/video automation harnesses; the original project introduced Vesper, Malakor and the rooftop districts.
  - **AI Image Generation (`image-generator`) + Python (`Pillow` / `NumPy`)**: Used to generate base illustrations for *Vesper*, enemies, tiles, Malakor keyframes, and sculpted Gothic UI frames (`Assets/Art/`), followed by Python chroma-keying, rim cleanup, and 9-slice framing.
  - **Custom Python DSP Audio Synthesis (`NumPy` / `wave`)**: All 17 stereo `44100 Hz` `.wav` sound effects and music tracks (`Assets/Audio/`) were procedurally synthesized cleanly in Python (zero copyrighted audio).
- **Font**: Crimson Text by the Crimson Text Project Authors. The regular and bold fonts ship with the game under the SIL Open Font License. [Font license](Assets/StreamingAssets/Licenses/CrimsonText-OFL.txt)
- **Artwork and audio**: Created specifically for this project.
