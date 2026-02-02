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
    private readonly Random _rng = new Random();

    private readonly string _charactersDir =
        Path.Combine(@"d:\WorkSpace\StardewPoke\src", "Characters");

    public NpcSummoner(IMonitor monitor) {
      _monitor = monitor;
    }

    public NPC SummonAt(GameLocation location, Vector2 tile) {
      var pos = tile * 64f;
      var texture = LoadRandomTexture();
      if (texture == null) {
        _monitor.Log("未找到有效行走图，使用默认游戏贴图 Characters/Abigail", LogLevel.Warn);
        texture = Game1.content.Load<Texture2D>("Characters/Abigail");
      }
      int fw = Math.Max(1, texture.Width / 4);
      int fh = Math.Max(1, texture.Height / 4);

      var npc = Game1.getCharacterFromName(AssetInjection.NpcInternalId);
      if (npc == null) {
        _monitor.Log(
            "NPC 资产未就绪：请确保 Content Patcher 包已安装，且 Portraits/Characters 资产存在。",
            LogLevel.Warn);
        return null;
      }
      npc.position.Value = pos;
      npc.currentLocation = location;
      npc.Name = AssetInjection.NpcInternalId;
      npc.farmerPassesThrough = true;
      npc.speed = 2;
      npc.faceDirection(2);

      var key = AssetInjection.RegisterRuntimeTexture(texture);
      npc.Sprite.LoadTexture(key, syncTextureName: true);
      npc.Sprite.SpriteWidth = fw;
      npc.Sprite.SpriteHeight = fh;
      npc.Sprite.sourceRect = new Rectangle(0, 0, fw, fh);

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

    private Texture2D LoadRandomTexture() {
      try {
        if (!Directory.Exists(_charactersDir))
          return null;
        var files = Directory.EnumerateFiles(_charactersDir)
                        .Where(p => p.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                                    p.EndsWith(".xnb", StringComparison.OrdinalIgnoreCase))
                        .ToList();
        if (files.Count == 0)
          return null;
        var pick = files[_rng.Next(files.Count)];
        if (pick.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) {
          using var fs = File.OpenRead(pick);
          return Texture2D.FromStream(Game1.graphics.GraphicsDevice, fs);
        } else {
          var dir = Path.GetDirectoryName(pick);
          var name = Path.GetFileNameWithoutExtension(pick);
          using var cm = new LocalizedContentManager(Game1.content.ServiceProvider, dir);
          return cm.Load<Texture2D>(name);
        }
      } catch (Exception ex) {
        _monitor.Log($"加载随机行走图失败: {ex}", LogLevel.Warn);
        return null;
      }
    }
  }
}
