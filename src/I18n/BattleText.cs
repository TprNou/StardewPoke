using System.Collections.Generic;

namespace StardewPoke.I18n {
  public class BattleText {
    private readonly Dictionary<string, string> _dict;

    public BattleText(Dictionary<string, string> dict) {
      _dict = dict ?? new Dictionary<string, string>();
    }

    public string Get(string key) {
      return _dict.TryGetValue(key, out var v) ? v : string.Empty;
    }

    public string Format(string key, Dictionary<string, string> args = null) {
      var tpl = Get(key);
      if (string.IsNullOrEmpty(tpl)) return string.Empty;
      if (args == null || args.Count == 0) return tpl;
      foreach (var kv in args) {
        tpl = tpl.Replace($"[{kv.Key}]", kv.Value);
      }
      return tpl;
    }
  }
}
