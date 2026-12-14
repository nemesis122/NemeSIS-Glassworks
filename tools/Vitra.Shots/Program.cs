using SkiaSharp;
using Vitra.Core;
using Vitra.Render;

// Renders every design with every demo PC in all four positions and checks the layout:
// no text outside the picture, no texts on top of each other, no text too small.
string output = Path.GetFullPath(args.FirstOrDefault(a => !a.StartsWith("--")) ?? "shots");
Directory.CreateDirectory(output);
bool all = args.Contains("--all");
string logoPath = Path.Combine(AppContext.BaseDirectory, "nemesis.png");
using SKImage? logo = File.Exists(logoPath) ? SKImage.FromEncodedData(logoPath) : null;
bool motionReel = args.Contains("--motion-reel");
if (motionReel || args.Contains("--cascade-motion"))
{
    var settings = new VitraSettings
    {
        Design = "glassworks-cascade-gate",
        Edge = Edge.Right,
        Animation = true,
        FxHeroMotion = true
    };
    string[] sceneDesigns = motionReel
        ? ["glassworks-gpu-turbine", "glassworks-bellows-foundry", "glassworks-piston-bridge", "glassworks-etched-labyrinth"]
        : [settings.Design];
    int sidebarWidth = motionReel ? 360 : 540;
    int sidebarHeight = sidebarWidth * 2;
    var builder = new ReadoutBuilder();
    var demo = Profiles.Get("amd-nvidia", 1);
    using var surface = SKSurface.Create(new SKImageInfo(sidebarWidth * sceneDesigns.Length, sidebarHeight));
    for (int frame = 0; frame < 240; frame++)
    {
        float time = frame / 30f;
        float fraction = time < 3.5f ? Smooth((time - .7f) / 2.8f) : 1 - Smooth((time - 4.6f) / 2.9f);
        double load = 10 + 90 * fraction;
        var cpu = demo.Cpu! with
        {
            Load = load,
            CoreLoads = demo.Cpu!.CoreLoads.Select(core => Math.Min(100, (.5 + core / 140) * load)).ToArray()
        };
        var gpu = demo.Gpus.Select(unit => unit with { Load = load }).ToArray();
        var readout = builder.Build(demo with { Cpu = cpu, Gpus = gpu }, settings);
        surface.Canvas.Clear(SKColors.Black);
        for (int i = 0; i < sceneDesigns.Length; i++)
        {
            settings.Design = sceneDesigns[i];
            using var origin = new SKAutoCanvasRestore(surface.Canvas);
            surface.Canvas.Translate(i * sidebarWidth, 0);
            new Scene(surface.Canvas, readout, settings, time, logo).Draw(sidebarWidth, sidebarHeight, "14:27");
        }
        using var image = surface.Snapshot();
        using var encoded = image.Encode(SKEncodedImageFormat.Jpeg, 93);
        File.WriteAllBytes(Path.Combine(output, $"water-{frame:D3}.jpg"), encoded.ToArray());
    }
    return 0;

    static float Smooth(float value)
    {
        float x = Math.Clamp(value, 0, 1);
        return x * x * (3 - 2 * x);
    }
}
var designs = Environment.GetEnvironmentVariable("DESIGNS") is string ds && ds.Length > 0 ? ds.Split(',') : Designs.All.Select(d => d.Id).ToArray();
var profiles = all ? Profiles.Names : new[] { "amd-nvidia" };
bool fullMode = Environment.GetEnvironmentVariable("FULL") == "1";
// ESS=1: the Essentials view (sidebar on the right, one and two columns)
bool essMode = Environment.GetEnvironmentVariable("ESS") == "1";
var edges = fullMode || essMode ? new[] { Edge.Right } : Environment.GetEnvironmentVariable("EDGES") == "all" ? new[] { Edge.Right, Edge.Left, Edge.Top, Edge.Bottom } : all ? new[] { Edge.Right, Edge.Top } : new[] { Edge.Right };
var fullSizes = fullMode ? new[] { ("middle", 1920, 1080), ("left", 1920, 1080), ("middle", 1280, 720), ("left", 1280, 720), ("middle", 2560, 1440), ("left", 3440, 1440) } : new[] { ("", 0, 0) };
// PNGONLY=a,b: every picture is drawn and checked, but only those whose name contains one of these parts are saved
string[]? pngOnly = Environment.GetEnvironmentVariable("PNGONLY") is string po && po.Length > 0 ? po.Split(',') : null;
int problems = 0;
var report = new List<string>();
foreach (string profile in profiles)
foreach (string id in designs)
foreach (Edge edge in edges)
foreach (var (fullLayout, fullW, fullH) in fullSizes)
foreach (string lower in all && !fullMode ? new[] { "auto", "glass", "rgb", "3d", "standard" } : new[] { "auto" })
foreach (int cols in !fullMode && edge == Edge.Right && (lower == "auto" || !all) ? new[] { 1, 2 } : new[] { 1 })
{
    var set = new VitraSettings { Design = id, Edge = edge, LowerPart = lower, Columns = cols, Fullscreen = fullMode, FullscreenLayout = fullMode ? fullLayout : "middle", Essentials = essMode };
    if (int.TryParse(Environment.GetEnvironmentVariable("SIDEBAR_WIDTH"), out int sidebarWidth))
        set.SidebarWidth = Math.Clamp(sidebarWidth, VitraSettings.MinSidebarWidth, VitraSettings.MaxSidebarWidth);
    if (int.TryParse(Environment.GetEnvironmentVariable("OPACITY"), out int op)) set.Opacity = op;
    if (Environment.GetEnvironmentVariable("STRIPS") == "0") set.TextStrips = false;
    if (Environment.GetEnvironmentVariable("IGPU") == "1") foreach (var k in new[] { "igpu.temp", "igpu.load", "igpu.power" }) set.Sensors[k] = true;
    if (lower != "auto" && lower == Designs.Get(id).Lower) continue;
    if (profile == "many-sensors") { set.Sensors["gpu2"] = true; foreach (var t in new[] { "board.system", "board.chipset", "board.vrm-mos", "cpu.voltage" }) set.Sensors[t] = true; }
    var builder = new ReadoutBuilder();
    Readout r = builder.Build(Profiles.Get(profile, 0), set);
    r = builder.Build(Profiles.Get(profile, 1), set);
    // SWEEP=1: the moment of full scale after a design change
    if (Environment.GetEnvironmentVariable("NEEDSADMIN") == "1") r.NeedsAdmin = true;
    if (Environment.GetEnvironmentVariable("NEEDSDRIVER") == "1") r.NeedsDriver = true;
    int w = fullMode ? fullW : set.Horizontal ? 1920 : set.Width, h = fullMode ? fullH : set.Horizontal ? set.BarHeight * set.BarRows : 1080;
    int ss = fullMode ? 1 : 2;
    using var surface = SKSurface.Create(new SKImageInfo(w * ss, h * ss));
    surface.Canvas.Scale(ss);
    var scene = new Scene(surface.Canvas, r, set, 1.3f, logo) { HeroReadout = Environment.GetEnvironmentVariable("SWEEP") == "1" ? ReadoutBlend.Sweep(r, 1) : null };
    scene.Draw(w, h, "21:47");
    string name = fullMode ? $"{profile}-{id}-full-{fullLayout}-{fullW}" : $"{profile}-{id}-{edge.ToString().ToLower()}{(cols == 2 ? "-wide" : "")}{(lower == "auto" ? "" : "-" + lower)}{(essMode ? "-ess" : "")}";
    if (pngOnly == null || pngOnly.Any(name.Contains)) using (var img = surface.Snapshot()) using (var data = img.Encode(SKEncodedImageFormat.Png, 90)) File.WriteAllBytes(Path.Combine(output, name + ".png"), data.ToArray());
    var texts = scene.Texts;
    foreach (var t in texts)
    {
        var b = t.Box;
        if (b.Left < -0.5f || b.Top < -0.5f || b.Right > w + 0.5f || b.Bottom > h + 0.5f) { problems++; report.Add($"{name}: outside '{t.Text}' {b}"); }
        float min = t.Owner is "cpu" or "cpubar" && t.Text.All(char.IsDigit) && t.Size < 11 ? 6.5f : profile == "many-sensors" ? 7f : set.Horizontal ? 10.9f : 9.9f;
        if (t.Size < min) { problems++; report.Add($"{name}: too small {t.Size:0.0}px '{t.Text}'"); }
    }
    for (int i = 0; i < texts.Count; i++)
    for (int j = i + 1; j < texts.Count; j++)
    {
        var a = texts[i].Box; var c = texts[j].Box;
        var x = SKRect.Intersect(a, c);
        if (!x.IsEmpty && x.Width > 1.5f && x.Height > 2.5f) { problems++; report.Add($"{name}: overlap '{texts[i].Text}' / '{texts[j].Text}'"); }
    }
}
File.WriteAllLines(Path.Combine(output, "report.txt"), report);
Console.WriteLine($"{designs.Length} designs × {profiles.Length} PCs: {problems} problems");
foreach (var line in report.Take(60)) Console.WriteLine(line);
return problems == 0 ? 0 : 1;
