using System;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.TerrainFeatures;

namespace StardewPoke;

public class ScopedTerrainFeatureRemoval : IDisposable {
  private readonly GameLocation _location;
  private readonly Vector2 _tile;
  private readonly TerrainFeature _feature;
  public ScopedTerrainFeatureRemoval(GameLocation location, Point tile) {
    _location = location;
    _tile = tile.ToVector2();
    if (_location.terrainFeatures.TryGetValue(_tile, out _feature)) {
      _location.terrainFeatures.Remove(_tile);
    }
  }
  public void Dispose() {
    if (_feature != null) {
      _location.terrainFeatures[_tile] = _feature;
    }
  }
}
