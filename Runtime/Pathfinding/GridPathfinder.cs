using System;
using System.Collections.Generic;

namespace WTFGames.Hephaestus.Grid
{
    /// <summary>
    /// Shortest paths and movement ranges on a <see cref="GridMap"/>, for any <see cref="IGridLayout"/>.
    /// Not thread-safe; reuses its buffers between queries, so keep one instance per map.
    /// </summary>
    public sealed class GridPathfinder
    {
        private const int Unvisited = -1;

        private readonly GridMap _map;
        private readonly int[] _costs;
        private readonly int[] _cameFrom;
        private readonly int[] _visitStamp;
        private readonly GridPriorityQueue _open = new GridPriorityQueue();
        private int _stamp;

        public GridPathfinder(GridMap map)
        {
            _map = map ?? throw new ArgumentNullException(nameof(map));
            _costs = new int[map.CellCount];
            _cameFrom = new int[map.CellCount];
            _visitStamp = new int[map.CellCount];
        }

        public GridMap Map => _map;

        /// <summary>
        /// Finds the cheapest path from <paramref name="start"/> to <paramref name="goal"/>. On success
        /// <paramref name="path"/> is filled with the steps after <paramref name="start"/>, ending with
        /// <paramref name="goal"/>, and <paramref name="totalCost"/> holds their cost.
        /// </summary>
        /// <param name="isPassable">Cells that may be entered; defaults to <see cref="GridMap.IsWalkable(GridCoord)"/>.</param>
        /// <param name="stepCost">Step costs; defaults to 1 per step.</param>
        public bool TryFindPath(GridCoord start, GridCoord goal, List<GridCoord> path, out int totalCost,
            Predicate<GridCoord> isPassable = null, GridStepCost stepCost = null)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            path.Clear();
            totalCost = 0;
            isPassable = isPassable ?? _map.IsWalkable;

            if (!_map.TryGetIndex(start, out var startIndex) || !_map.TryGetIndex(goal, out var goalIndex) ||
                !isPassable(goal))
            {
                return false;
            }

            if (startIndex == goalIndex)
            {
                return true;
            }

            BeginSearch();
            Visit(startIndex, 0, Unvisited);
            _open.Enqueue(startIndex, Heuristic(start, goal));

            var layout = _map.Layout;
            while (_open.Count > 0)
            {
                var current = _open.Dequeue();
                if (current == goalIndex)
                {
                    totalCost = _costs[goalIndex];
                    BuildPath(goalIndex, path);
                    return true;
                }

                var currentCell = _map.GetCell(current);
                for (var direction = 0; direction < layout.DirectionCount; direction++)
                {
                    var neighbour = layout.GetNeighbour(currentCell, direction);
                    if (!_map.TryGetIndex(neighbour, out var neighbourIndex) || !isPassable(neighbour))
                    {
                        continue;
                    }

                    var step = stepCost?.Invoke(currentCell, neighbour) ?? 1;
                    if (step < 0)
                    {
                        continue;
                    }

                    var cost = _costs[current] + Math.Max(step, 1);
                    if (IsVisited(neighbourIndex) && cost >= _costs[neighbourIndex])
                    {
                        continue;
                    }

                    Visit(neighbourIndex, cost, current);
                    _open.Enqueue(neighbourIndex, cost + Heuristic(neighbour, goal));
                }
            }

            return false;
        }

        /// <summary>
        /// Collects every cell reachable from <paramref name="start"/> with at most <paramref name="budget"/> cost
        /// (for example the action points left), excluding <paramref name="start"/> itself.
        /// </summary>
        /// <param name="costs">Optional: receives the cost to reach each collected cell.</param>
        public void GetReachable(GridCoord start, int budget, List<GridCoord> result,
            Dictionary<GridCoord, int> costs = null, Predicate<GridCoord> isPassable = null,
            GridStepCost stepCost = null)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            result.Clear();
            costs?.Clear();
            isPassable = isPassable ?? _map.IsWalkable;

            if (budget <= 0 || !_map.TryGetIndex(start, out var startIndex))
            {
                return;
            }

            BeginSearch();
            Visit(startIndex, 0, Unvisited);
            _open.Enqueue(startIndex, 0);

            var layout = _map.Layout;
            while (_open.Count > 0)
            {
                var current = _open.Dequeue();
                var currentCell = _map.GetCell(current);
                for (var direction = 0; direction < layout.DirectionCount; direction++)
                {
                    var neighbour = layout.GetNeighbour(currentCell, direction);
                    if (!_map.TryGetIndex(neighbour, out var neighbourIndex) || neighbourIndex == startIndex ||
                        !isPassable(neighbour))
                    {
                        continue;
                    }

                    var step = stepCost?.Invoke(currentCell, neighbour) ?? 1;
                    if (step < 0)
                    {
                        continue;
                    }

                    var cost = _costs[current] + Math.Max(step, 1);
                    if (cost > budget || (IsVisited(neighbourIndex) && cost >= _costs[neighbourIndex]))
                    {
                        continue;
                    }

                    if (!IsVisited(neighbourIndex))
                    {
                        result.Add(neighbour);
                    }

                    Visit(neighbourIndex, cost, current);
                    _open.Enqueue(neighbourIndex, cost);
                }
            }

            if (costs != null)
            {
                foreach (var cell in result)
                {
                    _map.TryGetIndex(cell, out var index);
                    costs[cell] = _costs[index];
                }
            }
        }

        private int Heuristic(GridCoord from, GridCoord goal) => _map.Layout.Distance(from, goal);

        private void BeginSearch()
        {
            _open.Clear();
            _stamp++;
            if (_stamp == int.MaxValue)
            {
                Array.Clear(_visitStamp, 0, _visitStamp.Length);
                _stamp = 1;
            }
        }

        private bool IsVisited(int index) => _visitStamp[index] == _stamp;

        private void Visit(int index, int cost, int cameFrom)
        {
            _visitStamp[index] = _stamp;
            _costs[index] = cost;
            _cameFrom[index] = cameFrom;
        }

        private void BuildPath(int goalIndex, List<GridCoord> path)
        {
            for (var index = goalIndex; _cameFrom[index] != Unvisited; index = _cameFrom[index])
            {
                path.Add(_map.GetCell(index));
            }

            path.Reverse();
        }
    }
}
