# 3D Birds architecture

[Project and installation](README.md) | [Adding a scene](#adding-a-scene) | [Adding a bird](#adding-a-bird) | [Debug tools](#debug-tools)

## From a window to a frame

[WindowMode](src/Tools/WindowMode.cs) is the windowed entry point. The loop passes elapsed seconds and the render dimensions to `Show.Frame` between raylib's `BeginDrawing` and `EndDrawing`. The screensaver uses the same show with different window management.

| Windows mode | Host |
| --- | --- |
| `/s` | [FullScreenMode](src/Shell/FullScreenMode.cs) starts a separate process per monitor because raylib owns one window per process. |
| `/p HWND` | [PreviewMode](src/Shell/PreviewMode.cs) copies frames from a hidden raylib window into a child of the Windows preview dialog. |
| `/c`, `/c:HWND` or no arguments | [SettingsForm](src/Shell/SettingsForm.cs) edits the current user's settings. |

[Show](src/Engine/Show.cs) shuffles the enabled scenes and picks a seed on the render thread. A worker builds the first [SceneRun](src/Engine/SceneRun.cs) immediately. At the end of a scene, the screen fades to black and releases the outgoing scene's meshes, reflection target and bird cache. The next scene is then built afterward. The window continues processing messages while the screen is black. The first draw uploads the new geometry under a fully opaque fade. The next frame starts the fade-in.

Scene construction does not make window calls or GPU allocations, so `--check` can run without OpenGL.

[Stage](src/Engine/Stage.cs) holds the CPU data. One unit is about a meter. X increases to the right, Y upward and Z toward the camera. A typical view spans X = -25 to 25 with the camera near Z = 36.

[SceneMeshes](src/Engine/SceneMeshes.cs) owns the uploaded geometry. Dispose the show before closing the raylib window: unloading GPU resources requires a live OpenGL context.

## Procedural geometry

[Parasol](src/Scenery/Parasol.cs) builds an object from primitives. [MeshBuilder](src/Engine/MeshBuilder.cs) collects three vertices per triangle. After construction, [SceneryBatch](src/Engine/SceneryBatch.cs) packs colors in the same byte format used for upload.

It indexes static scenery in chunks of at most 65,535 corners to fit raylib's 16-bit indices. Triangle order stays intact within each culling group. A vertex can be reused only when position, normal, packed color (including the light switch) and extra attributes match. The worker releases the builder arrays once it has packed each batch. Headless checks keep the original triangles for inspection.

Props and movable objects that reference the same builder share one GPU mesh. Their transforms and tints remain independent. The first draw releases the CPU geometry for these parts. The texture coordinate slots carry other data, including wind response and emissive intensity.

| Geometry | Implementation | Example |
| --- | --- | --- |
| Parametric surface | [Surface](src/Engine/Surface.cs) samples a grid of (u, v) coordinates. | [Snow cover](src/Scenery/SnowBlanket.cs) |
| Variable cross section | [Loft](src/Engine/Loft.cs) joins rings along a curve. | Animal bodies and limbs |
| Implicit surface | [Sculpture](src/Engine/Sculpture.cs) uses surface nets to extract the zero crossing of a field. | Ice arches and overhangs |
| Animated surface | [FlexibleMesh](src/Engine/FlexibleMesh.cs) updates geometry on the CPU. | Shapes that deform each frame |

[Blossom](src/Scenery/Blossom.cs) gives thousands of two-triangle clusters normals from the same rounded canopy, so the foliage catches light as a whole. [The Utah teapot](src/Cameos/Tea/Teapot.cs) revolves a profile and mirrors curved patches defined by Martin Newell's Bezier control points.

## Rendering

Raylib owns the window, meshes and shader programs. The renderer uses its lower-level `rlgl` interface for depth attachments, floating-point reflections, culling and instanced draws. All three views share the same geometry.

[ShadowMap](src/Engine/ShadowMap.cs) records the closest surface seen from the light. The main pass compares each surface's depth with that map. Both passes use [world.vert](src/Shaders/world.vert) so a wing and its shadow move together. In [world.frag](src/Shaders/world.frag), `sunlightAt` filters nine neighborhoods of four depth comparisons each. Where available `textureGather` fetches each group of four. The reflection uses just the center group.

Scenes with reflective water render a mirrored view into a texture. [WaterMirror](src/Engine/WaterMirror.cs) halves both dimensions, leaving a quarter of the pixels. For a bounded pond it projects the corners and adds a margin for wave distortion before setting the scissor rectangle. The RGBA16F target preserves highlights above white until the water shader samples them. Transparent pixels let the shader fill in the sky.

[Renderer](src/Engine/Renderer.cs) draws opaque geometry and sky before transparent surfaces. Alpha blending depends on the existing pixel color, so overlapping translucent objects need back-to-front ordering.

[SurfaceKind](src/Engine/SurfaceKind.cs) selects shader behavior. Keep its numeric values in sync with the shader constants. [common.glsl](src/Shaders/common.glsl) shares sky effects across passes. Compare `rainbowLight`, which uses the viewing angle, with `auroraLight`, which samples noise along the view ray. [Surf](src/Scenery/Surf.cs) builds the wave mesh once and `placeSurf` animates it in GLSL.

### Culling and normals

[MeshBuilder](src/Engine/MeshBuilder.cs) marks outward-wound balls and complete blobs. The scenery packer groups them for backface culling in all three views. Reflected transforms with reversed winding, cutaway blobs, leaves and open surfaces stay two-sided. Only opaque scenery can be regrouped this way.

Stretching a ball changes the direction of its surface normals. For geometry baked on the CPU, `ToWorldNormal` uses the cached inverse transpose. For a mesh transformed at draw time, raylib supplies `matNormal`. A zero normal requests a flat face computed from screen derivatives. Normalizing nonzero normals before interpolation keeps shrinking an object from switching it to flat shading.

### Vertex layout

This is the data passed from [MeshBuilder](src/Engine/MeshBuilder.cs) to [world.vert](src/Shaders/world.vert). The numbers are [SurfaceKind](src/Engine/SurfaceKind.cs) IDs. UV0 is `vertexTexCoord` and UV1 is `vertexTexCoord2`. Both are pairs of floats. Position and normal have three floats each, tangent has four, and color is four normalized bytes. A dash means unused. The shadow pass reads the same layout. Prints and sky have separate vertex shaders.

| Kind | Position | Normal | Color | UV0 | Tangent | UV1 |
| --- | --- | --- | --- | --- | --- | --- |
| 0 Solid | Local XYZ | Smooth or zero | RGB + switch | Sway, glow | - | - |
| 1 Bird | Perched XYZ | Flying XYZ | Plumage, 255 | Part, follow | Perched normal XYZ, flying normal Z | Flying normal XY |
| 2 Water | Plane XYZ | Up | Deep RGB, 255 | - | - | - |
| 3 Flakes | Random XYZ | Corner offset | RGB + switch | Rain flag, glow | - | - |
| 4 Smoke | Local XYZ | Smooth | RGB, 255 | - | - | - |
| 5 Halo | Local XYZ | Smooth | RGB, 255 | - | - | - |
| 6 Surf sheet | Sea XYZ | - | - | Offshore, along | - | - |
| 6 Surf spray | Launch XYZ | Disc offset XY | Direction RG, seed B | -5 - size, along | - | - |
| 7 Glossy | Local XYZ | Smooth or zero | RGB + switch | Sway, glow | - | - |
| 8 Sheer | Local XYZ | Smooth or zero | RGB + switch | -, glow | - | - |
| 9 Ice | Local XYZ | Smooth or zero | RGB + switch | -, glow | - | - |
| Prints | Ground XYZ | Ground normal | - | Foot coordinates | Shape, size, birth, number | Strength, - |
| Sky | Clip XY | - | - | - | - | - |

Color alpha encodes a [light switch](src/TimeOfDay/Switchboard.cs). Values 0-126 select brightness, 128-254 select a pane with the same index plus 128, and 255 means no switch. 127 is unused. The draw tint supplies opacity. For water its RGB channels instead carry sheen, chop and rain.

Bird vertices use body lengths. Part IDs 0-3 mean body, wing, left leg and right leg. The follow weight controls head or foot motion. The flying normal combines UV1 with tangent W. Both poses use the same topology.

Flakes and surf use meters. [Flakes](src/Engine/SceneMeshes.cs) share a random triple across a particle's corners. Rain uses UV0.x = 1 and stretches along the fall direction. [Surf](src/Scenery/Surf.cs) uses UV0.x > -5 for the sheet. Spray packs its horizontal direction from [-1, 1] into [0, 1].

Prints use [PrintMesh](src/Engine/PrintMesh.cs) and [prints.vert](src/Shaders/prints.vert). UV0 is in foot lengths, size in meters and birth in seconds. A negative number marks a permanent print. [Sky](src/Shaders/sky.vert) sets its own depth.

The Debug `--check` command runs [VertexLayoutCheck](src/Tools/VertexLayoutCheck.cs) before the simulations. It compares shader constants with the C# IDs, checks switch packing, instance capacity and stride, checks a two-pose test patch and a scaled normal, and inspects each species' near, far and alternate meshes. Use `--shots` as well to check the linked shaders and GPU attributes.

## Flock and animation

[Flock](src/Flocking/Flock.cs) coordinates rest and crossings. [RoutePlanner](src/Flocking/RoutePlanner.cs) sets a route for each crossing. [Steering](src/Flocking/Steering.cs) combines separation, alignment and cohesion (Reynolds' boids) with route following and obstacle avoidance. Near the destination, [LandingCurve](src/Flocking/LandingCurve.cs) takes over so each bird reaches its assigned perch.

### Two poses in one mesh

[PosedMesh](src/Species/PosedMesh.cs) gives each point on the skin a matching point in flight. Vertex colors carry the plumage, leaving the texture and tangent slots free for the two sets of normals and the animation controls. See the [vertex layout](#vertex-layout) for the exact packing.

[BirdAnimator](src/Flocking/BirdAnimator.cs) controls the pose. In [world.vert](src/Shaders/world.vert), `poseBird` bends the flying wing at the shoulder and elbow before blending the poses. The wing has its own blend weight so it can fold after the feet have touched down. Feeding and calling use an alternate mesh.

### Instanced flock draws

[FlockBatch](src/Engine/FlockBatch.cs) groups opaque flock members by mesh and head-down state in each pass. Birds below 2.8% of the viewport height use the coarse mesh, as do all birds in shadows and reflections. A batch borrows the mesh's vertex array from the renderer. The scene cache owns its lifetime.

Each instanced draw carries up to 12 birds. `gl_InstanceID` selects seven vectors per bird from `uBirds`. Four hold the affine transform, with a spare component for the walking nod. Three carry pose, wing and foot controls. Keep the array length, stride and capacity in sync. The shader receives view-projection alone for these draws. Individual visitors still use raylib's ordinary model-view-projection path.

The Debug benchmark counts flock draws in the last camera pass of its early sample. Compare that number with the bird count to see how much batching saved. It excludes shadows, reflections and individual visitors. Frame time includes the whole scene, so fewer flock draws can have little effect when shading dominates.

## Adding a scene

Implement `Id`, `Name` and `Build(Stage stage)` on a [Scene](src/Scenes/Scene.cs) subclass and register it in `Scene.All`. Keep the ID stable because settings and command-line tools use it. [PelicanCoast](src/Scenes/PelicanCoast.cs) shows how to set lighting, shape terrain, place reusable [scenery](src/Scenery/) and assign residents.

- Register at least four perches on each of `stage.SideA` and `stage.SideB`. Scenery helpers with a `perches` argument can populate these lists. Use `WaterPerches` for swimming and `GroundPerches` for wading.
- Set `stage.Look` for fixed lighting or `stage.DayCycle` for clock-driven scenes. See [HokkaidoHours](src/Scenes/Hokkaido/HokkaidoHours.cs). `Show` supplies the clock. The simulation estimates longitude from the standard UTC offset and assumes 50 degrees N.
- `Glow` lights the object itself. A `Lamp` illuminates nearby surfaces. Group both with `stage.OnSwitch` to change them together. [Switchboard](src/TimeOfDay/Switchboard.cs) updates a small array of brightness levels so the window geometry stays on the GPU.
- For snow, mud or sand, assign `stage.Footprints`. Its softness function determines where tracks appear. `OldTrail` adds tracks that predate the scene.
- Adjust `stage.BirdSize` near people or animals. `CloseVisitors` routes birds past the camera. Use `VisitorLight` to keep them visible at night.

## Adding a bird

Define a species in [its family](src/Species/Families/). For example, a fieldfare can inherit the blackbird's defaults while overriding the head color.

```csharp
public static readonly BirdSpecies Fieldfare = Blackbird with
{
    Name = "Fieldfare",
    Latin = "Turdus pilaris",
    Plumage = Blackbird.Plumage with { Head = _ => Hex(0x8C97A3) },
};
```

Declare the base bird first. Static field order across partial class files is undefined, so each family has its own class. Avoid circular dependencies between families. Register the variant in [Birds.All](src/Species/Birds.cs) for checks and portraits, then add it to a scene's `Residents`.

Lengths are relative to body length. Compare `--portraits fieldfare.png --species fieldfare` with reference photos. Check silhouette and posture (`Pitch`) before adjusting wing shape and plumage.

| To get | Change |
|---|---|
| A long neck (crane, goose, flamingo) | `NeckRadius`, `HeadPerched`, and the bends in `NeckPerched` and `NeckFlying` |
| Pointed or broad wings | `WingFront` and `WingRear`: close together at the tip, or far apart; `WingFingers` |
| A forked, wedge-shaped or raised tail | `TailFork` above or below zero, `TailLift` |
| A hooked, thick or flat bill | `BillHook`, `BillDepth`, `BillRadius`; `BillTip` in the plumage |
| A bird that strolls and nods instead of hopping | `WalkingSpeed` in the flight style |
| A flat face like a dish (owl) | `FaceFlatness`, with an `EyeForward` of 1.2 |
| Ears, a crest, eyes that look forward | `CrestLength`, `CrestSplit`, `EyeForward` |
| A crest that is combed back (waxwing) | `CrestSweep` |
| A plume that nods over the forehead (quail) | `Topknot` |
| A pale underwing, a colored iris | `Underwing` and `EyeRing` in the plumage |
| A bill in two colors | `LowerBill` in the plumage |
| A tail so long that it hangs past the perch (macaw, parakeet) | `TailHangs`, and perches with a `Facing` |
| Couples that stay side by side in the air | `InPairs` in the flight style |
| A bill that stays thick to the end, with colored bands (puffin) | `BillTaper`, and `BillBands` in the plumage |
| A catch in the bill | `FishInBill` |
| A bird that feeds with its head upside down in the water (flamingo) | `HeadFeeding`, `NeckFeeding`, `FeedingTilt` |
| Straighter legs, or a rest on one of them | `AnkleBack`; `OnOneLeg` in the flight style |
| Birds that march in step now and then | `Marches` in the flight style, and `ParadeGrounds` in the scene |
| A bird that waddles, or lands head over heels | `Waddle` and `Clumsiness` in the flight style |
| Birds that chase each other off the best seats (gull) | `StealsSeats` in the flight style, and perches with `IsPrized` |
| A bird that throws back its head and calls | `CallsOut` in the flight style, with `HeadFeeding` as the pose |
| Long wings that stay arched while gliding | `GlideArch` in the flight style |
| Birds that sit pressed together in a row | `Huddles` in the flight style, and perches made with a `PerchRow` |
| Birds that fly in a V (goose) | `Formation.Vee` in the flight style; `FlyPast` in the flight plan gives it room |
| A bird that swims and skis (goose, duck) | `SwimmingSpeed`, `FloatHeight`, and perches from `WaterPerches` |
| Another footprint than a songbird's or a webbed one | `Print`, with a shape from `PrintShape` |
| Spectacles: a wide ring around the eye | `EyeRing` in the plumage, and `EyeRingSize` |

If `--check` reports geometry below the feet, check the tail angle and leg length first.

## Cameos and characters

Register a factory in the scene's `Cameos` property. [PelicanCyclist](src/Cameos/PelicanCyclist.cs) is one example. `flock.Scare(point)` scatters birds off their perches. Set `IsAlwaysThere` for an animal visible before the scripted action begins. `FourLegged` uses `PawPrint` for tracks. Other walkers update `Feet` with sole positions each frame.

A `PersonLook` specifies appearance independently of the walking and gesture animation.

```csharp
static readonly PersonLook Postman = PersonLook.Grandmother with
{
    Height = 1.80f,
    Roundness = 0.85f,
    Hair = Hex(0x5A3A28),
    HasBun = false,
    HasPearls = false,
    Coat = Hex(0x2F5E9E),
    Hat = null,
};
```

Assign the character a `Spot`, schedule `WalkTo` in the script and call `Update` and `Draw` each frame. See [LadyAtGingerbread](src/Cameos/Reunion/LadyAtGingerbread.cs).

## More examples

| Technique | Source |
| --- | --- |
| Interpolating cloth between ribs | [Umbrella](src/Cameos/Rain/Umbrella.cs) |
| Generating knitwear from a text pattern | [Jumper](src/Cameos/Jumper.cs) |
| Synchronized walking | [Parade](src/Flocking/Parade.cs) |
| Animating a formation without extra geometry | [MillOfStarlings](src/Cameos/MillOfStarlings.cs) |
| Buoyancy and spring motion | [FloatingBoat](src/Cameos/Honeymoon/FloatingBoat.cs) |
| Combining emissive geometry, halos and local lighting | [Neon](src/Scenery/Neon.cs) |
| Generating wakes from moving birds | [SwimmersTrace](src/Engine/SwimmersTrace.cs) |
| Scheduling rare events | [ShootingStars](src/Engine/ShootingStars.cs) |

## Memory and frame times

The following measurements came from a single hidden 2560 x 1440 window on AMD Radeon Graphics with 4x MSAA requested and VSync off. A Release test harness ran the same four scenes in order (Christmas market, autumn cottage, Frankfurt riverbank and Antarctic summer) before and after the changes. Both runs used seed 3, normal flock size, cameos off and a clock starting at 21:00 on 24 December 2026 in Central European time.

| Process memory (MiB) | Before | After |
| --- | ---: | ---: |
| Mean private memory during playback | 557 | 475 |
| Mean working set during playback | 534 | 450 |
| Highest sampled private memory including transitions | 632 | 539 |

The test used the 30-second scene setting and a 50 ms simulation step. The harness read Windows process counters after each frame. The means include frames with an active scene, including fades. The peak also includes samples taken while the screen was black. Private memory measures committed process memory, while the working set measures resident pages, including shared pages. Neither counter measures total GPU memory. Sampling can miss peaks within a frame.

The 99th percentile of playback frame time went from 10.50 to 7.79 ms in this run. This measures elapsed time around the raylib frame loop, including buffer swaps, excluding black intervals and the first frame of each scene when the renderer uploads geometry.

There is a short pause at full black. A separate test cycled through 20 transitions, timing cleanup, construction and first draw without the 1.8-second fades. The median was 103 ms. Times ranged from 42 ms to 711 ms, with Antarctic summer taking the longest. Slower machines may take longer. The window continues to process input while the worker builds the scene.

For a local check, run the Debug build with `--soak memory.txt --size 2560x1440 --seed 3`. It samples memory roughly every 100 ms and reports playback frame times and black intervals. It uses accelerated time and enables cameos, so results will differ from the controlled Release comparison.

## Debug tools

```powershell
dotnet build src\Birds3D.csproj -c Debug
.\src\bin\Debug\net10.0-windows\win-x64\Birds3D.exe --window --scene pelican-coast --cameo
```

| Option | Purpose |
| --- | --- |
| `--window [--scene ID] [--cameo]` | Run in a resizable window. Force a cameo with `--cameo`. |
| `--shots DIR --at 6,15 --seed 3 [--scene ID] [--cameo [--after 1]]` | Save PNGs at the specified seconds. `--after` counts crossings before the cameo. |
| `--size 1600x900 --zoom 4 --look x,y,z` | Set screenshot resolution, magnification and target. |
| `--portraits FILE.png [--species robin] [--size 640x520]` | Render a contact sheet. Size applies to each pose. |
| `--check FILE --minutes 10 --seeds 2 [--scene ID]` | Check vertex layouts, bird geometry, flights and disturbances without a window. |
| `--bench FILE --size 2560x1440 [--scene ID]` | Report frame times, camera-pass flock draws and the slowest sampled half-second of a cameo. |
| `--soak FILE [--size 2560x1440] [--seed 3]` | Sample memory and time frames and transitions for 45 seconds. Defaults to 320 x 180. |
| `--real-sizes` | Show animals at their real size with `--window`, `--shots` or `--check`. |
| `--wish` | Increase shooting star frequency with `--window` or `--shots`. |
| `--plane [--banner TEXT]` | Send the plane with a banner at once with `--window` or `--shots`. |
| `--time 2026-12-24T16:20` | Set Central European time for `--window`, `--shots`, `--check` or `--bench`. |
| `--day-in 60` | Advance one day in 60 seconds in windowed mode. |

The screensaver and windowed mode default to local time. Screenshots, checks and benchmarks default to 21:00 Central European time on 24 December 2026. Use the same seed, time and scene to reproduce a shot.

The application has no console. Exit code 1 indicates an exception logged to `%TEMP%\3dbirds_error.log`. Exit code 2 means `--check` found problems. A successful report ends with `ALL GOOD`.
