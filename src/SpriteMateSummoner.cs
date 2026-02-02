using System;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Characters;

namespace StardewPoke {
  public class SpriteMateSummoner {
    private readonly IMonitor _monitor;
    private readonly Random _rng = new Random();
    private readonly string _charactersDir =
        Path.Combine(@"d:\WorkSpace\StardewPoke\src", "Characters");
    private const string DataKey = "TprNou.sdv.mods.StardewPoke.Entity";

    public SpriteMateSummoner(IMonitor monitor) {
      _monitor = monitor;
    }

    public Horse SummonAt(GameLocation location, Vector2 tile) {
      var posTile = tile;
      Guid id = Guid.NewGuid();
      var horse = new SpriteMateHorse(id, (int)posTile.X, (int)posTile.Y);
      horse.ownerId.Value = 0;
      horse.farmerPassesThrough = true;
      horse.position.Value = posTile * 64f;
      horse.currentLocation = location;
      horse.modData[DataKey] = "summoned";

      var texture = LoadRandomTexture();
      if (texture == null) {
        _monitor.Log("未找到有效行走图，使用默认Tractor纹理", LogLevel.Warn);
        texture = Game1.content.Load<Texture2D>("Mods/Pathoschild.TractorMod/Tractor");
      }
      int fw = Math.Max(1, texture.Width / 4);
      int fh = Math.Max(1, texture.Height / 4);
      var assetKey = AssetInjection.RegisterRuntimeTexture(texture);
      horse.Sprite.LoadTexture(assetKey, syncTextureName: true);
      horse.Sprite.SpriteWidth = fw;
      horse.Sprite.SpriteHeight = fh;
      horse.Sprite.sourceRect = new Rectangle(0, 0, fw, fh);

      location.addCharacter(horse);
      return horse;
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
