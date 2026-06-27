using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace StardewPoke {
  public static class BattleSpriteLoader {
    private static readonly ConcurrentDictionary<string, Texture2D> Cache = new ConcurrentDictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, Task<Texture2D>> Pending = new ConcurrentDictionary<string, Task<Texture2D>>(StringComparer.OrdinalIgnoreCase);
    private static string ResourcesDir => Path.Combine(ModEntry.Instance?.Helper?.DirectoryPath ?? "", "Resources");
    private static string BattlebacksDir => Path.Combine(ResourcesDir, "Battlebacks");
    private static Texture2D LoadFromFile(string path) {
      using var fs = File.OpenRead(path);
      return Texture2D.FromStream(Game1.graphics.GraphicsDevice, fs);
    }
    private static string ResolveFile(string dir, string charId, string species) {
      var file1 = Path.Combine(dir, $"char_{charId}.png");
      if (File.Exists(file1)) return file1;
      var file2 = Path.Combine(dir, $"{(species ?? "000").ToUpperInvariant()}.png");
      if (File.Exists(file2)) return file2;
      var file3 = Path.Combine(dir, "000.png");
      if (File.Exists(file3)) return file3;
      return null;
    }
    public static Texture2D Get(string side, string charId, string species) {
      var key = $"{side}:{charId}:{species}".ToUpperInvariant();
      if (Cache.TryGetValue(key, out var tex)) return tex;
      var dir = side.Equals("Back", StringComparison.OrdinalIgnoreCase) ? Path.Combine(ResourcesDir, "Back") : Path.Combine(ResourcesDir, "Front");
      if (!Directory.Exists(dir)) {
        ModEntry.SMonitor?.Log($"Sprite directory missing: {dir}", StardewModdingAPI.LogLevel.Warn);
        return null;
      }
      var file = ResolveFile(dir, charId, species);
      if (file == null) {
        ModEntry.SMonitor?.Log($"Sprite file missing for {charId}/{species} in {dir}", StardewModdingAPI.LogLevel.Warn);
        return null;
      }
      try {
        tex = LoadFromFile(file);
        Cache[key] = tex;
        return tex;
      } catch (Exception ex) {
        ModEntry.SMonitor?.Log($"贴图加载失败: {file}, {ex.Message}", StardewModdingAPI.LogLevel.Warn);
        return null;
      }
    }
    public static Task<Texture2D> GetAsync(string side, string charId, string species) {
      var key = $"{side}:{charId}:{species}".ToUpperInvariant();
      if (Cache.TryGetValue(key, out var t)) return Task.FromResult(t);
      return Pending.GetOrAdd(key, _ => Task.Run(() => Get(side, charId, species)));
    }
    public static Texture2D GetBattleback(string nameHint = "field_bg.png") {
      var key = $"BG:{nameHint}".ToUpperInvariant();
      if (Cache.TryGetValue(key, out var tex)) return tex;
      string file = null;
      try {
        var preferred = Path.Combine(BattlebacksDir, nameHint);
        if (File.Exists(preferred)) file = preferred;
        if (file == null) {
          foreach (var p in Directory.EnumerateFiles(BattlebacksDir, "*_bg.png")) { file = p; break; }
        }
      } catch { }
      if (file == null) return null;
      try {
        tex = LoadFromFile(file);
        Cache[key] = tex;
        return tex;
      } catch {
        return null;
      }
    }
    public static Task<Texture2D> GetBattlebackAsync(string nameHint = "field_bg.png") {
      var key = $"BG:{nameHint}".ToUpperInvariant();
      if (Cache.TryGetValue(key, out var t)) return Task.FromResult(t);
      return Pending.GetOrAdd(key, _ => Task.Run(() => GetBattleback(nameHint)));
    }
  }
}
