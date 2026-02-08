using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace StardewPoke {
  public static class ResourceCache {
    private static readonly Dictionary<string, Texture2D> CharacterTextures = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, string> CharacterPaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, Texture2D> Portraits = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
    private static Texture2D StatusesTex;
    private static Texture2D TypesTex;
    private static readonly Dictionary<string, Texture2D> BallIcons = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, int> TypeIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) {
      ["NORMAL"]=0, ["Normal"]=0, ["普通"]=0,
      ["FIGHT"]=1, ["Fighting"]=1, ["格斗"]=1,
      ["FLYING"]=2, ["Flying"]=2, ["飞行"]=2,
      ["POISON"]=3, ["Poison"]=3, ["毒"]=3,
      ["GROUND"]=4, ["Ground"]=4, ["地面"]=4,
      ["ROCK"]=5, ["Rock"]=5, ["岩石"]=5,
      ["BUG"]=6, ["Bug"]=6, ["虫"]=6,
      ["GHOST"]=7, ["Ghost"]=7, ["幽灵"]=7,
      ["STEEL"]=8, ["Steel"]=8, ["钢"]=8,
      ["???"]=9, ["？？？"]=9, ["无"]=9,
      ["FIRE"]=10, ["Fire"]=10, ["火"]=10,
      ["WATER"]=11, ["Water"]=11, ["水"]=11,
      ["GRASS"]=12, ["Grass"]=12, ["草"]=12,
      ["ELECTRIC"]=13, ["Electric"]=13, ["电"]=13,
      ["PSYCHIC"]=14, ["Psychic"]=14, ["超能力"]=14,
      ["ICE"]=15, ["Ice"]=15, ["冰"]=15,
      ["DRAGON"]=16, ["Dragon"]=16, ["龙"]=16,
      ["DARK"]=17, ["Dark"]=17, ["恶"]=17,
      ["FAIRY"]=18, ["Fairy"]=18, ["妖精"]=18
    };
    private static readonly Dictionary<string, int> StatusIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) {
      ["psn"]=0,["tox"]=1,["brn"]=2,["par"]=3,["slp"]=4,["frz"]=5
    };
    public static void Preload(IModHelper helper) {
      var baseDir = helper?.DirectoryPath ?? "";
      var srcDir = Path.Combine(baseDir);
      TryLoadCharacters(Path.Combine(srcDir, "Characters"));
      TryLoadPortraits(Path.Combine(srcDir, "Resources", "Front"));
      TryLoadUI(Path.Combine(srcDir, "Resources", "UI", "statuses.png"),
                Path.Combine(srcDir, "Resources", "UI", "types.png"));
      TryLoadBallIcons(Path.Combine(srcDir, "Resources", "UI"));
    }
    private static void TryLoadCharacters(string dir) {
      try {
        if (!Directory.Exists(dir)) return;
        foreach (var p in Directory.EnumerateFiles(dir)) {
          if (p.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) {
            using var fs = File.OpenRead(p);
            var tex = Texture2D.FromStream(Game1.graphics.GraphicsDevice, fs);
            var name = Path.GetFileName(p);
            CharacterTextures[name] = tex;
            CharacterPaths[name] = p;
          } else if (p.EndsWith(".xnb", StringComparison.OrdinalIgnoreCase)) {
            var baseDir = Path.GetDirectoryName(p);
            var assetName = Path.GetFileNameWithoutExtension(p);
            using var cm = new LocalizedContentManager(Game1.content.ServiceProvider, baseDir);
            var tex = cm.Load<Texture2D>(assetName);
            var name = Path.GetFileName(p);
            CharacterTextures[name] = tex;
            CharacterPaths[name] = p;
          }
        }
      } catch { }
    }
    private static void TryLoadPortraits(string dir) {
      try {
        if (!Directory.Exists(dir)) return;
        foreach (var p in Directory.EnumerateFiles(dir)) {
          if (!p.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;
          using var fs = File.OpenRead(p);
          var tex = Texture2D.FromStream(Game1.graphics.GraphicsDevice, fs);
          var name = Path.GetFileNameWithoutExtension(p);
          Portraits[name] = tex;
        }
      } catch { }
    }
    private static void TryLoadUI(string statusesPath, string typesPath) {
      try {
        if (File.Exists(statusesPath)) {
          using var fs = File.OpenRead(statusesPath);
          StatusesTex = Texture2D.FromStream(Game1.graphics.GraphicsDevice, fs);
        }
      } catch { }
      try {
        if (File.Exists(typesPath)) {
          using var fs = File.OpenRead(typesPath);
          TypesTex = Texture2D.FromStream(Game1.graphics.GraphicsDevice, fs);
        }
      } catch { }
    }
    private static void TryLoadBallIcons(string dir) {
      try {
        if (!Directory.Exists(dir)) return;
        foreach (var p in Directory.EnumerateFiles(dir, "*.png")) {
          var name = Path.GetFileName(p);
          if (string.Equals(name, "statuses.png", StringComparison.OrdinalIgnoreCase)) continue;
          if (string.Equals(name, "types.png", StringComparison.OrdinalIgnoreCase)) continue;
          using var fs = File.OpenRead(p);
          var tex = Texture2D.FromStream(Game1.graphics.GraphicsDevice, fs);
          var key = Path.GetFileNameWithoutExtension(p).ToUpperInvariant();
          BallIcons[key] = tex;
        }
      } catch { }
    }
    public static bool TryGetCharacterTexture(string name, out Texture2D tex, out string path) {
      tex = null; path = null;
      if (name == null) return false;
      if (CharacterTextures.TryGetValue(name, out tex)) {
        CharacterPaths.TryGetValue(name, out path);
        return true;
      }
      return false;
    }
    public static Texture2D GetRandomCharacterTexture() {
      foreach (var kv in CharacterTextures) {
        return kv.Value;
      }
      return null;
    }
    public static Texture2D GetPortrait(string species) {
      if (string.IsNullOrEmpty(species)) return null;
      Portraits.TryGetValue(species, out var tex);
      return tex;
    }
    public static Texture2D GetStatusesTexture() => StatusesTex;
    public static Texture2D GetTypesTexture() => TypesTex;
    public static Texture2D GetBallIconTexture(string ballType) {
      var key = NormalizeBallName(ballType);
      if (key == null) return null;
      BallIcons.TryGetValue(key, out var tex);
      return tex;
    }
    private static string NormalizeBallName(string s) {
      if (string.IsNullOrEmpty(s)) return null;
      var up = s.ToUpperInvariant().Replace(" ", "");
      return up;
    }
    public static Microsoft.Xna.Framework.Rectangle GetStatusRect(string status) {
      var tex = StatusesTex;
      if (tex == null) return Microsoft.Xna.Framework.Rectangle.Empty;
      int idx = StatusIndex.TryGetValue(status ?? "", out var i) ? i : -1;
      if (idx < 0) return Microsoft.Xna.Framework.Rectangle.Empty;
      int w = tex.Height;
      return new Microsoft.Xna.Framework.Rectangle(idx * w, 0, w, tex.Height);
    }
    public static Microsoft.Xna.Framework.Rectangle GetTypeRect(string type) {
      var tex = TypesTex;
      if (tex == null) return Microsoft.Xna.Framework.Rectangle.Empty;
      int idx = TypeIndex.TryGetValue(type ?? "", out var i) ? i : -1;
      if (idx < 0) return Microsoft.Xna.Framework.Rectangle.Empty;
      int count = 19;
      int iconH = tex.Height / count;
      return new Microsoft.Xna.Framework.Rectangle(0, idx * iconH, tex.Width, iconH);
    }
  }
}
