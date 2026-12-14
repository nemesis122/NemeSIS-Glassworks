# NemeSIS Glassworks

Glassworks is a portable Windows hardware-monitoring sidebar with **22 animated designs**. The sidebar shows live CPU temperature and load, per-core activity, GPU temperature and load, drive activity, and network traffic.

![Glass and Metal and Mechanics Rack, the two original Glassworks designs](docs/images/glassworks-sidebars.png)

## Download for Windows

[Download NemeSIS Glassworks 1.0 for Windows x64 (ZIP)](https://github.com/nemesis122/NemeSIS-Glassworks/releases/download/personal-use-v1.0.0/NemeSIS-Glassworks-1.1.0-win-x64.zip) · [Release notes](https://github.com/nemesis122/NemeSIS-Glassworks/releases/tag/personal-use-v1.0.0)

Extract the ZIP and run `NemeSIS-Glassworks.exe` from a writable folder. No installer is required. Settings are stored in `glassworks-settings.json`. Run `NemeSIS-Glassworks.exe --demo` to preview the designs with demo readings.

## Designs

- **Glass and Metal** pairs twin glass reservoirs and a coaxial GPU cooler with a cutaway hard drive and an optical network ring.
- **Mechanics Rack** arranges a cooling coil, per-core glass gauges, a GPU piston, drive instruments, and two fiber-optic channels in one chassis.
- **01–10** add Dual Reservoirs, Microchannel Core, Thermal Plate, GPU Turbine, NVMe Cartridge, Twin NVMe, Fiber Loop, Modular Spine, CPU Turbine and Unified Chassis.
- **11–20** add Capillary Crown, Bellows Foundry, Prism Manifold, Triple Helix, Cascade Gate, Piston Bridge, Etched Labyrinth, Stacked Radiator, Gyroscope Loop and Crossflow Reactor. Cascade Gate's animated waterfall responds to CPU load.

Liquid color follows temperature. The network instruments show download and upload activity, and the design-change sweep briefly runs the instruments to full scale before they return to live values.

## Build from source

The 22-design source in this repository targets .NET 8. From the repository root, run:

```powershell
dotnet test tests/Vitra.Tests -c Release
dotnet run --project tools/Vitra.Shots -c Release -- shots --all
dotnet publish src/Vitra.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o publish
```

## License

The current Windows download is free for personal, noncommercial use under the [Personal Use License](/nemesis122/NemeSIS-Glassworks/blob/personal-use-v1.0.0/Personal-Use-License.txt). The MIT license continues to apply to the original material. The Personal Use License covers the new proprietary material. Third-party components retain their own licenses. The Windows ZIP includes the license notices and information on obtaining corresponding open-source code.

Glassworks is based on the shared sensor and rendering code from [NemeSIS Sentinel](https://github.com/nemesis122/NemeSIS-Sentinel). See [LICENSE](LICENSE) and the [third-party notices](licenses/README.txt).
