using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    // Coordinates are in a common 380 × 760 space, after removing the margin around each concept.
    private sealed record ReferenceLayout(
        int Left, int Right, int ClockRight, int ClockY,
        int CpuRight, int CpuY, int GpuRight, int GpuY, int DriveY,
        SKRect CpuName, SKRect GpuName,
        int CoreFirst, int CoreLast, int CoreTop, int CoreBottom, int CoreText, int CountY,
        SKRect[] Drives, int NetworkY, SKRect[] Traffic);

    private static SKRect B(float left, float top, float right, float bottom) => new(left, top, right, bottom);

    private static readonly ReferenceLayout[] ReferenceLayouts =
    [
        new(0,887,337,27,359,62,359,358,494,B(134,209,247,224),B(128,451,253,468),
            37,345,263,301,327,251,[B(226,592,359,617)],644,[B(293,655,359,688),B(293,690,359,727)]),
        new(242,1038,337,33,366,71,366,363,508,B(141,206,237,222),B(128,465,250,480),
            36,346,262,303,330,250,[B(313,516,368,603)],642,[B(23,699,115,733),B(279,699,368,733)]),
        new(0,887,339,27,364,66,364,388,516,B(132,226,250,243),B(129,469,252,485),
            30,351,285,330,355,272,[B(23,604,359,624)],654,[B(92,688,160,716),B(221,688,291,716)]),
        new(0,887,335,28,362,68,362,327,529,B(134,170,245,186),B(247,467,360,483),
            33,348,224,269,296,213,[B(289,537,361,616)],656,[B(289,669,365,698),B(289,702,365,732)]),
        new(79,808,288,27,362,59,362,323,447,B(131,183,251,200),B(129,405,252,423),
            37,343,238,275,298,227,[B(29,552,350,594)],622,[B(287,641,359,676),B(287,682,359,719)]),
        new(135,889,332,33,362,69,362,309,437,SKRect.Empty,SKRect.Empty,
            27,355,211,253,280,199,[B(300,453,366,483),B(300,483,366,513),B(300,514,366,543),B(300,543,366,575)],
            604,[]),
        new(34,988,345,29,368,66,368,333,472,B(144,193,239,209),B(140,432,241,448),
            37,344,246,287,306,235,[B(280,488,358,512),B(280,515,358,540)],580,[]),
        new(0,887,333,27,362,65,362,319,460,B(266,120,364,137),B(148,416,275,432),
            84,351,217,262,286,202,[B(296,471,363,503),B(296,503,363,532),B(296,536,363,569),B(296,569,363,599)],
            633,[]),
        new(243,1037,345,31,367,73,367,370,508,B(264,131,364,149),B(134,461,250,479),
            34,348,256,308,336,243,[B(272,518,364,578)],616,[B(287,629,367,656),B(287,663,367,690)]),
        new(0,887,329,31,315,88,339,368,488,SKRect.Empty,SKRect.Empty,
            50,332,278,314,337,267,[B(282,497,339,571)],608,[B(262,633,316,660),B(262,671,316,698)])
    ];

    public bool DrawReference(float width, float height, string clock, out SKRect adminButton)
    {
        adminButton = SKRect.Empty;
        if (Variant < 1 || settings.Horizontal || width <= 0 || height <= 0) return false;

        var layout = Variant <= ReferenceLayouts.Length ? ReferenceLayouts[Variant - 1] : null;
        var workshop = layout == null ? WorkshopLayouts[Variant - 11] : null;
        var image = ConceptImage(Variant);
        // Center the vertical design when used on a wide display, preserving the shared chassis.
        float displayWidth = Math.Min(width, height * .61f);
        float left = (width - displayWidth) / 2;
        var source = B(layout?.Left ?? 0, 0, layout?.Right ?? image.Width, image.Height);
        var (cutTop, cutBottom) = Variant switch
        {
            6 => (514, 576),
            8 => (536, 601),
            18 => (554, 595),
            _ => (760, 760)
        };
        int cutHeight = cutBottom - cutTop;
        float scaleX = displayWidth / 380, scaleY = height / (760 - cutHeight);
        using var outer = new SKAutoCanvasRestore(canvas);
        canvas.Translate(left, 0);
        canvas.Scale(scaleX, scaleY);
        float trim = Variant switch { 2 or 7 => 2, 6 => 3.5f, _ => 0 };
        using var chassis = new SKRoundRect(B(0, trim, 380, 760 - cutHeight - trim), 15, 15);
        canvas.ClipRoundRect(chassis, antialias: true);
        adminButton = DrawSegment(0, cutTop, 0);
        if (cutHeight > 0) DrawSegment(cutBottom, 760, -cutHeight);
        ink.GlyphHeightScale = 1;
        ink.TextBoundsTransform = null;
        ink.TextBoundsClip = null;
        return true;

        SKRect DrawSegment(float top, float bottom, float offset)
        {
            using var segment = new SKAutoCanvasRestore(canvas);
            canvas.Translate(0, offset);
            var clip = B(0, top, 380, bottom);
            canvas.ClipRect(clip);
            ink.GlyphHeightScale = scaleX / scaleY;
            ink.TextBoundsTransform = new SKMatrix
            {
                ScaleX = scaleX, ScaleY = scaleY, TransX = left, TransY = offset * scaleY, Persp2 = 1
            };
            ink.TextBoundsClip = clip;
            using var paint = new SKPaint { FilterQuality = SKFilterQuality.High, Color = SKColors.White.WithAlpha((byte)(255 * palette.Opacity)) };
            canvas.DrawImage(image, source, B(0, 0, 380, 760), paint);
            if (Variant == 11) ReframeCapillary(image, source, paint);

            ink.Owner = "header";
            bool accessRequired = (live.NeedsAdmin || live.NeedsDriver) && live.Alarm == null;
            var clockBox = layout == null ? workshop!.Clock : B(
                layout.ClockRight - (accessRequired ? 60 : Variant is 4 or 6 ? 48 : 38), layout.ClockY - 13,
                layout.ClockRight + 2, layout.ClockY + 3);
            if (accessRequired && live.NeedsAdmin)
                clockBox = B(clockBox.Right - 124, clockBox.Top, clockBox.Right, clockBox.Bottom);
            if (layout != null) RestyleReference(layout, clockBox.Left);
            else RestyleWorkshop(workshop!, clockBox.Left);
            DrawWorkshopClock(clockBox, clock, accessRequired);

            if (layout != null)
            {
                ProcessorValues(false, layout.CpuRight, layout.CpuY, layout.CpuName);
                ProcessorValues(true, layout.GpuRight, layout.GpuY, layout.GpuName);
                DrawReferenceCores(layout, image, source);
                DrawReferenceDrives(layout);
                DrawReferenceNetwork(layout);
            }
            else
                DrawWorkshop(workshop!, image, source);
            DrawReferenceMotion();
            DrawReferenceMechanisms(image, source);
            return accessRequired && top == 0
                ? B(left + clockBox.Left * scaleX, clockBox.Top * scaleY,
                    left + clockBox.Right * scaleX, clockBox.Bottom * scaleY)
                : SKRect.Empty;
        }
    }

    private void ProcessorValues(bool gpu, int right, int baseline, SKRect name)
    {
        ink.Owner = gpu ? "GPU" : "CPU";
        var hero = gpu ? live.Gpu : live.Cpu;
        var rows = gpu ? live.GpuRows : live.CpuRows;
        var load = rows.FirstOrDefault(row => row.Key == (gpu ? "gpu.load" : "cpu.load"));
        string temperature = Temperature(hero?.Temp);
        string usage = load == null ? "—" : $"{load.Value}%";
        const float size = 14;
        string reading = $"{temperature}    {usage}";
        var valueBox = B(right - 104, baseline - 14, right + 2, baseline + 3);
        Replace(valueBox, reading, size, Palette.Warned(WorkshopIvory, palette.TempK(hero?.Temp)));
        float labelLeft = ReferenceLabelLeft(gpu ? "GPU" : "CPU");
        var nameBox = B(labelLeft + 59, valueBox.Top, valueBox.Left, valueBox.Bottom);
        Cover(nameBox);
        DrawHardwareName(HardwareName(gpu), nameBox.Left, nameBox.Right - 6, valueBox.MidY + size * .33f);
        if (!name.IsEmpty) Cover(name);
        if (Variant == 9 && !gpu)
            Meter(B(272, 156, 324, 169), ProcessorActivity(false), Teal);
    }

    private void DrawReferenceCores(ReferenceLayout layout, SKImage image, SKRect source)
    {
        ink.Owner = "CORES";
        int count = live.Cores.Count;
        float countRight = Variant switch { 6 => 363, 10 => 344, _ => 365 };
        Replace(B(countRight - 29, layout.CountY - 13, countRight + 2, layout.CountY + 3),
            count == 0 ? "—" : count.ToString(), 13, WorkshopIvory);
        DrawCoreSockets(layout.CoreFirst, layout.CoreLast, layout.CoreTop, layout.CoreBottom,
            layout.CoreText, image, source, true, Variant != 7);
    }

    private void DrawCoreSockets(int first, int last, int top, int bottom, int textBaseline,
        SKImage image, SKRect source, bool labels, bool percentages)
    {
        int count = live.Cores.Count;
        float originalStep = (last - first) / 15f;
        float left = first - originalStep / 2, right = last + originalStep / 2;
        if (count != 16)
            Cover(B(left, top, right, labels ? textBaseline + 2 : bottom));
        else if (labels)
            Cover(B(left, bottom + 1, right, textBaseline + 3));
        if (count == 0) return;

        float step = (right - left) / count;
        float socketWidth = Math.Min(step * .87f, originalStep * .74f);
        using var paint = new SKPaint { FilterQuality = SKFilterQuality.High };
        for (int i = 0; i < count; i++)
        {
            float x = count == 16 ? first + i * originalStep : left + (i + .5f) * step;
            if (count != 16)
            {
                float sx = source.Left + source.Width * first / 380;
                float sw = source.Width * originalStep * .37f / 380;
                var socket = B(sx - sw, image.Height * top / 760f,
                    sx + sw, image.Height * bottom / 760f);
                canvas.DrawImage(image, socket, B(x - socketWidth / 2, top, x + socketWidth / 2, bottom), paint);
            }

            float fill = Unit(visual.Cores.ElementAtOrDefault(i) / 100);
            float glassTop = top + 8, glassBottom = bottom - 6;
            float glassWidth = labels ? Math.Min(socketWidth * .49f, 6.4f)
                : Math.Min(socketWidth * .68f, 9.2f);
            var glass = B(x - glassWidth / 2, glassTop, x + glassWidth / 2, glassBottom);
            using var shadow = new SKPaint { Color = new SKColor(11, 15, 19, 223) };
            canvas.DrawRect(glass, shadow);
            float level = glassBottom - Math.Max(1, (glassBottom - glassTop) * fill);
            var color = Variant is 15 or 18 or 20 ? Water : Palette.Mix(Water, Brass, fill * .75);
            using var liquid = SKShader.CreateLinearGradient(new SKPoint(glass.Left, level),
                new SKPoint(glass.Right, glassBottom), [color.WithAlpha(220), color.WithAlpha(80), color],
                [0f, .48f, 1f], SKShaderTileMode.Clamp);
            using var fluid = new SKPaint { Shader = liquid, IsAntialias = true };
            canvas.DrawRect(B(glass.Left, level, glass.Right, glassBottom), fluid);
            fluid.Shader = null;
            fluid.Color = Palette.Mix(color, SKColors.White, .58).WithAlpha(165);
            canvas.DrawOval(x, level, glassWidth * .46f, .65f, fluid);
            if (Moving && fill > .08f && step >= 9)
            {
                fluid.Color = color.WithAlpha(137);
                for (int bubble = 0; bubble < 3; bubble++)
                {
                    float phase = Fraction(time * (.43f + .46f * fill) + i * .371f + bubble * .618f);
                    float cx = x + MathF.Sin(phase * MathF.Tau + i + bubble) * glassWidth * .27f;
                    float cy = glassBottom - 1 - phase * Math.Max(0, glassBottom - level - 2);
                    canvas.DrawCircle(cx, cy, .44f + bubble * .16f, fluid);
                }
            }
            if (labels && step >= 11)
            {
                ink.Text((i + 1).ToString(), x, textBaseline - (percentages ? 11 : 3),
                    Fonts.LabelSemi, Math.Min(9, step * .46f), WorkshopIvory, Align.Center, maxWidth: step - 1);
                if (percentages)
                {
                    string reading = $"{live.Cores[i]:0}%";
                    ink.Text(reading, x, textBaseline - 1, Fonts.LabelSemi,
                        Fit(reading, Math.Min(8, step * .42f), step - 1, Fonts.LabelSemi),
                        WorkshopIvory, Align.Center);
                }
            }
        }
    }

    private void DrawReferenceDrives(ReferenceLayout layout)
    {
        ink.Owner = "NVMe";
        var first = live.Drives.FirstOrDefault();
        float right = Variant == 10 ? 340 : Variant == 7 ? 369 : 366;
        float left = ReferenceLabelLeft("NVMe · C:") + 99;
        WorkshopValue("NVMe", B(left, layout.DriveY - 13, right, layout.DriveY + 3),
            DriveReadings(first), false, 13);
        var positions = layout.Drives;
        if (Variant == 1)
        {
            Cover(positions[0]);
            ReadableRate(B(25, 593, 180, 622), "READ", first?.Read, ToFull(first?.ReadFill ?? 0), Teal, true);
            ReadableRate(B(196, 593, 357, 622), "WRITE", first?.Write, ToFull(first?.WriteFill ?? 0), Brass, true);
            return;
        }
        if (Variant == 2)
        {
            ReadableRate(B(311, 516, 371, 559), "READ", first?.Read, ToFull(first?.ReadFill ?? 0), Teal, false);
            ReadableRate(B(311, 560, 371, 603), "WRITE", first?.Write, ToFull(first?.WriteFill ?? 0), Brass, false);
            return;
        }
        if (Variant == 3)
        {
            ReadableRate(B(23, 601, 183, 629), "READ", first?.Read, ToFull(first?.ReadFill ?? 0), Teal, true);
            ReadableRate(B(197, 601, 359, 629), "WRITE", first?.Write, ToFull(first?.WriteFill ?? 0), Brass, true);
            return;
        }
        if (positions.Length == 1)
        {
            var box = positions[0];
            if (Variant == 5)
            {
                float center = box.MidX;
                ReadableRate(B(box.Left, box.Top, center - 4, box.Bottom), "READ", first?.Read, ToFull(first?.ReadFill ?? 0), Teal, true);
                ReadableRate(B(center + 4, box.Top, box.Right, box.Bottom), "WRITE", first?.Write, ToFull(first?.WriteFill ?? 0), Brass, true);
            }
            else
            {
                ReadableRate(B(box.Left, box.Top, box.Right, box.MidY), "READ", first?.Read, ToFull(first?.ReadFill ?? 0), Teal, false);
                ReadableRate(B(box.Left, box.MidY, box.Right, box.Bottom), "WRITE", first?.Write, ToFull(first?.WriteFill ?? 0), Brass, false);
            }
            return;
        }

        ReadableRate(positions[0], "READ", first?.Read, ToFull(first?.ReadFill ?? 0), Teal, false);
        ReadableRate(positions[1], "WRITE", first?.Write, ToFull(first?.WriteFill ?? 0), Brass, false);

    }

    private void DrawReferenceNetwork(ReferenceLayout layout)
    {
        ink.Owner = "NETWORK";
        var net = live.Net;
        string? down = NetworkRate(net?.DownBytesPerSecond, net?.Down);
        string? up = NetworkRate(net?.UpBytesPerSecond, net?.Up);
        float left = ReferenceLabelLeft("NETWORK") + 99;
        float right = Variant == 10 ? 335 : 365;
        WorkshopValue("NETWORK", B(left, layout.NetworkY - 13, right + 3, layout.NetworkY + 3),
            TrafficReadings(down, up), false, 13);
        if (Variant == 8)
        {
            // The four port labels belong to the illustration. The readout has adapter totals only.
            Cover(B(110, 726, 338, 740));
            ink.Text($"↓ {down ?? "—"}    ↑ {up ?? "—"}", 222, 736,
                Fonts.LabelSemi, 13, palette.Value, Align.Center, maxWidth: 224);
        }
        else if (Variant == 10)
        {
            foreach (var box in layout.Traffic) Cover(box);
            // Only the aggregate adapter rates are available in the sidebar readout.
            Replace(layout.Traffic[0], "—", 10, palette.Label, Align.Center);
            Replace(layout.Traffic[1], "—", 10, palette.Label, Align.Center);
        }
        else if (layout.Traffic.Length == 2)
        {
            float rx = NetworkLevel(net?.DownBytesPerSecond, net?.LinkBitsPerSecond, net?.DownFill ?? 0);
            float tx = NetworkLevel(net?.UpBytesPerSecond, net?.LinkBitsPerSecond, net?.UpFill ?? 0);
            if (Variant == 3)
            {
                Replace(B(86, 688, 166, 716), $"↑ {up ?? "—"}", 13, Brass, Align.Center);
                Replace(B(215, 688, 297, 716), $"↓ {down ?? "—"}", 13, Teal, Align.Center);
            }
            else if (Variant == 1)
            {
                ReadableRate(B(288, 655, 367, 690), "RX", down, rx, Teal, false);
                ReadableRate(B(288, 692, 367, 727), "TX", up, tx, Brass, false);
            }
            else if (Variant == 2)
            {
                ReadableRate(layout.Traffic[0], "RX", down, rx, Teal, false);
                ReadableRate(layout.Traffic[1], "TX", up, tx, Brass, false);
            }
            else
            {
                ReadableRate(layout.Traffic[0], "RX", down, rx, Teal, false);
                ReadableRate(layout.Traffic[1], "TX", up, tx, Brass, false);
            }
        }
        if (Variant == 7)
        {
            Meter(B(205, 629, 243, 643), Unit(net?.DownFill ?? 0), Teal);
            Meter(B(205, 702, 243, 715), Unit(net?.UpFill ?? 0), Brass);
        }
        if (Variant == 5)
            Meter(B(132, 670, 182, 689), Unit(net?.DownFill ?? 0), Teal);
    }

    private void ReadableRate(SKRect box, string label, string? value, float fill, SKColor color, bool inline)
    {
        Cover(box);
        const float labelSize = 10, valueSize = 14;
        float left = box.Left + 2;
        float labelBaseline = box.Top + 9;
        float valueLeft = inline ? left + Ink.Measure(label, Fonts.LabelBold, labelSize) + 7 : left;
        bool meter = box.Height >= (inline ? 24 : 29);
        float valueBaseline = inline ? box.Top + 15 : Math.Min(box.Top + 24, box.Bottom - (meter ? 8 : 2));
        string reading = value ?? "—";
        float width = box.Right - valueLeft - 2;
        ink.Text(label, left, inline ? valueBaseline : labelBaseline, Fonts.LabelBold, labelSize, color);
        ink.Text(reading, valueLeft, valueBaseline, Fonts.LabelSemi,
            Fit(reading, valueSize, width, Fonts.LabelSemi), WorkshopIvory);
        if (meter) Meter(B(left, box.Bottom - 7, box.Right - 2, box.Bottom - 3), fill, color);
    }

    private void Meter(SKRect box, float fill, SKColor color)
    {
        const int segments = 14;
        float step = box.Width / segments;
        using var paint = new SKPaint();
        for (int i = 0; i < segments; i++)
        {
            paint.Color = color.WithAlpha(i < MathF.Ceiling(Unit(fill) * segments) ? (byte)220 : (byte)42);
            canvas.DrawRect(box.Left + i * step, box.Top, Math.Max(1, step - .8f), box.Height, paint);
        }
    }

    private void Replace(SKRect box, string text, float size, SKColor color, Align align = Align.Right)
    {
        Cover(box);
        float x = align == Align.Center ? box.MidX : box.Right - 2;
        ink.Text(text, x, box.MidY + size * .33f, Fonts.NumberMedium, Fit(text, size, box.Width - 4),
            color, align, maxWidth: box.Width - 4);
    }

    private static float Fit(string text, float size, float width, SKTypeface? typeface = null) =>
        Math.Min(size, size * Math.Max(width - .5f, 1) / Math.Max(1, Ink.Measure(text, typeface ?? Fonts.NumberMedium, size)));

    private void Cover(SKRect box)
    {
        using var paint = new SKPaint { Color = new SKColor(12, 12, 12) };
        canvas.DrawRect(box, paint);
    }

    private static string Temperature(double? value) => value is double t ? $"{t:0} °C" : "—";
}
