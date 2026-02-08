using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace StardewPoke {
  public class PokemonPartyPage : IClickableMenu {
    private readonly PokemonStorageManager _storage;
    private readonly Farmer _farmer;
    private List<PokemonInstance> _party;
    private Dictionary<string, Texture2D> _portraitCache = new Dictionary<string, Texture2D>();
    private const int MaxSlots = 6;
    private const int PortraitSizeConst = 192;
    private const int PortraitFrameInset = 12;
    private readonly List<ClickableComponent> _cells = new List<ClickableComponent>(MaxSlots);
    private int _selectedIndex = -1;
    public PokemonPartyPage(int x, int y, int w, int h, PokemonStorageManager storage, Farmer farmer) : base(x, y, w, h, showUpperRightCloseButton: false) {
      _storage = storage;
      _farmer = farmer;
      _party = storage.GetParty(farmer).Party;
    }
    public void SyncWith(GameMenu gm) {
      if (gm == null) return;
      initialize(gm.xPositionOnScreen, gm.yPositionOnScreen, gm.width, gm.height, showUpperRightCloseButton: false);
      UpdateCellBounds();
    }
    public override void populateClickableComponentList() {
      base.populateClickableComponentList();
      _cells.Clear();
      int count = Math.Min(MaxSlots, _party.Count);
      for (int i = 0; i < count; i++) {
        _cells.Add(new ClickableComponent(new Rectangle(0, 0, 1, 1), $"slot_{i}"));
      }
    }
    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds) {
      base.gameWindowSizeChanged(oldBounds, newBounds);
      UpdateCellBounds();
    }
    private void UpdateCellBounds() {
      int count = Math.Min(MaxSlots, _party?.Count ?? 0);
      if (_cells.Count < count) {
        for (int i = _cells.Count; i < count; i++) {
          _cells.Add(new ClickableComponent(new Rectangle(0, 0, 1, 1), $"slot_{i}"));
        }
      } else if (_cells.Count > count) {
        _cells.RemoveRange(count, _cells.Count - count);
      }
      int innerX = xPositionOnScreen+IClickableMenu.borderWidth;
      int innerY = yPositionOnScreen + IClickableMenu.spaceToClearTopBorder;
      int innerW = width;
      int innerH = height - IClickableMenu.spaceToClearTopBorder;
      int cols = 2;
      int rows = 3;
      int cellW = innerW / cols;
      int cellH = innerH / rows;
      for (int idx = 0; idx < count; idx++) {
        int col = idx % cols;
        int row = idx / cols;
        int cellX = innerX + col * cellW;
        int cellY = innerY + row * cellH;
        _cells[idx].bounds = new Rectangle(cellX, cellY, cellW, cellH);
      }
    }
    public override void receiveLeftClick(int x, int y, bool playSound = true) {
      UpdateCellBounds();
      int count = Math.Min(MaxSlots, _party.Count);
      for (int i = 0; i < count; i++) {
        if (_cells[i].containsPoint(x, y)) {
          _selectedIndex = i;
          Game1.playSound("smallSelect");
          return;
        }
      }
      _selectedIndex = -1;
    }
    public override void receiveRightClick(int x, int y, bool playSound = true) {
      _selectedIndex = -1;
    }
    public override void draw(SpriteBatch b) {
      Game1.drawDialogueBox(xPositionOnScreen, yPositionOnScreen, width, height, speaker: false, drawOnlyBox: true);
      _party = _storage.GetParty(_farmer).Party;
      int innerX = xPositionOnScreen;
      int innerY = yPositionOnScreen + IClickableMenu.spaceToClearTopBorder;
      int innerW = width;
      int innerH = height - IClickableMenu.spaceToClearTopBorder;
      int cols = 2;
      int rows = 3;
      int cellW = innerW / cols;
      int cellH = innerH / rows;
      
      // 绘制所有6个格子的边框（无论是否有精灵）
      for (int idx = 0; idx < MaxSlots; idx++) {
        int col = idx % cols;
        int row = idx / cols;
        int cellX = innerX + col * cellW;
        int cellY = innerY + row * cellH;
        DrawCellBorder(b, new Rectangle(cellX, cellY, cellW, cellH));
      }
      // 绘制所有6个格子的肖像位置边框（无论是否有精灵）
      for (int idx = 0; idx < MaxSlots; idx++) {
        int col = idx % cols;
        int row = idx / cols;
        int cellX = innerX + col * cellW;
        int cellY = innerY + row * cellH;
        int portraitRegionW = Math.Min(cellW / 2, cellH);
        int borderSize = PortraitSizeConst;
        int borderX = cellX + (portraitRegionW - borderSize) / 2;
        int borderY = cellY + (cellH - borderSize) / 2;
        Rectangle portraitBorderBox = new Rectangle(borderX, borderY, borderSize, borderSize);
        IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), 
          portraitBorderBox.X, portraitBorderBox.Y, portraitBorderBox.Width, portraitBorderBox.Height, 
          Color.White, 1f, false);
        int cx = portraitBorderBox.X + portraitBorderBox.Width / 2;
        int cy = portraitBorderBox.Y + portraitBorderBox.Height / 2;
        b.Draw(Game1.staminaRect, new Rectangle(portraitBorderBox.X, cy, portraitBorderBox.Width, 2), Color.Red);
        b.Draw(Game1.staminaRect, new Rectangle(cx, portraitBorderBox.Y, 2, portraitBorderBox.Height), Color.Red);
      }
      
      int count = Math.Min(MaxSlots, _party.Count);
      if (count <= 0) {
        _selectedIndex = -1;
      }
      UpdateCellBounds();
      
      for (int idx = 0; idx < count; idx++) {
        int col = idx % cols;
        int row = idx / cols;
        int cellX = innerX + col * cellW;
        int cellY = innerY + row * cellH;
        
        int pad = 8;
        int portraitRegionW = Math.Min(cellW / 2, cellH);
        int portraitSize = PortraitSizeConst;
        int portraitX = cellX + (portraitRegionW - portraitSize) / 2;
        int portraitY = cellY + (cellH - portraitSize) / 2;
        int textX = cellX + portraitRegionW + pad;
        int textY = cellY + pad;
        int textWidth = cellW - (textX - cellX) - pad;
        
        int i = idx;
        var p = _party[i];
        var portrait = GetPortrait(p.Species);
        
        // 调试辅助线：显示肖像贴图目标区域
        {
          int inset = PortraitFrameInset;
          int px = portraitX + inset, py = portraitY + inset, ps = portraitSize - inset * 2;
          b.Draw(Game1.staminaRect, new Rectangle(px, py, ps, 2), Color.Red);
          b.Draw(Game1.staminaRect, new Rectangle(px, py + ps - 2, ps, 2), Color.Red);
          b.Draw(Game1.staminaRect, new Rectangle(px, py, 2, ps), Color.Red);
          b.Draw(Game1.staminaRect, new Rectangle(px + ps - 2, py, 2, ps), Color.Red);
          b.Draw(Game1.staminaRect, new Rectangle(px - 2, py - 2, 4, 4), Color.Yellow);
          b.Draw(Game1.staminaRect, new Rectangle(px + ps - 2, py - 2, 4, 4), Color.Yellow);
          b.Draw(Game1.staminaRect, new Rectangle(px - 2, py + ps - 2, 4, 4), Color.Yellow);
          b.Draw(Game1.staminaRect, new Rectangle(px + ps - 2, py + ps - 2, 4, 4), Color.Yellow);
        }
        
        if (portrait != null) {
          Rectangle dst = new Rectangle(portraitX, portraitY, portraitSize, portraitSize);
          Rectangle src = new Rectangle(0, 0, portrait.Width, portrait.Height);
          b.Draw(portrait, dst, src, Color.White);
          var ballTex = ResourceCache.GetBallIconTexture(p.BallType);
          if (ballTex != null) {
            int iconSize = Math.Min(48, portraitSize / 3);
            int ballX = portraitX + portraitSize - iconSize - 4;
            int ballY = portraitY + portraitSize - iconSize - 4;
            Rectangle ballDst = new Rectangle(ballX, ballY, iconSize, iconSize);
            Rectangle ballSrc = new Rectangle(0, 0, ballTex.Width, ballTex.Height);
            b.Draw(ballTex, ballDst, ballSrc, Color.White);
            b.Draw(Game1.staminaRect, new Rectangle(ballX, ballY, iconSize, 2), Color.Cyan);
            b.Draw(Game1.staminaRect, new Rectangle(ballX, ballY + iconSize - 2, iconSize, 2), Color.Cyan);
            b.Draw(Game1.staminaRect, new Rectangle(ballX, ballY, 2, iconSize), Color.Cyan);
            b.Draw(Game1.staminaRect, new Rectangle(ballX + iconSize - 2, ballY, 2, iconSize), Color.Cyan);
          }
        }
        
        string title = $"{i + 1}. {p.Species} Lv{p.Level}";
        var font = Game1.smallFont;
        int lineH = (int)(font.LineSpacing * 0.95f);
        StardewValley.Utility.drawTextWithShadow(b, title, font, new Vector2(textX, textY), Game1.textColor, 1f, 0.00011f);
        
        int barW = Math.Min(textWidth, 140);
        int barH = 10;
        int cur = Math.Max(0, p.CurrentHP);
        int max = Math.Max(1, p.MaxHP);
        int fillW = (int)(barW * (cur / (float)max));
        b.Draw(Game1.staminaRect, new Rectangle(textX, textY + lineH, barW, barH), Color.Gray);
        b.Draw(Game1.staminaRect, new Rectangle(textX, textY + lineH, fillW, barH), Color.LimeGreen);
        StardewValley.Utility.drawTextWithShadow(b, $"{cur}/{max}", font, new Vector2(textX + barW + 8, textY + lineH - 2), Game1.textColor, 1f, 0.00011f);
        
        var stTex = ResourceCache.GetStatusesTexture();
        var stRect = ResourceCache.GetStatusRect(p.Status);
        if (stTex != null && !stRect.IsEmpty) {
          int iconSize = 20; 
          b.Draw(stTex, new Rectangle(textX, textY + lineH * 2, iconSize, iconSize), stRect, Color.White);
        }
        
        var tpTex = ResourceCache.GetTypesTexture();
        var tpRect1 = ResourceCache.GetTypeRect(p.Type1);
        var tpRect2 = ResourceCache.GetTypeRect(p.Type2);
        int typeY = textY + lineH * 2;
        int iconX = 64;
        int iconY = 28;
        int offX = textX + 22;
        
        // 修复属性图标压缩问题 - 确保绘制时使用正确的大小
        if (tpTex != null && !tpRect1.IsEmpty) {
          b.Draw(tpTex, new Rectangle(offX, typeY, iconX, iconY), tpRect1, Color.White);
          offX += iconX + 4;
        }
        if (tpTex != null && !tpRect2.IsEmpty) {
          b.Draw(tpTex, new Rectangle(offX, typeY, iconX, iconY), tpRect2, Color.White);
          offX += iconX + 4;
        }
        
        // 球种图标已绘制在肖像右下角，这里不再绘制文字
      }
      
      if (_selectedIndex >= 0 && _selectedIndex < count) {
        int panelW = innerW;
        int panelH = innerH;
        Game1.drawDialogueBox(innerX, innerY, panelW, panelH, speaker: false, drawOnlyBox: true);
        var p = _party[_selectedIndex];
        var dex = SpeciesDex.Get(p.Species);
        string typeInfo = string.IsNullOrEmpty(p.Type2) ? p.Type1 : $"{p.Type1}/{p.Type2}";
        string moves = string.Join("、", p.Moves?.ConvertAll(m => m.Name) ?? new List<string>());
        string baseStats = dex != null ? $"种族值 {dex.BaseStats.HP}/{dex.BaseStats.Attack}/{dex.BaseStats.Defense}/{dex.BaseStats.SpAttack}/{dex.BaseStats.SpDefense}/{dex.BaseStats.Speed}" : "种族值 未知";
        string ivs = $"IV {p.IVs.HP}/{p.IVs.Attack}/{p.IVs.Defense}/{p.IVs.SpAttack}/{p.IVs.SpDefense}/{p.IVs.Speed}";
        string evs = $"EV {p.EVs.HP}/{p.EVs.Attack}/{p.EVs.Defense}/{p.EVs.SpAttack}/{p.EVs.SpDefense}/{p.EVs.Speed}";
        int CalcHP(int bstat, int iv, int ev, int lv) { return (int)Math.Floor((2 * bstat + iv + Math.Floor(ev / 4.0)) * lv / 100.0) + lv + 10; }
        int CalcOther(int bstat, int iv, int ev, int lv, double nm = 1.0) { return (int)Math.Floor((Math.Floor((2 * bstat + iv + Math.Floor(ev / 4.0)) * lv / 100.0) + 5) * nm); }
        string stats = "";
        if (dex != null) {
          int hp = CalcHP(dex.BaseStats.HP, p.IVs.HP, p.EVs.HP, p.Level);
          int atk = CalcOther(dex.BaseStats.Attack, p.IVs.Attack, p.EVs.Attack, p.Level);
          int def = CalcOther(dex.BaseStats.Defense, p.IVs.Defense, p.EVs.Defense, p.Level);
          int spa = CalcOther(dex.BaseStats.SpAttack, p.IVs.SpAttack, p.EVs.SpAttack, p.Level);
          int spd = CalcOther(dex.BaseStats.SpDefense, p.IVs.SpDefense, p.EVs.SpDefense, p.Level);
          int spe = CalcOther(dex.BaseStats.Speed, p.IVs.Speed, p.EVs.Speed, p.Level);
          stats = $"实数值 {hp}/{atk}/{def}/{spa}/{spd}/{spe}";
        }
        var font = Game1.smallFont;
        int lineH = (int)(font.LineSpacing * 0.95f);
        int tx = innerX + 24;
        int ty = innerY + 24;
        StardewValley.Utility.drawTextWithShadow(b, $"{p.Species} Lv{p.Level}", font, new Vector2(tx, ty), Game1.textColor, 1f, 0.00011f);
        StardewValley.Utility.drawTextWithShadow(b, $"属性 {typeInfo} 性格 {p.Nature} 性别 {p.Gender}", font, new Vector2(tx, ty + lineH), Game1.textColor, 1f, 0.00011f);
        StardewValley.Utility.drawTextWithShadow(b, baseStats, font, new Vector2(tx, ty + lineH * 2), Game1.textColor, 1f, 0.00011f);
        StardewValley.Utility.drawTextWithShadow(b, ivs, font, new Vector2(tx, ty + lineH * 3), Game1.textColor, 1f, 0.00011f);
        StardewValley.Utility.drawTextWithShadow(b, evs, font, new Vector2(tx, ty + lineH * 4), Game1.textColor, 1f, 0.00011f);
        if (!string.IsNullOrEmpty(stats)) {
          StardewValley.Utility.drawTextWithShadow(b, stats, font, new Vector2(tx, ty + lineH * 5), Game1.textColor, 1f, 0.00011f);
        }
        StardewValley.Utility.drawTextWithShadow(b, "技能：" + moves, font, new Vector2(tx, ty + lineH * 6), Game1.textColor, 1f, 0.00011f);
      }
    }
    
    private void DrawCellBorder(SpriteBatch b, Rectangle r) {
      IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), 
        r.X, r.Y, r.Width, r.Height, Color.White, 1f, false);
    }
    
    private Texture2D GetPortrait(string species) {
      var tex = ResourceCache.GetPortrait(species);
      if (tex != null) return tex;
      return null;
    }
  }
}
