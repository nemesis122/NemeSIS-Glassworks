using SkiaSharp;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    private static readonly SKColor WorkshopIvory = new(235, 225, 206);
    private static readonly SKColor WorkshopGold = new(193, 154, 99);
    private static readonly SKTypeface WorkshopSerif =
        SKTypeface.FromFamilyName("Georgia") ?? SKTypeface.Default;
    private static readonly float[] ReferenceGearCenters = [353, 354, 356, 353, 306, 350, 359, 355, 356, 347];
    private static readonly (float X, float Y)[] WorkshopBadgeCenters =
    [
        (39, 21), (43, 24), (42, 24), (47, 24), (49, 24),
        (56, 24), (37, 23), (41, 24), (41, 26), (48, 24)
    ];
    private static readonly Lazy<SKImage> NemeSISBadge = new(() =>
    {
        using var stream = typeof(RealSidebar).Assembly.GetManifestResourceStream("brand/nemesis.png")
            ?? throw new InvalidDataException("Missing NemeSIS logo");
        return SKImage.FromEncodedData(stream) ?? throw new InvalidDataException("Invalid NemeSIS logo");
    });
    private static readonly (int Cpu, int Cores, int Gpu, int Drive, int Net)[] WorkshopLabelStarts =
    [
        (34,32,31,32,31), (34,42,35,36,34), (27,26,26,25,25), (40,40,41,39,38),
        (37,37,38,38,38), (46,43,44,46,46), (38,37,38,38,37), (27,27,28,28,28),
        (29,30,29,28,28), (38,35,38,38,38)
    ];

    public SKRect DrawWorkshopHeader(float width, string clock)
    {
        DrawWorkshopBadge(B(13, 6, 41, 34));
        ink.Owner = "header";
        bool access = (live.NeedsAdmin || live.NeedsDriver) && live.Alarm == null;
        var clockBox = B(width - (access && live.NeedsAdmin ? 160 : 111), 7, width - 34, 34);
        float titleWidth = clockBox.Left - 55;
        ink.Text("NemeSIS Glassworks", 50, 27, WorkshopSerif,
            Fit("NemeSIS Glassworks", 18, titleWidth, WorkshopSerif), WorkshopIvory);
        DrawWorkshopGear(width - 20, 20);
        DrawWorkshopClock(clockBox, clock, access);
        return access ? clockBox : SKRect.Empty;
    }

    private float ReferenceLabelLeft(string title) =>
        Variant switch { 8 => 68, 10 => title == "CPU" ? 64 : 40, _ => 14 };

    private void RestyleReference(ReferenceLayout layout, float clockLeft)
    {
        Cover(B(14, 7, Math.Max(clockLeft - 3, layout.ClockRight - 44), 39));
        DrawWorkshopBadge(B(17, 10, 42, 35));
        using (var rule = new SKPaint { Color = WorkshopGold, StrokeWidth = .55f, IsAntialias = true })
            canvas.DrawLine(48, 13, 48, 32, rule);
        ink.Text("NemeSIS Glassworks", 55, 29, WorkshopSerif,
            Fit("NemeSIS Glassworks", 17, clockLeft - 61, WorkshopSerif), WorkshopIvory);

        float gear = ReferenceGearCenters[Variant - 1];
        DrawWorkshopGear(gear, layout.ClockY - 4);

        HeaderLabel("CPU", layout.CpuY);
        HeaderLabel("CORES", layout.CountY);
        HeaderLabel("GPU", layout.GpuY);
        HeaderLabel("NVMe · C:", layout.DriveY);
        HeaderLabel("NETWORK", layout.NetworkY);

        void HeaderLabel(string title, int baseline)
        {
            float left = ReferenceLabelLeft(title);
            float top = Variant == 2 && title == "NETWORK" ? baseline - 19 : baseline - 13;
            var box = B(left, top, left + 105, baseline + 4);
            Cover(box);
            ink.Owner = title;
            using var mark = new SKPaint { Color = WorkshopGold, IsAntialias = true };
            using var diamond = new SKPath();
            float x = left + 8, y = baseline - 5;
            diamond.MoveTo(x, y - 2.8f);
            diamond.LineTo(x + 2.8f, y);
            diamond.LineTo(x, y + 2.8f);
            diamond.LineTo(x - 2.8f, y);
            diamond.Close();
            canvas.DrawPath(diamond, mark);
            ink.Text(title, left + 16, baseline, WorkshopSerif, 13, WorkshopIvory);
        }
    }

    private void DrawWorkshopBadge(SKRect badge)
    {
        using var paint = new SKPaint
        {
            Color = new SKColor(12, 12, 12), IsAntialias = true, FilterQuality = SKFilterQuality.High
        };
        canvas.DrawOval(badge, paint);
        float diameter = Math.Min(badge.Width, badge.Height / ink.GlyphHeightScale);
        var logo = SKRect.Create(badge.MidX - diameter / 2,
            badge.MidY - diameter * ink.GlyphHeightScale / 2,
            diameter, diameter * ink.GlyphHeightScale);
        paint.Color = SKColors.White;
        canvas.DrawImage(NemeSISBadge.Value, logo, paint);
    }

    private void RestyleWorkshop(WorkshopLayout layout, float clockLeft)
    {
        var (badgeX, badgeY) = WorkshopBadgeCenters[Variant - 11];
        DrawWorkshopBadge(B(badgeX - 16.5f, badgeY - 16.5f, badgeX + 16.5f, badgeY + 16.5f));
        float start = Variant is 12 or 14 or 16 or 18 or 20 ? 79 : 72;
        Cover(B(start - 3, 8, Math.Max(clockLeft, layout.Clock.Left) - 12, 36));
        ink.Text("NemeSIS Glassworks", start, 29, WorkshopSerif,
            Fit("NemeSIS Glassworks", 17, clockLeft - start - 14, WorkshopSerif), WorkshopIvory);

        // The text is re-lettered separately from the image so different screen shapes
        // cannot squeeze it along with the metal plates.
        var starts = WorkshopLabelStarts[Variant - 11];
        if (Variant != 11) Label("CPU", layout.Cpu, starts.Cpu, 45);
        Label("CORES", layout.Cores, starts.Cores, 66);
        Label("GPU", layout.Gpu, starts.Gpu, 45);
        Label("NVMe", layout.Drive, starts.Drive, 60);
        Label("NETWORK", layout.Network, starts.Net, 88);

        void Label(string label, SKRect values, float x, float width)
        {
            float maxRight = Math.Min(values.Left - 3, x + width);
            var field = B(x - 5, values.MidY - 9, maxRight, values.MidY + 9);
            float size = Math.Min(13, 13 * Math.Max(8, field.Width - 6) / Ink.Measure(label, WorkshopSerif, 13));
            Cover(field);
            ink.Owner = label;
            ink.Text(label, x, values.MidY + 4.3f, WorkshopSerif, size, WorkshopIvory);
        }
    }

    private void DrawWorkshopClock(SKRect box, string clock, bool access)
    {
        if (!access)
        {
            WorkshopValue("header", box, clock, false, 14);
            return;
        }
        using var outline = new SKPaint { Color = WorkshopGold, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .75f };
        var frame = B(box.Left, box.Top + 1, box.Right, box.Bottom - 1);
        Cover(frame);
        canvas.DrawRoundRect(frame, 4, 4, outline);
        string action = live.NeedsAdmin ? "Start as administrator" : "Install PawnIO";
        ink.Owner = "header";
        ink.Text(action, frame.MidX, frame.MidY + 4, Fonts.LabelSemi,
            Fit(action, 13, frame.Width - 8, Fonts.LabelSemi), WorkshopIvory, Align.Center);
    }

    private void DrawWorkshopGear(float x, float y)
    {
        Cover(B(x - 10, y - 10, x + 10, y + 10));
        using var gear = new SKPath { FillType = SKPathFillType.EvenOdd };
        for (int i = 0; i < 32; i++)
        {
            float rad = i % 4 is 1 or 2 ? 7.4f : 5.8f;
            float angle = i * MathF.Tau / 32;
            float px = x + MathF.Cos(angle) * rad, py = y + MathF.Sin(angle) * rad;
            if (i == 0) gear.MoveTo(px, py); else gear.LineTo(px, py);
        }
        gear.Close();
        gear.AddCircle(x, y, 2.8f);
        using var paint = new SKPaint { Color = WorkshopGold, IsAntialias = true };
        canvas.DrawPath(gear, paint);
    }
}
