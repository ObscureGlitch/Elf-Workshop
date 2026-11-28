# Elf Workshop: Art Direction

**One line:** a chunky toy diorama of Santa's workshop on Christmas Eve, where clumsy bean-shaped elves wrap gifts badly, and the physics is the joke.

References: **Overcooked** (readable couch-co-op camera, saturated toy kitchen, chaos you can read at a glance) and **PEAK** (dead-simple characters with dot faces, floppy physics that makes failure funny).

All colors come from `Assets/Scripts/Palette.cs`. If a color isn't in there, add it there first.

---

## 1. The three rules

1. **Read it from the couch.** At the game camera, on a TV, every player should spot their elf, the gift and the tape within half a second. Shape and color come first, detail never.
2. **Simple shapes, big motion.** Models stay simple enough to build from Unity primitives. The fun comes from how things move: wobble, squash, tumble, flop.
3. **Failure looks funny, not punishing.** A gift falling apart should look like a cartoon, with paper flying and the elf flopping over, never like an error state.

## 2. Shape language

| Thing | Shape | Notes |
|---|---|---|
| Elves | Capsule body (the head is the top of the bean), cone hat with a pom-pom, two black dot eyes. Stubby mitten hands, no fingers, no legs, or tiny stub feet. | PEAK-style faces: eyes plus an optional small mouth. Eyes blink and go `> <` on a hit. |
| Toys to wrap | Awkward silhouettes: rocking horse, rubber duck, teddy, robot, trumpet. Every toy is made of 2 to 5 primitives. | Awkward shapes are the challenge. A plain box is too easy. |
| Wrapping paper | Flat sheets that bend in only 2 or 3 places, so they look crumpled without cloth simulation. | Use a Props color plus a stripe or dot. A small tiling texture is OK for this, the only texture in the game. |
| Tape and ribbon | Oversized. A tape roll is as big as an elf's head. | Oversized props are funnier and easier to read. |
| Workshop | Rounded blocks: benches, conveyor belts, chimney, tree. Bevel or round every edge. | No sharp corners anywhere. |

**Scale:** props are about 1.5× real-world size compared to the elves. Elves are about 1 m tall in Unity units.

## 3. Color

Base palette (already in `Palette.cs`):

| Role | Color | Hex |
|---|---|---|
| Floor | walnut planks | `#7A4E32` |
| Walls | gingerbread cream | `#F1E3C8` |
| Elf body | pine green | `#2F8F5B` |
| Elf trim / face | felt cream | `#EBCB9F` |
| Props, gift paper | candy red | `#D2393D` |
| Shadow tint | twilight blue | `#4A5A7A` |
| Accent (stars, score, UI highlights) | gold | `#F5C542` |
| Backdrop (windows, outside) | night navy | `#232B42` |
| Toys | block yellow / teddy caramel / tin metal (plus candy red) | `#FFE15A` `#D08F4E` `#9FB4C2` |

**Player colors** (`Palette.Players[0..3]`) go on the **hat** and on a **ground ring** under each elf, the way Overcooked marks its chefs:

| P1 | P2 | P3 | P4 |
|---|---|---|---|
| Blue `#3A86FF` | Orange `#FF9F1C` | Pink `#FF5DA2` | Snow white `#F7F7F2` |

Don't rely on color alone: each player's hat also gets a different tip (pom-pom, bell, star, curl), so players can be told apart without seeing color.

**Rules:**
- Only the toys, paper and player hats are saturated. The room stays warm and mid-toned, so the playable things stand out.
- Gold is only for good things: score, a perfect wrap, Santa's approval. Don't use it as decoration.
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

## 5. Camera

- Overcooked framing: a fixed camera tilted 50 to 60° down that looks at the whole workbench area.
- A **narrow FOV (30 to 35°)**, pulled back far. It flattens the scene into a toy diorama.
- Use a Cinemachine Group Framing camera on all elves, with slow, damped zoom. Never cut away mid-round.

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

## 8. Tools for the game dev

**Blender for all models.** The primitives in the scene are only placeholders.
- Keep models low-poly and chunky, with every edge beveled. If a shape can't be described as "a bean with a hat", it's too detailed.
- Don't texture or paint in Blender. Assign the matching `Assets/Art/Materials/M_<hex>.mat` material in Unity, and give each color part its own material slot.
- Export as FBX with Apply Scale set to "FBX All", Forward set to -Z and Up set to Y, and apply all transforms before exporting. An elf should come in about 1 unit tall.
- Model the pivot at the bottom center, so objects sit on the floor at y = 0.

**ChatGPT / Codex for art and everything else.** Use them for:
- Concept sketches and variations (toys, hat tips, workshop props) before you model anything. Paste sections 2 and 3 of this guide into the prompt so the results stay on style.
- The gift-paper pattern textures (stripes, dots, stars) in the palette colors.
- Scripts for the juice in section 6 (spring wobble, squash and stretch, particles), Blender helper scripts, and general code help.
- Check every result against this guide. If it adds detail, outlines or off-palette colors, tone it down.

## 9. Don't

- Realistic textures, normal maps or PBR detail.
- Thin props such as needles or string. Everything must be readable at the game camera's distance.
- Sharp corners on anything.
- Dark, desaturated or "gritty" scenes. It's Christmas Eve and it's cozy.
- Hand-animating anything a spring could do.
