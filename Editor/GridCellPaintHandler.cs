namespace WTFGames.Hephaestus.Grid.Editor
{
    /// <summary>Applies a <see cref="GridCellPainter"/> brush to one cell. <paramref name="erase"/> is true while Shift is held.</summary>
    public delegate void GridCellPaintHandler(GridCoord cell, bool erase);
}
