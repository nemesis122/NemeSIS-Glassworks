using System.Security.Cryptography;
using SkiaSharp;
using Vitra.Core;
using Vitra.Render;
using Xunit;

[Collection("Scene renderer")]
public class RealSidebarTests
{
    [Fact]
    public void Only_the_two_approved_designs_are_packaged()
    {
        Assert.Equal(new[] { Designs.RealGlass, Designs.RealRack }, Designs.All.Select(d => d.Id));
        Assert.Equal(Designs.RealGlass, Designs.Get("glass-cylinders").Id);
        Assert.Equal("glassworks-settings.json", Edition.SettingsFile);
        Assert.All(Designs.All,d => Assert.True(d.IsRealSidebar()));
        var names = typeof(Scene).Assembly.GetManifestResourceNames();
        Assert.Equal(10,names.Count(name => name.StartsWith("real/",StringComparison.Ordinal)));
        Assert.DoesNotContain(names,name => name.StartsWith("hardware/",StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(Designs.RealGlass)]
    [InlineData(Designs.RealRack)]
    public void The_complete_sidebar_shows_live_values_and_reacts_to_the_native_sweep(string id)
    {
        var settings = new VitraSettings { Design = id };
        var sample = Profiles.Get("amd-nvidia");
        var input = new ReadoutBuilder().Build(sample with
        {
            Cpu = sample.Cpu! with { Name = "AMD Ryzen 7 9800X3D", Temperature = 49, Load = 34,
                CoreLoads = [64,28,57,12,40,18,36,17] },
            Gpus = [sample.Gpus[0] with { Temperature = 43, Load = 27 }],
            Disks = [sample.Disks[0] with { ReadBytesPerSecond = 136_000_000, WriteBytesPerSecond = 42_000_000 }],
            Network = sample.Network! with { DownloadBytesPerSecond = 42_500_000, UploadBytesPerSecond = 10_625_000 }
        },settings);
        var first = Frame(.22f,true,false);
        var moving = Frame(.62f,true,false);
        var sweep = Frame(1.40f,true,true);
        Assert.Contains(first.Texts, t => t.Owner == "CPU" && t.Text.Contains("49 °C"));
        Assert.Contains(first.Texts, t => t.Owner == "GPU" && t.Text.Contains("43 °C"));
        Assert.Contains(first.Texts, t => t.Owner == "CORES" && t.Text == "64%");
        Assert.Contains(first.Texts, t => t.Owner == "DRIVES" && t.Text == input.Drives[0].Read);
        Assert.Contains(first.Texts, t => t.Owner == "NETWORK" && t.Text == "340 Mbit/s");
        Assert.Contains(sweep.Texts, t => t.Owner == "CPU" && t.Text.Contains("99 °C"));
        Assert.Contains(sweep.Texts, t => t.Owner == "GPU" && t.Text.Contains("99 °C"));
        Assert.NotEqual(first.Hash,moving.Hash);
        Assert.NotEqual(moving.Hash,sweep.Hash);
        Assert.Equal(Frame(.22f,false,false).Hash,Frame(.62f,false,false).Hash);

        (TextBox[] Texts, string Hash) Frame(float time,bool animate,bool sweepActive)
        {
            settings.Animation = animate;
            using var bitmap = new SKBitmap(380,1080);
            using var canvas = new SKCanvas(bitmap);
            var scene = new Scene(canvas,input,settings,time,null)
            {
                HeroReadout = sweepActive ? ReadoutBlend.Sweep(input,1) : null
            };
            scene.Draw(380,1080,"21:47");
            canvas.Flush();
            return (scene.Texts.ToArray(),Convert.ToHexString(SHA256.HashData(bitmap.GetPixelSpan())));
        }
    }
}
