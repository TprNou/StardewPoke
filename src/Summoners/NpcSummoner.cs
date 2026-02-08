using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace StardewPoke {
  public class NpcSummoner {
    private readonly IMonitor _monitor;
    private readonly IModHelper _helper;
    private readonly Random _rng = new Random();
    private int _frameIntervalMs = 200;
    private static readonly string[] _rotateFiles =
        new[] { "AIPOM.png", "ARCEUS.png", "CELESTEELA.png", "CALYREX_1.png" };
    private static int _rotateIndex = 0;

    private readonly string _charactersDir =
        Path.Combine(ModEntry.Instance?.Helper?.DirectoryPath ?? "", "Characters");

    public NpcSummoner(IMonitor monitor, IModHelper helper) {
      _monitor = monitor;
      _helper = helper;
    }
    public void SetFrameInterval(int ms) {
      _frameIntervalMs = Math.Max(50, ms);
    }

    public NPC SummonAt(GameLocation location, Vector2 tile) {
      var pos = tile * 64f;
      var pick = LoadRandomTexture();
      Texture2D texture = pick.texture;
      string path = pick.path;
      string species = null;
      if (texture == null) {
        _monitor.Log("未找到有效行走图，使用默认游戏贴图 Characters/Abigail", LogLevel.Warn);
        texture = Game1.content.Load<Texture2D>("Characters/Abigail");
        path = "Characters/Abigail";
        species = "ABIGAIL";
      }
      int fw = Math.Max(1, texture.Width / 4);
      int fh = Math.Max(1, texture.Height / 4);

      var npc = new CustomCompanion(texture, _frameIntervalMs);
      npc.position.Value = pos;
      npc.currentLocation = location;
      npc.faceDirection(2);
      npc.Name = AssetInjection.NpcInternalId;
      npc.displayName = AssetInjection.NpcDisplayName;
      try {
        var fallback = Game1.content.Load<Texture2D>("Portraits/Abigail");
        if (fallback != null)
          npc.Portrait = fallback;
      } catch {
      }
      if (!string.IsNullOrEmpty(path))
        npc.modData["TprNou.sdv.mods.StardewPoke.Texture"] = path;
      if (species == null && !string.IsNullOrEmpty(path)) {
        var name = System.IO.Path.GetFileNameWithoutExtension(path);
        species = name?.ToUpperInvariant();
      }
      if (!string.IsNullOrEmpty(species))
        npc.modData["TprNou.sdv.mods.StardewPoke.Species"] = species;
      try {
        var level = Game1.random.Next(3, 20);
        var inst = SpeciesDex.GenerateDefault(species ?? "UNKNOWN", level);
        var json = System.Text.Json.JsonSerializer.Serialize(inst);
        npc.modData["TprNou.sdv.mods.StardewPoke.PokemonInstance"] = json;
      } catch { }
      location.addCharacter(npc);
      return npc;
    }

    private void TryReplaceSpriteTexture(NPC npc, Texture2D texture, int fw, int fh) {
      try {
        var key = AssetInjection.RegisterRuntimeTexture(texture);
        npc.Sprite.LoadTexture(key, syncTextureName: true);
        npc.Sprite.SpriteWidth = fw;
        npc.Sprite.SpriteHeight = fh;
        npc.Sprite.sourceRect = new Rectangle(0, 0, fw, fh);
      } catch (Exception ex) {
        _monitor.Log($"替换NPC行走图失败: {ex}", LogLevel.Warn);
      }
    }

    private (Texture2D texture, string path) LoadRandomTexture() {
      try {
        var name = _rotateFiles[_rotateIndex % _rotateFiles.Length];
        _rotateIndex++;
        if (ResourceCache.TryGetCharacterTexture(name, out var tex, out var path)) {
          return (tex, path);
        }
        return (ResourceCache.GetRandomCharacterTexture(), null);
      } catch (Exception ex) {
        _monitor.Log($"加载顺序行走图失败: {ex}", LogLevel.Warn);
        return (null, null);
      }
    }
  }
}
