using System;
using System.Collections.Generic;
using System.Linq;

namespace StardewPoke {
  public class Move {
    public string Name { get; set; }
    public PokeType Type { get; set; }
    public int Power { get; set; }
    public bool IsSpecial { get; set; }
    public int MaxPP { get; set; } = 20;
    public int CurrentPP { get; set; } = 20;
  }
  public class Ability {
    public string Name { get; set; }
  }
  public class Nature {
    public string Name { get; set; }
    public string Increase { get; set; }
    public string Decrease { get; set; }
  }
  public class IVs {
    public int HP { get; set; }
    public int Attack { get; set; }
    public int Defense { get; set; }
    public int SpAttack { get; set; }
    public int SpDefense { get; set; }
    public int Speed { get; set; }
  }
  public class EVs {
    public int HP { get; set; }
    public int Attack { get; set; }
    public int Defense { get; set; }
    public int SpAttack { get; set; }
    public int SpDefense { get; set; }
    public int Speed { get; set; }
  }
  public class PokemonSpecies {
    public string Name { get; set; }
    public PokeType Type1 { get; set; }
    public PokeType? Type2 { get; set; }
    public int BaseHP { get; set; }
    public int BaseAttack { get; set; }
    public int BaseDefense { get; set; }
    public int BaseSpAttack { get; set; }
    public int BaseSpDefense { get; set; }
    public int BaseSpeed { get; set; }
    public List<string> Learnset { get; set; } = new List<string>();
    public List<string> AbilityPool { get; set; } = new List<string>();
  }
  public class MoveSet {
    public List<Move> Moves { get; } = new List<Move>();
  }
  public class Pokemon {
    public PokemonSpecies Species { get; set; }
    public int Level { get; set; }
    public string Gender { get; set; }
    public string Status { get; set; }
    public string BallType { get; set; }
    public IVs IVs { get; set; } = new IVs();
    public EVs EVs { get; set; } = new EVs();
    public Nature Nature { get; set; }
    public MoveSet MoveSet { get; set; } = new MoveSet();
    public Ability Ability { get; set; }
    public int CurrentHealth { get; set; }
    public int MaxHealth { get; set; }
    public Guid Id { get; set; } = Guid.NewGuid();
    public Pokemon SafeCopyOf() {
      var copy = new Pokemon {
        Species = Species,
        Level = Level,
        IVs = new IVs {
          HP = IVs.HP, Attack = IVs.Attack, Defense = IVs.Defense, SpAttack = IVs.SpAttack, SpDefense = IVs.SpDefense, Speed = IVs.Speed
        },
        EVs = new EVs {
          HP = EVs.HP, Attack = EVs.Attack, Defense = EVs.Defense, SpAttack = EVs.SpAttack, SpDefense = EVs.SpDefense, Speed = EVs.Speed
        },
        Nature = Nature,
        Ability = Ability,
        CurrentHealth = CurrentHealth,
        MaxHealth = MaxHealth
      };
      foreach (var m in MoveSet.Moves) {
        copy.MoveSet.Moves.Add(new Move { Name = m.Name, Type = m.Type, Power = m.Power, IsSpecial = m.IsSpecial, MaxPP = m.MaxPP, CurrentPP = m.CurrentPP });
      }
      return copy;
    }
  }
  public static class Catalogs {
    public static readonly Dictionary<string, Move> Moves = new Dictionary<string, Move>(StringComparer.OrdinalIgnoreCase) {
      ["tackle"] = new Move { Name = "Tackle", Type = PokeType.Normal, Power = 40, IsSpecial = false },
      ["thundershock"] = new Move { Name = "ThunderShock", Type = PokeType.Electric, Power = 40, IsSpecial = true },
      ["ember"] = new Move { Name = "Ember", Type = PokeType.Fire, Power = 40, IsSpecial = true },
      ["watergun"] = new Move { Name = "Water Gun", Type = PokeType.Water, Power = 40, IsSpecial = true },
      ["vinewhip"] = new Move { Name = "Vine Whip", Type = PokeType.Grass, Power = 45, IsSpecial = false },
      ["quickattack"] = new Move { Name = "Quick Attack", Type = PokeType.Normal, Power = 40, IsSpecial = false },
      ["spark"] = new Move { Name = "Spark", Type = PokeType.Electric, Power = 65, IsSpecial = false }
    };
    public static readonly Dictionary<string, PokemonSpecies> Species = new Dictionary<string, PokemonSpecies>(StringComparer.OrdinalIgnoreCase) {
      ["Pikachu"] = new PokemonSpecies {
        Name = "Pikachu", Type1 = PokeType.Electric,
        BaseHP = 35, BaseAttack = 55, BaseDefense = 40, BaseSpAttack = 50, BaseSpDefense = 50, BaseSpeed = 90,
        Learnset = new List<string> { "thundershock", "quickattack", "spark", "tackle" },
        AbilityPool = new List<string> { "Static", "Lightning Rod" }
      },
      ["Charmander"] = new PokemonSpecies {
        Name = "Charmander", Type1 = PokeType.Fire,
        BaseHP = 39, BaseAttack = 52, BaseDefense = 43, BaseSpAttack = 60, BaseSpDefense = 50, BaseSpeed = 65,
        Learnset = new List<string> { "ember", "tackle", "quickattack" },
        AbilityPool = new List<string> { "Blaze", "Solar Power" }
      }
    };
    public static readonly List<Nature> Natures = new List<Nature> {
      new Nature { Name = "Timid", Increase = "Speed", Decrease = "Attack" },
      new Nature { Name = "Modest", Increase = "SpAttack", Decrease = "Attack" },
      new Nature { Name = "Adamant", Increase = "Attack", Decrease = "SpAttack" },
      new Nature { Name = "Jolly", Increase = "Speed", Decrease = "SpAttack" }
    };
  }
  public static class PokemonFactory {
    public static Pokemon Create(string speciesName, int level, Random rng = null) {
      rng ??= new Random();
      var sp = Catalogs.Species[speciesName];
      var p = new Pokemon {
        Species = sp,
        Level = level,
        Gender = rng.NextDouble() < 0.5 ? "M" : "F",
        IVs = new IVs {
          HP = rng.Next(0, 32), Attack = rng.Next(0, 32), Defense = rng.Next(0, 32), SpAttack = rng.Next(0, 32), SpDefense = rng.Next(0, 32), Speed = rng.Next(0, 32)
        },
        EVs = new EVs(),
        Nature = Catalogs.Natures[rng.Next(Catalogs.Natures.Count)],
        Ability = new Ability { Name = sp.AbilityPool[rng.Next(sp.AbilityPool.Count)] }
      };
      var moves = sp.Learnset.Take(4).Select(id => Catalogs.Moves[id]).ToList();
      p.MoveSet.Moves.AddRange(moves);
      p.MaxHealth = CalculateStat(sp.BaseHP, p.IVs.HP, p.EVs.HP, level, true);
      p.CurrentHealth = p.MaxHealth;
      return p;
    }
    public static int CalculateStat(int baseStat, int iv, int ev, int lvl, bool isHP = false) {
      if (isHP) {
        return (int)Math.Floor(((2 * baseStat + iv + ev / 4.0) * lvl) / 100.0) + lvl + 10;
      }
      var n = ((2 * baseStat + iv + ev / 4.0) * lvl) / 100.0 + 5;
      return (int)Math.Floor(n);
    }
  }
}
