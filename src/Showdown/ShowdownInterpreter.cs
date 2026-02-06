using System;
using System.Collections.Generic;

namespace StardewPoke {
  public class ShowdownInterpreter {
    private string _lang = "zh";
    private readonly System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<string, string>> _tpl = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<string, string>> {
      { "start", new System.Collections.Generic.Dictionary<string,string> { { "zh", "对战开始" }, { "en", "Battle starts" } } },
      { "turn", new System.Collections.Generic.Dictionary<string,string> { { "zh", "第{0}回合开始" }, { "en", "Turn {0} begins" } } },
      { "switch", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 上场：{1}" }, { "en", "{0} sends out {1}" } } },
      { "drag", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 被换上：{1}" }, { "en", "{0} was dragged out: {1}" } } },
      { "details", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 形态变化为 {1}" }, { "en", "{0} changed form to {1}" } } },
      { "move", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 使用了 {1}{2}" }, { "en", "{0} used {1}{2}" } } },
      { "damage", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 受伤，当前HP {1}" }, { "en", "{0} took damage, HP {1}" } } },
      { "heal", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 回复，当前HP {1}" }, { "en", "{0} healed, HP {1}" } } },
      { "faint", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 倒下了" }, { "en", "{0} fainted" } } },
      { "status", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 陷入状态：{1}" }, { "en", "{0} is now {1}" } } },
      { "curestatus", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 状态解除：{1}" }, { "en", "{0} is cured of {1}" } } },
      { "boost", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 的{1}提升了{2}级" }, { "en", "{0}'s {1} rose by {2}" } } },
      { "unboost", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 的{1}下降了{2}级" }, { "en", "{0}'s {1} fell by {2}" } } },
      { "weather", new System.Collections.Generic.Dictionary<string,string> { { "zh", "天气：{0}" }, { "en", "Weather: {0}" } } },
      { "fieldstart", new System.Collections.Generic.Dictionary<string,string> { { "zh", "场地效果开始：{0}" }, { "en", "Field effect starts: {0}" } } },
      { "fieldend", new System.Collections.Generic.Dictionary<string,string> { { "zh", "场地效果结束：{0}" }, { "en", "Field effect ends: {0}" } } },
      { "terrainstart", new System.Collections.Generic.Dictionary<string,string> { { "zh", "场地地形开始：{0}" }, { "en", "Terrain starts: {0}" } } },
      { "terrainend", new System.Collections.Generic.Dictionary<string,string> { { "zh", "场地地形结束：{0}" }, { "en", "Terrain ends: {0}" } } },
      { "sidestart", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 场地效果开始：{1}" }, { "en", "{0} side effect starts: {1}" } } },
      { "sideend", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 场地效果结束：{1}" }, { "en", "{0} side effect ends: {1}" } } },
      { "cant", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 无法行动：{1}{2}" }, { "en", "{0} can't move: {1}{2}" } } },
      { "fail", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 的行动失败{1}" }, { "en", "{0}'s action failed{1}" } } },
      { "miss", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 攻击未命中{1}" }, { "en", "{0} missed{1}" } } },
      { "crit", new System.Collections.Generic.Dictionary<string,string> { { "zh", "要害一击！" }, { "en", "A critical hit!" } } },
      { "supereffective", new System.Collections.Generic.Dictionary<string,string> { { "zh", "效果拔群！" }, { "en", "It's super effective!" } } },
      { "resisted", new System.Collections.Generic.Dictionary<string,string> { { "zh", "效果不太好..." }, { "en", "It's not very effective..." } } },
      { "immune", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 免疫了伤害" }, { "en", "{0} is immune" } } },
      { "item", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 触发道具：{1}" }, { "en", "{0} triggered item: {1}" } } },
      { "enditem", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 失去道具：{1}" }, { "en", "{0} lost item: {1}" } } },
      { "ability", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 触发特性：{1}" }, { "en", "{0} activated ability: {1}" } } },
      { "endability", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 特性效果结束" }, { "en", "{0}'s ability effect ended" } } },
      { "volatile_start", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 获得状态：{1}" }, { "en", "{0} gained status: {1}" } } },
      { "volatile_end", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 状态结束：{1}" }, { "en", "{0} lost status: {1}" } } },
      { "prepare", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 蓄力：{1}" }, { "en", "{0} is preparing: {1}" } } },
      { "formechange", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 变化为 {1}" }, { "en", "{0} transformed into {1}" } } },
      { "setboost", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 的{1}设为{2}" }, { "en", "{0}'s {1} set to {2}" } } },
      { "clearboost", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 的能力阶级被清除" }, { "en", "{0}'s stat boosts were cleared" } } },
      { "cureteam", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0} 队伍状态解除" }, { "en", "{0}'s team was cured" } } },
      { "win", new System.Collections.Generic.Dictionary<string,string> { { "zh", "胜者：{0}" }, { "en", "Winner: {0}" } } },
      { "tie", new System.Collections.Generic.Dictionary<string,string> { { "zh", "平局" }, { "en", "Tie" } } },
      { "message", new System.Collections.Generic.Dictionary<string,string> { { "zh", "{0}" }, { "en", "{0}" } } },
      { "unknown", new System.Collections.Generic.Dictionary<string,string> { { "zh", "[{0}]" }, { "en", "[{0}]" } } },
    };
    public void SetLanguage(string lang) { _lang = string.IsNullOrWhiteSpace(lang) ? "zh" : lang; }
    private string T(string key, params string[] args) {
      if (_tpl.TryGetValue(key, out var langs) && langs.TryGetValue(_lang, out var fmt)) {
        return string.Format(fmt, args);
      }
      var fallback = _tpl.TryGetValue(key, out var fallbackLangs) && fallbackLangs.TryGetValue("en", out var f) ? f : "{0}";
      return string.Format(fallback, args);
    }
    private static readonly System.Collections.Generic.HashSet<string> _ignore = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase) { "t:", "gametype", "player", "gen", "tier", "", "teamsize", "upkeep" };
    private static string ShortName(string id) {
      var i = id.IndexOf(":");
      if (i >= 0) return id.Substring(i + 2);
      return id;
    }
    public IEnumerable<ShowdownEvent> Parse(string text) {
      var list = new List<ShowdownEvent>();
      if (string.IsNullOrEmpty(text)) return list;
      foreach (var line in text.Split('\n')) {
        if (!line.StartsWith("|")) { list.Add(new ShowdownEvent { Type = ShowdownEventType.Message, Raw = T("message", line) }); continue; }
        var parts = line.Split('|');
        if (parts.Length < 2) continue;
        var cmd = parts[1];
        var ev = new ShowdownEvent { Raw = line };
        switch (cmd) {
          case "":
            continue;
          case "turn":
            ev.Type = ShowdownEventType.Turn;
            if (parts.Length > 2) ev.Data["turn"] = parts[2];
            ev.Raw = T("turn", parts.Length > 2 ? parts[2] : "");
            break;
          case "drag":
            ev.Type = ShowdownEventType.Message;
            if (parts.Length > 2) ev.Data["who"] = parts[2];
            if (parts.Length > 3) ev.Data["species"] = parts[3].Split(',')[0];
            ev.Raw = T("drag", ShortName(parts.Length > 2 ? parts[2] : ""), ev.Data.TryGetValue("species", out var dsp) ? dsp : "");
            break;
          case "detailschange":
            ev.Type = ShowdownEventType.Message;
            if (parts.Length > 2) ev.Data["who"] = parts[2];
            if (parts.Length > 3) ev.Data["species"] = parts[3].Split(',')[0];
            ev.Raw = T("details", ShortName(parts.Length > 2 ? parts[2] : ""), ev.Data.TryGetValue("species", out var nsp) ? nsp : "");
            break;
          case "gametype":
          case "player":
          case "gen":
          case "tier":
          case "teamsize":
          case "upkeep":
          case "t:":
            continue;
          case "move":
            ev.Type = ShowdownEventType.Move;
            if (parts.Length > 2) ev.Data["who"] = parts[2];
            if (parts.Length > 3) ev.Data["move"] = parts[3];
            var target = parts.Length > 4 ? parts[4] : "";
            var tail = string.IsNullOrEmpty(target) ? "" : (" → " + ShortName(target));
            ev.Raw = T("move", ShortName(parts[2]), parts.Length > 3 ? parts[3] : "", tail);
            break;
          case "cant":
            ev.Type = ShowdownEventType.Message;
            var mv = parts.Length > 3 ? parts[3] : "";
            var mvTail = string.IsNullOrEmpty(mv) ? "" : ("：" + mv);
            ev.Raw = T("cant", ShortName(parts.Length > 2 ? parts[2] : ""), parts.Length > 3 ? parts[3] : parts.Length > 4 ? parts[4] : "", mvTail);
            break;
          case "-damage":
            ev.Type = ShowdownEventType.Damage;
            if (parts.Length > 2) ev.Data["who"] = parts[2];
            if (parts.Length > 3) ev.Data["hp"] = parts[3];
            ev.Raw = T("damage", ShortName(parts[2]), parts.Length > 3 ? parts[3] : "");
            break;
          case "-heal":
            ev.Type = ShowdownEventType.Damage;
            if (parts.Length > 2) ev.Data["who"] = parts[2];
            if (parts.Length > 3) ev.Data["hp"] = parts[3];
            ev.Raw = T("heal", ShortName(parts[2]), parts.Length > 3 ? parts[3] : "");
            break;
          case "-miss":
            ev.Type = ShowdownEventType.Message;
            var missTarget = parts.Length > 3 ? (" → " + ShortName(parts[3])) : "";
            ev.Raw = T("miss", ShortName(parts.Length > 2 ? parts[2] : ""), missTarget);
            break;
          case "-crit":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("crit");
            break;
          case "-supereffective":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("supereffective");
            break;
          case "-resisted":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("resisted");
            break;
          case "-immune":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("immune", ShortName(parts.Length > 2 ? parts[2] : ""));
            break;
          case "-activate":
            continue;
          case "-item":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("item", ShortName(parts.Length > 2 ? parts[2] : ""), parts.Length > 3 ? parts[3] : "");
            break;
          case "-enditem":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("enditem", ShortName(parts.Length > 2 ? parts[2] : ""), parts.Length > 3 ? parts[3] : "");
            break;
          case "-ability":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("ability", ShortName(parts.Length > 2 ? parts[2] : ""), parts.Length > 3 ? parts[3] : "");
            break;
          case "-endability":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("endability", ShortName(parts.Length > 2 ? parts[2] : ""));
            break;
          case "-start":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("volatile_start", ShortName(parts.Length > 2 ? parts[2] : ""), parts.Length > 3 ? parts[3] : "");
            break;
          case "-end":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("volatile_end", ShortName(parts.Length > 2 ? parts[2] : ""), parts.Length > 3 ? parts[3] : "");
            break;
          case "-prepare":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("prepare", ShortName(parts.Length > 2 ? parts[2] : ""), parts.Length > 3 ? parts[3] : "");
            break;
          case "-formechange":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("formechange", ShortName(parts.Length > 2 ? parts[2] : ""), parts.Length > 3 ? parts[3].Split(',')[0] : "");
            break;
          case "faint":
            ev.Type = ShowdownEventType.Faint;
            if (parts.Length > 2) ev.Data["who"] = parts[2];
            ev.Raw = T("faint", ShortName(parts[2]));
            break;
          case "win":
            ev.Type = ShowdownEventType.Win;
            if (parts.Length > 2) ev.Data["winner"] = parts[2];
            ev.Raw = T("win", parts.Length > 2 ? parts[2] : "");
            break;
          case "tie":
            ev.Type = ShowdownEventType.Win;
            ev.Raw = T("tie");
            break;
          case "request":
            ev.Type = ShowdownEventType.Request;
            if (parts.Length > 2) ev.Data["json"] = parts[2];
            break;
          case "start":
            ev.Type = ShowdownEventType.Started;
            ev.Raw = T("start");
            break;
          case "switch":
            ev.Type = ShowdownEventType.Message;
            if (parts.Length > 2) ev.Data["who"] = parts[2];
            if (parts.Length > 3) ev.Data["species"] = parts[3].Split(',')[0];
            ev.Raw = T("switch", ShortName(parts.Length > 2 ? parts[2] : ""), ev.Data.TryGetValue("species", out var sp) ? sp : "");
            break;
          case "weather":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("weather", parts.Length > 2 ? parts[2] : "");
            break;
          case "-message":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("message", parts.Length > 2 ? parts[2] : "");
            break;
          case "-hint":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("message", parts.Length > 2 ? parts[2] : "");
            break;
          case "-status":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("status", ShortName(parts.Length > 2 ? parts[2] : ""), parts.Length > 3 ? parts[3] : "");
            break;
          case "-curestatus":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("curestatus", ShortName(parts.Length > 2 ? parts[2] : ""), parts.Length > 3 ? parts[3] : "");
            break;
          case "-cureteam":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("cureteam", ShortName(parts.Length > 2 ? parts[2] : ""));
            break;
          case "-boost":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("boost", ShortName(parts.Length > 2 ? parts[2] : ""), parts.Length > 3 ? parts[3] : "", parts.Length > 4 ? parts[4] : "1");
            break;
          case "-unboost":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("unboost", ShortName(parts.Length > 2 ? parts[2] : ""), parts.Length > 3 ? parts[3] : "", parts.Length > 4 ? parts[4] : "1");
            break;
          case "-setboost":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("setboost", ShortName(parts.Length > 2 ? parts[2] : ""), parts.Length > 3 ? parts[3] : "", parts.Length > 4 ? parts[4] : "0");
            break;
          case "-clearboost":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("clearboost", ShortName(parts.Length > 2 ? parts[2] : ""));
            break;
          case "-fieldstart":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("fieldstart", parts.Length > 2 ? parts[2] : "");
            break;
          case "-fieldend":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("fieldend", parts.Length > 2 ? parts[2] : "");
            break;
          case "-terrainstart":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("terrainstart", parts.Length > 2 ? parts[2] : "");
            break;
          case "-terrainend":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("terrainend", parts.Length > 2 ? parts[2] : "");
            break;
          case "-sidestart":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("sidestart", parts.Length > 2 ? parts[2] : "", parts.Length > 3 ? parts[3] : "");
            break;
          case "-sideend":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = T("sideend", parts.Length > 2 ? parts[2] : "", parts.Length > 3 ? parts[3] : "");
            break;
          default:
            ev.Type = ShowdownEventType.Unknown;
            ev.Data["cmd"] = cmd;
            ev.Raw = T("unknown", cmd);
            break;
        }
        list.Add(ev);
      }
      return list;
    }
  }
}
