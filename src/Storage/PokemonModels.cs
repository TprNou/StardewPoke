using System;
using System.Collections.Generic;

namespace StardewPoke {
  public class StatBlock {
    public int HP { get; set; }
    public int Attack { get; set; }
    public int Defense { get; set; }
    public int SpAttack { get; set; }
    public int SpDefense { get; set; }
    public int Speed { get; set; }
  }
  public class MoveData {
    public string Name { get; set; }
    public int PP { get; set; }
  }
  public class PokemonInstance {
    public Guid Id { get; set; }
    public string Species { get; set; }
    public int Level { get; set; }
    public long Experience { get; set; }
    public string Type1 { get; set; }
    public string Type2 { get; set; }
    public int MaxHP { get; set; }
    public int CurrentHP { get; set; }
    public string Status { get; set; }
    public string BallType { get; set; }
    public StatBlock IVs { get; set; } = new StatBlock();
    public StatBlock EVs { get; set; } = new StatBlock();
    public List<MoveData> Moves { get; set; } = new List<MoveData>();
    public string Nature { get; set; }
    public string Gender { get; set; }
  }
  public class PlayerPartyData {
    public List<PokemonInstance> Party { get; set; } = new List<PokemonInstance>();
    public int MaxSize { get; set; } = 6;
  }
  public class PCStorageData {
    public List<PokemonInstance> Stored { get; set; } = new List<PokemonInstance>();
  }
  public class SaveRootData {
    public Dictionary<long, PlayerPartyData> Parties { get; set; } = new Dictionary<long, PlayerPartyData>();
    public Dictionary<long, PCStorageData> PCs { get; set; } = new Dictionary<long, PCStorageData>();
    public string SaveId { get; set; }
  }
}
