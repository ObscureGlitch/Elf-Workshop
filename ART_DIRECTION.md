# Elf Workshop: Art Direction

**One line:** a cozy toy workshop on Christmas Eve, seen through the eyes of a clumsy little elf who wraps gifts badly, and the physics is the joke.

**View:** first person, single player first, split screen later. You see your own mitten hands and tools, the bench and the toy in front of you, and the other elves around the workshop.

References:
- **PEAK**: the first-person feel, simple characters and floppy physics that makes failure funny.
- **Overcooked**: the saturated toy-kitchen look and chaos you can read at a glance.
- **The user's elf reference sheet** ("Elf Workshop: Player Elf", front, side, back and P1-P4) is the source of truth for the elves; see §2. Keep a copy at `Assets/Art/Reference/elf_reference.png`.

All colors come from `Assets/Scripts/Palette.cs`. If a color isn't in there, add it there first.

---

## 0. Steam desktop update (2026-11-30)

The jam build was made for WebGL. The paid Steam version runs on Windows desktops, so the budget goes up, but the look stays the same: **cozy, saturated, chunky, funny**. More GPU buys depth and warmth, not realism. Where this section conflicts with §1-9 (which were written for the jam), **this section wins**.

**Quality target (High preset, GTX 1060 / RX 580 class at 1080p 60 fps; a quality slider covers lower-end PCs):**
- **Real lighting.** Soft shadows on the key light, plus **shadowed point lights** for the fireplace, the giant tree and the lanterns (at most 4 shadowed lights in view). Baked light probes and reflection probes per room. SSAO on (soft, low radius), so props sit in their corners.
- **Materials get a light texture pass.** We keep the palette materials. Wood, felt, plaster and stone get a subtle detail or normal map (as the jam's MT_* family does). Gift paper gets real patterns. No photoreal PBR, and no grime.
- **Post:** keep Neutral tonemapping. Bloom reaches the string lights and gold (threshold ~0.9). Add a warm colour grade (white balance +5) and a gentle vignette. Depth of field stays **off** in play; use it only in the finale and photo moments.
- **Density:** decorations can double in the hub and rooms, but every gameplay object (parts, belts, panels, stations, MAT spots) must still read at a glance. Run the squint test: if you can't find the part in a screenshot within a second, remove some decor.
- **Low preset (the slider):** the jam settings (one shadowed light, no SSAO, half-res bloom). The game must still look like itself there.

**The hub and the giant tree:**
- The **main hub** is a tall hall (7.2 m or more, with timber trusses) around **one giant tree, about 12 m tall (Spec-Hub; atrium ~15 m)**. It's modelled properly (tiered and chunky, with a short trunk, never a stretched model). It has emissive bulbs that slowly chase, a big gold star with a real light, and presents piled at its base. It is the landmark you can see from every doorway, and every room's "way back" points to it.
- The hub has a **walk-up shop counter** (Santa's Shop: striped awning, price tags as gift tags, coin jar) and the **lounge corner** (fire, sofa, cocoa). The hub stays warm gold; the work rooms keep their own accent (kitchen copper, postal red/cream, repair tin/teal, belt room yellow/slate), so you always know which room you're in.
- Santa is **never** seen. The "To Santa" hatches stay the hint.

**Elves:**
- They stay on model with the reference sheet (green felt tunic, cream collar and cuffs, brown belt, gold buckle; P1-P4 hat bands). The Modeler's new elves (A1) become the in-game elves once scale and axes are fixed. "Arm R"/"Arm L" and Elf_Hat stay, and they are prefab-only swaps.
- Next up (M2, after A1): blink and simple face swaps (happy, oops, focused), hat bells that jiggle, mitten squash on grab, a ragdoll flop on big fails, and cosmetics unlocks that change the hat only, so the silhouette and the player colour stay readable.

**UI:**
- **Fonts:** Fredoka (titles, buttons) and Nunito ExtraBold (body, numbers), both SIL OFL. They replace LiberationSans everywhere.
- The style is still **gift tags and candy cane**. Cream panels, chocolate text, a hard paper-cut shadow (no blur), and small hand-placed tilts are allowed only on titles and buttons, never on numbers or prompts.
- On desktop, design for 16:9 at 1080p and scale up to 4K, with safe areas for ultrawide. Every menu works with mouse, keyboard and controller (focus states are a must). The HUD stays in the corners.
- Icons first, words second, as in the jam pass. Keep text short. Everything is localisable (no text baked into images).
- **Store art** (Steam capsules, header, library hero) is rendered from the real game with `AgentScripts/Icon.cs` + `Tools/make_icon.py`. It's the same hero elf and gift, the candy-cane logo, and the hub tree as bokeh. Store images must show the real game. The game's art was made with AI assistants, so this goes in Steam's AI-content disclosure (see [[Roadmap]]).

**Review rule:** every visual PR includes before/after screenshots at High and Low, taken from the same camera spots.

## 1. The three rules

1. **Read it at a glance, up close.** In first person, the player should tell the toy, the paper, the tape and what they're holding within half a second, and spot another elf across the room by its hat. Shape and color come first, detail never.
2. **Simple shapes, big motion.** Models stay simple enough to build from Unity primitives. The fun comes from how things move: wobble, squash, tumble, flop.
3. **Failure looks funny, not punishing.** A gift falling apart should look like a cartoon, with paper flying and the elf flopping over, never like an error state.

## 2. Shape language

| Thing | Shape | Notes |
|---|---|---|
| Elves | **Follow the user's reference sheet.** Chibi build: a big round head (about 40% of the height), pointy ears, dot eyes, a rosy nose and a small smile. Green felt tunic with a jagged hem, cream scalloped collar and cuffs, brown belt with a gold buckle, green leggings, brown mittens and chunky brown boots. A green felt hat with a cream brim and a drooping tip with a gold bell. | Soft, felt-toy look. No fingers. Eyes blink and go `> <` on a hit. |
| First-person hands | The same elf arm from the camera: a green sleeve, a cream fur cuff and a chunky brown mitten with a thumb. | Big and close to the camera, kept to the lower corners so they never cover the toy. |
| Held tools | A cream tape roll with a caramel core. A candy-red "paper cannon" with a striped gift-paper roll loaded on top. | Toy-like and chunky, not realistic. Each tool must be recognizable from its silhouette alone. |
| Toys to wrap | Block Tower, Toy Train, Teddy Bear, Rocket, Robot (see the vault's Toy Recipes). Every toy is made of 3 to 5 primitives. | Awkward shapes are the challenge. A plain box is too easy. |
| Wrapping paper | Flat sheets that stick at slightly different angles. | Candy-red with cream stripes, the only texture in the game. |
| Workshop | Rounded blocks: benches, conveyor belts, chimney, tree. Bevel or round every edge. | No sharp corners anywhere. |

**Scale (first person):**
- Elves are about 1.3 m tall with the hat, and the first-person eye height is about 1.0 m.
- Workbenches are about 0.6 m tall: waist height for an elf. The old 0.9 m bench is at eye level and blocks the view.
- Toys should fit on the bench and stay below eye level, so you look down at the gift you're wrapping. Check with `ArtReview.EyeLevel`.

## 3. Color

Base palette (already in `Palette.cs`):

| Role | Color | Hex |
|---|---|---|
| Floor | walnut planks | `#7A4E32` |
| Walls | gingerbread cream | `#F1E3C8` |
| Elf felt (tunic, leggings, hat) | felt green | `#2E7D3E` |
| Elf trim (collar, cuffs, hat brim) | felt cream | `#EBCB9F` |
| Elf leather (mittens, boots, belt) | chocolate | `#6B3E26` |
| Elf nose | rosy | `#E8907A` |
| Props, gift paper | candy red | `#D2393D` |
| Shadow tint | twilight blue | `#4A5A7A` |
| Accent (stars, score, UI highlights) | gold | `#F5C542` |
| Backdrop (windows, outside) | night navy | `#232B42` |
| Toys | block yellow / teddy caramel / tin metal (plus candy red) | `#FFE15A` `#D08F4E` `#9FB4C2` |

**Players**, from the reference sheet. Everyone wears the same green outfit; you tell players apart by the hat band color (`Palette.Players`), the hat shape, and hair and skin (`Palette.Hair`, `Palette.Skin`):

| | P1 | P2 | P3 | P4 |
|---|---|---|---|---|
| Hat band | gold `#E8B23A` | red `#C8423F` | cream `#EBCB9F` | blue `#5868C0` |
| Hat shape | drooping, gold bell | drooping, gold bell | upright, cream pom-pom | two-pointed jester, two bells |
| Hair | ginger curls `#C0562B` | dark brown `#4A2C1E` | very dark curls `#3A2418` | blonde `#E3A845` |
| Skin | light `#F4C8A4` | light | deep `#9C6644` | light |

The hat shape is the cue that doesn't rely on color. P1 and P2 share a shape, so their band colors (gold and red) must stay strongly different.

**Rules:**
- Only the toys, paper and player details are saturated. The room stays warm and mid-toned, so the playable things stand out.
- Gold means good things: score, a perfect wrap, Santa's approval. The one exception is small gold trim on the elves (bells and buckles), as on the reference sheet. Don't add gold anywhere else.
- No pure black except the elves' eyes. Shadows are tinted twilight blue.

## 4. Materials and rendering (URP)

- **One material per palette color.** URP Lit, no textures, Smoothness 0.15 to 0.25, Metallic 0. That gives the soft, plasticky Overcooked look.
- **No outlines and no hard cel-shading.** Simple soft shading looks closer to both reference games and saves jam time.
- Shadows: one directional light with soft shadows on. Shadows matter, because they show where a falling object will land.

**Lighting** (colors already in `Palette.cs`):
- Key light: a warm directional light (`KeyLight`) from the fireplace side, at about 45° elevation.
- Ambient: Gradient mode, set from `AmbientSky`, `AmbientEquator` and `AmbientGround`.
- Optional: a small warm point light in the fireplace that flickers.

**Post-processing** (in the Volume profile):
- Tonemapping: **Neutral**. ACES washes out the saturated colors.
- Bloom: threshold 1.0, intensity about 0.3. Only gold and lights should glow.
- Color Adjustments: Saturation +10, Contrast +5.
- Vignette: 0.2. Depth of field: off, because it hurts readability.

## 5. Camera (first person)

- **Main view:** first person at about 1.0 m eye height, with a vertical FOV of about 70°. Near clip 0.05 m, so the hands don't get cut off.
- **View-models** (`Assets/Art/Prefabs/VM_*`) are parented to the camera, with their local transform reset. Use one at a time: `VM_Hands` when empty-handed, `VM_Tape` and `VM_PaperSpray` for the tools. They have shadows turned off.
- Add a small bob while walking and a short squash or kick when using a tool (§6). Never use a big head bob, because it hurts readability and can cause motion sickness.
- **Split screen later:** each player gets the same view. Their own hat isn't visible in first person, so their name and HUD accents use their `Players` color.
- The top-down camera rig from the first look pass (fixed tilt, narrow FOV) can stay as the end-of-round scoreboard and Golden Hat shot.

## 6. Juice: making physics look fun

This is the part of the art direction that matters most. Spend polish time here before you spend it on models.

| Moment | What we see |
|---|---|
| Elf picks something up | Quick squash and stretch on the elf (0.1 s), and the item wobbles. |
| Something lands or hits | Squash on impact, a small dust puff, and a "bonk" sound. |
| Tape applied | Tape stretches as it's pulled, then a small "thwip" sparkle. |
| Gift falls apart | Paper scraps burst out (particles in Props colors), and the elf does a short ragdoll flop. |
| Elves bump into each other | Both wobble, and the eyes go `> <` for a moment. |
| Gift scored | Confetti, gold stars pop out, and the score number bounces in. |
| Golden Hat / Coal Elf | The winner gets a gold hat that glows a little. The loser gets a lump of coal and a small smoke puff. |

- Animation should be procedural where possible: springs, wobble and squash in code, not hand-keyed clips.
- Easing: overshoot (back-out) on anything that pops in. Nothing moves linearly.
- Screen shake: small and short, only for big moments such as a gift falling apart or the final score.

## 7. UI

- Big, rounded, chunky sans-serif font such as Fredoka or Baloo (both free on Google Fonts).
- Panels are cream (`Walls`) with a thick rounded border, like gift tags.
- Score numbers are gold with a dark outline, and they bounce when they change.
- Keep the in-round HUD to the corners: a timer and the player scores, nothing else.
- **Crosshair** (`UI_Crosshair`): a small cream dot with a chocolate outline. It turns into a ring when you look at something you can use. Never use a gun-style cross.
- **Interact prompt:** a cream gift-tag pill under the crosshair with chocolate text, such as "**[E]** Pick up". Use short verbs: Pick up, Place, Tape, Spray, Judge.

## 8. Tools for the game dev

**Blender for all models.** The primitives in the scene are only placeholders.
- Keep models low-poly and chunky, with every edge beveled. Match the reference sheet's chunky, felt-toy proportions; no fingers or fine detail.
- Don't texture or paint in Blender. Assign the matching `Assets/Art/Materials/M_<hex>.mat` material in Unity, and give each color part its own material slot.
- Export as FBX with Apply Scale set to "FBX All", Forward set to -Z and Up set to Y, and apply all transforms before exporting. An elf should come in about 1.3 units tall, including the hat.
- Model the pivot at the bottom center, so objects sit on the floor at y = 0.

**ChatGPT / Codex for art and everything else.** Use them for:
- Concept sketches and variations (toys, hat tips, workshop props) before you model anything. Paste sections 2 and 3 of this guide into the prompt so the results stay on style.
- The gift-paper pattern textures (stripes, dots, stars) in the palette colors.
- Scripts for the juice in section 6 (spring wobble, squash and stretch, particles), Blender helper scripts, and general code help.
- Check every result against this guide. If it adds detail, outlines or off-palette colors, tone it down.

## 9. Don't

- Realistic textures, normal maps or PBR detail.
- Thin props such as needles or string. Everything must be readable in first person, from across the workshop.
- Sharp corners on anything.
- Dark, desaturated or "gritty" scenes. It's Christmas Eve and it's cozy.
- Hand-animating anything a spring could do.
