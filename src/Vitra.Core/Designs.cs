namespace Vitra.Core;

/// <summary>The effect that moves inside the liquid of a design.</summary>
public enum LiquidEffect { Bubbles, Vortex, Jelly, Glitter, Snow, Fizz }

/// <summary>One Glassworks sidebar direction. All entries use the full-height sensor-linked renderer.</summary>
public sealed record Design(string Id, string Name, string Hero, LiquidEffect Effect, string Family)
{
    /// <summary>The lower part this design brings along: "glass", "rgb" (RGB hardware) or "3d" (real 3D).</summary>
    public string Lower { get; init; } = "glass";
    /// <summary>Number of the Glassworks concept used by the sidebar renderer.</summary>
    public int GlassworksVariant { get; init; }
}

public static class Designs
{
    public const string RealGlass = "real-glass-metal";
    public const string RealRack = "real-mechanics-rack";
    public const string Mechanics = "Glassworks";
    private static Design Glassworks(string id, string name, int variant) =>
        new(id, name, id, LiquidEffect.Bubbles, Mechanics) { GlassworksVariant = variant };

    public static readonly IReadOnlyList<Design> All = new[]
    {
        Glassworks(RealGlass, "Glass and Metal", 0),
        Glassworks(RealRack, "Mechanics Rack", -1),
        Glassworks("glassworks-dual-reservoirs", "01 · Dual Reservoirs", 1),
        Glassworks("glassworks-microchannel-core", "02 · Microchannel Core", 2),
        Glassworks("glassworks-thermal-plate", "03 · Thermal Plate", 3),
        Glassworks("glassworks-gpu-turbine", "04 · GPU Turbine", 4),
        Glassworks("glassworks-nvme-cartridge", "05 · NVMe Cartridge", 5),
        Glassworks("glassworks-twin-nvme", "06 · Twin NVMe", 6),
        Glassworks("glassworks-fiber-loop", "07 · Fiber Loop", 7),
        Glassworks("glassworks-modular-spine", "08 · Modular Spine", 8),
        Glassworks("glassworks-cpu-turbine", "09 · CPU Turbine", 9),
        Glassworks("glassworks-unified", "10 · Unified Chassis", 10),
        Glassworks("glassworks-capillary-crown", "11 · Capillary Crown", 11),
        Glassworks("glassworks-bellows-foundry", "12 · Bellows Foundry", 12),
        Glassworks("glassworks-prism-manifold", "13 · Prism Manifold", 13),
        Glassworks("glassworks-triple-helix", "14 · Triple Helix", 14),
        Glassworks("glassworks-cascade-gate", "15 · Cascade Gate", 15),
        Glassworks("glassworks-piston-bridge", "16 · Piston Bridge", 16),
        Glassworks("glassworks-etched-labyrinth", "17 · Etched Labyrinth", 17),
        Glassworks("glassworks-stacked-radiator", "18 · Stacked Radiator", 18),
        Glassworks("glassworks-gyroscope-loop", "19 · Gyroscope Loop", 19),
        Glassworks("glassworks-crossflow-reactor", "20 · Crossflow Reactor", 20),
    };

    public static Design Get(string? id) => All.FirstOrDefault(d => d.Id == id) ?? All[0];
    public static bool IsRealSidebar(this Design d) => d.Family == Mechanics;
    public static bool IsRealRack(this Design d) => d.Id == RealRack || d.GlassworksVariant is 2 or 4 or 6 or 8 or 10;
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
