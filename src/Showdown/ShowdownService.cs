using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;

namespace StardewPoke {
  public class ShowdownService {
    private readonly ClearScriptShowdownBridge _bridge;
    private readonly ShowdownInterpreter _interpreter;
    public event Action<ShowdownEvent> OnEvent;
    public ShowdownService(string baseDir, StardewPoke.I18n.TranslationService translationService) {
      _bridge = new ClearScriptShowdownBridge(baseDir);
      _bridge.OnEvent += OnBridgeEvent;
      _interpreter = new ShowdownInterpreter(translationService);
    }
    public void SetLanguage(string lang) {
      _interpreter.SetLanguage(lang);
    }
    public void Start() {
      _bridge.Start();
    }
    public void Stop() {
      _bridge.Stop();
    }
    private void OnBridgeEvent(JsonElement ev) {
      if (ev.TryGetProperty("event", out var et)) {
        var t = et.GetString();
        if (t == "output") {
          var msg = ev.GetProperty("data").GetString();
          string channel = null;
          if (!string.IsNullOrEmpty(msg)) {
            if (msg.StartsWith("p1|")) { channel = "p1"; msg = msg.Substring(3); }
            else if (msg.StartsWith("p2|")) { channel = "p2"; msg = msg.Substring(3); }
          }
          var parsed = _interpreter.Parse(msg);
          foreach (var e in parsed) {
            if (!string.IsNullOrEmpty(channel)) e.Data["channel"] = channel;
            OnEvent?.Invoke(e);
          }
          // 如果没有可解析事件则忽略，以避免显示维护性日志如 gametype/teamsize
        } else if (t == "error") {
          var m = ev.GetProperty("message").GetString();
          if (m.StartsWith("|error|")) {
             m = m.Substring(7);
          }
          OnEvent?.Invoke(new ShowdownEvent { Type = ShowdownEventType.Message, Raw = "系统错误: " + m });
        }
      }
    }
    public Task<string> StartBattleAsync(string format, string p1Id, string team1, string p2Id, string team2) {
      return _bridge.StartBattleAsync(format, p1Id, team1, p2Id, team2);
    }
    public Task ChooseAsync(string battleId, string player, string choice) {
      return _bridge.Choose(battleId, player, choice);
    }
  }
}
