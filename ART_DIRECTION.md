# Elf Workshop: Art Direction v2

> **A handmade felt-and-gingerbread toy box at night: chunky bevelled shapes, warm lamplight pools against cool blue shadow, and only the things you can grab, fix or ship are allowed to be loud.**

v2 (2026-11-30) replaces the jam guide. It comes from the honest audit (`vault/Design/Art-Audit.md`) and the reference study (`vault/Design/Art-Study.md`). The style was right; the execution wasn't. v2 is a **rulebook**: every asset, light and screen follows the same rules, and the art lead rejects anything that doesn't. Where v1 and v2 conflict, v2 wins. Conflict decisions are logged in `vault/Process/Decisions.md`.

All colours come from `Assets/Scripts/Palette.cs`. We learn principles from PEAK, Lethal Company, Overcooked, A Short Hike and the like. We never copy their characters, assets, fonts or signature looks.

---

## 1. The five rules
1. **One hand.** Every asset obeys §3-§5 (bevel, poly, roughness, saturation), whoever made it: Blender kit, Modeler, Level design or a script. Raw primitives never ship.
2. **Light makes the mood, not post.** Warmth comes from lamps, fire, the tree and the star making **pools of light**. Cool moonlight fills the shadows. Post only finishes the image.
3. **Saturation budget.** Parts, toys, paper, tape, belts, emergencies and hat bands are loud (chroma > 60%). Architecture and furniture are calm (< 40%). Decor louder than a toy part is a bug.
4. **Fewer, better, clustered.** Decor lives in 3-5 **vignettes** per room around stations, with negative space between them. Odd numbers, variants and jitter. Every prop has a gameplay or story reason, or it's cut.
5. **Read it in half a second.** In first person you must find the toy, the part, the tape and the next step instantly. Silhouette and value come first, detail last.

## 2. Characters (elves)
- **Reference sheet is canon:** a chibi bean body, a head 40-45% of total height, no neck, pointy ears, green felt tunic with a jagged hem, cream scalloped collar and cuffs, brown belt with a gold buckle, mittens, chunky boots. Identity = **hat silhouette + band colour** (P1 gold/bell, P2 red/bell, P3 cream/pom, P4 blue jester).
- **Material: felt, not plastic.** Smoothness 0.05, plus a fresnel rim (cream, ~15%) for fuzz. No glossy elves.
- **Faces are decals, not geometry:** an atlas of states for idle, blink (every 3-6 s), happy, oops `> <`, focused, and a 2-frame talk flap tied to voice. Pupils track the nearest elf within 3 m.
- **Life:** the hat tip and bell on a spring, a mitten squash on grab, and a ragdoll flop on big fails.
- **Budget:** 8-12k tris per elf. Cosmetics change the hat only.
- **First-person hands:** oversized felt mittens with a fur cuff, kept to the lower corners and never covering the toy.

## 3. Modelling rules (Blender, every asset)
- **Bevel = 8-12% of the object's smallest dimension**, 2 segments (3 on hero props), plus the **Weighted Normals** modifier so faces stay flat. A 60 cm bench top gets a ~2 cm bevel; a 6 cm toy part gets ~6 mm. No mushy auto-smooth blobs, and no sharp boxes.
- **One "toy feature" per box:** a knob, a lip, feet, a rounded top or a toe-kick. Tall things get a 2-5° taper or lean.
- **Detail goes on interactables and silhouettes;** big surfaces stay calm. At 2 m, at most one secondary feature per 30 cm. Background props get half the detail of station props.
- **Triangle budgets:**

| Asset | Tris |
|---|---|
| Held parts, toys | 300-1.5k |
| Small decor | 200-800 |
| Furniture, stations | 1.5-5k |
| Landmarks (giant tree, shop, belt machine) | 6-35k |
| Elves | 8-12k |

  10× over budget is a red flag.
- **Scale is built around the 1.3 m elf** (eye height 1.0 m):

| Thing | Size |
|---|---|
| Elf-sized rooms: bench top, handle | 0.6 m |
| Elf-sized rooms: seat | 0.35 m |
| Elf-sized rooms: door | 2.2 m wide |
| Santa-sized rooms (living room, kitchen, bedroom) | ×1.6 |
| Planks | 15-20 cm wide |
| Floor tiles | 30 cm, laid square, thin light grout |

- **Variants:** repeated props get 2-3 variants, plus ±15° rotation and ±10% scale.
- **Export (unchanged):** FBX with "FBX All" scale, -Z forward, Y up, bake_space_transform off (Unity bakes the axis conversion). Pivot bottom-centre. Placement code must multiply onto the FBX root's import rotation, never replace it.

## 4. Materials (two families only)
| Family | Use | Smoothness | Metallic |
|---|---|---|---|
| **Felt** | elves, hats, cushions, rugs, stockings, curtains | 0.05 + rim | 0 |
| **Painted** wood / tin / paper / gingerbread | furniture, walls, toys, props | wood 0.30 · toy lacquer 0.55 · tin 0.6 · paper 0.15 | tin 0.6, gold 1.0 (smoothness 0.7), else 0 |
- **Palette atlas:** one 256² texture of `Palette.cs` swatches, each a soft vertical gradient, so the paint gets free shading. Most props use one material with UVs on their swatch.
- **One subtle detail overlay per family** (felt weave, wood grain, paper fibre): a 512 px tiling map at about 256 px/m, strength ≤ 15%. This **replaces v1's "no textures" rule**.
- **Walls are clean:** cream with a gentle top-light gradient. Interest comes from geometry (wainscot, rails, beams). **The cloud-noise plaster is deleted.**
- No baked lighting in textures, no photo textures, no grime.

## 5. Colour and palette zones
- **Value plan:** walls light, floor mid-dark, and the bench top is the lightest mid-tone, so the toy always has a clean stage.
- **At most 3 decor hues per room:** that room's **accent**, as one big shape, plus green and cream.

| Room | Accent |
|---|---|
| Hub | warm gold |
| Kitchen | copper |
| Postal | red / cream |
| Repair | tin / teal |
| Belt room | yellow / slate |
| Living room | deep red |
| Lounge | green / gold |

- Gold means "good" (score, stars, coins). Red with the siren icon means alert. The part beacon stays icy cyan (no part uses it).

## 6. Lighting and post recipe (URP)
**Lights**
- **Key:** moonlight lavender-blue `#8FA0D0` at intensity ~0.4, through the windows, with soft shadows.
- **Practicals carry the warmth:**
  - The lanterns, fireplaces, tree star, counter lamp and oven are **real point lights** in `#FFC27A`, and they make pools on the benches and floor.
  - Shadowed practicals: ≤ 4 in view, the fireplaces first. The rest stay unshadowed with tight ranges.
  - Emissive-only sources: bulbs, string lights, garlands and candles.
- **Ambient:** Gradient. Cool sky `#4A5A7A`, mid `#7A6A6A`, warm ground `#5A3E2E`. **Shadows read blue, light reads gold.**
- **Probes:** Adaptive Probe Volumes (or light probes), plus one reflection probe per room. Bake the static rooms; dynamic lights stay realtime (tree bands, emergency lights).
- **No black voids overhead:** uplight the trusses and ceilings with a soft warm wash.
- **SSAO:** radius ~0.3, intensity ~0.8, direct-lighting strength 0.25 (High preset).

**Post** (a global Volume, plus a per-room accent override if needed)
- Tonemapping Neutral.
- Shadows/Midtones/Highlights: shadows toward blue, highlights slightly warm.
- Bloom: threshold 0.9, intensity 0.4, scatter 0.6, half-res HQ.
- **Fog: Linear, start 10 m, end 60 m, warm lilac `#6E5A7A`.** It starts beyond the work zone, so play stays crisp, but the far hall and the atrium recede.
- Vignette 0.2. **Film grain: Thin, 0.12** (the unifying grain).
- No colour-grading tricks to fake warmth. Depth of field stays **off** in play (finale and photo spots only).
- **Outlines:** still **none**. The exception, an *experiment*: a full-screen pass that darkens depth/normal edges by 20-30% **in shadow tint, never black**. It ships only if the High/Low review passes.

**Quality presets**
- **High:** as above.
- **Low:** 1 shadowed light, no SSAO, quarter-res bloom without HQ, fog kept, grain off.
- It must look like the same game on both.

## 7. Set dressing
- **Vignettes:**
  - a tool wall by the repair panels
  - a cookie-cooling corner by the ovens
  - a letter-sorting island
  - the lounge ring
  - the hub counter
- **Negative space between vignettes is deliberate.**
- **Ceilings:** one strong motif per room, clustered on the main axis, with warm-white lights. No more "everything everywhere".
- **Gift piles:** odd counts, varied sizes, some tipped. Never a row at even spacing.
- **Pictures and signs:** fewer and bigger, with real illustrated content (the UI icon set or painted textures), not primitive icons.
- **Text in the world** uses the UI fonts (Fredoka/Nunito). **No LiberationSans anywhere.**

## 8. UI system
The spec is `vault/Design/UI.md` (approved), and these rules are binding:
- **Type:** Fredoka (display, buttons) and Nunito ExtraBold with tabular figures (body, numbers). Sizes per UI.md §2. **LiberationSans is removed from the build.**
- **Shape:** an 8 px grid, cream gift-tag panels with a 6 px chocolate outline, a 3 px stitch on modal panels only, and a hard 8 px twilight shadow. Tilts:

| Element | Tilt |
|---|---|
| Panels | ±0.75° |
| Buttons | ±1.5° |
| Titles | ±2° |
| Stickers | ±4° |
| Numbers, prompts, inputs | never |

- **A scrim behind every menu:** blur and dim the scene to 40%.
- **One icon set:** a 128 px grid, 6 px chocolate stroke, palette fills. **Placeholder art fails review.** Labels never overlap fills.
- **Logo:** a shared baseline with deliberate alternating ±3° letter tilts and a paper-cut shadow.
- **Store art** is rendered from the real game (`AgentScripts/Icon.cs` + `Tools/make_icon.py`) and re-rendered after the redo. AI assistance is declared in Steam's AI disclosure.

## 9. Camera and motion
- First person: eye height 1.0 m, FOV ~70°, near clip 0.05.
- View-model bob is small, and a short kick plays on tool use. No big head bob.
- **Motion sells simple shapes:**
  - squash on every placement
  - wobble on hanging decor when an elf bumps it
  - the hat-tip spring
  - a lantern flicker when an emergency fires
  - back-out easing on pop-ins; nothing moves linearly
- Screen shake is small and only for big moments.
- **Reduce motion** stops wobble, bounce, flashing, chase lights and shake.

## 10. The top 10 to redo (owner in brackets)
1. **Lighting recipe (§6):**
   - key, practicals, ambient, probes and post
   - fewer lights, all motivated
   - the ceiling uplight
   - [Game art]
2. **Walls and floors:**
   - clean gradient plaster with wainscot
   - 15-20 cm planks
   - 30 cm square tiles
   - re-export the map
   - [Game art, `workshop.py`]
3. **Material families (§4):**
   - the palette atlas and detail overlays
   - the felt shader plus rim
   - the roughness pass on every material
   - [Game art]
4. **Declutter and cluster (§5, §7):**
   - halve the hall-ceiling decor
   - gift rows become odd piles
   - fewer, bigger pictures
   - 3 hues per room
   - [Game art + Level design for LVL_Grand]
5. **Elves:**
   - the felt material
   - decal face states, blink and talk flap
   - the hat spring
   - bigger soot
   - [Modeler + VFX]
6. **Hero stations:**
   - a bevel pass on the workbench, belt frames and hatches
   - a calm, light bench-top stage
   - animated belt chevrons
   - gold only on the output hatch
   - [Modeler]
7. **Kitchen island and stoves:**
   - bevels, toe-kick, overhang and knobs
   - a copper hood
   - fire glow that lights the floor
   - [Modeler]
8. **Lanterns:**
   - 2 variants (hanging, wall)
   - a real light, chain-length and rotation jitter
   - [Modeler + Game art]
9. **HUD, shop UI and logo (§8):**
   - fonts and the scrim
   - the icon set, with no placeholders
   - the fixed bar label
   - the logo baseline
   - [Particle & UI]
10. **The hub (per `vault/Design/Art-Hub.md`):**
    - the giant tree (builder done)
    - counter, lounge ring, fireplace light
    - the layout readability pass
    - LVL_Grand pieces rebuilt to §3 (bevelled, palette materials, UI fonts)
    - [Level design + Game art + Modeler]

## 11. Review gate (every visual PR)
- Before/after screenshots at **High and Low**, from fixed camera spots (`ArtReview.*`, `Festive.Shot*`, the room shots).
- New assets are **screenshotted beside the elf lineup** before import.
- A PR is rejected if it breaks the bevel, roughness, saturation or poly rules, adds raw primitives or placeholders, or adds decor louder than a toy.
- The art lead approves; the Manager merges.

## 12. Don't
- Raw Unity primitives, unbevelled boxes or mushy blobs in the shipped game.
- Noise textures, photo textures, baked lighting, grime.
- Evenly spaced repeats, rainbow-everything decor, or decor louder than a toy.
- Lights that light nothing, black ceilings, or warmth faked with a colour grade.
- LiberationSans, placeholder squares, overlapping labels.
- Thin props (needles, string) that can't be read in first person.
- Copying another game's characters, assets, fonts or signature filter.
