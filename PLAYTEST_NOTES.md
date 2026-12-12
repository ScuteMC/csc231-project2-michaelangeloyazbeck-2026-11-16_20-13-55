# Playtest Notes — Vesper: Twilight Courier

## Project 3 — Campaign route checks

An initial scripted input run crossed the early Archive in under a minute and reached its last gate before landing a clean hit on the relay. The revised route adds the Pressure Yard, Turbine Bay, Overflow, and Sluice Vault. The Crown route now climbs through the High Belfry and Glass Canopy before the final relay-powered crossings. Uncharged relays now participate in the player's existing aim assist. Taller checkpoint triggers catch players who glide past the lanterns.

| Route | Scripted completion | Respawns | Game overs |
| :--- | ---: | ---: | ---: |
| Floodgate Archive | 1:32.8 | 0 | 0 |
| Eclipse Crown | 1:23.6 | 0 | 0 |

The script used normal jump, glide, movement, and firing inputs through Unity physics. It used the known route and took every checkpoint. These are reference runs for route geometry and progression. First-time human timing, Level 1's complete run, and the itch.io browser build still need verification.

## Project 3 — Release checks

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
