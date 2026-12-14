# NemeSIS Glassworks

Glassworks is a portable Windows hardware-monitoring sidebar with two complete, animated designs. Both show live CPU temperature and load, per-core activity, GPU temperature and load, drive activity, and network traffic.

![Glass and Metal and Mechanics Rack in Glassworks, using demo sensors](docs/images/glassworks-sidebars.png)

## Designs

- **Glass and Metal** pairs twin glass reservoirs and a coaxial GPU cooler with a cutaway hard drive and an optical network ring.
- **Mechanics Rack** arranges a cooling coil, per-core glass gauges, a GPU piston, drive instruments, and two fiber-optic channels in one chassis.

Liquid color follows temperature. The network instruments show download and upload activity, and the design-change sweep briefly runs the instruments to full scale before they return to live values.

## Run on Windows

Download [NemeSIS-Glassworks.exe](https://github.com/nemesis122/NemeSIS-Glassworks/releases/latest) and run it from a writable folder. Glassworks stores its own portable settings in `glassworks-settings.json`. Use `NemeSIS-Glassworks.exe --demo` to preview the designs with demo readings.

## Build from source

The project targets .NET 8. From the repository root, run:

```powershell
dotnet test tests/Vitra.Tests -c Release
dotnet run --project tools/Vitra.Shots -c Release -- shots --all
dotnet publish src/Vitra.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o publish
```

Glassworks is based on the shared sensor and rendering code from [NemeSIS Sentinel](https://github.com/nemesis122/NemeSIS-Sentinel). See [LICENSE](LICENSE) and the [third-party notices](licenses/README.txt).
