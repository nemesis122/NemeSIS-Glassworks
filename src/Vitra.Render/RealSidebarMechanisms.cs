using SkiaSharp;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    private SKRect ReferenceBounds(int variant, SKImage image) =>
        variant > 10 ? B(0, 0, image.Width, image.Height)
        : B(ReferenceLayouts[variant - 1].Left, 0, ReferenceLayouts[variant - 1].Right, image.Height);

    private static SKRect MapRect(SKRect box, SKRect from, SKRect to) =>
        B(to.Left + (box.Left - from.Left) * to.Width / from.Width,
          to.Top + (box.Top - from.Top) * to.Height / from.Height,
          to.Left + (box.Right - from.Left) * to.Width / from.Width,
          to.Top + (box.Bottom - from.Top) * to.Height / from.Height);

    private void RemoveArtworkReadouts(string part, SKImage image, SKRect crop, SKRect destination)
    {
        int variant = ConceptArtIndex;
        if (variant is < 1 or > 20) return;
        var bounds = ReferenceBounds(variant, image);
        var reference = B(0, 0, 380, 760);
        using var restore = new SKAutoCanvasRestore(canvas);
        canvas.ClipRect(destination);
        void Remove(SKRect region)
        {
            if (!region.IsEmpty) Cover(MapRect(MapRect(region, reference, bounds), crop, destination));
        }
        if (variant <= 10)
        {
            var layout = ReferenceLayouts[variant - 1];
            if (part == "cpu") Remove(layout.CpuName);
            else if (part == "gpu") Remove(layout.GpuName);
            else if (part == "drive")
                foreach (var field in layout.Drives) Remove(field);
            else if (part == "network")
            {
                foreach (var field in layout.Traffic) Remove(field);
                if (variant == 8) Remove(B(110, 714, 352, 745));
            }
        }
        else if (variant == 11 && part == "cpu")
        {
            var art = MapRect(crop, bounds, reference);
            canvas.Translate(destination.Left, destination.Top);
            canvas.Scale(destination.Width / art.Width, destination.Height / art.Height);
            canvas.Translate(-art.Left, -art.Top);
            using var paint = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true };
            DrawCapillaryShoulders(image, bounds, paint);
            RemoveCapillaryLabel(image, bounds);
        }
        else if (variant == 18 && part == "network")
        {
            Remove(B(268, 647, 316, 667));
            Remove(B(266, 696, 316, 716));
        }
    }

    private void DrawReferenceMechanisms(SKImage image, SKRect source, string? part = null)
    {
        if (!Moving || Variant < 1) return;
        switch (Variant)
        {
            case 4 when part is null or "gpu":
                TurnRotor(image, source, 156, 405, 47, ProcessorActivity(true), "gpu");
                break;
            case 9 when part is null or "cpu":
                TurnRotor(image, source, 194, 142, 38, ProcessorActivity(false), "cpu");
                break;
            case 12 when part is null or "cpu":
                PressureNeedle(image, source, ProcessorActivity(false));
                break;
            case 16 when part is null or "gpu":
                OpposedPistons(image, source, ProcessorActivity(true));
                break;
        }
    }

    private void TurnRotor(SKImage image, SKRect source, float x, float y, float radius, float load, string key)
    {
        var rotor = B(x - radius, y - radius, x + radius, y + radius);
        float turn = Phase.Of($"reference:{Variant}:rotor:{key}", time, .38f + load * 2.8f) * 360;
        using var clip = new SKPath();
        clip.AddCircle(x, y, radius - .4f);
        using var paint = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true };
        using var restore = new SKAutoCanvasRestore(canvas);
        canvas.ClipPath(clip, antialias: true);
        canvas.RotateDegrees(turn, x, y);
        canvas.DrawImage(image, MapRect(rotor, B(0, 0, 380, 760), source), rotor, paint);
    }

    private void PressureNeedle(SKImage image, SKRect source, float load)
    {
        const float x = 190, y = 145;
        var erase = B(185, 114, 211, 150);
        using var restore = new SKAutoCanvasRestore(canvas);
        using var paint = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true };
        using (var originalNeedle = new SKPath())
        {
            originalNeedle.MoveTo(186, 148);
            originalNeedle.LineTo(192, 150);
            originalNeedle.LineTo(212, 115);
            originalNeedle.LineTo(206, 113);
            originalNeedle.Close();
            canvas.Save();
            canvas.ClipPath(originalNeedle, antialias: true);
            canvas.DrawImage(image, MapRect(B(169, 115, 184, 151), B(0, 0, 380, 760), source), erase, paint);
            canvas.Restore();
        }
        float angle = (133 + 272 * load + MathF.Sin(time * 12) * 2) * MathF.PI / 180;
        var tip = new SKPoint(x + MathF.Cos(angle) * 33, y + MathF.Sin(angle) * 33);
        paint.Color = new SKColor(64, 35, 14);
        paint.StrokeWidth = 3.1f;
        paint.StrokeCap = SKStrokeCap.Round;
        canvas.DrawLine(x, y, tip.X, tip.Y, paint);
        paint.Color = new SKColor(255, 192, 103);
        paint.StrokeWidth = 1.65f;
        canvas.DrawLine(x, y, tip.X, tip.Y, paint);
        canvas.DrawCircle(x, y, 2.7f, paint);
    }

    private void OpposedPistons(SKImage image, SKRect source, float load)
    {
        float displacement = MathF.Sin(Phase.Of("reference:16:piston", time, .55f + 2f * load) * MathF.Tau)
            * (2.6f + 5f * load);
        var reference = B(0, 0, 380, 760);
        using var paint = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true };
        using var restore = new SKAutoCanvasRestore(canvas);
        canvas.ClipRoundRect(new SKRoundRect(B(117, 410, 264, 467), 8, 8), antialias: true);
        canvas.DrawImage(image, MapRect(B(175, 414, 205, 465), reference, source), B(142, 414, 241, 465), paint);
        DrawHead(B(125, 411, 171, 466), displacement);
        DrawHead(B(210, 411, 252, 466), -displacement);

        void DrawHead(SKRect head, float dx) =>
            canvas.DrawImage(image, MapRect(head, reference, source), B(head.Left + dx, head.Top, head.Right + dx, head.Bottom), paint);
    }

    private void DrawLegacyStorageMotion(Artwork art, float read, float write)
    {
        if (!Moving || art.Region.IsEmpty) return;
        using var route = new SKPath();
        route.MoveTo(art.Point(.23f, .48f));
        route.LineTo(art.Point(.86f, .48f));
        if (read > 0) PulsePath(route, Phase.Of("legacy-nvme:read", time, .85f + read * 2), read, Teal, 1.28f);
        if (write > 0) PulsePath(route, -Phase.Of("legacy-nvme:write", time, .85f + write * 2), write, Brass, 1.28f);
    }
}
