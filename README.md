# 3D Birds (OpenGL)

This is first and foremost a [raylib](https://www.raylib.com/) graphics demo. It's written in C# and GLSL and packaged as a Windows screensaver. It includes **20 scenes**, which fit in one **4 MB** file. Every object is generated procedurally, down to the feathers on a wing and the individual stitches in a jumper.

![Frankfurt riverbank](screenshots/frankfurt-riverbank.png)

I guess there's a bit of the demoscene in the way it works. The [autumn cottage](screenshots/cottage-autumn.png) alone can generate over **200,000 triangles** of scenery before a single bird is drawn. Its code contains the routines that build it all, with no external models, texture maps or pre-rendered backgrounds. A seed controls details like tree placement. The GPU animates wind, wingbeats and breaking waves.

A flock crosses the scene, settles on the far side and eventually flies back. Some scenes follow the local clock, so the same street can look quite different after sunset. Every few minutes the view changes. Occasionally a pelican rides past on a bicycle.

| Lapland | Amazon |
| --- | --- |
| ![Northern lights](screenshots/lapland-aurora.png) | ![Amazon after rain](screenshots/amazon-after-rain.png) |

| Puffin cliffs | Christmas market |
| --- | --- |
| ![Puffin cliffs](screenshots/puffin-cliffs.png) | ![Christmas market](screenshots/christmas-market.png) |

Find more screenshots in the [screenshots folder](screenshots/)

## System requirements

**To run the screensaver, install the [.NET 10 Desktop Runtime for Windows (x64)](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).** Choose **.NET Desktop Runtime** and select **x64** under Windows.

| Component | Requirement |
| --- | --- |
| Operating system | Windows 10 or 11 (x64) |
| Graphics | Hardware-accelerated OpenGL 3.3 or later |
| Drivers | Use a current graphics driver from Intel, AMD or NVIDIA |
| Memory | Allow several hundred MB per active display. See [Memory use](#memory-use). I'm sorry. 😔 |
| Disk space | About 4 MB for the screensaver itself, plus the runtime and files extracted at launch |

Integrated graphics can work, but it depends on the driver. For high resolutions or multiple displays, a dedicated GPU is a better bet. Each active monitor runs its own process, builds its own scenery and renders its own view. Enabling more displays increases both RAM and GPU use.

## Memory use

The 4 MB file contains the instructions for building each scene. At runtime, it needs space for the generated meshes, a 4096 x 4096 shadow map, 4x anti-aliasing and water reflections. Each scene releases its geometry before the next scene is built. This limits how much has to fit in RAM at once.

## Install

Save `ssbirds.scr` in a permanent location, then right-click it and choose **Install**. If that doesn't work, copy the file to `C:\Windows\System32`. It should then show up in the Windows screen saver settings control panel applet.

Settings are stored under `HKEY_CURRENT_USER\Software\Birds3D`. Errors are logged to `%TEMP%\3dbirds_error.log`.

Running the compiled build will likely trigger a "Windows protected your PC" warning. I can't afford a code signing certificate and even if I could, the warning wouldn't disappear. If you don't trust me, compile the code yourself.

## Build from source

Building requires the **.NET 10 SDK**. The project uses [Raylib-cs](https://github.com/raylib-cs/raylib-cs) for the C# bindings. To try it in a window without installing the screensaver, run

```powershell
dotnet run --project src\Birds3D.csproj -c Debug -- --window
```

To build the single-file screensaver, run

```powershell
dotnet publish src\Birds3D.csproj -c Release
```

The result is `dist\ssbirds.scr`. It includes raylib and the shaders. 

## Quick links to interesting things

- [Pelican coast](src/Scenes/PelicanCoast.cs) builds a scene from reusable pieces, places the birds and registers the cyclist.
- [MeshBuilder](src/Engine/MeshBuilder.cs) turns those pieces into triangles and uploads them to raylib.
- [The vertex shader](src/Shaders/world.vert) animates the birds from two poses stored in the same mesh.
- [The renderer](src/Engine/Renderer.cs) draws the shadow map, water reflections and camera view.

[ARCHITECTURE.md](ARCHITECTURE.md) traces a frame through the code and covers adding scenes, birds and cameos.

## License

Copyright © 2026 Shuuryou

This project is free software under the [GNU General Public License, version 3 only](LICENSE) (`GPL-3.0-only`) with [additional terms](ADDITIONAL-TERMS.md) under its section 7. You can use, study, modify and share it. The GPL permits commercial distribution. If you distribute a modified version, keep the required notices, identify your changes and license the covered work under GPL v3. If you distribute binaries, make the corresponding source available under the terms of section 6.

The additional terms are basically: keep the attribution, and don't misrepresent where this comes from. 3D Birds is free of charge. If somebody sold it to you without telling you that, ask for a refund.

This project comes without warranty.

See [third-party notices](THIRD-PARTY-NOTICES.md) for the licenses and credits of the components it uses.
