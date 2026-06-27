using System;
using System.Threading.Tasks;
using StardewModdingAPI;
using StardewPoke.I18n;

namespace StardewPoke {
  public class ShowdownConsoleRunner {
    private readonly IModHelper _helper;
    private readonly IMonitor _monitor;
    private readonly ShowdownService _service;
    private string _currentBattleId;
    public string CurrentBattleId => _currentBattleId;

    public ShowdownConsoleRunner(IModHelper helper, IMonitor monitor, TranslationService translationService) {
      _helper = helper;
      _monitor = monitor;
      var baseDir = System.IO.Path.Combine(helper.DirectoryPath, "showdown");
      _service = new ShowdownService(baseDir, translationService);
      _service.OnEvent += OnShowdownEvent;
      RegisterCommands();
    }

    private void RegisterCommands() {
      _helper.ConsoleCommands.Add("ps-start",
                                  "ps-start <format> <p1> <team1> <p2> <team2>  Start a battle",
                                  OnStart);
      _helper.ConsoleCommands.Add("ps-choose",
                                  "ps-choose <battleId?> <player> <choice>  Choose action for player",
                                  OnChoose);
      _helper.ConsoleCommands.Add("ps-end", "ps-end <battleId?>  End current/specified battle", OnEnd);
      _helper.ConsoleCommands.Add("ps-lang", "ps-lang <zh|en>  Set output language", OnLang);
    }

    public async Task<string> StartBattleAsync(string format, string p1, string team1, string p2, string team2) {
      _service.Start();
      _currentBattleId = await _service.StartBattleAsync(format, p1, team1, p2, team2);
      _monitor.Log($"PS: battleId={_currentBattleId}", LogLevel.Info);
      return _currentBattleId;
    }
    public Task ChooseAsync(string player, string choice) {
      return _service.ChooseAsync(_currentBattleId, player, NormalizeChoice(choice));
    }
    private string NormalizeChoice(string choice) {
      if (!string.IsNullOrEmpty(choice)) {
        var trimmed = choice.Trim();
        bool isNumber = int.TryParse(trimmed, out var n);
        if (isNumber) {
          return $"move {n}";
        }
      }
      return choice;
    }

    private void OnShowdownEvent(ShowdownEvent e) {
      switch (e.Type) {
        case ShowdownEventType.Started:
          _monitor.Log("PS: Battle created", LogLevel.Info);
          break;
        case ShowdownEventType.Move:
        case ShowdownEventType.Damage:
        case ShowdownEventType.Faint:
        case ShowdownEventType.Turn:
        case ShowdownEventType.Win:
          _monitor.Log(e.Raw, LogLevel.Info);
          break;
        case ShowdownEventType.Message:
          _monitor.Log(e.Raw, LogLevel.Info);
          break;
        default:
          break;
      }
    }

    private void OnStart(string name, string[] args) {
      if (args.Length < 5) {
        _monitor.Log("Usage: ps-start <format> <p1> <team1> <p2> <team2>", LogLevel.Warn);
        return;
      }
      string format = args[0];
      string p1 = args[1];
      string team1 = args[2];
      string p2 = args[3];
      string team2 = args[4];

      Task.Run(async () => {
        try {
          _service.Start();
          _currentBattleId = await _service.StartBattleAsync(format, p1, team1, p2, team2);
          _monitor.Log($"PS: battleId={_currentBattleId}", LogLevel.Info);
        } catch (Exception ex) {
          _monitor.Log($"Failed to start battle: {ex.Message}", LogLevel.Error);
        }
      });
    }

    private void OnChoose(string name, string[] args) {
      if (args.Length < 2) {
        _monitor.Log("Usage: ps-choose <battleId?> <player> <choice>", LogLevel.Warn);
        return;
      }
      string battleId;
      string player;
      string choice;
      if (args.Length >= 3) {
        battleId = string.IsNullOrWhiteSpace(args[0]) ? _currentBattleId : args[0];
        player = args[1];
        choice = NormalizeChoice(args[2]);
      } else {
        battleId = _currentBattleId;
        player = args[0];
        choice = NormalizeChoice(args[1]);
      }
      if (string.IsNullOrEmpty(battleId)) {
        _monitor.Log("没有当前对战，请先执行 ps-start", LogLevel.Warn);
        return;
      }
      Task.Run(async () => {
        try {
          await _service.ChooseAsync(battleId, player, choice);
        } catch (Exception ex) {
          _monitor.Log($"选择失败: {ex.Message}", LogLevel.Error);
        }
      });
    }

    private void OnEnd(string name, string[] args) {
      _service.Stop();
      _monitor.Log("PS: 已停止对战服务", LogLevel.Info);
      _currentBattleId = null;
    }
    public void Stop() {
      _service.Stop();
      _currentBattleId = null;
    }
    private void OnLang(string name, string[] args) {
      if (args.Length < 1) {
        _monitor.Log("用法: ps-lang <zh|en>", LogLevel.Warn);
        return;
      }
      var lang = args[0];
      _service.SetLanguage(lang);
      _monitor.Log("PS: 已设置语言 " + lang, LogLevel.Info);
    }
  }
}
