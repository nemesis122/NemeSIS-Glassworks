using System.Collections.Concurrent;
using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>The two full-height layouts of Sentinel Real share sensor bindings, with separate artwork and bezels.</summary>
internal sealed partial class RealSidebar(SKCanvas canvas, Ink ink, VitraSettings settings, Readout live, Readout visual,
    float time, bool rack)
{
    private static readonly ConcurrentDictionary<string, SKImage> Images = new();
    private static readonly Dictionary<string, string> Resources = typeof(RealSidebar).Assembly.GetManifestResourceNames()
        .Where(name => name.StartsWith("real/",StringComparison.Ordinal))
        .ToDictionary(name => name.Replace('\\','/'),StringComparer.Ordinal);
    private static readonly SKColor Brass = new(221,164,83), Water = new(65,183,231), Heat = new(242,89,46);
    private static readonly SKColor Teal = new(57,221,209);
    private readonly Palette palette = new(settings);
    private bool Moving => settings.Animation && settings.FxHeroMotion;
    private bool Trails => Moving && settings.FxOrbits;
    private bool Full => settings.Fullscreen;
    private float Sweep => Unit(visual.DesignSweepAmount);

    public void Draw(float width, float height)
    {
        float margin = Full ? Math.Clamp(width * .035f,10,64) : 8;
        float span = Full || settings.Horizontal ? width - 2 * margin : Math.Min(width - 2 * margin,620);
        var region = SKRect.Create((width-span)/2,47,span,height-55);
        if (region.Width < 100 || region.Height < 100) return;
        float gap = Full ? 14 : 7;
        if (rack) Chassis(region);
        if (rack) region.Inflate(-4,-4);

        SKRect[] panels;
        if (Full && region.Width >= 930)
        {
            float firstHeight = (region.Height-gap) * .53f;
            var upper = SKRect.Create(region.Left,region.Top,region.Width,firstHeight);
            var lower = SKRect.Create(region.Left,upper.Bottom+gap,region.Width,region.Bottom-upper.Bottom-gap);
            panels = settings.FullscreenLayout == "left"
                ? [Column(upper,3,0,gap),Column(upper,3,2,gap),Column(upper,3,1,gap),Column(lower,2,0,gap),Column(lower,2,1,gap)]
                : [Column(upper,3,1,gap),Column(upper,3,0,gap),Column(upper,3,2,gap),Column(lower,2,0,gap),Column(lower,2,1,gap)];
        }
        else if (settings.Horizontal && region.Width >= 810)
        {
            panels = Enumerable.Range(0,5).Select(i => Column(region,5,i,gap)).ToArray();
        }
        else
        {
            float available = region.Height - gap * 4;
            float[] fractions = rack ? [.205f,.190f,.172f,.221f,.212f] : [.215f,.171f,.189f,.211f,.214f];
            panels = new SKRect[5];
            float top = region.Top;
            for (int i = 0; i < panels.Length; i++)
            {
                panels[i] = SKRect.Create(region.Left,top,region.Width,available * fractions[i]);
                top += panels[i].Height + gap;
            }
        }

        Processor(panels[0],gpu:false);
        Cores(panels[1]);
        Processor(panels[2],gpu:true);
        Storage(panels[3]);
        Network(panels[4]);
    }

    private static SKRect Column(SKRect row, int columns, int index, float gap)
    {
        float width = (row.Width - gap * (columns-1)) / columns;
        return SKRect.Create(row.Left + index * (width+gap),row.Top,width,row.Height);
    }

    private void Chassis(SKRect area)
    {
        using var paint = new SKPaint { IsAntialias = true };
        using var brush = SKShader.CreateLinearGradient(new SKPoint(area.Left,0),new SKPoint(area.Right,0),
            [new SKColor(55,47,39),new SKColor(20,19,19),new SKColor(41,33,29)],[0,.49f,1],SKShaderTileMode.Clamp);
        paint.Shader = brush;
        canvas.DrawRoundRect(area,12,12,paint);
        paint.Shader = null;
        paint.Style = SKPaintStyle.Stroke;
        paint.StrokeWidth = .8f;
        paint.Color = new SKColor(163,124,83,160);
        canvas.DrawRoundRect(area,12,12,paint);
    }

    private void Panel(SKRect area, string title, Tone tone, string summary = "", SKColor? summaryColor = null)
    {
        ink.Owner = title;
        using var paint = new SKPaint { IsAntialias = true, Color = new SKColor(15,15,15,(byte)(255*palette.Opacity)) };
        canvas.DrawRoundRect(area,9,9,paint);
        paint.Style = SKPaintStyle.Stroke;
        paint.StrokeWidth = rack ? 1.12f : .8f;
        paint.Color = rack ? new SKColor(162,121,78,185) : new SKColor(127,97,62,158);
        canvas.DrawRoundRect(area,9,9,paint);
        if (settings.TextStrips)
        {
            paint.Color = new SKColor(104,84,56,148);
            canvas.DrawLine(area.Left+8,area.Top+25,area.Right-8,area.Top+25,paint);
        }
        float indent = area.Left+11;
        if (rack)
        {
            paint.Style = SKPaintStyle.Fill;
            paint.Color = palette.Heading(tone);
            canvas.DrawCircle(indent+2,area.Top+13,2.7f,paint);
            indent += 10;
        }
        ink.Text(title,indent,area.Top+19,Fonts.LabelBold,area.Width >= 290 ? 15 : 12,
            palette.Heading(tone),maxWidth:area.Width * (summary.Length == 0 ? .82f : .39f));
        ink.Text(summary,area.Right-11,area.Top+19,Fonts.NumberBold,area.Width >= 290 ? 15 : 12,
            summaryColor ?? palette.Value,Align.Right,maxWidth:area.Width * .55f);
    }

    private void Processor(SKRect area, bool gpu)
    {
        var hero = gpu ? visual.Gpu : visual.Cpu;
        var loads = gpu ? live.GpuRows : live.CpuRows;
        var load = loads.FirstOrDefault(row => row.Key == (gpu ? "gpu.load" : "cpu.load"));
        float activity = ToFull(load?.Fill ?? 0);
        float heat = HeatLevel(hero?.Temp);
        string name = settings.ShowHardwareNames ? (gpu ? live.GpuName : live.CpuName) : "";
        string values = hero?.Temp is double temp ? $"{temp:0} °C" : "—";
        if (load != null) values += $"    {load.Value} %";
        var tone = gpu ? Tone.Gpu : Tone.Cpu;
        Panel(area,gpu ? "GPU" : "CPU",tone,values,Palette.Warned(palette.Value,palette.TempK((gpu ? live.Gpu : live.Cpu)?.Temp)));
        bool nameBelow = name.Length > 0 && area.Height >= 89;
        var well = new SKRect(area.Left+9,area.Top+28,area.Right-9,area.Bottom-(nameBelow ? 23 : 8));
        if (well.Height < 14) return;
        var art = PaintArt(gpu ? "gpu" : "cpu",well);
        if (gpu && rack) Piston(art,activity,heat);
        else if (!gpu && !rack) Cylinders(art,activity,HeatLevel(hero?.Temp));
        else Pipework(art,gpu,activity,heat);
        if (nameBelow)
            ink.Text(ShortName(name),area.MidX,area.Bottom-8,Fonts.LabelSemi,11.5f,palette.Label,Align.Center,
                maxWidth:area.Width-22);
    }

    private void Cores(SKRect area)
    {
        int count = live.Cores.Count;
        Panel(area,"CORES",Tone.Cpu,count == 0 ? "—" : $"{count}");
        if (count == 0 || area.Height < 49) return;
        float space = area.Width - 18, height = area.Height - 30;
        int perRow = Math.Min(count,Math.Max(1,(int)(space / 29)));
        int capacity = Math.Max(1,(int)(height/33));
        perRow = Math.Max(perRow,(count + capacity - 1) / capacity);
        int rows = (count + perRow - 1) / perRow;
        float stepY = height / rows;
        for (int i = 0; i < count; i++)
        {
            int line = i / perRow, slot = i % perRow, inRow = Math.Min(perRow,count-line*perRow);
            float cell = Math.Min(82f,space/inRow), x = area.MidX + (slot-(inRow-1)/2f)*cell;
            float y = area.Top + 27 + stepY * line;
            bool percent = cell >= 34 && stepY >= 61, indices = cell >= 16 && stepY >= 32;
            float artHeight = stepY - (percent ? 29 : indices ? 15 : 3);
            if (artHeight >= 12)
            {
                var art = PaintArt("core",SKRect.Create(x-cell*.46f,y,cell*.92f,artHeight));
                float fill = Unit(visual.Cores[i] / 100);
                float surface = .83f - fill * .61f;
                FillVessel(art,.27f,.74f,.205f,rack ? .46f : .51f,.83f,surface,
                    rack ? Water : Brass);
            }
            if (indices) ink.Text($"{i+1}",x,y+stepY-(percent ? 16 : 3),Fonts.Label,11,palette.Label,Align.Center);
            if (percent) ink.Text($"{live.Cores[i]:0}%",x,y+stepY-3,Fonts.NumberBold,11,palette.Value,Align.Center);
        }
    }

    private void Storage(SKRect area)
    {
        var drive = live.Drives.FirstOrDefault();
        string summary = drive?.Temp is double temp ? $"{temp:0} °C" : drive?.Letters ?? "—";
        Panel(area,"DRIVES",Tone.Drive,summary);
        bool beside = !rack && area.Width >= 242 || area.Height < 104;
        var well = new SKRect(area.Left+9,area.Top+29,beside ? area.Left+area.Width*.61f : area.Right-9,
            area.Bottom-(beside ? 8 : 35));
        if (well.Height >= 13)
        {
            var art = PaintArt("drive",well);
            if (drive != null && Moving) Disk(art,ToFull(drive.ReadFill),ToFull(drive.WriteFill));
        }
        Pair(area,beside,"READ",drive?.Read,"WRITE",drive?.Write,Tone.Down,Tone.Up);
        if (live.Drives.Count > 1 && area.Width >= 210)
        {
            string others = string.Join("   ",live.Drives.Skip(1).Select(d => $"{d.Letters} {d.Read} / {d.Write}"));
            ink.Text(others,area.Left+11,area.Bottom-4,Fonts.Label,11,palette.Label,maxWidth:area.Width-22);
        }
    }

    private void Network(SKRect area)
    {
        Panel(area,"NETWORK",Tone.Down);
        var net = live.Net;
        bool beside = !rack && area.Width >= 242 || area.Height < 104;
        var well = new SKRect(area.Left+9,area.Top+29,beside ? area.Left+area.Width*.60f : area.Right-9,
            area.Bottom-(beside ? 8 : 34));
        if (well.Height >= 13)
        {
            var art = PaintArt("network",well);
            if (net != null && Trails)
            {
                float down = NetworkLevel(net.DownBytesPerSecond,net.LinkBitsPerSecond,net.DownFill);
                float up = NetworkLevel(net.UpBytesPerSecond,net.LinkBitsPerSecond,net.UpFill);
                NetworkMotion(art,down,up);
            }
        }
        Pair(area,beside,"DOWN",NetworkRate(net?.DownBytesPerSecond,net?.Down),
            "UP",NetworkRate(net?.UpBytesPerSecond,net?.Up),Tone.Down,Tone.Up);
    }

    private void Pair(SKRect area, bool beside, string left, string? a, string right, string? b, Tone first, Tone second)
    {
        bool drives = left == "READ";
        float footer = drives && live.Drives.Count > 1 && area.Width >= 210 ? 15 : 0;
        float x = beside ? area.Left + area.Width * .64f : area.Left + 11;
        float baseline = area.Bottom - 9 - footer;
        float valueSize = area.Width >= 345 ? 15 : 12, labelSize = 11;
        if (beside)
        {
            float available = area.Right-x-8;
            float step = Math.Min(47,(area.Height-28-footer)/2);
            baseline = Math.Min(baseline,area.MidY+step*.70f+10-footer/2);
            float top = baseline - step;
            if (step >= 26)
            {
                ink.Text(left,x,top-12,Fonts.LabelBold,labelSize,palette.Heading(first),maxWidth:available);
                ink.Text(right,x,baseline-12,Fonts.LabelBold,labelSize,palette.Heading(second),maxWidth:available);
            }
            ink.Text(a ?? "—",x,top+2,Fonts.NumberBold,valueSize,palette.Value,maxWidth:available);
            ink.Text(b ?? "—",x,baseline+2,Fonts.NumberBold,valueSize,palette.Value,maxWidth:available);
        }
        else
        {
            float cell = area.Width/2-12;
            PairHalf(x,left,a,first);
            PairHalf(area.MidX+6,right,b,second);
            void PairHalf(float start, string label, string? value, Tone tone)
            {
                float labelWidth = Ink.Measure(label,Fonts.LabelBold,labelSize)+6;
                ink.Text(label,start,baseline,Fonts.LabelBold,labelSize,palette.Heading(tone));
                ink.Text(value ?? "—",start+labelWidth,baseline,Fonts.NumberBold,valueSize,palette.Value,maxWidth:cell-labelWidth);
            }
        }
    }

    private record struct Artwork(SKImage Image, SKRect Region)
    {
        public SKPoint Point(float x,float y) => new(Region.Left+x*Region.Width,Region.Top+y*Region.Height);
        public SKRect Box(float x,float y,float right,float bottom) => new(Point(x,y).X,Point(x,y).Y,Point(right,bottom).X,Point(right,bottom).Y);
        public SKRect Source(float x,float y,float right,float bottom) => new(x*Image.Width,y*Image.Height,right*Image.Width,bottom*Image.Height);
    }

    private Artwork PaintArt(string part, SKRect well)
    {
        string path = "real/" + (rack ? "rack/" : "glass/") + part + ".png";
        var image = Images.GetOrAdd(path,key =>
        {
            using var stream = typeof(RealSidebar).Assembly.GetManifestResourceStream(Resources[key])
                ?? throw new InvalidDataException(key);
            return SKImage.FromEncodedData(stream) ?? throw new InvalidDataException(key);
        });
        float s = Math.Min(well.Width/image.Width,well.Height/image.Height);
        var rectangle = SKRect.Create(well.MidX-image.Width*s/2,well.MidY-image.Height*s/2,image.Width*s,image.Height*s);
        using var paint = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.High };
        var art = new Artwork(image,rectangle);
        if (!rack && part == "network")
        {
            using var silhouette = new SKPath();
            silhouette.AddOval(art.Box(.016f,0,.984f,.886f));
            silhouette.AddRect(art.Box(0,.746f,1,1));
            canvas.Save();
            canvas.ClipPath(silhouette,antialias:true);
            canvas.DrawImage(image,rectangle,paint);
            canvas.Restore();
        }
        else if (part == "core") canvas.DrawImage(image,rectangle,paint);
        else
        {
            canvas.SaveLayer(rectangle,null);
            canvas.DrawImage(image,rectangle,paint);
            float feather = Math.Min(3,rectangle.Height*.04f);
            var l = rectangle.Left; var t = rectangle.Top; var r = rectangle.Right; var b = rectangle.Bottom;
            Feather(new SKRect(l,t,l+feather,b),new SKPoint(l,t),new SKPoint(l+feather,t));
            Feather(new SKRect(r-feather,t,r,b),new SKPoint(r,t),new SKPoint(r-feather,t));
            Feather(new SKRect(l,t,r,t+feather),new SKPoint(l,t),new SKPoint(l,t+feather));
            Feather(new SKRect(l,b-feather,r,b),new SKPoint(l,b),new SKPoint(l,b-feather));
            canvas.Restore();
        }
        return art;
    }

    private void Feather(SKRect rect, SKPoint edge, SKPoint inside)
    {
        using var shader = SKShader.CreateLinearGradient(edge,inside,[SKColors.Transparent,SKColors.White],[0f,1f],SKShaderTileMode.Clamp);
        using var mask = new SKPaint { BlendMode = SKBlendMode.DstIn, Shader = shader };
        canvas.DrawRect(rect,mask);
    }

    private static string ShortName(string name) => name.Replace("AMD ","").Replace("NVIDIA GeForce ","");
    private static string? NetworkRate(double? bytes, string? fallback) => bytes is double value && double.IsFinite(value)
        ? $"{value/125_000:0.#} Mbit/s" : fallback;
    private float HeatLevel(double? temp) => settings.TempGradient ? Unit(((temp ?? 40)-40)/55) : 0;
    private float NetworkLevel(double? bytes,double? bits,double fallback) => ToFull(bytes is > 0 && bits is > 0 ? bytes.Value*8/bits.Value : fallback);
    private float ToFull(double normal) => Unit(normal + (1-normal)*Sweep);
    private static float Unit(double value) => double.IsFinite(value) ? (float)Math.Clamp(value,0,1) : 0;
}
