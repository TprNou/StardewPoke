using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System;
using System.Linq;
using StardewValley;
using StardewValley.Monsters;
using StardewValley.Pathfinding;

namespace StardewPoke;

public class FollowerManager {
  private NPC _npc;
  private int _stuckTicks;
  private Vector2 _lastPos;
  private int _tick;
  private Stack<Point> _path;
  private int _currentMoveDirection = -1;
  private Point? _lastTargetTile;
  private int _settleTicks;
  private readonly Queue<Point> _leaderTrail = new Queue<Point>();
  private bool _usingTrail;

  public void Clear() {
    if (_npc != null)
      _npc.controller = null;
    _npc = null;
    _stuckTicks = 0;
    _lastPos = Vector2.Zero;
    _path = null;
    _currentMoveDirection = -1;
    _tick = 0;
    _lastTargetTile = null;
    _settleTicks = 0;
  }

  public void Update(Farmer player) {
    _tick++;
    bool isSlowTick = (_tick % 10) == 0;
    RecordLeaderPoint(player);
    if (_npc == null || _npc.currentLocation != player.currentLocation) {
      _npc = FindNearestFollower(player);
      _stuckTicks = 0;
      _lastPos = _npc != null ? _npc.Position : Vector2.Zero;
      if (_npc != null)
        ConfigureNpcForFollowing(_npc);
      _usingTrail = true;
    }
    if (_npc == null)
      return;

    if (_npc.currentLocation != player.currentLocation) {
      _usingTrail = true;
    }

    UpdateSpeed(player);

    float distPixels = Vector2.Distance(_npc.Position, player.Position);
    if (distPixels > 64f * 20f) {
      _usingTrail = true;
    }

    GenerateAndFollowPath(player, isSlowTick);

    if ((_path == null || _path.Count == 0) && (_npc.isMoving() || _currentMoveDirection != -1)) {
      _npc.Halt();
      _currentMoveDirection = -1;
    }

    if (_settleTicks > 0) {
      _settleTicks--;
    }

    if (_stuckTicks > 20) {
      WarpBesidePlayer(player);
      _path?.Clear();
      _currentMoveDirection = -1;
      _stuckTicks = 0;
      return;
    }

    _lastPos = _npc.Position;
  }
  private void GenerateAndFollowPath(Farmer player, bool isSlowTick) {
    var location = player.currentLocation;
    Point targetTile;
    if (_usingTrail && _leaderTrail.Count > 0) {
      targetTile = _leaderTrail.Peek();
      if (player.currentLocation != _npc.currentLocation) {
        WarpBesidePlayer(player);
      }
    } else {
      var ideal = GetIdealFollowTile(player);
      targetTile = ideal ?? player.Tile.ToPoint();
    }
    if (_settleTicks > 0 && _lastTargetTile.HasValue && _lastTargetTile.Value == targetTile) {
      return;
    }
    if (!AStarPathfinder.IsTilePassableForFollower(location, targetTile, _npc)) {
      var neighbor = AStarPathfinder.FindClosestPassableNeighbor(location, targetTile, _npc, null,
                                                                 false, null);
      targetTile = neighbor ?? player.Tile.ToPoint();
    }
    var targetCenter = targetTile.ToVector2() * 64f + new Vector2(32, 32);
    var npcCenter = _npc.getStandingPosition();
    if (Vector2.Distance(npcCenter, targetCenter) <= 48f) {
      _npc.Halt();
      _path = null;
      _currentMoveDirection = -1;
      _lastTargetTile = targetTile;
      _settleTicks = 10;
      return;
    }
    var npcTile = _npc.Tile.ToPoint();
    if (isSlowTick || _path == null || _path.Count == 0) {
      Stack<Point> newPath = null;
      if (AStarPathfinder.IsPathUnobstructed(location, npcTile, targetTile, _npc)) {
        newPath = new Stack<Point>();
        newPath.Push(targetTile);
      } else {
        newPath = AStarPathfinder.FindPath(location, npcTile, targetTile, _npc, null);
        if (newPath != null && newPath.Count > 0 && newPath.Peek() == npcTile) {
          newPath.Pop();
        }
      }

      if (newPath != null && newPath.Count > 0) {
        _path = newPath;
        _stuckTicks = 0;
        _currentMoveDirection = -1;
        _lastTargetTile = targetTile;
      } else {
        _stuckTicks++;
      }
    }

    if (_path != null && _path.Count > 0) {
      ExecutePathMovement(location);
    }
    if (_usingTrail) {
      var npcTile2 = _npc.Tile.ToPoint();
      if (npcTile2 == targetTile && _leaderTrail.Count > 0) {
        _leaderTrail.Dequeue();
      }
      if (_leaderTrail.Count == 0) {
        _usingTrail = false;
      }
    }
  }

  private void ExecutePathMovement(GameLocation location) {
    if (_path == null || _path.Count == 0) {
      _npc.Halt();
      _currentMoveDirection = -1;
      return;
    }
    var startTile = _npc.Tile.ToPoint();
    Point targetNode = _path.Peek();
    if (_path.Count > 1) {
      var pathList = _path.ToList();
      for (int i = pathList.Count - 2; i >= 0; i--) {
        var candidate = pathList[i];
        if (AStarPathfinder.IsPathUnobstructed(location, startTile, candidate, _npc)) {
          if (AStarPathfinder.IsDirectPathFullyPassable(location, startTile, candidate, _npc)) {
            targetNode = candidate;
          } else {
            break;
          }
        } else {
          break;
        }
      }
    }

    var targetCenter = targetNode.ToVector2() * 64f + new Vector2(32, 32);
    var npcCenter = _npc.getStandingPosition();

    if (_currentMoveDirection == -1) {
      var directionVector = targetCenter - npcCenter;
      if (Math.Abs(directionVector.X) > Math.Abs(directionVector.Y)) {
        _currentMoveDirection = directionVector.X > 0 ? 1 : 3;
      } else {
        _currentMoveDirection = directionVector.Y > 0 ? 2 : 0;
      }
    }

    _npc.faceDirection(_currentMoveDirection);
    bool isSummoned = _npc != null && _npc.modData.ContainsKey(EntityDataKey);
    if (isSummoned) {
      int step = (int)((Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 100) % 4);
      int row = _currentMoveDirection switch {
        0 => 2,  // Up: third row
        1 => 1,  // Right: second row
        2 => 0,  // Down: first row
        3 => 3,  // Left: fourth row
        _ => 0
      };
      var sprite = _npc.Sprite;
      int fw = sprite.SpriteWidth;
      int fh = sprite.SpriteHeight;
      // int frame = row * 4 + step;
      // _npc.Sprite.currentFrame = frame;
      sprite.sourceRect = new Rectangle(step * fw, row * fh, fw, fh);
      _npc.flip = false;
    } else {
      _npc.animateInFacingDirection(Game1.currentGameTime);
    }
    var v = Utility.getVelocityTowardPoint(npcCenter, targetCenter, _npc.speed);
    _npc.position.Value += v;

    if (Vector2.Distance(npcCenter, targetCenter) <= _npc.speed) {
      while (_path.Count > 0 && _path.Peek() != targetNode) {
        _path.Pop();
      }
      if (_path.Count > 0) {
        _path.Pop();
      }
      _currentMoveDirection = -1;
      if (_path.Count == 0) {
        _npc.Halt();
      }
    }
  }

  private const string EntityDataKey = "TprNou.sdv.mods.StardewPoke.Entity";

  public NPC GetCurrentFollower() {
    return _npc;
  }

  private NPC FindNearestFollower(Farmer player) {
    var location = player.currentLocation;
    NPC best = null;
    float bestDist = float.MaxValue;
    foreach (var npc in location.characters) {
      if (npc == null)
        continue;
      if (npc is Monster)
        continue;
      if (npc.IsInvisible)
        continue;
      if (!npc.modData.ContainsKey(EntityDataKey))
        continue;
      float d = Vector2.Distance(npc.Position, player.Position);
      if (d < bestDist) {
        best = npc;
        bestDist = d;
      }
    }
    return best;
  }

  private void WarpBesidePlayer(Farmer player) {
    var behind = GetIdealFollowTile(player) ?? player.Tile.ToPoint();
    var tile = behind.ToVector2();
    _npc.controller = null;
    _npc.position.Value = tile * 64f;
    _npc.currentLocation = player.currentLocation;
    ConfigureNpcForFollowing(_npc);
  }
  private void RecordLeaderPoint(Farmer player) {
    var p = player.Tile.ToPoint();
    if (_leaderTrail.Count == 0 || _leaderTrail.LastOrDefault() != p) {
      _leaderTrail.Enqueue(p);
      while (_leaderTrail.Count > 10) {
        _leaderTrail.Dequeue();
      }
    }
  }

  private void UpdateSpeed(Farmer player) {
    float distanceToTarget = Vector2.Distance(_npc.Tile, player.Tile);
    float playerMove = player.getMovementSpeed();
    int baseNpcSpeed = Math.Max(1, (int)playerMove);

    bool isCatchingUp = _path != null && _path.Count > 0;
    if (isCatchingUp) {
      int taskSpeed = (int)playerMove + 1;
      _npc.speed = Math.Max(2, taskSpeed);
      return;
    }

    if (distanceToTarget > 5f)
      _npc.speed = baseNpcSpeed + 2;
    else if (distanceToTarget < 2.8f)
      _npc.speed = Math.Max(1, baseNpcSpeed - 1);
    else
      _npc.speed = baseNpcSpeed;
  }

  private Point? GetIdealFollowTile(Farmer player) {
    var p = player.Tile.ToPoint();
    int f = player.FacingDirection;
    Point behind, side1, side2, behind2;
    switch (f) {
      case 0:
        behind = new Point(p.X, p.Y + 1);
        side1 = new Point(p.X - 1, p.Y);
        side2 = new Point(p.X + 1, p.Y);
        behind2 = new Point(p.X, p.Y + 2);
        break;
      case 1:
        behind = new Point(p.X - 1, p.Y);
        side1 = new Point(p.X, p.Y - 1);
        side2 = new Point(p.X, p.Y + 1);
        behind2 = new Point(p.X - 2, p.Y);
        break;
      case 2:
        behind = new Point(p.X, p.Y - 1);
        side1 = new Point(p.X + 1, p.Y);
        side2 = new Point(p.X - 1, p.Y);
        behind2 = new Point(p.X, p.Y - 2);
        break;
      default:
        behind = new Point(p.X + 1, p.Y);
        side1 = new Point(p.X, p.Y + 1);
        side2 = new Point(p.X, p.Y - 1);
        behind2 = new Point(p.X + 2, p.Y);
        break;
    }
    var loc = player.currentLocation;
    if (AStarPathfinder.IsTilePassableForFollower(loc, behind, _npc))
      return behind;
    if (AStarPathfinder.IsTilePassableForFollower(loc, behind2, _npc))
      return behind2;
    if (AStarPathfinder.IsTilePassableForFollower(loc, side1, _npc))
      return side1;
    if (AStarPathfinder.IsTilePassableForFollower(loc, side2, _npc))
      return side2;
    var neighbor = AStarPathfinder.FindClosestPassableNeighbor(loc, p, _npc, null, false, null);
    return neighbor;
  }

  private void ConfigureNpcForFollowing(NPC npc) {
    npc.farmerPassesThrough = true;
    npc.Halt();
    npc.controller = null;
    npc.temporaryController = null;
    npc.DirectionsToNewLocation = null;
    npc.IsWalkingInSquare = false;
  }
}
