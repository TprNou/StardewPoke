using System;
using System.Collections.Generic;
using System.Linq;

namespace StardewPoke {
  public enum BattleGameType { Singles, Doubles }
  public class BattleTeam {
    public List<BattlePokemon> Members { get; } = new List<BattlePokemon>();
    public int[] ActiveIndexes { get; set; } = new[] { 0 };
    public bool HasAlive() {
      return Members.Any(m => m.EffectedPokemon.CurrentHealth > 0);
    }
    public IEnumerable<BattlePokemon> Active() {
      foreach (var i in ActiveIndexes) {
        if (i >= 0 && i < Members.Count) yield return Members[i];
      }
    }
  }
  public class PlayerBattleActor {
    public string Id { get; }
    public BattleTeam Team { get; }
    public PlayerBattleActor(string id, BattleTeam team) { Id = id; Team = team; }
  }
  public class Battle {
    public BattleGameType GameType { get; }
    public PlayerBattleActor Side1 { get; }
    public PlayerBattleActor Side2 { get; }
    private readonly Random _rng = new Random();
    public Battle(BattleGameType type, PlayerBattleActor side1, PlayerBattleActor side2) {
      GameType = type;
      Side1 = side1;
      Side2 = side2;
      if (type == BattleGameType.Doubles) {
        Side1.Team.ActiveIndexes = new[] { 0, Math.Min(1, Side1.Team.Members.Count - 1) };
        Side2.Team.ActiveIndexes = new[] { 0, Math.Min(1, Side2.Team.Members.Count - 1) };
      }
    }
    public void UseMove(BattlePokemon attacker, BattlePokemon defender, Move move) {
      if (attacker.EffectedPokemon.CurrentHealth <= 0) return;
      if (move.CurrentPP <= 0) return;
      var atkStat = move.IsSpecial ? PokemonFactory.CalculateStat(attacker.EffectedPokemon.Species.BaseSpAttack, attacker.EffectedPokemon.IVs.SpAttack, attacker.EffectedPokemon.EVs.SpAttack, attacker.EffectedPokemon.Level) :
                                     PokemonFactory.CalculateStat(attacker.EffectedPokemon.Species.BaseAttack, attacker.EffectedPokemon.IVs.Attack, attacker.EffectedPokemon.EVs.Attack, attacker.EffectedPokemon.Level);
      var defStat = move.IsSpecial ? PokemonFactory.CalculateStat(defender.EffectedPokemon.Species.BaseSpDefense, defender.EffectedPokemon.IVs.SpDefense, defender.EffectedPokemon.EVs.SpDefense, defender.EffectedPokemon.Level) :
                                     PokemonFactory.CalculateStat(defender.EffectedPokemon.Species.BaseDefense, defender.EffectedPokemon.IVs.Defense, defender.EffectedPokemon.EVs.Defense, defender.EffectedPokemon.Level);
      int level = attacker.EffectedPokemon.Level;
      double baseDamage = (((2 * level / 5.0 + 2) * move.Power * atkStat / Math.Max(1, defStat)) / 50.0) + 2;
      double stab = (attacker.EffectedPokemon.Species.Type1 == move.Type || attacker.EffectedPokemon.Species.Type2 == move.Type) ? 1.5 : 1.0;
      double rand = _rng.Next(85, 101) / 100.0;
      int damage = Math.Max(1, (int)Math.Floor(baseDamage * stab * rand));
      defender.EffectedPokemon.CurrentHealth = Math.Max(0, defender.EffectedPokemon.CurrentHealth - damage);
      move.CurrentPP = Math.Max(0, move.CurrentPP - 1);
    }
    public void Switch(BattleTeam team, int activeSlot, int toIndex) {
      if (toIndex < 0 || toIndex >= team.Members.Count) return;
      if (team.Members[toIndex].EffectedPokemon.CurrentHealth <= 0) return;
      var newActives = (int[])team.ActiveIndexes.Clone();
      newActives[activeSlot] = toIndex;
      team.ActiveIndexes = newActives;
    }
    public bool IsOver() {
      return !Side1.Team.HasAlive() || !Side2.Team.HasAlive();
    }
  }
  public static class BattleBuilder {
    public static Battle Pvp1v1(List<Pokemon> p1, List<Pokemon> p2, bool cloneParties = true, bool healFirst = true, BattleGameType type = BattleGameType.Singles) {
      var t1 = new BattleTeam();
      foreach (var pk in p1) {
        var c = cloneParties ? pk.SafeCopyOf() : pk;
        if (healFirst) { c.CurrentHealth = c.MaxHealth; }
        t1.Members.Add(new BattlePokemon(c, false));
      }
      var t2 = new BattleTeam();
      foreach (var pk in p2) {
        var c = pk.SafeCopyOf();
        if (healFirst) { c.CurrentHealth = c.MaxHealth; }
        t2.Members.Add(new BattlePokemon(c, false));
      }
      var a1 = new PlayerBattleActor("p1", t1);
      var a2 = new PlayerBattleActor("p2", t2);
      return new Battle(type, a1, a2);
    }
  }
}
