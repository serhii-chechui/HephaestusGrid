namespace WTFGames.Hephaestus.Grid
{
    /// <summary>
    /// Cost of stepping from <paramref name="from"/> to its neighbour <paramref name="to"/>. Must be at least 1;
    /// return a negative value to forbid the step.
    /// </summary>
    public delegate int GridStepCost(GridCoord from, GridCoord to);
}
