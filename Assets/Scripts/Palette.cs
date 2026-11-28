using UnityEngine;

// Art bible (see ART_DIRECTION.md): soft-shaded toy workshop on Christmas Eve. Every color in the project reads from here.
public static class Palette
{
    public static readonly Color Floor = Hex("#7A4E32");          // walnut planks
    public static readonly Color Walls = Hex("#F1E3C8");          // gingerbread cream
    public static readonly Color ElfPrimary = Hex("#2F8F5B");     // pine green
    public static readonly Color ElfSecondary = Hex("#EBCB9F");   // felt cream
    public static readonly Color Props = Hex("#D2393D");          // candy red, gift paper
    public static readonly Color Shadow = Hex("#4A5A7A");         // twilight blue
    public static readonly Color Accent = Hex("#F5C542");         // gold star, score

    // Toy bodies. Kept away from player colors and gold so toys never read as a player or a reward.
    public static readonly Color ToyYellow = Hex("#FFE15A");      // toy blocks
    public static readonly Color ToyBrown = Hex("#D08F4E");       // teddy, train chimney (light caramel so it reads on the walnut floor)
    public static readonly Color ToyMetal = Hex("#9FB4C2");       // tin robot, train boiler

    // Player hat + ground ring, index = player number. Hat tip shape also differs so color isn't the only cue.
    public static readonly Color[] Players = { Hex("#3A86FF"), Hex("#FF9F1C"), Hex("#FF5DA2"), Hex("#F7F7F2") };

    // Light story: warm firelight key, cool moonlit bounce.
    public static readonly Color KeyLight = Hex("#FFE8C8");
    public static readonly Color AmbientSky = Hex("#6E7FA3");
    public static readonly Color AmbientEquator = Hex("#A89580");
    public static readonly Color AmbientGround = Hex("#3B2A20");
    public static readonly Color Backdrop = Hex("#232B42");

    static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
}
