using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace StardewPoke {
  public class PokemonShowdownBridge {
    private readonly string _nodePath;
    private readonly string _adapterPath;
    private Process _proc;
    public event Action<JsonElement> OnEvent;
    public PokemonShowdownBridge(string nodePath, string adapterPath) {
      _nodePath = nodePath;
      _adapterPath = adapterPath;
    }
    public void Start() {
      if (_proc != null && !_proc.HasExited) return;
      var si = new ProcessStartInfo {
        FileName = _nodePath,
        Arguments = $"\"{_adapterPath}\"",
        UseShellExecute = false,
        RedirectStandardInput = true,
        RedirectStandardOutput = true,
        CreateNoWindow = true,
        WorkingDirectory = Path.GetDirectoryName(_adapterPath) ?? ""
      };
      si.StandardOutputEncoding = Encoding.UTF8;
      _proc = Process.Start(si);
      Task.Run(ReadLoop);
    }
    private async Task ReadLoop() {
      var sr = _proc.StandardOutput;
      while (!_proc.HasExited) {
        var line = await sr.ReadLineAsync();
        if (string.IsNullOrEmpty(line)) continue;
        try {
          var doc = JsonDocument.Parse(line);
          OnEvent?.Invoke(doc.RootElement);
        } catch {
        }
      }
    }
    public async Task<string> StartBattleAsync(string format, string p1Id, string team1, string p2Id, string team2) {
      var battleId = $"b_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";
      var cmd = new {
        action = "start",
        format,
        battleId,
        p1 = new { id = p1Id, team = team1 },
        p2 = new { id = p2Id, team = team2 }
      };
      var json = JsonSerializer.Serialize(cmd);
      await _proc.StandardInput.WriteLineAsync(json);
      return battleId;
    }
    public async Task Choose(string battleId, string player, string choice) {
      var cmd = new { action = "choose", battleId, player, choice };
      var json = JsonSerializer.Serialize(cmd);
      await _proc.StandardInput.WriteLineAsync(json);
    }
    public void Stop() {
      try {
        if (_proc != null && !_proc.HasExited) _proc.Kill();
      } catch {
      }
    }
  }
}
