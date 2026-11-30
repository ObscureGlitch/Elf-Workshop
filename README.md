# Elf Workshop

**Scavenge the parts, build Santa's toys, wrap them in paper and tape, and hit the quota before Christmas is cancelled.**

A first-person Christmas co-op workshop game, made in one day for a game jam. Play solo, online with 2-4 friends (each on their own device), or hot-seat on one computer.

▶ **Play in your browser:** https://obscureglitch.itch.io/elf-workshop

![Title screen](Screenshots/ui_title.png)

## How a night works

1. **Scavenge.** The TV shows the toy Santa wants. Its parts are scattered across the workshop, kitchen, postal office and living room. Follow the glowing beams and the arrow, and grab the parts.
2. **Build.** Snap the parts together on your bench, following the glowing ghost of the finished toy.
3. **Wrap.** Fold the paper flaps around the toy, then roll out a strip of tape and cut it. Taped flaps hold better.
4. **Send it.** Carry the gift to your conveyor and through the "To Santa" hatch, and watch the coins pop. If the round timer runs out before you hand it in, the gift fails.
5. **Five rounds a night.** The last round is worth double. Hit the team **coin quota** to earn up to three stars, or Christmas is cancelled.

**Emergencies:** from round 2, the conveyor jams (fix it with a quick rewire or gears mini-game at the fix panel) or gift boxes pile up. Each emergency has a 30-second countdown, and if nobody fixes it, the round fails.

**Shop:** spend the coins above the quota between nights on Big Roll, Tape Gun, Hot Glue and Stress Scanner. The quota rises every night.

**Awards:** the Golden Hat for the best elf, the Coal Elf for the worst, plus funny award cards.

![Wrapping hall](Screenshots/deco2_hall.png)

## Controls (keyboard and mouse)

| Action | Key |
|---|---|
| Move, run, jump | WASD, Shift, Space |
| Look | Mouse (click to capture, Esc to release); arrow keys or middle mouse also work |
| Pick up a part, place it on the ghost, carry the gift | E |
| Quick hand-in | Enter |
| Fold a paper flap | Left click |
| Tape roller (hold, drag, release to cut) | T or right click |
| Fix a belt jam / clear a pile-up / Hot Glue | E at the panel / hold E on boxes / G |
| Gestures (online) | 1-4 during a round |
| Host / join an online night | H / J |

## Open the project

1. Install **Unity 6000.6.3f1** with **WebGL Build Support** (via Unity Hub).
2. Clone the repo: `git clone https://github.com/ObscureGlitch/Elf-Workshop.git`
3. In Unity Hub, choose **Add project from disk** and pick the folder. The first import takes a few minutes.
4. Open `Assets/Scenes/Workshop.unity` and press **Play**.
5. To build for the web: **File > Build Profiles > Web > Build**. The project already uses Gzip with decompression fallback, which itch.io needs.
   - When uploading to itch.io, zip the build folder so the zip has `index.html` at its root **and** contains folder entries (e.g. `Build/`). Some zip tools omit those, and itch then only extracts `index.html`, giving a blank screen.

Online play uses Unity Gaming Services (Multiplayer Services sessions for the lobby, and Relay + Netcode for GameObjects to show other players' elves). To run online in your own copy, link the project to your own Unity Cloud project (**Edit > Project Settings > Services**).

## Project layout

| Path | What's there |
|---|---|
| `Assets/Scripts/Flow` | The night and round flow (`NightFlow`), the HUD and the TV |
| `Assets/Scripts/Wrapping` | Paper flaps, tape strips, building and scoring the gift |
| `Assets/Scripts/Workshop` | Emergencies (`EventDirector`), belts, fix panels |
| `Assets/Scripts/Player` | The first-person elf controller |
| `Assets/Scripts/Net` | Online lobby, avatar sync, shared emergencies, gestures |
| `Assets/Scripts/Shared` | Plain C# rules: `ScoreCalculator`, `RoundManager`, `Economy`, `Shop`, `Progression` |
| `Assets/Art` | Models, materials, UI, FX, audio and art scripts |
| `AgentScripts`, `Tools` | Editor builder scripts and Blender/audio generators used to make the art |
| `Screenshots` | Renders of the game and art passes |

## Known issues

- Seeing other players' elves needs a network that allows Unity Relay; otherwise online falls back to shared scores.
- The online lobby screen is still a plain text card.
- See the post-jam list for planned improvements: a shop you can visit anytime, a giant tree, an upstairs, new elf models and more.

## Credits

- Game by ObscureGlitch, made with Unity and Claude (Anthropic) AI assistants.
- Music: "Hidden Agenda" by Kevin MacLeod (incompetech.com). Licensed under Creative Commons: By Attribution 4.0 License, http://creativecommons.org/licenses/by/4.0/
- Jingle music: a procedurally generated arrangement of "Jingle Bells" (public domain).
- Sound effects: Freesound.org (CC0) by Rob_Marion, VKProduktion, Harrisando, keweldog, AGFX, magnuswaker, Selector, Tairblenn and plasterbrain.

## Developer setup (once per clone)
```
git lfs install
git config merge.unityyamlmerge.name "Unity SmartMerge"
git config merge.unityyamlmerge.driver "'<UnityEditor>/Editor/Data/Tools/UnityYAMLMerge.exe' merge -p %O %B %A %A"
git config merge.unityyamlmerge.recursive binary
```
Binaries (fbx, png, wav, mp3, ...) go through Git LFS; scenes, prefabs and assets merge with UnityYAMLMerge.
