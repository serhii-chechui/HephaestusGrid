# Changelog

All notable changes to this project will be documented in this file in accordance with the [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/) guidelines.

## [Unreleased]

### Changed

- Relicensed from `GPL-3.0-or-later` to `MPL-2.0`.

## [1.0.0] - 2026-11-26

### feat
- Shape-independent grid core: `GridCoord`, `IGridLayout`, `GridMap` with walkability, `GridSurface` for world ↔ cell conversion.
- `GridPathfinder`: A* paths and movement ranges with step costs and passability predicates.
- `GridRenderer`: compute-shader instance building and a procedural shader that draw the whole grid in one draw call, with highlight layers, pulse, focus fade, camera culling, hidden blocked cells and fade in/out.
- `GridStyle` asset for the base grid and highlight layers.
