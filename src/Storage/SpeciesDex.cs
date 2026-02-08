using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.ClearScript.V8;

namespace StardewPoke {
  public class SpeciesDexEntry {
    public string Species { get; set; }
    public string Type1 { get; set; }
    public string Type2 { get; set; }
    public StatBlock BaseStats { get; set; } = new StatBlock();
    public List<string> DefaultMoves { get; set; } = new List<string>();
  }
  public static class SpeciesDex {
    private static readonly Dictionary<string, SpeciesDexEntry> _dexFallback = new(StringComparer.OrdinalIgnoreCase) {
      ["PIKACHU"] = new SpeciesDexEntry {
        Species = "PIKACHU",
        Type1 = "Electric",
        Type2 = null,
        BaseStats = new StatBlock { HP = 35, Attack = 55, Defense = 40, SpAttack = 50, SpDefense = 50, Speed = 90 },
        DefaultMoves = new List<string> { "Thunderbolt", "Quick Attack", "Iron Tail", "Protect" }
      },
      ["CHARMANDER"] = new SpeciesDexEntry {
        Species = "CHARMANDER",
        Type1 = "Fire",
        Type2 = null,
        BaseStats = new StatBlock { HP = 39, Attack = 52, Defense = 43, SpAttack = 60, SpDefense = 50, Speed = 65 },
        DefaultMoves = new List<string> { "Ember", "Scratch", "SmokeScreen", "Protect" }
      },
      ["EEVEE"] = new SpeciesDexEntry {
        Species = "EEVEE",
        Type1 = "Normal",
        Type2 = null,
        BaseStats = new StatBlock { HP = 55, Attack = 55, Defense = 50, SpAttack = 45, SpDefense = 65, Speed = 55 },
        DefaultMoves = new List<string> { "Quick Attack", "Bite", "Sand Attack", "Baby-Doll Eyes" }
      }
    };
    private static Dictionary<string, SpeciesDexEntry> _dex = new(StringComparer.OrdinalIgnoreCase);
    private static bool _loaded;
    private static readonly object _lock = new object();
    private static string NormalizeKey(string species) {
      if (string.IsNullOrWhiteSpace(species)) return null;
      species = species.Trim();
      species = species.Replace(" ", "").Replace("-", "").Replace(".", "").Replace("'", "");
      species = species.ToLowerInvariant();
      return species;
    }
    private static void EnsureLoaded() {
      if (_loaded) return;
      lock (_lock) {
        if (_loaded) return;
        try {
          var root = @"d:\WorkSpace\StardewPoke\tools\showdown\data";
          var dexPath = Path.Combine(root, "pokedex.js");
          var learnsetsPath = Path.Combine(root, "learnsets.js");
          if (!File.Exists(dexPath)) {
            _dex = new Dictionary<string, SpeciesDexEntry>(_dexFallback, StringComparer.OrdinalIgnoreCase);
            _loaded = true;
            return;
          }
          using var engine = new V8ScriptEngine();
          engine.Execute("var module = {exports:{}}; var exports = {};");
          engine.Execute(File.ReadAllText(dexPath));
          engine.Execute("var PokedexData = module.exports.Pokedex;");
          // load learnsets in the same engine
          engine.Execute("var module = {exports:{}}; var exports = {};");
          engine.Execute(File.ReadAllText(learnsetsPath));
          engine.Execute("var LearnsetsData = module.exports.Learnsets;");
          // get keys
          var keys = (IEnumerable<object>)engine.Evaluate("Object.keys(PokedexData)");
          foreach (var kobj in keys) {
            var key = kobj?.ToString();
            if (string.IsNullOrEmpty(key)) continue;
            dynamic e = engine.Evaluate($"PokedexData['{key}']");
            if (e == null) continue;
            string name = (string)e.name ?? key;
            List<string> types = new List<string>();
            try {
              foreach (var t in (IEnumerable<object>)engine.Evaluate($"PokedexData['{key}'].types")) {
                types.Add(t?.ToString());
              }
            } catch { }
            dynamic bs = e.baseStats;
            var entry = new SpeciesDexEntry {
              Species = name.ToUpperInvariant(),
              Type1 = types.Count > 0 ? types[0] : "Normal",
              Type2 = types.Count > 1 ? types[1] : null,
              BaseStats = new StatBlock {
                HP = Convert.ToInt32(bs.hp),
                Attack = Convert.ToInt32(bs.atk),
                Defense = Convert.ToInt32(bs.def),
                SpAttack = Convert.ToInt32(bs.spa),
                SpDefense = Convert.ToInt32(bs.spd),
                Speed = Convert.ToInt32(bs.spe)
              }
            };
            // default moves: pick first 4 from learnset keys
            try {
              dynamic lsNode = engine.Evaluate($"LearnsetsData['{key}']");
              List<string> moves = new List<string>();
              if (lsNode != null && lsNode.learnset != null) {
                var moveKeys = (IEnumerable<object>)engine.Evaluate($"Object.keys(LearnsetsData['{key}'].learnset)");
                int count = 0;
                foreach (var mk in moveKeys) {
                  var mname = mk?.ToString();
                  if (!string.IsNullOrEmpty(mname)) {
                    moves.Add(ToTitleCase(mname.Replace("-", " ")));
                    count++;
                    if (count >= 4) break;
                  }
                }
              }
              if (moves.Count == 0) {
                moves.AddRange(new[] { "Tackle", "Growl", "Quick Attack", "Protect" });
              }
              entry.DefaultMoves = moves;
            } catch {
              entry.DefaultMoves = new List<string> { "Tackle", "Growl", "Quick Attack", "Protect" };
            }
            _dex[name] = entry;
            _dex[key.ToUpperInvariant()] = entry;
          }
          _loaded = true;
        } catch {
          _dex = new Dictionary<string, SpeciesDexEntry>(_dexFallback, StringComparer.OrdinalIgnoreCase);
          _loaded = true;
        }
      }
    }
    private static string ToTitleCase(string s) {
      if (string.IsNullOrEmpty(s)) return s;
      var parts = s.Split(' ');
      for (int i = 0; i < parts.Length; i++) {
        if (parts[i].Length == 0) continue;
        parts[i] = char.ToUpper(parts[i][0]) + (parts[i].Length > 1 ? parts[i].Substring(1).ToLowerInvariant() : "");
      }
      return string.Join(" ", parts);
    }
    public static SpeciesDexEntry Get(string species) {
      if (species == null) return null;
      EnsureLoaded();
      _dex.TryGetValue(species, out var entry);
      return entry;
    }
    public static PokemonInstance GenerateDefault(string species, int level) {
      var rng = new Random();
      var entry = Get(species) ?? new SpeciesDexEntry {
        Species = species,
        Type1 = "Normal",
        Type2 = null,
        BaseStats = new StatBlock { HP = 50, Attack = 50, Defense = 50, SpAttack = 50, SpDefense = 50, Speed = 50 },
        DefaultMoves = new List<string> { "Tackle", "Growl", "Quick Attack", "Protect" }
      };
      var iv = new StatBlock {
        HP = rng.Next(0, 32), Attack = rng.Next(0, 32), Defense = rng.Next(0, 32),
        SpAttack = rng.Next(0, 32), SpDefense = rng.Next(0, 32), Speed = rng.Next(0, 32)
      };
      var ev = new StatBlock {
        HP = rng.Next(0, 252), Attack = rng.Next(0, 252), Defense = rng.Next(0, 252),
        SpAttack = rng.Next(0, 252), SpDefense = rng.Next(0, 252), Speed = rng.Next(0, 252)
      };
      var moves = new List<MoveData>();
      foreach (var m in entry.DefaultMoves) {
        moves.Add(new MoveData { Name = m, PP = 20 });
      }
      var p = new PokemonInstance {
        Id = Guid.NewGuid(),
        Species = entry.Species,
        Level = Math.Max(1, level),
        Experience = 0,
        Type1 = entry.Type1,
        Type2 = entry.Type2,
        MaxHP = (int)Math.Floor((2 * entry.BaseStats.HP + iv.HP + Math.Floor(ev.HP / 4.0)) * Math.Max(1, level) / 100.0) + Math.Max(1, level) + 10,
        CurrentHP = 0,
        Status = null,
        BallType = "Pokeball",
        IVs = iv,
        EVs = ev,
        Moves = moves,
        Nature = "Serious",
        Gender = "M"
      };
      p.CurrentHP = p.MaxHP;
      return p;
    }
  }
}
