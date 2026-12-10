# Wrench.API

The `Wrench.Api` package: the core API that every [Wrench](https://github.com/ProjectZomboid-Wrench/Wrench) mod
compiles against. Wrench lets you write Project Zomboid mods in .NET; see the main repository for how it works.

Most mods also reference [Wrench.Game.Java](https://github.com/ProjectZomboid-Wrench/Wrench.Game.Java) and
[Wrench.Game.Lua](https://github.com/ProjectZomboid-Wrench/Wrench.Game.Lua) for typed access to the game's classes.

## What's in it

| Folder | Contents |
|---|---|
| `Mods/` | `ModInstance`, the base class of every mod, and `ModLog`. |
| `Events/` | `LuaEvents` (the name of every Lua event PZ fires, generated), `LuaEventArgs`, and `LuaEventBatch` for events that fire in floods. |
| `Lua/` | `LuaApi`: PZ's Lua state (globals, tables, functions, calls) and `LuaException`. |
| `Game/` | `GameObject`, a handle to a Java object, and `GameObjectBatch` for bulk calls over many objects in one crossing. |
| `Constants/` | `SandboxValues` (generated from the game's sandbox options) and `ZomboidMaps`. |
| `Internal/` | Contracts implemented by Wrench.Host. Not for mods. |

A mod is a class that derives from `ModInstance`. Wrench creates one instance of it and calls `OnLoad` once:

```csharp
using Wrench;

public sealed class Hello : ModInstance
{
    public override void OnLoad()
    {
        RegisterLuaEvent(LuaEvents.OnGameStart, () => Log.Info("Game started"));
        RegisterLuaEventBatch(LuaEvents.LoadGridsquare, batch => { /* one call per chunk, not per square */ });
        PatchLua(() => { /* replace or wrap Lua functions; re-run each time PZ reloads its Lua */ });
    }
}
```

Reference the package with `ExcludeAssets="runtime"`. Wrench.Host provides it at runtime, and a mod must not ship its
own copy:

```xml
<PackageReference Include="Wrench.Api" Version="0.1.1" ExcludeAssets="runtime" />
```

## Packaging a mod

The package brings a build step (`build/Wrench.PzMod.targets`, imported into any project that references the
package). It lays out the mod as a regular PZ mod after each build. Set `PZModId` in the project:

```xml
<PZModId>MyMod</PZModId>
```

and put the mod's files in `mod/`:

```
mod/
  42/mod.info        must contain id=MyMod and dotnet=dotnet/<assembly>.dll, and should contain require=\Wrench
  common/...         translations, scripts, textures...
```

The build writes `bin/.../pzmod/MyMod/`, ready to copy into `~/Zomboid/mods/` or upload to the Workshop. Your assembly
and its dependencies go into `42/dotnet/`; the Wrench packages are left out. `PZModSource` and `PZModVersionFolder`
change the source folder (default `mod/`) and the version folder (default `42`).

## Building

You need the .NET SDK pinned in `global.json`.

```sh
dotnet pack
```

The package goes to `../packages/` (next to this checkout), which the other Wrench repositories restore from. Set
`WrenchPackages` to use a different folder.

## Regenerating after a game update

```sh
dotnet run tools/GenerateLuaEvents.cs -- /path/to/projectzomboid.jar <game version>
dotnet run tools/GenerateSandboxValues.cs -- /path/to/projectzomboid <game version>
```

These rewrite `Events/Generated/LuaEvents.g.cs` and `Constants/Generated/SandboxValues.g.cs`. Sandbox option names and
summaries come from the game's English labels; to override one, edit `tools/sandboxvalues/overlay.yml`.

## License

LGPL 2.1; see [LICENSE](LICENSE).
