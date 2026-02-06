using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace ShowdownC {
  class Program {
    static async Task Main(string[] args) {
      string baseDir = GetBaseDir(args);
      var service = new ShowdownService(baseDir);
      foreach (var a in args ?? Array.Empty<string>()) {
        if (a.StartsWith("lang=", StringComparison.OrdinalIgnoreCase)) {
          service.SetLanguage(a.Substring(5));
        }
      }
      service.OnEvent += e => Console.WriteLine(e.Raw ?? "");
      service.Start();
      Console.WriteLine("ready");
      string currentBattleId = "";
      if (args != null && args.Length > 0 && (args[0].Equals("start", StringComparison.OrdinalIgnoreCase))) {
        var cmdArgs = args;
        if (cmdArgs.Length >= 6) {
          currentBattleId = await service.StartBattleAsync(cmdArgs[1], cmdArgs[2], cmdArgs[3], cmdArgs[4], cmdArgs[5]);
        }
        await Task.Delay(1000);
        int i = 6;
        while (i + 2 <= cmdArgs.Length) {
          var c = cmdArgs[i];
          if (c.Equals("choose", StringComparison.OrdinalIgnoreCase) && i + 2 < cmdArgs.Length) {
            var player = cmdArgs[i + 1];
            var mv = NormalizeChoice(cmdArgs[i + 2]);
            await service.ChooseAsync(currentBattleId, player, mv);
            await Task.Delay(800);
            i += 3;
            continue;
          }
          if (c.Equals("end", StringComparison.OrdinalIgnoreCase)) break;
          i++;
        }
        await Task.Delay(2500);
        service.Stop();
        return;
      }
      while (true) {
        var line = Console.ReadLine();
        if (line == null) break;
        var trimmed = line.Trim();
        if (trimmed.Length == 0) continue;
        var parts = SplitArgs(trimmed);
        var cmd = parts[0];
        if (cmd.Equals("exit", StringComparison.OrdinalIgnoreCase)) break;
        if (cmd.Equals("start", StringComparison.OrdinalIgnoreCase)) {
          if (parts.Length < 6) {
            Console.WriteLine("usage: start <format> <p1> <team1> <p2> <team2>");
            continue;
          }
          string format = parts[1];
          string p1 = parts[2];
          string team1 = parts[3];
          string p2 = parts[4];
          string team2 = parts[5];
          currentBattleId = await service.StartBattleAsync(format, p1, team1, p2, team2);
          Console.WriteLine("battleId " + currentBattleId);
          continue;
        }
        if (cmd.Equals("choose", StringComparison.OrdinalIgnoreCase)) {
          if (parts.Length < 3) {
            Console.WriteLine("usage: choose <player> <choice>");
            continue;
          }
          string player = parts[1];
          string choice = NormalizeChoice(parts[2]);
          if (string.IsNullOrEmpty(currentBattleId)) {
            Console.WriteLine("no battle");
            continue;
          }
          await service.ChooseAsync(currentBattleId, player, choice);
          await Task.Delay(800);
          continue;
        }
        if (cmd.Equals("end", StringComparison.OrdinalIgnoreCase)) {
          await Task.Delay(1200);
          service.Stop();
          Console.WriteLine("done");
          break;
        }
      }
    }
    static string GetBaseDir(string[] args) {
      string dir = "";
      if (args != null && args.Length > 0 && !(args[0].Equals("start", StringComparison.OrdinalIgnoreCase))) dir = args[0];
      if (!string.IsNullOrWhiteSpace(dir) && Directory.Exists(dir)) return dir;
      var candidates = new string[] {
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "src", "bin", "Debug", "showdown"),
        "d:\\WorkSpace\\StardewPoke\\src\\bin\\Debug\\showdown",
        Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "src", "bin", "Debug", "showdown"),
        Path.Combine(AppContext.BaseDirectory, "..", "showdown")
      };
      foreach (var c in candidates) {
        var p = Path.GetFullPath(c);
        if (Directory.Exists(p)) return p;
      }
      return Directory.GetCurrentDirectory();
    }
    static string[] SplitArgs(string line) {
      var l = new System.Collections.Generic.List<string>();
      bool inQ = false;
      var cur = new System.Text.StringBuilder();
      foreach (var ch in line) {
        if (ch == '"') { inQ = !inQ; continue; }
        if (!inQ && char.IsWhiteSpace(ch)) {
          if (cur.Length > 0) { l.Add(cur.ToString()); cur.Clear(); }
        } else {
          cur.Append(ch);
        }
      }
      if (cur.Length > 0) l.Add(cur.ToString());
      return l.ToArray();
    }
    static string NormalizeChoice(string c) {
      if (int.TryParse(c, out var n)) return "move " + n;
      return c;
    }
  }
}
