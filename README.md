# Hephaestus Grid

Hephaestus Grid is a part of the Hephaestus framework. It is the shape-independent core of a tactical grid:
cell maps, pathfinding and a GPU renderer that draws the whole grid (outlines, fills, highlights) with **one
compute dispatch and one draw call** per frame, whatever the number of cells.

The package knows nothing about the shape of a cell. A grid kind (hex, square, ...) is a separate package that
implements `IGridLayout` and a `GridSurface` subclass — see
[Hephaestus Grid Hex](https://github.com/serhii-chechui/HephaestusGridHex).

## Features

- `IGridLayout` — the only contract a grid kind implements: cell ↔ local position, cell polygon, neighbours, distance.
- `GridMap` — a finite set of cells with walkability, dense indices and local bounds.
- `GridPathfinder` — A* paths and movement ranges (`GetReachable`) with optional step costs and passability.
- `GridSurface` — places a map in the scene (the transform's local XY plane) and converts world ↔ cell.
- `GridRenderer` — one draw call for any grid:
  - a compute shader resolves each cell's style (base grid, up to 31 highlight layers, pulse, focus fade,
    orthographic camera culling, hidden blocked cells) into an instance buffer;
  - a procedural shader builds every cell polygon (fill + inset outline) from `SV_VertexID`;
  - the draw goes through a hidden `MeshRenderer`, so it obeys sorting layers like a sprite (URP 2D, URP, built-in);
  - `Show()` / `Hide()` fade the grid; a hidden grid costs neither a dispatch nor a draw call.
- `GridStyle` — a ScriptableObject with the base outline and the highlight layers (reachable, path, target, cursor, ...).

## Installation

Add the WTFGames registry and the package to `Packages/manifest.json`:

```json
{
  "scopedRegistries": [
    {
      "name": "WTFGames",
      "url": "https://upm.wtfgames.com.ua/",
      "scopes": ["com.wtfgames.hephaestus"]
    }
  ],
  "dependencies": {
    "com.wtfgames.hephaestus.grid": "1.0.0"
  }
}
```

## Usage

1. Add a grid kind's surface (for example `HexGridSurface`) and a `GridRenderer` to a GameObject. The grid lies
   in the object's local XY plane.
2. Create a style via *Create → Hephaestus → Grid → Grid Style* and assign it (a default style is used otherwise).
3. Pick the renderer's sorting layer and order so the grid is drawn above the floor and below characters.

```csharp
var map = surface.Map;
var pathfinder = new GridPathfinder(map);

// Movement range for 6 action points, shown on highlight layer 0.
var reachable = new List<GridCoord>();
pathfinder.GetReachable(surface.WorldToCell(player.position), 6, reachable);
gridRenderer.SetHighlights(0, reachable);

// Path to the cell under the cursor on layer 1.
var path = new List<GridCoord>();
if (surface.TryGetCell(cursorWorld, out var target) &&
    pathfinder.TryFindPath(surface.WorldToCell(player.position), target, path, out var cost))
{
    gridRenderer.SetHighlights(1, path);
}

// Occupied cells.
map.SetBlocked(enemyCell, true);
```

When a cell is in several highlight layers, the layer with the highest index wins. A `GridSurface` rebuilds its
map when its settings change; listen to `GridSurface.Rebuilt` and recreate pathfinders that hold the old map.

### Level data

Walls, pits and props that never move are authored once per level in a `GridCellData` asset
(*Create → Hephaestus → Grid → Grid Cell Data*) assigned to `GridSurface.CellData`: every map the surface builds gets
those cells blocked, and editing the asset rebuilds the map. In the editor, blocked cells are marked red in the scene
view only (`GridCellDataSceneOverlay`). Derive from `GridCellData` to keep game-specific markup (exits, spawn cells) in
the same asset; build a painting tool on `GridCellPainter` and `GridSceneViewUtility`, and draw your markup from
`GridCellDataSceneOverlay.DrawingSurface`.

## Implementing a grid kind

Implement `IGridLayout` (corners must form a convex polygon in a consistent winding order) and derive from
`GridSurface`:

```csharp
public sealed class MyGridSurface : GridSurface
{
    protected override IGridLayout CreateLayout() => new MyLayout(...);
    protected override IEnumerable<GridCoord> CreateCells(IGridLayout layout) => ...;
}
```

Rendering, pathfinding and highlights then work without further code.

## Requirements

- Unity 2022.3 or newer.
- Compute shader support (`SystemInfo.supportsComputeShaders`): Metal, Vulkan, D3D11+, OpenGL ES 3.1+. On devices
  without it the renderer logs a warning and draws nothing; the map and pathfinding still work.

## License

Copyright (C) 2026-2026 Serhii Chechui (WTFGames).

Hephaestus Grid is free software: you can redistribute it and/or modify it under the terms of the GNU General
Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option)
any later version (`GPL-3.0-or-later`). See [LICENSE.md](LICENSE.md) for the full text.
