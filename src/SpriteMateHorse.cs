using System;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Characters;

namespace StardewPoke {
  public class SpriteMateHorse : Horse {
    public SpriteMateHorse(Guid id, int tileX, int tileY) : base(id, tileX, tileY) {
      this.farmerPassesThrough = true;
      this.Name = "SpriteMate";
    }

    public override bool checkAction(Farmer who, GameLocation location) {
      return false;
    }
  }
}
