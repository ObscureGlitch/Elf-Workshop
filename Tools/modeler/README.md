# Modeler style kit (Blender)

Every Modeler asset is built through these scripts, so it matches ART_DIRECTION v2 §3-4 whoever runs it.

| File | What it is |
|---|---|
| `style.py` | The rules as numbers: bevel 8-12% (10% default, 2 segments, 3 on hero props), triangle budgets per class, scale references around the 1.30 m elf, material families, and the palette read from `Assets/Scripts/Palette.cs`. No `bpy`. |
| `mk.py` | Blender helpers. `box`, `cyl`, `lathe` and `ball` come out bevelled by rule, with Weighted Normals and box-projected UVs. `paint` gives the project's material name. `group` makes a named pivot. `export` writes the FBX (-Z forward, Y up, FBX All, origin at the bottom centre) and refuses off-palette materials or 10× over budget. |
| `build_kit.py` | Builds `kit/StyleKit.blend`: an elf base mesh (1.30 m, head 42%), a toy-part kit and a prop kit sized to the elf. Optionally renders a review sheet. |
| `check.py` | Checks FBX files against the rules: budget by name prefix, height, bottom-centre origin, palette materials, raw unbevelled boxes. One PASS/WARN/FAIL line per model. |

## Materials
Use the names Unity already understands (`AgentScripts/Imports.cs`, `MaterialPass.cs`):

| Family | Name | Unity finish |
|---|---|---|
| Felt | `MT_Felt_<hex>` | felt detail texture, smoothness 0.05 |
| Wood | `MT_Wood_<hex>` | wood grain, smoothness 0.30 |
| Paint | `M_<hex>` | smoothness 0.30 (copper, tin and gold get their metal finish by hex) |
| Lacquer | `M_<hex>_Gloss` | toy lacquer, smoothness 0.55 |
| Glow | `M_Glow_<hex>` | emissive |

Colours come from `Palette.cs` by name (`"ElfPrimary"`, `"Players0"`) or as a hex that's already in use. Don't add new colours.

## Commands
```
D:\Blender\blender.exe -b --python Tools/modeler/build_kit.py -- <review.png>
D:\Blender\blender.exe -b --python Tools/modeler/check.py -- Assets/Art/Models/Modeler
```
