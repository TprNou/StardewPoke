using System;
using System.Collections.Generic;
using System.IO;
using StardewModdingAPI;
using StardewValley;

namespace StardewPoke {
  public class PokemonStorageManager {
    private readonly IModHelper _helper;
    private SaveRootData _data;
    private const string SaveKey = "StardewPoke.SaveData";
    public PokemonStorageManager(IModHelper helper) {
      _helper = helper;
    }
    public void Load() {
      _data = _helper.Data.ReadSaveData<SaveRootData>(SaveKey) ?? new SaveRootData { SaveId = Game1.uniqueIDForThisGame + "" };
    }
    public void Save() {
      if (_data == null)
        _data = new SaveRootData { SaveId = Game1.uniqueIDForThisGame + "" };
      _helper.Data.WriteSaveData(SaveKey, _data);
    }
    public PlayerPartyData GetParty(Farmer who) {
      EnsureLoaded();
      long id = who.UniqueMultiplayerID;
      if (!_data.Parties.TryGetValue(id, out var party)) {
        party = new PlayerPartyData();
        _data.Parties[id] = party;
      }
      return party;
    }
    public PCStorageData GetPC(Farmer who) {
      EnsureLoaded();
      long id = who.UniqueMultiplayerID;
      if (!_data.PCs.TryGetValue(id, out var pc)) {
        pc = new PCStorageData();
        _data.PCs[id] = pc;
      }
      return pc;
    }
    public bool TryAddToParty(Farmer who, PokemonInstance p) {
      var party = GetParty(who);
      if (party.Party.Count >= party.MaxSize)
        return false;
      party.Party.Add(p);
      return true;
    }
    public void AddToPC(Farmer who, PokemonInstance p) {
      var pc = GetPC(who);
      pc.Stored.Add(p);
    }
    public void Backup() {
      EnsureLoaded();
      string relativePath = Path.Combine("backups", $"{Game1.uniqueIDForThisGame}.json");
      _helper.Data.WriteJsonFile(relativePath.Replace('\\', '/'), _data);
    }
    public bool RestoreLatest() {
      string relativePath = Path.Combine("backups", $"{Game1.uniqueIDForThisGame}.json").Replace('\\', '/');
      var loaded = _helper.Data.ReadJsonFile<SaveRootData>(relativePath);
      if (loaded == null)
        return false;
      _data = loaded;
      Save();
      return true;
    }
    private void EnsureLoaded() {
      if (_data == null)
        Load();
    }
  }
}
