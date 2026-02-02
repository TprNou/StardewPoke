using Microsoft.Xna.Framework;

namespace StardewPoke;

public interface IMapInfo {
  bool IsTilePassable(Point tile);
}
