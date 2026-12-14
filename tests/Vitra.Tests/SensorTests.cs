using Vitra.Core;
using Vitra.Render;
using Xunit;

// Scene shares text and animation caches, as in the app under Scene.Gate.
[Xunit.Collection("Scene renderer")]
public class SensorTests
{
    private static Readout Build(VitraSettings s, string profile = "amd-nvidia") => new ReadoutBuilder().Build(Profiles.Get(profile), s);

    [Fact]
    public void Defaults_are_written_only_on_the_first_start()
    {
        var s = new VitraSettings();
        var r = Build(s);
        s.SeedDefaults(r.Found.Select(f => f.Key));
        Assert.True(s.FirstRunDone);
        s.Sensors["cpu.load"] = false;
        s.SeedDefaults(r.Found.Select(f => f.Key)); // a later start must not overwrite the user's choice
        Assert.False(s.IsOn("cpu.load"));
    }

    [Fact]
    public void Choice_stays_when_the_design_changes()
    {
        var s = new VitraSettings { Sensors = { ["gpu.hotspot"] = false } };
        foreach (var d in Designs.All)
        {
            s.Design = d.Id;
            Assert.DoesNotContain(Build(s).GpuRows, x => x.Key == "gpu.hotspot");
        }
    }

    [Fact]
    public void Older_sensor_switches_leave_required_glassworks_readings_visible()
    {
        var on = Build(new VitraSettings());
        var s = new VitraSettings { Sensors = { ["gpu.load"] = false, ["cpu.cores"] = false } };
        var off = Build(s);
        Assert.Equal(on.CpuRows.Count, off.CpuRows.Count);
        Assert.Contains(off.GpuRows, row => row.Key == "gpu.load");
        Assert.Equal(on.GpuRows.Count, off.GpuRows.Count);
        Assert.NotEmpty(off.Cores);
        Assert.Equal(on.Cores.Count, off.Cores.Count);
        Assert.NotNull(off.Net);
        Assert.Equal(on.AllFans.Count, off.AllFans.Count);
        Assert.Equal(on.Drives.Count, off.Drives.Count);
    }

    [Fact]
    public void Every_switch_is_in_its_own_section()
    {
        var r = Build(new VitraSettings { Sensors = { ["gpu2"] = true } }, "two-gpus");
        foreach (var f in r.Found)
        {
            string expected = f.Key.Split('.')[0] switch
            {
                "cpu" => "CPU", "gpu" => "GPU", "igpu" => "iGPU", "gpu2" => "Second GPU", "fan" => f.Key == "fan.gpu" ? "GPU" : f.Key == "fan.gpu2" ? "Second GPU" : "CPU", "ram" => "Memory",
                "drive" => "Drives", "net" => "Network", "board" => "Board", _ => "?"
            };
            Assert.True(expected == f.Section, $"{f.Key} is in {f.Section}");
        }
    }

    [Fact]
    public void Fans_at_zero_rpm_are_shown_and_second_gpu_and_igpu_are_off_by_default()
    {
        var r = Build(new VitraSettings(), "two-gpus");
        Assert.Contains(r.AllFans, f => f.Rpm == 0);
        // every fan sits in its section as a plain "Fan" row: the graphics card fan in the GPU panel, at 0 rpm as a number
        Assert.Contains(r.GpuRows, x => x.Key == "fan.gpu" && x.Label == "Fan");
        Assert.Empty(r.Fans);
        Assert.Empty(r.Gpu2Rows);
        Assert.Contains(r.Found, f => f.Key == "gpu2");
        Assert.Empty(r.IgpuRows);
        Assert.Contains(r.Found, f => f.Key == "igpu.load");
        Assert.NotEmpty(Build(new VitraSettings { Sensors = { ["igpu.load"] = true } }, "two-gpus").IgpuRows);
        var withSecond = Build(new VitraSettings { Sensors = { ["gpu2"] = true } }, "two-gpus");
        Assert.NotEmpty(withSecond.Gpu2Rows);
    }

    [Fact]
    public void No_value_is_shown_twice()
    {
        foreach (string p in Profiles.Names)
        {
            var r = Build(new VitraSettings { Sensors = { ["gpu2"] = true, ["cpu.voltage"] = true } }, p);
            var keys = r.CpuRows.Concat(r.GpuRows).Concat(r.Gpu2Rows).Concat(r.IgpuRows).Concat(r.Board).Select(x => x.Key).ToList();
            Assert.Equal(keys.Count, keys.Distinct().Count());
            Assert.Equal(r.Found.Count, r.Found.Select(f => f.Key).Distinct().Count());
        }
    }

    [Fact]
    public void Hardware_names_can_be_hidden()
    {
        var r = Build(new VitraSettings { ShowHardwareNames = false }, "amd-nvidia");
        Assert.Equal("", r.CpuName); Assert.Equal("", r.GpuName); Assert.Equal("", r.Cpu!.Name);
        Assert.NotEqual("", Build(new VitraSettings(), "amd-nvidia").CpuName);
    }

    [Fact]
    public void Board_temperatures_are_off_and_voltage_on_by_default()
    {
        var r = Build(new VitraSettings(), "many-sensors");
        Assert.DoesNotContain(r.Board, x => x.Key.StartsWith("board."));
        Assert.Contains(r.CpuRows, x => x.Key == "cpu.voltage");
        // an older settings file that had the voltage off by default gets it on once
        var old = new VitraSettings { Migrated = 0 }; old.Sensors["cpu.voltage"] = false; old.Clamp();
        Assert.True(old.IsOn("cpu.voltage")); Assert.Equal(2, old.Migrated);
        Assert.Equal("black", new VitraSettings().Background);
        var dark = new VitraSettings { Migrated = 1, Background = "dark" }; dark.Clamp(); Assert.Equal("black", dark.Background);
    }

    [Fact]
    public void Missing_temperatures_stay_unavailable()
    {
        var r = Build(new VitraSettings(), "limited");
        Assert.Null(r.Cpu);
        Assert.True(r.Limited);
    }

    [Fact]
    public void Settings_survive_save_and_load()
    {
        string path = Path.Combine(Path.GetTempPath(), "vitra-test-" + Guid.NewGuid() + ".json");
        var s = new VitraSettings { Design = Designs.RealRack, Edge = Edge.Bottom, BarRows = 2, Sensors = { ["net.up"] = false } };
        s.Save(path);
        var l = VitraSettings.Load(path);
        Assert.Equal(Designs.RealRack, l.Design); Assert.Equal(Edge.Bottom, l.Edge); Assert.Equal(2, l.BarRows); Assert.False(l.IsOn("net.up"));
        File.Delete(path);
    }

    [Fact]
    public void Values_have_fixed_width_digits()
    {
        Assert.Equal(Ink.Measure("1111", Fonts.NumberBold, 18), Ink.Measure("8888", Fonts.NumberBold, 18), 3);
    }

}
