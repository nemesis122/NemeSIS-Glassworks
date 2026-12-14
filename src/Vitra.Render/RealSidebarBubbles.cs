using SkiaSharp;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    private void DrawReferenceVesselBubbles(string part)
    {
        if (!Moving) return;
        bool cpu = part == "cpu";
        float activity = ProcessorActivity(!cpu);
        var cold = Liquid(HeatLevel(cpu ? visual.Cpu?.Temp : visual.Gpu?.Temp), Water);
        void Cool(float l, float t, float r, float b, int count) =>
            VesselBubbles(B(l, t, r, b), cold, activity, count);
        void Warm(float l, float t, float r, float b, int count) =>
            VesselBubbles(B(l, t, r, b), Brass, activity, count);
        switch (Variant, part)
        {
            case (1, "cpu"): Cool(68, 151, 130, 189, 15); Warm(252, 161, 311, 189, 14); break;
            case (2, "cpu"): Cool(36, 151, 74, 193, 16); Warm(306, 152, 343, 193, 14); break;
            case (5, "cpu"): Cool(137, 126, 176, 167, 15); Warm(204, 130, 244, 166, 14); break;
            case (5, "gpu"): Cool(88, 354, 147, 384, 12); break;
            case (6, "cpu"): Cool(150, 96, 210, 148, 16); break;
            case (7, "cpu"): Cool(57, 133, 106, 176, 15); Warm(279, 137, 326, 177, 14); break;
            case (8, "cpu"): Cool(129, 104, 174, 149, 14); break;
            case (10, "cpu"): Cool(78, 175, 141, 209, 15); Warm(242, 181, 300, 210, 14); break;
            case (11, "cpu"): Cool(163, 178, 220, 230, 28); break;
            case (12, "gpu"): Cool(195, 407, 331, 449, 19); break;
            case (13, "cpu"): Warm(65, 176, 122, 222, 16); Warm(163, 169, 215, 221, 15); Warm(267, 176, 318, 221, 16); break;
            case (13, "gpu"): Cool(96, 480, 286, 508, 22); break;
            case (16, "gpu"): Cool(81, 431, 121, 459, 11); Cool(259, 431, 291, 459, 10); break;
            case (20, "gpu"): Cool(42, 456, 109, 488, 15); Warm(253, 460, 327, 489, 15); break;
        }
    }

    private void VesselBubbles(SKRect liquid, SKColor tint, float activity, int count)
    {
        if (!Moving || liquid.Width < 12 || liquid.Height < 7) return;
        float maxRadius = Math.Min(liquid.Width * .055f, 3.2f);
        using var outline = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .5f };
        using var glint = new SKPaint { IsAntialias = true };
        using var clip = new SKRoundRect(liquid, Math.Min(7,liquid.Width*.12f), Math.Min(7,liquid.Height*.12f));
        using var restore = new SKAutoCanvasRestore(canvas);
        canvas.ClipRoundRect(clip, antialias: true);
        for (int i = 0; i < count; i++)
        {
            float seed = Fraction(.618034f * (i + 1) + liquid.Left * .0037f);
            float phase = Fraction(time * (.16f + seed * .20f + activity * .20f) + i * .3647f);
            float y = liquid.Bottom - (liquid.Height + maxRadius * 2) * phase + maxRadius;
            float drift = MathF.Sin(time * 2.3f + i * 1.49f + phase * 7) * maxRadius;
            float x = liquid.Left + maxRadius + seed * (liquid.Width - maxRadius * 2) + drift;
            float radius = maxRadius * (.32f + .63f * Fraction(seed * 11.9f));
            float edge = Unit(Math.Min(phase * 9, (1 - phase) * 8));
            outline.Color = Palette.Mix(tint, SKColors.White, .68).WithAlpha((byte)(edge * 166));
            canvas.DrawCircle(x, y, radius, outline);
            glint.Color = SKColors.White.WithAlpha((byte)(edge * 139));
            canvas.DrawCircle(x - radius * .34f, y - radius * .43f, Math.Max(.34f, radius * .25f), glint);
        }
    }
}
