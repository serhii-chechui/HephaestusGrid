# Changelog

All notable changes to this project will be documented in this file in accordance with the [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/) guidelines.

## [1.1.0] - 2026-12-25

### Changed

- Relicensed from `GPL-3.0-or-later` to `MPL-2.0`.

### feat
- `GridCellData` asset with hand-authored blocked cells, applied by `GridSurface.CellData` to every map it builds; derive from it for game-specific cell markup.
- `GridCoord.FromVector2Int` / `ToVector2Int` for serializing coordinates.
- `GridSurface.TryGetWorldPosition` — the world position of a cell that belongs to the map.
- Editor: `GridCellPainter` scene-view brush, `GridSceneViewUtility` cell picking and drawing, and `GridCellDataSceneOverlay`, which marks blocked cells red in the scene view only.

### fix
- `GridRenderer` no longer vanishes in edit mode after a rebuild (cell data edited, undo, script reload): it redraws from the editor update loop instead of waiting for the next scene change.

## [1.0.0] - 2026-11-26

### feat
- Shape-independent grid core: `GridCoord`, `IGridLayout`, `GridMap` with walkability, `GridSurface` for world ↔ cell conversion.
- `GridPathfinder`: A* paths and movement ranges with step costs and passability predicates.
- `GridRenderer`: compute-shader instance building and a procedural shader that draw the whole grid in one draw call, with highlight layers, pulse, focus fade, camera culling, hidden blocked cells and fade in/out.
- `GridStyle` asset for the base grid and highlight layers.
