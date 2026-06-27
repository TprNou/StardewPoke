using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace StardewPoke {
  public class BattleMenu : IClickableMenu {
    private enum BattleUIState { Command, MoveSelect, SwitchSelect }
    private readonly Battle _battle;
    private readonly Action _onClose;
    private readonly PokemonStorageManager _storage;
    private readonly Farmer _player;

    private readonly List<ClickableComponent> _moveButtons = new List<ClickableComponent>();
    private readonly List<ClickableComponent> _commandButtons = new List<ClickableComponent>();
    private readonly List<ClickableComponent> _activeSelectors = new List<ClickableComponent>();
    private readonly List<ClickableComponent> _partyButtons = new List<ClickableComponent>();
    private BattleUIState _state = BattleUIState.Command;
    private readonly List<string> _logLines = new List<string>();

    private int _selectedActiveIndex = 0;
    private int _selectedTargetIndex = 0;
    private string _message = null;
    private bool _fightDisabled = false;

    public BattleMenu(Battle battle, Action onClose) : base(
        Game1.uiViewport.Width / 2 - 400,
        Game1.uiViewport.Height / 2 - 300,
        800, 600, showUpperRightCloseButton: true) {
      _battle = battle;
      _onClose = onClose ?? (() => { });
      _storage = ModEntry.Instance?.GetStorage();
      _player = Game1.player;
      RebuildUI();
    }

    private void RebuildUI() {
      BuildCommandButtons();
      _moveButtons.Clear();
      _partyButtons.Clear();
      var me = _battle.Side1.Team.Members.ElementAtOrDefault(_battle.Side1.Team.ActiveIndexes[_selectedActiveIndex]);
      if (_state == BattleUIState.MoveSelect && me?.EffectedPokemon?.MoveSet?.Moves != null) {
        int baseX = xPositionOnScreen + width - 360;
        int baseY = yPositionOnScreen + height - 200;
        int i = 0;
        foreach (var m in me.EffectedPokemon.MoveSet.Moves.Take(4)) {
          int row = i / 2, col = i % 2;
          var rect = new Rectangle(baseX + col * 160, baseY + row * 90, 320, 76);
          _moveButtons.Add(new ClickableComponent(rect, $"move_{i}", m.Name));
          i++;
        }
      }
      if (_state == BattleUIState.SwitchSelect) {
        var team = _battle.Side1.Team;
        int baseX = xPositionOnScreen + width - 360;
        int baseY = yPositionOnScreen + height - 200;
        int i = 0;
        for (int idx = 0; idx < team.Members.Count; idx++) {
          var p = team.Members[idx].EffectedPokemon;
          int row = i / 2, col = i % 2;
          var rect = new Rectangle(baseX + col * 160, baseY + row * 90, 320, 76);
          var cc = new ClickableComponent(rect, $"party_{idx}", $"{p.Species.Name} Lv{p.Level}");
          _partyButtons.Add(cc);
          i++;
          if (i >= 6) break;
        }
      }
      _activeSelectors.Clear();
      var actives = _battle.Side1.Team.ActiveIndexes;
      for (int i = 0; i < actives.Length; i++) {
        var rect = new Rectangle(xPositionOnScreen + 40 + i * 120, yPositionOnScreen + height - 160, 100, 40);
        _activeSelectors.Add(new ClickableComponent(rect, $"active_{i}", $"Active{i+1}"));
      }
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true) {
      if (upperRightCloseButton != null && upperRightCloseButton.containsPoint(x, y) && readyToClose()) {
        CloseMenu();
        return;
      }
      foreach (var sel in _activeSelectors) {
        if (sel.containsPoint(x, y)) {
          _selectedActiveIndex = Math.Min(_activeSelectors.Count - 1, Math.Max(0, _activeSelectors.IndexOf(sel)));
          Game1.playSound("smallSelect");
          RebuildUI();
          return;
        }
      }
      if (_state == BattleUIState.Command) {
        foreach (var cmd in _commandButtons) {
          if (cmd.containsPoint(x, y)) {
            HandleCommand(cmd.name);
            return;
          }
        }
      }
      if (_state == BattleUIState.SwitchSelect) {
        foreach (var pb in _partyButtons) {
          if (pb.containsPoint(x, y)) {
            var idxStr = pb.name.Split('_').Last();
            if (int.TryParse(idxStr, out int toIndex)) {
              var team = _battle.Side1.Team;
              if (toIndex >= 0 && toIndex < team.Members.Count) {
                var target = team.Members[toIndex];
                bool alive = target.EffectedPokemon.CurrentHealth > 0;
                bool alreadyActive = team.ActiveIndexes.Contains(toIndex);
                if (alive && !alreadyActive) {
                  _battle.Switch(team, _selectedActiveIndex, toIndex);
                  AddLog($"我方换上了 {target.EffectedPokemon.Species.Name}");
                  _state = BattleUIState.Command;
                  RebuildUI();
                  Game1.playSound("smallSelect");
                } else {
                  Game1.playSound("cancel");
                }
              }
            }
            return;
          }
        }
      }
      foreach (var btn in _moveButtons) {
        if (btn.containsPoint(x, y)) {
          int idx = _moveButtons.IndexOf(btn);
          OnChooseMove(idx);
          return;
        }
      }
    }

    private void OnChooseMove(int moveIndex) {
      var myActiveIdx = _battle.Side1.Team.ActiveIndexes[_selectedActiveIndex];
      var me = _battle.Side1.Team.Members.ElementAtOrDefault(myActiveIdx);
      var foeActiveIdx = _battle.Side2.Team.ActiveIndexes[Math.Min(_selectedTargetIndex, _battle.Side2.Team.ActiveIndexes.Length - 1)];
      var foe = _battle.Side2.Team.Members.ElementAtOrDefault(foeActiveIdx);
      if (me == null || foe == null) return;
      var myMove = me.EffectedPokemon.MoveSet.Moves.ElementAtOrDefault(moveIndex);
      if (myMove == null || myMove.CurrentPP <= 0) {
        Game1.playSound("cancel");
        return;
      }
      var foeMove = ChooseRandomMove(foe);
      ResolveTurn(me, foe, myMove, foeMove);
      if (_battle.IsOver()) {
        CommitResultsAndClose();
      } else {
        _message = null;
        _state = BattleUIState.Command;
        RebuildUI();
      }
    }

    private void ResolveTurn(BattlePokemon me, BattlePokemon foe, Move myMove, Move foeMove) {
      int mySpe = PokemonFactory.CalculateStat(me.EffectedPokemon.Species.BaseSpeed, me.EffectedPokemon.IVs.Speed, me.EffectedPokemon.EVs.Speed, me.EffectedPokemon.Level);
      int foeSpe = PokemonFactory.CalculateStat(foe.EffectedPokemon.Species.BaseSpeed, foe.EffectedPokemon.IVs.Speed, foe.EffectedPokemon.EVs.Speed, foe.EffectedPokemon.Level);
      List<Action> actions = new List<Action>();
      void actMe() => _battle.UseMove(me, foe, myMove);
      void actFoe() { if (foeMove != null) _battle.UseMove(foe, me, foeMove); }
      if (mySpe >= foeSpe) { actions.Add(actMe); actions.Add(actFoe); }
      else { actions.Add(actFoe); actions.Add(actMe); }
      foreach (var a in actions) a();
      AddLog($"{me.EffectedPokemon.Species.Name} 使用了 {myMove.Name}");
      AddLog($"{foe.EffectedPokemon.Species.Name} HP {foe.EffectedPokemon.CurrentHealth}/{foe.EffectedPokemon.MaxHealth}");
      if (foeMove != null) {
        AddLog($"{foe.EffectedPokemon.Species.Name} 使用了 {foeMove.Name}");
        AddLog($"{me.EffectedPokemon.Species.Name} HP {me.EffectedPokemon.CurrentHealth}/{me.EffectedPokemon.MaxHealth}");
      }
      Game1.playSound("cowboy_monsterhit");
    }

    private Move ChooseRandomMove(BattlePokemon bp) {
      var ms = bp?.EffectedPokemon?.MoveSet?.Moves;
      if (ms == null || ms.Count == 0) return null;
      var candidates = ms.Where(m => m.CurrentPP > 0).ToList();
      if (candidates.Count == 0) return null;
      var rng = Game1.random ?? new Random();
      return candidates[rng.Next(candidates.Count)];
    }

    private void OpenSwitchMenu() {
      _state = BattleUIState.SwitchSelect;
      RebuildUI();
      _message = "选择要上场的宝可梦";
    }

    public override void receiveKeyPress(Microsoft.Xna.Framework.Input.Keys key) {
      base.receiveKeyPress(key);
      if (key == Microsoft.Xna.Framework.Input.Keys.E) {
        if (_state == BattleUIState.MoveSelect || _state == BattleUIState.SwitchSelect) {
          _state = BattleUIState.Command;
          _message = null;
          RebuildUI();
          Game1.playSound("cancel");
          return;
        }
      }
      if (_state == BattleUIState.SwitchSelect) return;
    }

    private int KeyToNumber(Microsoft.Xna.Framework.Input.Keys key) {
      switch (key) {
        case Microsoft.Xna.Framework.Input.Keys.D1:
        case Microsoft.Xna.Framework.Input.Keys.NumPad1: return 1;
        case Microsoft.Xna.Framework.Input.Keys.D2:
        case Microsoft.Xna.Framework.Input.Keys.NumPad2: return 2;
        case Microsoft.Xna.Framework.Input.Keys.D3:
        case Microsoft.Xna.Framework.Input.Keys.NumPad3: return 3;
        case Microsoft.Xna.Framework.Input.Keys.D4:
        case Microsoft.Xna.Framework.Input.Keys.NumPad4: return 4;
        case Microsoft.Xna.Framework.Input.Keys.D5:
        case Microsoft.Xna.Framework.Input.Keys.NumPad5: return 5;
        case Microsoft.Xna.Framework.Input.Keys.D6:
        case Microsoft.Xna.Framework.Input.Keys.NumPad6: return 6;
        default: return 0;
      }
    }

    private void BuildCommandButtons() {
      _commandButtons.Clear();
      try {
        var myActiveIdx = _battle.Side1.Team.ActiveIndexes[_selectedActiveIndex];
        var me = _battle.Side1.Team.Members.ElementAtOrDefault(myActiveIdx);
        _fightDisabled = me == null || me.EffectedPokemon.CurrentHealth <= 0;
      } catch { _fightDisabled = false; }
      int baseX = xPositionOnScreen + width - 360;
      int baseY = yPositionOnScreen + height - 180;
      _commandButtons.Add(new ClickableComponent(new Rectangle(baseX + 0, baseY + 0, 160, 48), "cmd_fight", "战斗"));
      _commandButtons.Add(new ClickableComponent(new Rectangle(baseX + 180, baseY + 0, 160, 48), "cmd_bag", "背包"));
      _commandButtons.Add(new ClickableComponent(new Rectangle(baseX + 0, baseY + 60, 160, 48), "cmd_pokemon", "宝可梦"));
      _commandButtons.Add(new ClickableComponent(new Rectangle(baseX + 180, baseY + 60, 160, 48), "cmd_run", "逃跑"));
    }

    private void HandleCommand(string name) {
      if (string.Equals(name, "cmd_fight", StringComparison.OrdinalIgnoreCase)) {
        if (_fightDisabled) { Game1.playSound("cancel"); return; }
        _state = BattleUIState.MoveSelect;
        RebuildUI();
        Game1.playSound("smallSelect");
      } else if (string.Equals(name, "cmd_pokemon", StringComparison.OrdinalIgnoreCase)) {
        OpenSwitchMenu();
        Game1.playSound("smallSelect");
      } else if (string.Equals(name, "cmd_run", StringComparison.OrdinalIgnoreCase)) {
        CommitResultsAndClose();
      } else if (string.Equals(name, "cmd_bag", StringComparison.OrdinalIgnoreCase)) {
        _message = "背包功能暂未实现";
        Game1.playSound("cancel");
      }
    }

    private void CommitResultsAndClose() {
      try {
        var party = _storage?.GetParty(_player);
        if (party != null) {
          var idMap = party.Party.ToDictionary(p => p.Id, p => p);
          foreach (var m in _battle.Side1.Team.Members) {
            var inst = idMap.TryGetValue(m.EffectedPokemon.Id, out var t) ? t : null;
            if (inst == null) continue;
            inst.CurrentHP = Math.Max(0, Math.Min(m.EffectedPokemon.CurrentHealth, inst.MaxHP > 0 ? inst.MaxHP : m.EffectedPokemon.MaxHealth));
            foreach (var md in inst.Moves) {
              var mv = m.EffectedPokemon.MoveSet.Moves.FirstOrDefault(mm => string.Equals(mm.Name, md.Name, StringComparison.OrdinalIgnoreCase));
              if (mv != null) md.PP = Math.Max(0, Math.Min(md.PP > 0 ? md.PP : mv.MaxPP, mv.CurrentPP));
            }
          }
          _storage.Save();
        }
      } catch { }
      CloseMenu();
    }

    private void CloseMenu() {
      Game1.activeClickableMenu = null;
      _onClose?.Invoke();
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds) {
      base.gameWindowSizeChanged(oldBounds, newBounds);
      int newX = Game1.viewport.Width / 2 - width / 2;
      int newY = Game1.viewport.Height / 2 - height / 2;
      if (newX + width > Game1.viewport.Width) newX = 0;
      if (newY + height > Game1.viewport.Height) newY = 0;
      xPositionOnScreen = newX;
      yPositionOnScreen = newY;
      initializeUpperRightCloseButton();
      RebuildUI();
    }

    public override void draw(SpriteBatch b) {
      IClickableMenu.drawTextureBox(b, xPositionOnScreen, yPositionOnScreen, width, height, Color.White);
      DrawField(b);
      DrawPanels(b);
      if (!string.IsNullOrEmpty(_message)) {
        var pos = new Vector2(xPositionOnScreen + 40, yPositionOnScreen + height - 240);
        b.DrawString(Game1.smallFont, _message, pos, Color.White);
      }
      drawMouse(b);
      upperRightCloseButton?.draw(b);
    }

    private void DrawBattleBackground(SpriteBatch b) {
      var tex = BattleSpriteLoader.GetBattleback("field_bg.png") ?? Game1.fadeToBlackRect;
      if (tex != null) {
        var rect = new Rectangle(xPositionOnScreen + 20, yPositionOnScreen + 20, width - 40, height - 220);
        b.Draw(tex, rect, Color.White);
      }
    }

    private void DrawField(SpriteBatch b) {
      DrawBattleBackground(b);
      var p1 = _battle.Side1.Team.Active().ToArray();
      var p2 = _battle.Side2.Team.Active().ToArray();
      for (int i = 0; i < p1.Length; i++) {
        var me = p1[i];
        var tex = BattleSpriteLoader.Get("Back", "player", me.EffectedPokemon.Species.Name) ?? ResourceCache.GetPortrait(me.EffectedPokemon.Species.Name);
        if (tex != null) {
          var pos = new Vector2(xPositionOnScreen + 120 + i * 180, yPositionOnScreen + height - 340);
          b.Draw(tex, pos, null, Color.White, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0.86f);
        }
      }
      for (int i = 0; i < p2.Length; i++) {
        var foe = p2[i];
        var tex = BattleSpriteLoader.Get("Front", "wild", foe.EffectedPokemon.Species.Name) ?? ResourceCache.GetPortrait(foe.EffectedPokemon.Species.Name);
        if (tex != null) {
          var pos = new Vector2(xPositionOnScreen + width - 260 - i * 180, yPositionOnScreen + height - 440);
          b.Draw(tex, pos, null, Color.White, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0.86f);
        }
      }
      DrawStatusBars(b, p1, true);
      DrawStatusBars(b, p2, false);
    }

    private void DrawStatusBars(SpriteBatch b, BattlePokemon[] list, bool isLeft) {
      for (int i = 0; i < list.Length; i++) {
        var bp = list[i];
        var rect = new Rectangle(isLeft ? xPositionOnScreen + 40 : xPositionOnScreen + width - 340,
                                 yPositionOnScreen + 30 + i * 80, 300, 60);
        IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), rect.X, rect.Y, rect.Width, rect.Height, Color.White, 1f, false);
        var name = $"{bp.EffectedPokemon.Species.Name} Lv{bp.EffectedPokemon.Level}";
        b.DrawString(Game1.smallFont, name, new Vector2(rect.X + 12, rect.Y + 8), Color.White);
        int hp = bp.EffectedPokemon.CurrentHealth;
        int max = bp.EffectedPokemon.MaxHealth;
        float pct = Math.Max(0f, Math.Min(1f, max > 0 ? hp / (float)max : 0f));
        var hpBack = new Rectangle(rect.X + 12, rect.Y + 30, rect.Width - 24, 16);
        b.Draw(Game1.fadeToBlackRect, hpBack, Color.Black * 0.25f);
        var hpBar = new Rectangle(hpBack.X, hpBack.Y, (int)(hpBack.Width * pct), hpBack.Height);
        var col = pct > 0.5f ? Color.LawnGreen : (pct > 0.2f ? Color.Gold : Color.OrangeRed);
        b.Draw(Game1.fadeToBlackRect, hpBar, col);
      }
    }

    public override void receiveRightClick(int x, int y, bool playSound = true) {
      if (_state == BattleUIState.MoveSelect || _state == BattleUIState.SwitchSelect) {
        _state = BattleUIState.Command;
        _message = null;
        RebuildUI();
        Game1.playSound("cancel");
        return;
      }
      base.receiveRightClick(x, y, playSound);
    }

    private void DrawPanels(SpriteBatch b) {
      IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), xPositionOnScreen + 20, yPositionOnScreen + height - 220, width - 40, 200, Color.White, 1f, false);
      var leftRect = new Rectangle(xPositionOnScreen + 32, yPositionOnScreen + height - 210, width - 380, 180);
      var rightRect = new Rectangle(xPositionOnScreen + width - 360, yPositionOnScreen + height - 210, 320, 180);
      IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), leftRect.X, leftRect.Y, leftRect.Width, leftRect.Height, Color.White, 1f, false);
      IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), rightRect.X, rightRect.Y, rightRect.Width, rightRect.Height, Color.White, 1f, false);
      DrawLog(b, leftRect);
      foreach (var sel in _activeSelectors) {
        var col = _activeSelectors.IndexOf(sel) == _selectedActiveIndex ? Color.White : Color.Gray;
        IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), sel.bounds.X, sel.bounds.Y, sel.bounds.Width, sel.bounds.Height, col, 1f, false);
        var pos = new Vector2(sel.bounds.X + 8, sel.bounds.Y + 8);
        b.DrawString(Game1.smallFont, sel.label, pos, Color.White);
      }
      if (_state == BattleUIState.Command) {
        foreach (var cmd in _commandButtons) {
          var col = (cmd.name == "cmd_fight" && _fightDisabled) ? Color.Gray : Color.White;
          IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), cmd.bounds.X, cmd.bounds.Y, cmd.bounds.Width, cmd.bounds.Height, col, 1f, false);
          var pos = new Vector2(cmd.bounds.X + 10, cmd.bounds.Y + 12);
          b.DrawString(Game1.smallFont, cmd.label, pos, Color.White);
        }
      } else if (_state == BattleUIState.MoveSelect) {
        foreach (var btn in _moveButtons) {
          IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), btn.bounds.X, btn.bounds.Y, btn.bounds.Width, btn.bounds.Height, Color.White, 1f, false);
          var pos = new Vector2(btn.bounds.X + 10, btn.bounds.Y + 8);
          b.DrawString(Game1.smallFont, btn.label, pos, Color.White);
          var me = _battle.Side1.Team.Members.ElementAtOrDefault(_battle.Side1.Team.ActiveIndexes[_selectedActiveIndex]);
          int idx = _moveButtons.IndexOf(btn);
          var mv = me?.EffectedPokemon?.MoveSet?.Moves?.ElementAtOrDefault(idx);
          if (mv != null) {
            string pp = $"PP {mv.CurrentPP}/{mv.MaxPP}";
            var ppPos = new Vector2(btn.bounds.X + 10, btn.bounds.Y + 26);
            b.DrawString(Game1.smallFont, pp, ppPos, Color.Gold);
            var typesTex = ResourceCache.GetTypesTexture();
            var rect = ResourceCache.GetTypeRect(mv.Type.ToString());
            if (typesTex != null && rect != Rectangle.Empty) {
              b.Draw(typesTex, new Rectangle(btn.bounds.Right - 40, btn.bounds.Y + 6, 32, 32), rect, Color.White);
            }
          }
        }
      } else if (_state == BattleUIState.SwitchSelect) {
        var team = _battle.Side1.Team;
        for (int i = 0; i < _partyButtons.Count; i++) {
          var pb = _partyButtons[i];
          var idxStr = pb.name.Split('_').Last();
          int.TryParse(idxStr, out int toIndex);
          var pkm = team.Members[toIndex].EffectedPokemon;
          bool alive = pkm.CurrentHealth > 0;
          bool alreadyActive = team.ActiveIndexes.Contains(toIndex);
          var col = alive && !alreadyActive ? Color.White : Color.Gray;
          IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), pb.bounds.X, pb.bounds.Y, pb.bounds.Width, pb.bounds.Height, col, 1f, false);
          var pos = new Vector2(pb.bounds.X + 10, pb.bounds.Y + 8);
          b.DrawString(Game1.smallFont, pb.label, pos, Color.White);
          string hp = $"HP {pkm.CurrentHealth}/{pkm.MaxHealth}";
          var hpPos = new Vector2(pb.bounds.X + 10, pb.bounds.Y + 28);
          b.DrawString(Game1.smallFont, hp, hpPos, alive ? Color.LawnGreen : Color.OrangeRed);
        }
      }
    }

    private void DrawLog(SpriteBatch b, Rectangle rect) {
      int lineHeight = 22;
      int maxLines = Math.Max(1, rect.Height / lineHeight - 1);
      int start = Math.Max(0, _logLines.Count - maxLines);
      for (int i = 0; i < Math.Min(maxLines, _logLines.Count); i++) {
        var text = _logLines[start + i];
        b.DrawString(Game1.smallFont, text, new Vector2(rect.X + 8, rect.Y + 8 + i * lineHeight), Color.White);
      }
      if (!string.IsNullOrEmpty(_message)) {
        b.DrawString(Game1.smallFont, _message, new Vector2(rect.X + 8, rect.Bottom - lineHeight - 6), Color.Gold);
      }
    }

    private void AddLog(string line) {
      if (string.IsNullOrWhiteSpace(line)) return;
      _logLines.Add(line);
      if (_logLines.Count > 200) _logLines.RemoveAt(0);
    }
  }
}
