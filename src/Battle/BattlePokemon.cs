using System;
using System.Collections.Generic;

namespace StardewPoke {
  public class StatStageChange {
    public int Attack { get; set; }
    public int Defense { get; set; }
    public int SpAttack { get; set; }
    public int SpDefense { get; set; }
    public int Speed { get; set; }
    public int Accuracy { get; set; }
    public int Evasion { get; set; }
  }
  public class BattlePokemon {
    public Pokemon OriginalPokemon { get; }
    public Pokemon EffectedPokemon { get; }
    public Action<object> PostBattleEntityOperation { get; }
    public StatStageChange StatChanges { get; } = new StatStageChange();
    public BattlePokemon(Pokemon originalPokemon, bool clone, Action<object> postBattleEntityOperation = null) {
      OriginalPokemon = originalPokemon;
      EffectedPokemon = clone ? originalPokemon.SafeCopyOf() : originalPokemon;
      PostBattleEntityOperation = postBattleEntityOperation;
    }
  }
}
