using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;
using StardewPoke.I18n;

namespace StardewPoke {
  public class ShowdownBattleMenu : IClickableMenu {
    private readonly ShowdownService _service;
    private readonly TranslationService _translationService;
    private string _battleId;
    private readonly ShowdownInterpreter _interpreter;
    private readonly Farmer _player;
    private readonly List<string> _log = new List<string>();
    private readonly List<ClickableComponent> _commandButtons = new List<ClickableComponent>();
    private readonly List<ClickableComponent> _moveButtons = new List<ClickableComponent>();
    private readonly List<ClickableComponent> _switchButtons = new List<ClickableComponent>();
    private readonly HashSet<string> _switchDisabled = new HashSet<string>();
    private bool _fightDisabled = false;
    private JsonElement _lastRequest;
    private int _lastHandledRqId = -1;
    private int _currentRqId = -1;
    private bool _waitingForTurn = true; // Start waiting until first request
    private enum UIState { Command, Move, Switch }
    private UIState _state = UIState.Command;
    private string _message;
    private string _p1SpeciesName;
    private string _p1SpeciesId;
    private string _p2SpeciesName;
    private string _p2SpeciesId;
    private float _p1HpPct = 1f;
    private float _p2HpPct = 1f;

    private readonly List<Pokemon> _partyInit = new List<Pokemon>();
    private readonly Pokemon _wildInit;
    public ShowdownBattleMenu(List<Pokemon> party, Pokemon wild)
        : base(Game1.uiViewport.Width / 2 - 400, Game1.uiViewport.Height / 2 - 300, 800, 600,
               showUpperRightCloseButton: true) {
      _player = Game1.player;
      _translationService = ModEntry.Instance?.GetTranslationService();
      _interpreter = new ShowdownInterpreter(_translationService);
      _partyInit = party?.ToList() ?? new List<Pokemon>();
      _wildInit = wild;
      
      if (_partyInit.Count > 0) {
        _p1SpeciesId = _partyInit[0].Species?.Name ?? "Pikachu";
        _p1SpeciesName = _translationService?.GetPokemonName(_p1SpeciesId) ?? _p1SpeciesId;
      }
      if (_wildInit != null) {
        _p2SpeciesId = _wildInit.Species?.Name ?? "Pikachu";
        _p2SpeciesName = _translationService?.GetPokemonName(_p2SpeciesId) ?? _p2SpeciesId;
      }

      _service = ModEntry.Instance?.GetShowdownService() ?? new ShowdownService(System.IO.Path.Combine(ModEntry.Instance.Helper.DirectoryPath, "showdown"), _translationService);
      _service.OnEvent += OnEvent;
      string p1 = BuildTeamString(party);
      string p2 = BuildTeamString(new List<Pokemon> { wild });
      StartBattle("gen9customgame", "p1", p1, "p2", p2);
      BuildCommands();
    }

    private async void StartBattle(string format, string p1Id, string team1, string p2Id,
                                   string team2) {
      try {
        _battleId = await _service.StartBattleAsync(format, p1Id, team1, p2Id, team2);
      } catch (Exception ex) {
        _message = "Battle failed to start: " + ex.Message;
      }
    }

    private void OnEvent(ShowdownEvent e) {
      if (e.Data != null && e.Data.TryGetValue("channel", out var channel) && channel == "p2") {
        if (e.Type == ShowdownEventType.Request) {
          HandleP2Request(e);
        }
        return;
      }
      var message = e.Raw;
      if (!string.IsNullOrWhiteSpace(message)) {
        AddLog(message);
      }
      switch (e.Type) {
        case ShowdownEventType.Started:
          // AddLog("对战开始");
          break;
        case ShowdownEventType.Switch: // Add Switch here to update sprites
        case ShowdownEventType.Move:
        case ShowdownEventType.Damage:
        case ShowdownEventType.Faint:
        case ShowdownEventType.Win:
        case ShowdownEventType.Message:
          // AddLog(e.Raw);
          if (e.Data != null && e.Data.TryGetValue("who", out var who) &&
              e.Data.TryGetValue("species", out var sp)) {
            if (!string.IsNullOrEmpty(who) && !string.IsNullOrEmpty(sp)) {
              var translatedName = _translationService?.GetPokemonName(sp) ?? sp;
              if (who.StartsWith("p1")) {
                _p1SpeciesId = sp;
                _p1SpeciesName = translatedName;
              } else if (who.StartsWith("p2")) {
                _p2SpeciesId = sp;
                _p2SpeciesName = translatedName;
              }
            }
          }
          if (e.Type == ShowdownEventType.Damage || e.Type == ShowdownEventType.Message) {
            if (e.Data != null && e.Data.TryGetValue("who", out var w) &&
                e.Data.TryGetValue("hp", out var hp)) {
              var pct = ParseHpPct(hp);
              if (w.StartsWith("p1"))
                _p1HpPct = pct;
              else if (w.StartsWith("p2"))
                _p2HpPct = pct;
            }
          }
          break;
        case ShowdownEventType.Turn:
          // AddLog(e.Raw);
          _state = UIState.Command;
          BuildCommands();
          break;
        case ShowdownEventType.Request:
          try {
            if (e.Data.TryGetValue("channel", out var ch) && ch != "p1") {
              break;
            }
            var json = e.Data.TryGetValue("json", out var s) ? s : null;
            if (!string.IsNullOrEmpty(json)) {
              using var doc = JsonDocument.Parse(json);
              _lastRequest = doc.RootElement.Clone();
              
              if (_lastRequest.TryGetProperty("rqid", out var rqidEl) && rqidEl.ValueKind == JsonValueKind.Number) {
                 _currentRqId = rqidEl.GetInt32();
              }
              bool isWait = _lastRequest.TryGetProperty("wait", out var waitEl) && waitEl.GetBoolean();
              
              if (!isWait && _currentRqId > _lastHandledRqId) {
                  _waitingForTurn = false;
                  // If we were waiting, update message
                  if (_message == "等待对战请求…" || _message == "等待对手行动…") {
                      _message = null;
                  }
              } else {
                  _waitingForTurn = true;
              }

              if (_lastRequest.TryGetProperty("active", out var actArr) &&
                  actArr.ValueKind == JsonValueKind.Array && actArr.GetArrayLength() > 0) {
                var a0 = actArr[0];
                if (a0.TryGetProperty("condition", out var cEl)) {
                  _p1HpPct = ParseHpPct(cEl.GetString());
                }
              }
              BuildFromRequest();
            }
          } catch {
          }
          break;
        default:
          break;
      }
    }

    private void BuildCommands() {
      _commandButtons.Clear();
      _fightDisabled = _p1HpPct <= 0f;
      int panelX = xPositionOnScreen + width - 360;
      int panelY = yPositionOnScreen + height - 210;
      int panelW = 320;
      int panelH = 180;
      int pad = 10;
      int btnW = (panelW - pad * 3) / 2;
      int btnH = (panelH - pad * 3) / 2;
      var positions = new[] {
        new Rectangle(panelX + pad, panelY + pad, btnW, btnH),
        new Rectangle(panelX + pad * 2 + btnW, panelY + pad, btnW, btnH),
        new Rectangle(panelX + pad, panelY + pad * 2 + btnH, btnW, btnH),
        new Rectangle(panelX + pad * 2 + btnW, panelY + pad * 2 + btnH, btnW, btnH),
      };
      _commandButtons.Add(new ClickableComponent(positions[0], "fight", "战斗"));
      _commandButtons.Add(new ClickableComponent(positions[1], "pokemon", "宝可梦"));
      _commandButtons.Add(new ClickableComponent(positions[2], "bag", "背包"));
      _commandButtons.Add(new ClickableComponent(positions[3], "run", "逃跑"));
    }

    private void BuildFromRequest() {
      _moveButtons.Clear();
      _switchButtons.Clear();
      _switchDisabled.Clear();
      try {
        if (_lastRequest.ValueKind == JsonValueKind.Object) {
          if (_lastRequest.TryGetProperty("active", out var activeArr) &&
              activeArr.ValueKind == JsonValueKind.Array && activeArr.GetArrayLength() > 0) {
            var a0 = activeArr[0];
            if (a0.TryGetProperty("moves", out var moves) &&
                moves.ValueKind == JsonValueKind.Array) {
              int panelX = xPositionOnScreen + width - 360;
              int panelY = yPositionOnScreen + height - 210;
              int panelW = 320;
              int panelH = 180;
              int pad = 10;
              int btnW = (panelW - pad * 3) / 2;
              int btnH = (panelH - pad * 3) / 2;
              int i = 0;
              foreach (var m in moves.EnumerateArray().Take(4)) {
                string label = null;
                if (m.TryGetProperty("move", out var moveNameEl))
                  label = moveNameEl.GetString();
                if (string.IsNullOrWhiteSpace(label) && m.TryGetProperty("id", out var idEl))
                  label = idEl.GetString();
                if (string.IsNullOrWhiteSpace(label))
                  label = "unknown";
                var translatedLabel = _translationService?.GetMoveName(label) ?? label;
                int r = i / 2;
                int c = i % 2;
                var rect = new Rectangle(panelX + pad + c * (btnW + pad),
                                         panelY + pad + r * (btnH + pad), btnW, btnH);
                _moveButtons.Add(new ClickableComponent(rect, $"mv_{i}", translatedLabel));
                i++;
              }
            }
          }
          if (_lastRequest.TryGetProperty("side", out var side) &&
              side.ValueKind == JsonValueKind.Object &&
              side.TryGetProperty("pokemon", out var pms) && pms.ValueKind == JsonValueKind.Array) {
            int j = 0;
            int idx = 0;
            int panelX = xPositionOnScreen + width - 360;
            int panelY = yPositionOnScreen + height - 210;
            int panelW = 320;
            int panelH = 180;
            int pad = 10;
            int btnW = (panelW - pad * 4) / 3;
            int btnH = (panelH - pad * 3) / 2;
            foreach (var p in pms.EnumerateArray()) {
              bool isActive = p.TryGetProperty("active", out var actEl) && actEl.GetBoolean();
              string ident = p.TryGetProperty("ident", out var idEl) ? idEl.GetString() : "";
              string cond = p.TryGetProperty("condition", out var cEl) ? cEl.GetString() : "";
              string details = p.TryGetProperty("details", out var dEl) ? dEl.GetString() : "";
              var species = details.Split(',') [0].Trim();
              var translatedSpecies = _translationService?.GetPokemonName(species) ?? species;

              int r = j / 3;
              int c = j % 3;
              var rect = new Rectangle(panelX + pad + c * (btnW + pad),
                                       panelY + pad + r * (btnH + pad), btnW, btnH);
              var name = $"sw_{idx+1}";
              _switchButtons.Add(
                  new ClickableComponent(rect, name, $"{translatedSpecies}  {cond}"));
              bool fainted = !string.IsNullOrEmpty(cond) &&
                             (cond.ToLowerInvariant().Contains("fnt") || cond.StartsWith("0"));
              if (isActive || fainted)
                _switchDisabled.Add(name);
              j++;
              if (j >= 6)
                break;
              idx++;
            }
          }
        }
      } catch {
      }
    }

    private static string MoveId(string name) {
      if (string.IsNullOrWhiteSpace(name))
        return "tackle";
      return new string(name.ToLowerInvariant().Where(ch => char.IsLetterOrDigit(ch)).ToArray());
    }
    private static string SpeciesId(string name) {
      if (string.IsNullOrWhiteSpace(name))
        return "pikachu";
      var id = new string(name.ToLowerInvariant().Where(ch => char.IsLetterOrDigit(ch)).ToArray());
      int cut = id.Length;
      for (int i = id.Length - 1; i >= 0; i--) {
        if (char.IsDigit(id[i]))
          cut = i;
        else
          break;
      }
      if (cut < id.Length)
        id = id.Substring(0, cut);
      return string.IsNullOrWhiteSpace(id) ? "pikachu" : id;
    }
    private static string BuildTeamString(List<Pokemon> party) {
      var sets = new List<string>();
      foreach (var p in party.Take(6)) {
        var moves = p.MoveSet.Moves.Count > 0
                        ? p.MoveSet.Moves.Select(m => MoveId(m.Name)).Take(4).ToArray()
                        : p.Species.Learnset.Take(4).Select(MoveId).ToArray();
        string mv = string.Join(",", moves);
        string nature = string.IsNullOrWhiteSpace(p.Nature?.Name) ? "Hardy" : p.Nature.Name;
        string gender = string.IsNullOrWhiteSpace(p.Gender) ? "M" : p.Gender;
        string level = p.Level != 100 ? p.Level.ToString() : "";
        string speciesOverride = SpeciesId(p.Species?.Name ?? "");
        string setBuf = $"{p.Species.Name}" +    // name
                        $"|{speciesOverride}" +  // species id override
                        $"|" +                   // item
                        $"|0|" +                 // ability: '0' 使用物种默认能力
                        $"{mv}|" +               // moves
                        $"{nature}|" +           // nature
                        $"|" +                   // evs (empty)
                        $"{gender}|" +           // gender
                        $"|" +                   // ivs (empty)
                        $"|" +                   // shiny (empty)
                        $"{level}|" +            // level if not 100
                        $"|";                    // happiness (empty)
        sets.Add(setBuf);
      }
      return string.Join("]", sets);
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true) {
      if (upperRightCloseButton != null && upperRightCloseButton.containsPoint(x, y)) {
        CloseMenu();
        return;
      }
      if (_state == UIState.Command) {
        foreach (var c in _commandButtons) {
          if (c.containsPoint(x, y)) {
            if (c.name == "fight") {
              if (_fightDisabled) {
                Game1.playSound("cancel");
                return;
              }
              BuildFromRequest();
              // Fallback removed to prevent premature moves
              // if (_moveButtons.Count == 0)
              //   BuildFallbackMoves();
              if (_moveButtons.Count > 0) {
                _state = UIState.Move;
                Game1.playSound("smallSelect");
              } else {
                _message = "等待对战请求…";
              }
              return;
            }
            if (c.name == "pokemon") {
              if (_waitingForTurn) {
                _message = "等待对手行动…";
                Game1.playSound("cancel");
                return;
              }
              BuildFromRequest();
              // if (_switchButtons.Count == 0)
              //   BuildFallbackSwitches();
              if (_switchButtons.Count > 0) {
                _state = UIState.Switch;
                _message = null;
                Game1.playSound("smallSelect");
              } else {
                _message = "暂无可切换的宝可梦";
              }
              return;
            }
            if (c.name == "bag") {
              _message = "背包尚未实现";
              Game1.playSound("smallSelect");
              return;
            }
            if (c.name == "run") {
              CloseMenu();
              return;
            }
          }
        }
      } else if (_state == UIState.Move) {
        for (int i = 0; i < _moveButtons.Count; i++) {
          var b = _moveButtons[i];
          if (b.containsPoint(x, y)) {
            ChooseAsync("p1", $"move {i+1}");
            _lastHandledRqId = _currentRqId;
            _waitingForTurn = true;
            _state = UIState.Command;
            return;
          }
        }
      } else if (_state == UIState.Switch) {
        foreach (var b in _switchButtons) {
          if (b.containsPoint(x, y)) {
            var idxStr = b.name.Split('_').Last();
            if (_switchDisabled.Contains(b.name)) {
              Game1.playSound("cancel");
              return;
            }
            ChooseAsync("p1", $"switch {idxStr}");
            _lastHandledRqId = _currentRqId;
            _waitingForTurn = true;
            _state = UIState.Command;
            return;
          }
        }
      }
    }
    private void BuildFallbackMoves() {
      _moveButtons.Clear();
      var me = _partyInit.FirstOrDefault();
      if (me == null)
        return;
      int panelX = xPositionOnScreen + width - 360;
      int panelY = yPositionOnScreen + height - 210;
      int panelW = 320;
      int panelH = 180;
      int pad = 10;
      int btnW = (panelW - pad * 3) / 2;
      int btnH = (panelH - pad * 3) / 2;
      int i = 0;
      foreach (var mv in me.MoveSet.Moves.Take(4)) {
        string rawLabel = mv?.Name ?? "unknown";
        var translatedLabel = _translationService?.GetMoveName(rawLabel) ?? rawLabel;
        if (translatedLabel == rawLabel) {
             translatedLabel = translatedLabel.Replace("-", " ");
        }
        int r = i / 2;
        int c = i % 2;
        var rect = new Rectangle(panelX + pad + c * (btnW + pad), panelY + pad + r * (btnH + pad),
                                 btnW, btnH);
        _moveButtons.Add(new ClickableComponent(rect, $"mv_{i}", translatedLabel));
        i++;
      }
    }
    private void BuildFallbackSwitches() {
      _switchButtons.Clear();
      int panelX = xPositionOnScreen + width - 360;
      int panelY = yPositionOnScreen + height - 210;
      int panelW = 320;
      int panelH = 180;
      int pad = 10;
      int btnW = (panelW - pad * 4) / 3;
      int btnH = (panelH - pad * 3) / 2;
      int j = 0;
      for (int idx = 0; idx < _partyInit.Count && j < 6; idx++) {
        var p = _partyInit[idx];
        if (p == null)
          continue;
        int r = j / 3;
        int c = j % 3;
        var rect = new Rectangle(panelX + pad + c * (btnW + pad), panelY + pad + r * (btnH + pad),
                                 btnW, btnH);
        string cond = $"{p.CurrentHealth}/{p.MaxHealth}";
        var translatedName =
            _translationService?.GetPokemonName(p.Species?.Name) ?? p.Species?.Name;
        _switchButtons.Add(
            new ClickableComponent(rect, $"sw_{idx+1}", $"{translatedName}  {cond}"));
        j++;
      }
    }

    private async void ChooseAsync(string player, string choice) {
      try {
        if (!string.IsNullOrEmpty(_battleId))
          await _service.ChooseAsync(_battleId, player, choice);
      } catch (Exception ex) {
        _message = "选择失败：" + ex.Message;
      }
    }
    private async void HandleP2Request(ShowdownEvent e) {
      if (e.Data == null || !e.Data.TryGetValue("json", out var json) || string.IsNullOrEmpty(json))
        return;
      try {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.TryGetProperty("wait", out var waitEl) && waitEl.GetBoolean())
          return;

        await System.Threading.Tasks.Task.Delay(200);

        if (!string.IsNullOrEmpty(_battleId)) {
          // 1. Force Switch
          if (root.TryGetProperty("forceSwitch", out var fs) && fs.ValueKind == JsonValueKind.Array) {
            bool mustSwitch = false;
            foreach (var b in fs.EnumerateArray()) {
              if (b.GetBoolean()) {
                mustSwitch = true;
                break;
              }
            }
            if (mustSwitch) {
              if (root.TryGetProperty("side", out var side) &&
                  side.TryGetProperty("pokemon", out var pms)) {
                int idx = 1;
                foreach (var p in pms.EnumerateArray()) {
                  bool isActive = p.TryGetProperty("active", out var act) && act.GetBoolean();
                  string cond = p.TryGetProperty("condition", out var c) ? c.GetString() : "";
                  bool fainted = cond.Contains("fnt") || cond.StartsWith("0 ");
                  if (!isActive && !fainted) {
                    await _service.ChooseAsync(_battleId, "p2", $"switch {idx}");
                    return;
                  }
                  idx++;
                }
              }
            }
          }

          // 2. Moves
          if (root.TryGetProperty("active", out var activeArr) &&
              activeArr.ValueKind == JsonValueKind.Array && activeArr.GetArrayLength() > 0) {
            var active = activeArr[0];
            if (active.TryGetProperty("moves", out var moves) &&
                moves.ValueKind == JsonValueKind.Array) {
              int i = 1;
              foreach (var m in moves.EnumerateArray()) {
                bool disabled = m.TryGetProperty("disabled", out var d) && d.GetBoolean();
                if (!disabled) {
                  await _service.ChooseAsync(_battleId, "p2", $"move {i}");
                  return;
                }
                i++;
              }
            }
          }

          // 3. Team Preview
          if (root.TryGetProperty("teamPreview", out var tp) && tp.GetBoolean()) {
            await _service.ChooseAsync(_battleId, "p2", "team 1");
            return;
          }
        }
      } catch {
      }
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds) {
      base.gameWindowSizeChanged(oldBounds, newBounds);
      int newX = Game1.viewport.Width / 2 - width / 2;
      int newY = Game1.viewport.Height / 2 - height / 2;
      if (newX + width > Game1.viewport.Width)
        newX = 0;
      if (newY + height > Game1.viewport.Height)
        newY = 0;
      xPositionOnScreen = newX;
      yPositionOnScreen = newY;
      initializeUpperRightCloseButton();
      BuildCommands();
      BuildFromRequest();
    }
    public override void draw(SpriteBatch b) {
      IClickableMenu.drawTextureBox(b, xPositionOnScreen, yPositionOnScreen, width, height,
                                    Color.White);
      var topRect =
          new Rectangle(xPositionOnScreen + 20, yPositionOnScreen + 20, width - 40, height - 240);
      var bg = BattleSpriteLoader.GetBattleback("field_bg.png") ?? Game1.fadeToBlackRect;
      if (bg != null)
        b.Draw(bg, topRect, Color.White);
      DrawSprites(b, topRect);
      DrawHpBars(b, topRect);
      DrawBottom(b);
      drawMouse(b);
      upperRightCloseButton?.draw(b);
    }
    private void DrawSprites(SpriteBatch b, Rectangle topRect) {
      if (!string.IsNullOrEmpty(_p1SpeciesId)) {
        var back = BattleSpriteLoader.Get("Back", "player", _p1SpeciesId) ??
                   ResourceCache.GetPortrait(_p1SpeciesId);
        if (back != null) {
          var pos = new Vector2(topRect.Left + 120, topRect.Bottom - 160);
          b.Draw(back, pos, null, Color.White, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0.86f);
        }
      }
      if (!string.IsNullOrEmpty(_p2SpeciesId)) {
        var front = BattleSpriteLoader.Get("Front", "wild", _p2SpeciesId) ??
                    ResourceCache.GetPortrait(_p2SpeciesId);
        if (front != null) {
          var pos = new Vector2(topRect.Right - 220, topRect.Top + 60);
          b.Draw(front, pos, null, Color.White, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0.86f);
        }
      }
    }
    private void DrawHpBars(SpriteBatch b, Rectangle topRect) {
      var p1BarRect = new Rectangle(topRect.Left + 40, topRect.Bottom - 200, 180, 16);
      var p2BarRect = new Rectangle(topRect.Right - 220, topRect.Top + 20, 180, 16);
      int padLR = 16;
      int padTop = 40;
      int padBottom = 24;
      var p1Frame =
          new Rectangle(p1BarRect.X - padLR, p1BarRect.Y - padTop, p1BarRect.Width + padLR * 2,
                        p1BarRect.Height + padTop + padBottom);
      var p2Frame =
          new Rectangle(p2BarRect.X - padLR, p2BarRect.Y - padTop, p2BarRect.Width + padLR * 2,
                        p2BarRect.Height + padTop + padBottom);
      IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), p1Frame.X,
                                    p1Frame.Y, p1Frame.Width, p1Frame.Height, Color.White, 1f,
                                    false);
      IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), p2Frame.X,
                                    p2Frame.Y, p2Frame.Width, p2Frame.Height, Color.White, 1f,
                                    false);
      DrawHpBar(b, p1BarRect, _p1HpPct, _p1SpeciesName);
      DrawHpBar(b, p2BarRect, _p2HpPct, _p2SpeciesName);
    }
    private void DrawHpBar(SpriteBatch b, Rectangle r, float pct, string name) {
      var bgColor = new Color(40, 40, 40);
      var borderColor = Color.White;
      var fillColor = pct >= 0.5f ? Color.Green : pct >= 0.2f ? Color.Yellow : Color.Red;
      b.Draw(Game1.fadeToBlackRect, r, bgColor);
      int fillW = Math.Max(0, (int)(r.Width * Math.Max(0f, Math.Min(1f, pct))));
      var fillRect = new Rectangle(r.X, r.Y, fillW, r.Height);
      b.Draw(Game1.fadeToBlackRect, fillRect, fillColor);
      b.Draw(Game1.fadeToBlackRect, new Rectangle(r.X - 2, r.Y - 2, r.Width + 4, 2), borderColor);
      b.Draw(Game1.fadeToBlackRect, new Rectangle(r.X - 2, r.Bottom, r.Width + 4, 2), borderColor);
      b.Draw(Game1.fadeToBlackRect, new Rectangle(r.X - 2, r.Y - 2, 2, r.Height + 4), borderColor);
      b.Draw(Game1.fadeToBlackRect, new Rectangle(r.Right, r.Y - 2, 2, r.Height + 4), borderColor);
      if (!string.IsNullOrEmpty(name)) {
        var translatedName = _translationService?.GetPokemonName(name) ?? name;
        var size = Game1.smallFont.MeasureString(translatedName);
        var pos = new Vector2(r.X + (r.Width - size.X) / 2f, r.Y - 22);
        b.DrawString(Game1.smallFont, translatedName, pos, Color.White);
      }
    }
    private float ParseHpPct(string s) {
      if (string.IsNullOrEmpty(s))
        return 1f;
      try {
        var parts = s.Split(' ') [0].Split('/');
        if (parts.Length >= 2 && int.TryParse(parts[0], out var cur) &&
            int.TryParse(parts[1], out var max) && max > 0) {
          return Math.Max(0f, Math.Min(1f, cur / (float)max));
        }
      } catch {
      }
      return 1f;
    }
    public override bool readyToClose() {
      return false;
    }
    public override void receiveRightClick(int x, int y, bool playSound = true) {
      if (_state == UIState.Move || _state == UIState.Switch) {
        _state = UIState.Command;
        _message = null;
        BuildCommands();
        Game1.playSound("cancel");
        return;
      }
      base.receiveRightClick(x, y, playSound);
    }
    public override void receiveKeyPress(Microsoft.Xna.Framework.Input.Keys key) {
      base.receiveKeyPress(key);
      if (key == Microsoft.Xna.Framework.Input.Keys.E) {
        if (_state == UIState.Move || _state == UIState.Switch) {
          _state = UIState.Command;
          _message = null;
          BuildCommands();
          Game1.playSound("cancel");
        }
      }
    }
    private int _scrollOffset = 0;
    private readonly List<string> _wrappedLogLines = new List<string>();

    public override void receiveScrollWheelAction(int direction) {
      if (direction > 0) {
        // Scroll up (view older messages)
        _scrollOffset++;
      } else if (direction < 0) {
        // Scroll down (view newer messages)
        _scrollOffset--;
      }
      
      // Calculate max scroll
      var innerLeftHeight = 180 - 32; // Approx height based on DrawBottom
      int lineH = 22;
      int visibleLines = innerLeftHeight / lineH;
      int maxScroll = Math.Max(0, _wrappedLogLines.Count - visibleLines);
      
      if (_scrollOffset > maxScroll) _scrollOffset = maxScroll;
      if (_scrollOffset < 0) _scrollOffset = 0;
    }

    private void DrawBottom(SpriteBatch b) {
      var leftRect =
          new Rectangle(xPositionOnScreen + 32, yPositionOnScreen + height - 210, width - 380, 180);
      var rightRect = new Rectangle(xPositionOnScreen + width - 360,
                                    yPositionOnScreen + height - 210, 320, 180);
      IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), leftRect.X,
                                    leftRect.Y, leftRect.Width, leftRect.Height, Color.White, 1f,
                                    false);
      IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60),
                                        rightRect.X, rightRect.Y, rightRect.Width, rightRect.Height,
                                        Color.White, 1f, false);
      var innerLeft =
          new Rectangle(leftRect.X + 24, leftRect.Y + 16, leftRect.Width - 48, leftRect.Height - 32);
      int lineH = 22;

      // Populate wrapped logs for display
      _wrappedLogLines.Clear();
      foreach (var logEntry in _log) {
        if (!logEntry.StartsWith("dbg ")) {
          _wrappedLogLines.AddRange(
              logEntry.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries));
        }
      }

      // Draw logs
      int visibleCount = innerLeft.Height / lineH;
      int totalLines = _wrappedLogLines.Count;
      
      // Determine start index based on scroll offset (0 = bottom/newest)
      // If we scroll up (offset > 0), we move back in history.
      // We want to display lines from (total - visible - offset) to (total - offset)
      
      int startLineIndex = Math.Max(0, totalLines - visibleCount - _scrollOffset);
      
      for (int i = 0; i < visibleCount; i++) {
        int idx = startLineIndex + i;
        if (idx >= totalLines) break;
        
        string line = _wrappedLogLines[idx];
        b.DrawString(Game1.smallFont, line, new Vector2(innerLeft.X, innerLeft.Y + i * lineH), Color.White);
      }

      // Draw Scrollbar
      if (totalLines > visibleCount) {
          int scrollbarHeight = (int)((float)visibleCount / totalLines * innerLeft.Height);
          scrollbarHeight = Math.Max(20, scrollbarHeight);
          int maxScroll = totalLines - visibleCount;
          float pct = (float)(maxScroll - _scrollOffset) / maxScroll;
          int trackHeight = innerLeft.Height;
          int barY = innerLeft.Y + (int)(pct * (trackHeight - scrollbarHeight));
          
          b.Draw(Game1.staminaRect, new Rectangle(innerLeft.Right - 6, barY, 4, scrollbarHeight), Color.LightGray);
      }

      if (!string.IsNullOrEmpty(_message)) {
         // Draw message at the bottom of the box area
         b.DrawString(Game1.smallFont, _message, new Vector2(innerLeft.X, innerLeft.Bottom - lineH), Color.Gold);
      }
      
      // ... existing command button drawing ...

      if (_state == UIState.Command) {
        foreach (var c in _commandButtons) {
          var col = (c.name == "fight" && _fightDisabled) ? Color.Gray : Color.White;
          IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60),
                                        c.bounds.X, c.bounds.Y, c.bounds.Width, c.bounds.Height,
                                        col, 1f, false);
          var size = Game1.smallFont.MeasureString(c.label);
          float tx = c.bounds.X + (c.bounds.Width - size.X) / 2f;
          float ty = c.bounds.Y + (c.bounds.Height - size.Y) / 2f;
          b.DrawString(Game1.smallFont, c.label, new Vector2(tx, ty), Color.White);
        }
      } else if (_state == UIState.Move) {
        foreach (var m in _moveButtons) {
          IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60),
                                        m.bounds.X, m.bounds.Y, m.bounds.Width, m.bounds.Height,
                                        Color.White, 1f, false);
          var size = Game1.smallFont.MeasureString(m.label);
          float tx = m.bounds.X + (m.bounds.Width - size.X) / 2f;
          float ty = m.bounds.Y + (m.bounds.Height - size.Y) / 2f;
          b.DrawString(Game1.smallFont, m.label, new Vector2(tx, ty), Color.White);
        }
      } else if (_state == UIState.Switch) {
        foreach (var s in _switchButtons) {
          var col = _switchDisabled.Contains(s.name) ? Color.Gray : Color.White;
          IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60),
                                        s.bounds.X, s.bounds.Y, s.bounds.Width, s.bounds.Height,
                                        col, 1f, false);
          var size = Game1.smallFont.MeasureString(s.label);
          float tx = s.bounds.X + (s.bounds.Width - size.X) / 2f;
          float ty = s.bounds.Y + (s.bounds.Height - size.Y) / 2f;
          b.DrawString(Game1.smallFont, s.label, new Vector2(tx, ty), Color.White);
        }
      }
    }
    private void AddLog(string s) {
      if (string.IsNullOrEmpty(s))
        return;
      // Deduplicate consecutive messages
      if (_log.Count > 0 && _log[_log.Count - 1] == s) {
        return;
      }
      _log.Add(s);
      if (_log.Count > 500)
        _log.RemoveAt(0);
    }
    private void CloseMenu() {
      try {
        if (_service != null)
          _service.OnEvent -= OnEvent;
      } catch {
      }
      Game1.activeClickableMenu = null;
    }
  }
}
