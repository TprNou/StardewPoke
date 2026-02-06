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
        Path.Combine(@"d:\WorkSpace\StardewPoke\src", "Characters");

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
      if (texture == null) {
        _monitor.Log("未找到有效行走图，使用默认游戏贴图 Characters/Abigail", LogLevel.Warn);
        texture = Game1.content.Load<Texture2D>("Characters/Abigail");
        path = "Characters/Abigail";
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
        if (!Directory.Exists(_charactersDir))
          return (null, null);
        var name = _rotateFiles[_rotateIndex % _rotateFiles.Length];
        _rotateIndex++;
        var pick = Directory.EnumerateFiles(_charactersDir)
                       .FirstOrDefault(p => string.Equals(Path.GetFileName(p), name,
                                                          StringComparison.OrdinalIgnoreCase));
        if (pick == null)
          return (null, null);
        if (pick.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) {
          using var fs = File.OpenRead(pick);
          return (Texture2D.FromStream(Game1.graphics.GraphicsDevice, fs), pick);
        } else {
          var dir = Path.GetDirectoryName(pick);
          var assetName = Path.GetFileNameWithoutExtension(pick);
          using var cm = new LocalizedContentManager(Game1.content.ServiceProvider, dir);
          return (cm.Load<Texture2D>(assetName), pick);
        }
      } catch (Exception ex) {
        _monitor.Log($"加载顺序行走图失败: {ex}", LogLevel.Warn);
        return (null, null);
      }
    }
  }
}
