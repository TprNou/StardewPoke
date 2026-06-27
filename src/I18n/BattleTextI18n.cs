using System.Collections.Generic;
using System.IO;
using StardewModdingAPI;

namespace StardewPoke.I18n {
  public class BattleTextI18n {
    private readonly IModHelper _helper;
    private readonly IMonitor _monitor;
    private readonly Dictionary<string, BattleText> _cache = new();

    public BattleTextI18n(IModHelper helper, IMonitor monitor) {
      _helper = helper;
      _monitor = monitor;
    }

    public BattleText Get(string lang) {
      if (string.IsNullOrWhiteSpace(lang)) lang = "default";
      if (_cache.TryGetValue(lang, out var bt)) return bt;

      var dict = Load(lang);
      if (dict == null && lang.Contains("-")) {
        var shortLang = lang.Split('-')[0];
        if (!string.IsNullOrWhiteSpace(shortLang) && shortLang != lang) {
          dict = Load(shortLang);
          if (dict != null) lang = shortLang;
        }
      }

      if (dict == null) {
        var normalized = (lang ?? string.Empty).ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(lang) && lang != "default") {
          _monitor.Log($"[I18n] 语言 {lang} 未找到", LogLevel.Warn);
        }
        dict = new Dictionary<string, string>();
      }

      bt = new BattleText(dict);
      _cache[lang] = bt;
      return bt;
    }

    private Dictionary<string, string> Load(string lang) {
      var path = Path.Combine(_helper.DirectoryPath, "i18n", $"{lang}.json");
      if (!File.Exists(path)) return null;
      try {
        return _helper.Data.ReadJsonFile<Dictionary<string, string>>($"i18n/{lang}.json");
      } catch (System.Exception ex) {
        _monitor.Log($"[I18n] 加载 {path} 失败：{ex}", LogLevel.Error);
        return null;
      }
    }
  }
}
