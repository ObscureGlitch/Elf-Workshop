using UnityEngine;

// Art bible (see ART_DIRECTION.md): soft-shaded toy workshop on Christmas Eve. Every color in the project reads from here.
public static class Palette
{
    public static readonly Color Floor = Hex("#7A4E32");          // walnut planks
    public static readonly Color Walls = Hex("#F1E3C8");          // gingerbread cream
    public static readonly Color ElfPrimary = Hex("#2E7D3E");     // felt green: tunic, leggings, hat
    public static readonly Color ElfSecondary = Hex("#EBCB9F");   // felt cream: collar, cuffs, hat brim
    public static readonly Color ElfLeather = Hex("#6B3E26");     // chocolate: mittens, boots, belt
    public static readonly Color ElfNose = Hex("#E8907A");        // rosy nose
    public static readonly Color Props = Hex("#D2393D");          // candy red, gift paper
    public static readonly Color Shadow = Hex("#4A5A7A");         // twilight blue
    public static readonly Color Accent = Hex("#F5C542");         // gold star, score

    // Toy bodies. Kept away from player colors and gold so toys never read as a player or a reward.
    public static readonly Color ToyYellow = Hex("#FFE15A");      // toy blocks
    public static readonly Color ToyBrown = Hex("#D08F4E");       // teddy, train chimney (light caramel so it reads on the walnut floor)
    public static readonly Color ToyMetal = Hex("#9FB4C2");       // tin robot, train boiler

    // Per player, index = player number, from the user's elf reference sheet (ART_DIRECTION.md §2).
    // Hat band color; the hat style also differs (P1 bell, P2 bell, P3 pom-pom, P4 jester) so color isn't the only cue.
    public static readonly Color[] Players = { Hex("#E8B23A"), Hex("#C8423F"), Hex("#EBCB9F"), Hex("#5868C0") };
    public static readonly Color[] Skin = { Hex("#F4C8A4"), Hex("#F4C8A4"), Hex("#9C6644"), Hex("#F4C8A4") };
    public static readonly Color[] Hair = { Hex("#C0562B"), Hex("#4A2C1E"), Hex("#3A2418"), Hex("#E3A845") };

    // Santa's mood chips on the order banner, in order Tidy, Weird, Rush, Fragile (icons: bow, spiral, bolt, glass).
    public static readonly Color[] Moods = { Hex("#2E7D3E"), Hex("#8E5CC7"), Hex("#D2393D"), Hex("#4FA3D9") };

    // Light story: warm firelight key, cool moonlit bounce.
    public static readonly Color KeyLight = Hex("#FFE8C8");
    public static readonly Color AmbientSky = Hex("#6E7FA3");
    public static readonly Color AmbientEquator = Hex("#A89580");
    public static readonly Color AmbientGround = Hex("#3B2A20");
    public static readonly Color Backdrop = Hex("#232B42");

    // FX and UI states (#RRGGBBAA where see-through). Same values the scripts used as literals before.
    public static readonly Color Highlight = Hex("#FFF6E0");      // warm white: sparkles, flashes
    public static readonly Color Untinted = Hex("#FFFFFF");       // multiply-neutral tint for full-colour sprites (FX coin cell)
    public static readonly Color Dust = Hex("#C9B89E");           // landing and footstep puffs
    public static readonly Color SlotMissing = Hex("#40332E59");  // inventory: part not found yet
    public static readonly Color StarEmpty = Hex("#73737359");    // finale: star not earned
    public static readonly Color GhostMissing = Hex("#BFBFCC38"), GhostMissingGlow = Hex("#1A1A1F");
    public static readonly Color GhostHave = Hex("#73FF8C73"), GhostHaveGlow = Hex("#40E659");
    public static readonly Color GhostNext = Hex("#FFD97380"), GhostNextGlow = Hex("#FFBF4D");

    static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
}
