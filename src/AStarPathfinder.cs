using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Characters;
using StardewValley.TerrainFeatures;

namespace StardewPoke {
  public static class AStarPathfinder {
    private const int MaxIterations = 80;

    public static Stack<Point> FindPath(IMapInfo mapInfo, Point start, Point end,
                                        IMonitor monitor = null) {
      var openList = new List<AStarNode>();
      var closedList = new HashSet<AStarNode>();
      var startNode = new AStarNode(start);
      var endNode = new AStarNode(end);
      int iterationCount = 0;

      openList.Add(startNode);
      while (openList.Count > 0) {
        if (iterationCount > MaxIterations) {
          monitor?.Log(
              $"Pathfinding aborted after {MaxIterations} iterations.",
              LogLevel.Trace);
          AStarDebugInfo.Last = new AStarDebugInfo {
            Open = openList.Select(n => n.Position).ToList(),
            Closed = closedList.Select(n => n.Position).ToList(),
            Path = new List<Point>()
          };
          return null;
        }
        iterationCount++;

        var currentNode = openList.OrderBy(n => n.FCost).ThenBy(n => n.HCost).First();
        openList.Remove(currentNode);
        closedList.Add(currentNode);

        if (currentNode.Equals(endNode)) {
          var path = ReconstructPath(currentNode);
          AStarDebugInfo.Last = new AStarDebugInfo {
            Open = openList.Select(n => n.Position).ToList(),
            Closed = closedList.Select(n => n.Position).ToList(),
            Path = path != null ? path.ToList() : new List<Point>()
          };
          return path;
        }

        var neighbors = GetNeighbors(mapInfo, currentNode);
        foreach (var neighbor in neighbors) {
          if (closedList.Contains(neighbor))
            continue;

          int newGCost = currentNode.GCost + GetStepCost(currentNode.Position, neighbor.Position);
          if (newGCost < neighbor.GCost || !openList.Contains(neighbor)) {
            neighbor.GCost = newGCost;
            neighbor.HCost = GetManhattan(neighbor.Position, endNode.Position);
            neighbor.Parent = currentNode;

            if (!openList.Contains(neighbor))
              openList.Add(neighbor);
          }
        }
      }

      AStarDebugInfo.Last = new AStarDebugInfo {
        Open = openList.Select(n => n.Position).ToList(),
        Closed = closedList.Select(n => n.Position).ToList(),
        Path = new List<Point>()
      };
      return null;
    }

    public static Stack<Point> FindPath(GameLocation location, Point start, Point end,
                                        Character character, IMonitor monitor) {
      return FindPath(new MapInfoWrapper(location, character), start, end, monitor);
    }

    public static Point? FindClosestPassableNeighbor(IMapInfo mapInfo, Point targetTile,
                                                     Point characterTile,
                                                     ISet<Vector2> claimedSpots = null,
                                                     bool validateReachability = false,
                                                     IMonitor monitor = null) {
      var neighbors = new List<Point> {
        new Point(targetTile.X, targetTile.Y + 1),  // Down
        new Point(targetTile.X - 1, targetTile.Y),  // Left
        new Point(targetTile.X + 1, targetTile.Y),  // Right
        new Point(targetTile.X, targetTile.Y - 1)   // Up
      };

      var validNeighbors = neighbors.Where(p => mapInfo.IsTilePassable(p));

      if (claimedSpots != null) {
        validNeighbors = validNeighbors.Where(p => !claimedSpots.Contains(p.ToVector2()));
      }

      if (validateReachability) {
        validNeighbors = validNeighbors.Where(p => {
          if (IsPathUnobstructed(mapInfo, characterTile, p))
            return true;
          var path = FindPath(mapInfo, characterTile, p, monitor);
          return path != null && path.Count > 0;
        });
      }

      return validNeighbors
          .OrderBy(p => Vector2.DistanceSquared(p.ToVector2(), characterTile.ToVector2()))
          .Cast<Point?>()
          .FirstOrDefault();
    }

    public static Point? FindClosestPassableNeighbor(GameLocation location, Point targetTile,
                                                     Character character,
                                                     ISet<Vector2> claimedSpots = null,
                                                     bool validateReachability = false,
                                                     IMonitor monitor = null) {
      using (new ScopedTerrainFeatureRemoval(location, targetTile)) {
        return FindClosestPassableNeighbor(new MapInfoWrapper(location, character), targetTile,
                                           character.TilePoint, claimedSpots, validateReachability,
                                           monitor);
      }
    }

    private static Stack<Point> ReconstructPath(AStarNode endNode) {
      var path = new Stack<Point>();
      var currentNode = endNode;
      while (currentNode != null) {
        path.Push(currentNode.Position);
        currentNode = currentNode.Parent;
      }
      return path;
    }

    private static List<AStarNode> GetNeighbors(IMapInfo mapInfo, AStarNode node) {
      var neighbors = new List<AStarNode>();
      Point currentPos = node.Position;

      for (int x = -1; x <= 1; x++) {
        for (int y = -1; y <= 1; y++) {
          if (x == 0 && y == 0)
            continue;

          Point neighborPos = new Point(currentPos.X + x, currentPos.Y + y);

          if (x != 0 && y != 0) {
            if (!mapInfo.IsTilePassable(new Point(currentPos.X + x, currentPos.Y)) ||
                !mapInfo.IsTilePassable(new Point(currentPos.X, currentPos.Y + y))) {
              continue;
            }
          }

          if (mapInfo.IsTilePassable(neighborPos)) {
            neighbors.Add(new AStarNode(neighborPos));
          }
        }
      }

      return neighbors;
    }

    public static bool IsTilePassableForFollower(GameLocation location, Point tile,
                                                 Character character) {
      if (location.objects.TryGetValue(tile.ToVector2(), out var obj) && !obj.isPassable())
        return false;

      if (location.terrainFeatures.TryGetValue(tile.ToVector2(), out var feature) &&
          !feature.isPassable(character))
        return false;

      var buildingLayer = location.Map.GetLayer("Buildings");
      if (buildingLayer != null && tile.X >= 0 && tile.Y >= 0 &&
          tile.X < buildingLayer.LayerWidth && tile.Y < buildingLayer.LayerHeight) {
        if (buildingLayer.Tiles[tile.X, tile.Y] != null) {
          string passableProperty =
              location.doesTileHaveProperty(tile.X, tile.Y, "Passable", "Buildings");
          if (passableProperty == null ||
              !passableProperty.Equals("T", StringComparison.OrdinalIgnoreCase))
            return false;
        }
      }

      string backPassableProperty =
          location.doesTileHaveProperty(tile.X, tile.Y, "Passable", "Back");
      if (backPassableProperty != null &&
          backPassableProperty.Equals("F", StringComparison.OrdinalIgnoreCase))
        return false;

      return true;
    }

    private static int GetManhattan(Point a, Point b) {
      int dx = Math.Abs(a.X - b.X);
      int dy = Math.Abs(a.Y - b.Y);
      return (dx + dy) * 10;
    }
    private static int GetStepCost(Point a, Point b) {
      int dx = Math.Abs(a.X - b.X);
      int dy = Math.Abs(a.Y - b.Y);
      if (dx == 1 && dy == 1)
        return 14;
      return 10;
    }

    public static bool IsPathUnobstructed(IMapInfo mapInfo, Point startTile, Point endTile) {
      Vector2 startPixels = startTile.ToVector2() * 64f + new Vector2(32, 32);
      Vector2 endPixels = endTile.ToVector2() * 64f + new Vector2(32, 32);

      Vector2 direction = endPixels - startPixels;
      float distance = direction.Length();
      if (distance == 0)
        return true;
      direction.Normalize();

      for (float i = 0; i < distance; i += 16f) {
        Vector2 currentPixelPos = startPixels + direction * i;
        Point currentTile = new Point((int)currentPixelPos.X / 64, (int)currentPixelPos.Y / 64);

        if (!mapInfo.IsTilePassable(currentTile)) {
          if (currentTile != startTile)
            return false;
        }
      }

      return true;
    }

    public static bool IsPathUnobstructed(GameLocation location, Point startTile, Point endTile,
                                          Character character) {
      return IsPathUnobstructed(new MapInfoWrapper(location, character), startTile, endTile);
    }

    public static bool IsDirectPathFullyPassable(IMapInfo mapInfo, Point start, Point end) {
      int dx = Math.Abs(end.X - start.X);
      int dy = Math.Abs(end.Y - start.Y);
      int sx = start.X < end.X ? 1 : -1;
      int sy = start.Y < end.Y ? 1 : -1;
      int err = dx - dy;

      int x = start.X;
      int y = start.Y;

      while (true) {
        Point currentTile = new Point(x, y);

        if (!mapInfo.IsTilePassable(currentTile))
          return false;

        if (x == end.X && y == end.Y)
          break;

        int e2 = 2 * err;
        if (e2 > -dy) {
          err -= dy;
          x += sx;
        }
        if (e2 < dx) {
          err += dx;
          y += sy;
        }
      }

      return true;
    }

    public static bool IsDirectPathFullyPassable(GameLocation location, Point start, Point end,
                                                 Character character) {
      return IsDirectPathFullyPassable(new MapInfoWrapper(location, character), start, end);
    }
  }
  public class AStarDebugInfo {
    public List<Point> Open { get; set; }
    public List<Point> Closed { get; set; }
    public List<Point> Path { get; set; }
    public static AStarDebugInfo Last { get; set; }
  }
}
