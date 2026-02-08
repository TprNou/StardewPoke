using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Monsters;
using StardewValley.BellsAndWhistles;
using StardewModdingAPI;

namespace StardewPoke {
  public class CustomCompanion : NPC {
    private readonly int _frameIntervalMs;
    private int _elapsedMs;
    private int _currentFrame;
    private int _currentRow;
    private Texture2D _texture;
    private string _assetKey;
    private Vector2 _prevPos;
    public const string DataKey = "TprNou.sdv.mods.StardewPoke.Entity";
    public CustomCompanion(Texture2D texture, int frameIntervalMs) : base() {
      _frameIntervalMs = Math.Max(50, frameIntervalMs);
      _elapsedMs = 0;
      _currentFrame = 0;
      _currentRow = 0;
      _texture = texture;
      _assetKey = AssetInjection.RegisterRuntimeTexture(texture);
      int fw = Math.Max(1, texture.Width / 4);
      int fh = Math.Max(1, texture.Height / 4);
      this.Sprite = new AnimatedSprite(_assetKey, 0, fw, fh);
      this.Sprite.loop = true;
      this.Sprite.sourceRect = new Rectangle(0, 0, fw, fh);
      this.Name = AssetInjection.NpcInternalId;
      this.displayName = AssetInjection.NpcDisplayName;
      try {
        var fallback = Game1.content.Load<Texture2D>("Portraits/Abigail");
        if (fallback != null)
          this.Portrait = fallback;
      } catch {
      }
      this.modData[DataKey] = "companion";
      this.farmerPassesThrough = true;
      this.speed = 2;
      _prevPos = this.Position;
    }
    public string AssetKey => _assetKey;
    public int CurrentFrame => _currentFrame;
    public int CurrentRow => _currentRow;
    public void ApplyAnimationSync(int frame, int row) {
      _currentFrame = ((frame % 4) + 4) % 4;
      _currentRow = ((row % 4) + 4) % 4;
      int fw = this.Sprite.SpriteWidth;
      int fh = this.Sprite.SpriteHeight;
      this.Sprite.sourceRect = new Rectangle(_currentFrame * fw, _currentRow * fh, fw, fh);
    }
    public override void update(GameTime time, GameLocation location, long id, bool move) {
      base.update(time, location, id, move);
      int ms = time.ElapsedGameTime.Milliseconds;
      _elapsedMs += ms;
      if (_elapsedMs >= _frameIntervalMs) {
        _elapsedMs = 0;
        _currentFrame = (_currentFrame + 1) % 4;
      }
      Vector2 prev = _prevPos;
      Vector2 cur = this.Position;
      Vector2 delta = cur - prev;
      if (Math.Abs(delta.X) > Math.Abs(delta.Y)) {
        _currentRow = delta.X > 0 ? 1 : 3;
      } else if (Math.Abs(delta.Y) > 0.1f) {
        _currentRow = delta.Y > 0 ? 0 : 2;
      }
      int fw = this.Sprite.SpriteWidth;
      int fh = this.Sprite.SpriteHeight;
      this.Sprite.sourceRect = new Rectangle(_currentFrame * fw, _currentRow * fh, fw, fh);
      _prevPos = cur;
    }
    public override void draw(SpriteBatch b) {
      var src = this.Sprite.sourceRect;
      int scale = Game1.pixelZoom;

      var standingPixelScreenPos = Game1.GlobalToLocal(
          Game1.viewport, new Vector2(this.StandingPixel.X, this.StandingPixel.Y));


      int spriteWidthPixels = src.Width * scale;
      int spriteHeightPixels = src.Height * scale;

      int offsetX = 3 * scale;
      int offsetY = 6 * scale;


      Vector2 targetPosition = standingPixelScreenPos + new Vector2(offsetX, offsetY);
      Vector2 screenPos = targetPosition - new Vector2(spriteWidthPixels / 2, spriteHeightPixels);

      float depth = (float)this.StandingPixel.Y / 10000f;

      b.Draw(_texture, screenPos, src, Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None,
             depth);

      int left = (int)screenPos.X;
      int top = (int)screenPos.Y;
      int width = spriteWidthPixels;
      int height = spriteHeightPixels;

      int baselineActual = top + height;

      b.Draw(Game1.staminaRect, new Rectangle(left, baselineActual, width, 1), Color.Red);
      b.Draw(Game1.staminaRect, new Rectangle(left, top, 1, height), Color.Green);
      b.Draw(Game1.staminaRect, new Rectangle(left + width, top, 1, height), Color.Green);

      var sp = standingPixelScreenPos;
      b.Draw(Game1.staminaRect, new Rectangle((int)sp.X - 5, (int)sp.Y, 10, 1), Color.Yellow);
      b.Draw(Game1.staminaRect, new Rectangle((int)sp.X, (int)sp.Y - 5, 1, 10), Color.Yellow);

      int centerX = left + width / 2;
      b.Draw(Game1.staminaRect, new Rectangle(centerX - 5, top, 10, 1), Color.Blue);
      b.Draw(Game1.staminaRect, new Rectangle(centerX, top, 1, height), Color.Blue);
    }
    public override void ChooseAppearance(LocalizedContentManager content = null) {}
    public override bool checkAction(Farmer who, GameLocation location) {
      string species = null;
      if (this.modData.TryGetValue("TprNou.sdv.mods.StardewPoke.Species", out var s))
        species = s;
      Texture2D portrait = ResourceCache.GetPortrait(species);
      if (portrait != null)
        this.Portrait = portrait;
      string name = species ?? this.displayName ?? "未知宝可梦";
      int level = 5;
      string typeInfo = "未知";
      string moves = "无";
      string nature = "未知";
      string gender = "未知";
      string ivs = "";
      string evs = "";
      string baseStats = "";
      string calcStats = "";
      if (this.modData.TryGetValue("TprNou.sdv.mods.StardewPoke.PokemonInstance", out var pjson)) {
        try {
          var p = System.Text.Json.JsonSerializer.Deserialize<PokemonInstance>(pjson);
          if (p != null) {
            level = p.Level;
            typeInfo = string.IsNullOrEmpty(p.Type2) ? p.Type1 : $"{p.Type1}/{p.Type2}";
            moves = string.Join("、", p.Moves?.ConvertAll(m => m.Name) ?? new System.Collections.Generic.List<string>());
            nature = string.IsNullOrEmpty(p.Nature) ? "未知" : p.Nature;
            gender = string.IsNullOrEmpty(p.Gender) ? "未知" : p.Gender;
            ivs = $"IV {p.IVs.HP}/{p.IVs.Attack}/{p.IVs.Defense}/{p.IVs.SpAttack}/{p.IVs.SpDefense}/{p.IVs.Speed}";
            evs = $"EV {p.EVs.HP}/{p.EVs.Attack}/{p.EVs.Defense}/{p.EVs.SpAttack}/{p.EVs.SpDefense}/{p.EVs.Speed}";
            var dex = SpeciesDex.Get(species ?? p.Species);
            if (dex != null) {
              baseStats = $"种族值 {dex.BaseStats.HP}/{dex.BaseStats.Attack}/{dex.BaseStats.Defense}/{dex.BaseStats.SpAttack}/{dex.BaseStats.SpDefense}/{dex.BaseStats.Speed}";
              int CalcHP(int b, int iv, int ev, int lv) {
                return (int)Math.Floor((2 * b + iv + Math.Floor(ev / 4.0)) * lv / 100.0) + lv + 10;
              }
              int CalcOther(int b, int iv, int ev, int lv, double natureMul = 1.0) {
                return (int)Math.Floor((Math.Floor((2 * b + iv + Math.Floor(ev / 4.0)) * lv / 100.0) + 5) * natureMul);
              }
              var hp = CalcHP(dex.BaseStats.HP, p.IVs.HP, p.EVs.HP, level);
              var atk = CalcOther(dex.BaseStats.Attack, p.IVs.Attack, p.EVs.Attack, level);
              var def = CalcOther(dex.BaseStats.Defense, p.IVs.Defense, p.EVs.Defense, level);
              var spa = CalcOther(dex.BaseStats.SpAttack, p.IVs.SpAttack, p.EVs.SpAttack, level);
              var spd = CalcOther(dex.BaseStats.SpDefense, p.IVs.SpDefense, p.EVs.SpDefense, level);
              var spe = CalcOther(dex.BaseStats.Speed, p.IVs.Speed, p.EVs.Speed, level);
              calcStats = $"实数值 {hp}/{atk}/{def}/{spa}/{spd}/{spe}";
            }
          }
        } catch {}
      }
      string detail = $"名称：{name}\n等级：{level}\n属性：{typeInfo}\n性格：{nature}\n性别：{gender}\n{baseStats}\n{ivs}\n{evs}\n{calcStats}\n技能：{moves}";
      var dlgText = detail + "#$q 1000 null#$r 1000 0 捕捉并加入队伍#……#$r 1000 1 放走#……";
      var dlg = new StardewValley.Dialogue(this, "StardewPoke:PokemonInteract", dlgText);
      dlg.answerQuestionBehavior = OnNpcQuestionAnswered;
      StardewValley.Game1.DrawDialogue(dlg);
      return true;
    }
    private bool OnNpcQuestionAnswered(int whichResponse) {
      var who = Game1.player;
      if (whichResponse == 0) {
        var species = this.modData.TryGetValue("TprNou.sdv.mods.StardewPoke.Species", out var s) ? s : "UNKNOWN";
        PokemonInstance inst = null;
        if (this.modData.TryGetValue("TprNou.sdv.mods.StardewPoke.PokemonInstance", out var pjson)) {
          try { inst = System.Text.Json.JsonSerializer.Deserialize<PokemonInstance>(pjson); } catch {}
        }
        inst ??= SpeciesDex.GenerateDefault(species, 5);
        if (Game1.IsMasterGame) {
          var store = StardewPoke.ModEntry.Instance?.GetStorage();
          bool added = false;
          if (store != null) {
            added = store.TryAddToParty(who, inst);
            if (!added)
              store.AddToPC(who, inst);
            store.Save();
          }
          Game1.drawObjectDialogue(added ? "已捕捉，加入当前队伍。" : "队伍已满，已转存入PC。");
          RemoveSelf();
        } else {
          var msg = new StardewPoke.ModEntry.CaptureMsg { Species = species, LocationName = this.currentLocation?.NameOrUniqueName, TileX = this.TilePoint.X, TileY = this.TilePoint.Y, PlayerId = who.UniqueMultiplayerID };
          var mod = StardewPoke.ModEntry.Instance;
          mod?.Helper.Multiplayer.SendMessage(msg, "PokeCapture", new[] { mod.ModManifest.UniqueID });
        }
        return true;
      } else if (whichResponse == 1) {
        if (Game1.IsMasterGame) {
          RemoveSelf();
          Game1.drawObjectDialogue("已放走。");
        } else {
          var species = this.modData.TryGetValue("TprNou.sdv.mods.StardewPoke.Species", out var s) ? s : "UNKNOWN";
          var msg = new StardewPoke.ModEntry.CaptureMsg { Species = species, LocationName = this.currentLocation?.NameOrUniqueName, TileX = this.TilePoint.X, TileY = this.TilePoint.Y, PlayerId = who.UniqueMultiplayerID };
          var mod = StardewPoke.ModEntry.Instance;
          mod?.Helper.Multiplayer.SendMessage(msg, "PokeRelease", new[] { mod.ModManifest.UniqueID });
        }
        return true;
      }
      return false;
    }
    private void AfterDialogue(Farmer who, string whichAnswer) {
      if (string.Equals(whichAnswer, "catch", StringComparison.OrdinalIgnoreCase)) {
        var species = this.modData.TryGetValue("TprNou.sdv.mods.StardewPoke.Species", out var s) ? s : "UNKNOWN";
        if (Game1.IsMasterGame) {
          var inst = new PokemonInstance { Id = Guid.NewGuid(), Species = species, Level = 5, Experience = 0, Moves = new System.Collections.Generic.List<MoveData>() };
          var store = StardewPoke.ModEntry.Instance?.GetStorage();
          bool added = false;
          if (store != null) {
            added = store.TryAddToParty(who, inst);
            if (!added)
              store.AddToPC(who, inst);
            store.Save();
          }
          if (added)
            Game1.drawObjectDialogue("已捕捉，加入当前队伍。");
          else
            Game1.drawObjectDialogue("队伍已满，已转存入PC。");
          RemoveSelf();
        } else {
          var msg = new StardewPoke.ModEntry.CaptureMsg { Species = species, LocationName = this.currentLocation?.NameOrUniqueName, TileX = this.TilePoint.X, TileY = this.TilePoint.Y, PlayerId = who.UniqueMultiplayerID };
          var mod = StardewPoke.ModEntry.Instance;
          mod?.Helper.Multiplayer.SendMessage(msg, "PokeCapture", new[] { mod.ModManifest.UniqueID });
        }
      } else if (string.Equals(whichAnswer, "release", StringComparison.OrdinalIgnoreCase)) {
        if (Game1.IsMasterGame) {
          RemoveSelf();
          Game1.drawObjectDialogue("已放走。");
        } else {
          var species = this.modData.TryGetValue("TprNou.sdv.mods.StardewPoke.Species", out var s) ? s : "UNKNOWN";
          var msg = new StardewPoke.ModEntry.CaptureMsg { Species = species, LocationName = this.currentLocation?.NameOrUniqueName, TileX = this.TilePoint.X, TileY = this.TilePoint.Y, PlayerId = who.UniqueMultiplayerID };
          var mod = StardewPoke.ModEntry.Instance;
          mod?.Helper.Multiplayer.SendMessage(msg, "PokeRelease", new[] { mod.ModManifest.UniqueID });
        }
      }
    }
    private void RemoveSelf() {
      var loc = this.currentLocation;
      if (loc != null)
        loc.characters.Remove(this);
    }
  }
}
