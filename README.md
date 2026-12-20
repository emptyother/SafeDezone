# Safe Dezone

A Cities: Skylines II mod (game 1.7.\*) that adds a **Safe dezone** toggle to
the zoning tool options.

With it turned on, right-click dezoning in **Fill**, **Marquee** or **Paint**
mode only removes zoning from cells that are empty right now. Cells with a
building on them keep their zone, so buildings are never left standing on
unzoned cells.

![Thumbnail](Properties/Thumbnail.png)

## Usage

1. Pick any zoning tool. A **Dezone** section with the Safe dezone button shows
   up after the tool modes.
2. Click the button to turn it on (highlighted) and dezone as usual with
   right-click or right-drag. It always starts off when the game starts.
3. The preview shows the result: occupied cells keep their colour, and empty
   ones are cleared.
4. Click the button again for vanilla behaviour. The same switch is also
   available in _Options → Safe Dezone_.

"Occupied" means covered by a building lot (including buildings under
construction, abandoned buildings and signature buildings) or by a few other lot
objects such as asset stamps, using the same footprint test as the game. Empty
cells behind or between lots can still be dezoned, even though the game marks
them as unavailable for new lots.

## How it works (short)

The vanilla zoning tool writes its result into temporary copies of the zone
blocks first (preview), and `ApplyZonesSystem` copies only cells flagged
`Selected` back. Safe Dezone runs a small managed system right after those
temporary blocks are generated, plus once more just before apply. For each
selected cell that would lose its zone while it is covered by a building lot
(same footprint test as the game's `CellOccupyJobs`), it restores the zone and
clears `Selected`. No Harmony, no Burst, no save-game
data. See [DESIGN.md](DESIGN.md).

## Building

Requirements: .NET SDK 8+ (tested with 10), Node 18+, and the game installed
(references come from `Cities2_Data/Managed`). The mod is plain managed code (no
Burst, no source generators), so the Unity toolchain and post-processor are not
needed to build or run it.

```bash
dotnet build -c Release -p:SkipDeploy=false # C# + UI, copy to the local Mods folder
dotnet build -c Release -p:SkipDeploy=true  # never touch the Mods folder
dotnet test tests/SafeDezone.Tests          # unit tests for the cell rule
```

Paths default to the developer's Linux setup and can be overridden with
`-p:GamePath=…`, `-p:CSII_USERDATAPATH=…` and so on, or with the official
`CSII_*` environment variables. See [STATUS.md](STATUS.md) for what has been
verified in game, what is left to test, and the publishing steps.

## Layout

```
Code/            C# mod (Mod, Setting, locales, systems)
UI/              UI module (TypeScript/React, webpack) → SafeDezone.mjs
Properties/      PublishConfiguration.xml, Thumbnail.png, publish profiles
Art/             Thumbnail source (generated SVG)
tests/           Unit tests (net10, no Unity needed)
```

## Credits

The UI approach (resolving the vanilla `Section`/`ToolButton` components from
the module registry and extending `MouseToolOptions`) follows the pattern
popularised by Yenyang's mods (Better Bulldozer, Anarchy). The code here is
written from scratch.
