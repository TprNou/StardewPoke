using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Characters;

namespace StardewPoke;

public class MapInfoWrapper : IMapInfo {
  private readonly GameLocation _location;
  private readonly Character _character;
  public MapInfoWrapper(GameLocation location, Character character) {
    _location = location;
    _character = character;
  }
  public bool IsTilePassable(Point tile) {
    return AStarPathfinder.IsTilePassableForFollower(_location, tile, _character);
  }
}
