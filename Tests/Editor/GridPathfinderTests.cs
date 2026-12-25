using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WTFGames.Hephaestus.Grid.Tests
{
    public sealed class GridPathfinderTests
    {
        private static GridMap CreateMap(int width, int height)
        {
            var cells = new List<GridCoord>();
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    cells.Add(new GridCoord(x, y));
                }
            }

            return new GridMap(new SquareTestLayout(), cells);
        }

        [Test]
        public void TryFindPath_OpenGrid_ReturnsShortestPath()
        {
            var pathfinder = new GridPathfinder(CreateMap(5, 5));
            var path = new List<GridCoord>();

            Assert.IsTrue(pathfinder.TryFindPath(new GridCoord(0, 0), new GridCoord(4, 2), path, out var cost));
            Assert.AreEqual(6, cost);
            Assert.AreEqual(6, path.Count);
            Assert.AreEqual(new GridCoord(4, 2), path[path.Count - 1]);
        }

        [Test]
        public void TryFindPath_GoesAroundBlockedCells()
        {
            var map = CreateMap(5, 3);
            map.SetBlocked(new GridCoord(2, 0), true);
            map.SetBlocked(new GridCoord(2, 1), true);
            var pathfinder = new GridPathfinder(map);
            var path = new List<GridCoord>();

            Assert.IsTrue(pathfinder.TryFindPath(new GridCoord(0, 0), new GridCoord(4, 0), path, out var cost));
            Assert.AreEqual(8, cost);
            CollectionAssert.DoesNotContain(path, new GridCoord(2, 0));
            CollectionAssert.DoesNotContain(path, new GridCoord(2, 1));
        }

        [Test]
        public void TryFindPath_WalledOff_ReturnsFalse()
        {
            var map = CreateMap(3, 3);
            for (var y = 0; y < 3; y++)
            {
                map.SetBlocked(new GridCoord(1, y), true);
            }

            var path = new List<GridCoord>();
            Assert.IsFalse(new GridPathfinder(map).TryFindPath(new GridCoord(0, 0), new GridCoord(2, 2), path, out _));
            Assert.IsEmpty(path);
        }

        [Test]
        public void TryFindPath_UsesStepCost()
        {
            var pathfinder = new GridPathfinder(CreateMap(3, 2));
            var path = new List<GridCoord>();

            // Row 0 is expensive, so the path detours over row 1.
            int Cost(GridCoord from, GridCoord to) => to.Y == 0 ? 10 : 1;

            Assert.IsTrue(pathfinder.TryFindPath(new GridCoord(0, 0), new GridCoord(2, 0), path, out var cost,
                stepCost: Cost));
            Assert.AreEqual(13, cost);
            Assert.AreEqual(new GridCoord(0, 1), path[0]);
        }

        [Test]
        public void GetReachable_RespectsBudget()
        {
            var pathfinder = new GridPathfinder(CreateMap(7, 7));
            var reachable = new List<GridCoord>();
            var costs = new Dictionary<GridCoord, int>();

            pathfinder.GetReachable(new GridCoord(3, 3), 2, reachable, costs);

            // Manhattan diamond of radius 2 without the center: 12 cells.
            Assert.AreEqual(12, reachable.Count);
            CollectionAssert.DoesNotContain(reachable, new GridCoord(3, 3));
            Assert.AreEqual(2, costs[new GridCoord(5, 3)]);
        }

        [Test]
        public void Inset_KeepsConstantEdgeDistance()
        {
            var corners = new Vector2[4];
            new SquareTestLayout().GetCorners(corners);
            var inner = new Vector2[4];

            GridPolygonUtility.Inset(corners, 4, 0.1f, inner);

            Assert.AreEqual(-0.4f, inner[0].x, 1e-4f);
            Assert.AreEqual(-0.4f, inner[0].y, 1e-4f);
            Assert.AreEqual(0.4f, inner[2].x, 1e-4f);
        }

        [Test]
        public void GridMap_IgnoresDuplicatesAndComputesBounds()
        {
            var map = new GridMap(new SquareTestLayout(), new[] { new GridCoord(0, 0), new GridCoord(0, 0), new GridCoord(2, 1) });

            Assert.AreEqual(2, map.CellCount);
            Assert.AreEqual(new Rect(-0.5f, -0.5f, 3f, 2f), map.LocalBounds);
        }
    }
}
