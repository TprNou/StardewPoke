using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;

namespace StardewPoke {
  public class ShowdownService {
    private readonly ClearScriptShowdownBridge _bridge;
    private readonly ShowdownInterpreter _interpreter = new ShowdownInterpreter();
    public event Action<ShowdownEvent> OnEvent;
    public ShowdownService(string baseDir) {
      _bridge = new ClearScriptShowdownBridge(baseDir);
      _bridge.OnEvent += OnBridgeEvent;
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
          var parsed = _interpreter.Parse(msg);
          bool any = false;
          foreach (var e in parsed) { any = true; OnEvent?.Invoke(e); }
          if (!any) OnEvent?.Invoke(new ShowdownEvent { Type = ShowdownEventType.Message, Raw = msg ?? "" });
        } else if (t == "battle_started") {
          OnEvent?.Invoke(new ShowdownEvent { Type = ShowdownEventType.Started, Raw = "started" });
        } else if (t == "error") {
          var m = ev.GetProperty("message").GetString();
          OnEvent?.Invoke(new ShowdownEvent { Type = ShowdownEventType.Message, Raw = m });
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
