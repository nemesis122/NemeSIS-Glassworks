namespace Vitra.Core;

/// <summary>The effect that moves inside the liquid of a design.</summary>
public enum LiquidEffect { Bubbles, Vortex, Jelly, Glitter, Snow, Fizz }

/// <summary>One Sentinel design. Every design shares the glass lower part; only the hero shape at the top
/// (CPU and GPU temperature) and the effect in the liquid differ.</summary>
public sealed record Design(string Id, string Name, string Hero, LiquidEffect Effect, string Family)
{
    /// <summary>The lower part this design brings along: "glass", "rgb" (RGB hardware) or "3d" (real 3D).</summary>
    public string Lower { get; init; } = "glass";
}

public static class Designs
{
    public const string RealGlass = "real-glass-metal";
    public const string RealRack = "real-mechanics-rack";
    public const string Mechanics = "Glassworks";
    public static readonly IReadOnlyList<Design> All = new[]
    {
        new Design(RealGlass, "Glass and Metal", RealGlass, LiquidEffect.Bubbles, Mechanics),
        new Design(RealRack, "Mechanics Rack", RealRack, LiquidEffect.Bubbles, Mechanics),
    };

    public static Design Get(string? id) => All.FirstOrDefault(d => d.Id == id) ?? All[0];
    public static bool IsRealSidebar(this Design d) => d.Hero is RealGlass or RealRack;
    public static bool Is3D(this Design d) => d.Family is "Real 3D" or Mechanics;
    public static bool IsLumen(this Design d) => d.Family == "Lumen classics";
    /// <summary>Hero designs drawn by the Lumen renderer that are new in Sentinel.</summary>
    public static bool IsOriginal(this Design d) => d.Family == "NemeSIS originals";
    /// <summary>Aurora Glass and Glass tech: glass, liquid and machinery, drawn by the Lumen renderer.</summary>
    public static bool IsGlassTech(this Design d) => d.Family is "Aurora Glass" or "Glass tech" or "All values" or "Luxury 3D";
    /// <summary>Metal, stone, carbon and gold instead of glass and liquid.</summary>
    public static bool IsLuxury(this Design d) => d.Family == "Luxury 3D";
    /// <summary>Heroes that show every reading on top and fill the space they get.</summary>
    public static bool IsAllValues(this Design d) => d.Family == "All values";
}
