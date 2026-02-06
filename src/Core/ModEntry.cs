using Microsoft.Xna.Framework;
using System;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Monsters;
using StardewValley.Pathfinding;
using System.Collections.Generic;
using StardewModdingAPI.Utilities;
using Microsoft.Xna.Framework.Graphics;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace StardewPoke;

public class ModEntry : Mod {
  public static IMonitor SMonitor;
  private FollowerManager _manager = new FollowerManager();
  private bool _active;
  private AssetInjection _assets;
  private NpcSummoner _summoner;
  private SpriteMateSummoner _mateSummoner;
  private int _summonCooldown;
  private ModConfig _config;
  private bool _debugOverlay;
  private ShowdownConsoleRunner _psConsole;
  private bool _autoRan;

  public override void Entry(IModHelper helper) {
    SMonitor = Monitor;
    Helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
    Helper.Events.Display.RenderingWorld += OnRenderingWorld;
    _assets = new AssetInjection(Helper, Monitor);
    _config = helper.ReadConfig<ModConfig>();
    _summoner = new NpcSummoner(Monitor, Helper);
    _summoner.SetFrameInterval(_config.FrameIntervalMs);
    _mateSummoner = new SpriteMateSummoner(Monitor);
    Helper.Events.World.DebrisListChanged += OnDebrisListChanged;
    Helper.Events.World.ObjectListChanged += OnObjectsChanged;
    Helper.Events.Input.ButtonsChanged += OnButtonsChanged;
    Helper.Events.Multiplayer.ModMessageReceived += OnModMessageReceived;
    Helper.Events.GameLoop.Saving += OnSaving;
    Helper.Events.GameLoop.Saved += OnSaved;
    _psConsole = new ShowdownConsoleRunner(Helper, Monitor);
  }

  private void OnUpdateTicked(object sender, UpdateTickedEventArgs e) {
    if (!Context.IsWorldReady)
      return;
    var player = Game1.player;
    if (_summonCooldown > 0)
      _summonCooldown--;
    var obj = player?.CurrentItem as StardewValley.Object;
    bool shouldActive = obj != null && obj.ParentSheetIndex == 472;

    if (shouldActive != _active) {
      _active = shouldActive;
      if (!_active) {
        _manager.Clear();
      }
    }

    if (!_active)
      return;

    _manager.Update(player);
    if (Context.IsMultiplayer && Game1.IsMasterGame && e.IsMultipleOf(12)) {
      BroadcastAnimationStates();
    }
    if (_config.ShowdownAutoDebug && !_autoRan && string.IsNullOrEmpty(_psConsole?.CurrentBattleId) && e.IsMultipleOf(30)) {
      _autoRan = true;
      Task.Run(async () => {
        try {
          var id = await _psConsole.StartBattleAsync(
              "gen9customgame", "p1",
              "Pikachu|||thunderbolt,protect||Timid|4,0,0,252,0,252|M", "p2",
              "Charmander|||ember,protect||Timid|4,0,0,252,0,252|M");
          await Task.Delay(500);
          await _psConsole.ChooseAsync("p1", "1");
          await Task.Delay(500);
          await _psConsole.ChooseAsync("p2", "1");
        } catch (Exception ex) {
          Monitor.Log($"自动对战调试失败: {ex.Message}", LogLevel.Error);
        }
      });
    }
  }

  private void OnDebrisListChanged(object sender,
                                   StardewModdingAPI.Events.DebrisListChangedEventArgs e) {
    if (!Context.IsWorldReady)
      return;
    if (_summonCooldown > 0)
      return;
    var player = Game1.player;
    if (player?.currentLocation != e.Location)
      return;
    foreach (var d in e.Added) {
      var item =
          d.item ??
          (!string.IsNullOrEmpty(d.itemId.Value) ? ItemRegistry.Create(d.itemId.Value) : null);
      if (item is StardewValley.Object o) {
        int id = o.ParentSheetIndex;
        if (id == 390 || id == 378 || id == 380 || id == 382 || id == 384 || id == 386) {
          var tile = player.Tile;
          _summoner.SummonAt(player.currentLocation, tile * 1f);
          _summonCooldown = 10;
          break;
        }
      }
    }
  }

  private void OnObjectsChanged(object sender, ObjectListChangedEventArgs e) {}

  private void OnRenderingWorld(object sender, RenderingWorldEventArgs e) {
    if (!Context.IsWorldReady)
      return;
    if (!_active)
      return;
    var npc = _manager.GetCurrentFollower();
    if (npc == null)
      return;
    if (!npc.modData.ContainsKey("TprNou.sdv.mods.StardewPoke.Entity"))
      return;
    var sb = e.SpriteBatch;
    var shadowTex = Game1.shadowTexture;
    if (shadowTex == null)
      return;
    var pos = npc.Position;
    Vector2 drawPos = new Vector2(pos.X + 32f, pos.Y + 64f - 4f);
    Vector2 origin = new Vector2(shadowTex.Width / 2f, shadowTex.Height / 2f);
    float scale = 0.5f;
    float layerDepth = (npc.Position.Y / 10000f) - 0.0001f;
    sb.Draw(shadowTex, drawPos, null, Color.White * 0.85f, 0f, origin, scale,
            Microsoft.Xna.Framework.Graphics.SpriteEffects.None, layerDepth);
    if (_debugOverlay) {
      DrawDebugOverlay(e.SpriteBatch);
    }
  }

  private void OnButtonsChanged(object sender, ButtonsChangedEventArgs e) {
    _debugOverlay = e.Held != null && e.Held.Contains(SButton.LeftAlt);
  }
  private void DrawDebugOverlay(SpriteBatch sb) {
    var info = AStarDebugInfo.Last;
    if (info == null)
      return;
    var colOpen = new Color(0, 180, 255, 140);
    var colClosed = new Color(255, 100, 0, 140);
    var colPath = new Color(0, 255, 0, 200);
    foreach (var p in info.Open) {
      DrawTileBox(sb, p, colOpen);
    }
    foreach (var p in info.Closed) {
      DrawTileBox(sb, p, colClosed);
    }
    foreach (var p in info.Path) {
      DrawTileBox(sb, p, colPath);
    }
  }
  private void DrawTileBox(SpriteBatch sb, Point tile, Color color) {
    var rect = new Rectangle(tile.X * 64, tile.Y * 64, 64, 64);
    var tex = Game1.staminaRect;
    sb.Draw(tex, rect, color);
  }
  private void BroadcastAnimationStates() {
    var states = new List<AnimState>();
    foreach (var loc in Game1.locations) {
      foreach (var c in loc.characters) {
        if (c is CustomCompanion cc) {
          var tile = cc.Tile.ToPoint();
          states.Add(new AnimState { LocationName = loc.NameOrUniqueName, TileX = tile.X,
                                     TileY = tile.Y, Frame = cc.CurrentFrame,
                                     Row = cc.CurrentRow });
        }
      }
    }
    if (states.Count > 0) {
      Helper.Multiplayer.SendMessage(states, "CompanionAnim", new[] { this.ModManifest.UniqueID });
    }
  }
  private void OnSaving(object sender, SavingEventArgs e) {
    string key = "TprNou.sdv.mods.StardewPoke.Entity";
    foreach (var loc in Game1.locations) {
      var removeList = new List<NPC>();
      foreach (var c in loc.characters) {
        if (c != null && c.modData.ContainsKey(key)) {
          removeList.Add(c);
        }
      }
      foreach (var c in removeList) {
        loc.characters.Remove(c);
      }
    }
  }
  private void OnSaved(object sender, SavedEventArgs e) {}
  private void OnModMessageReceived(object sender, ModMessageReceivedEventArgs e) {
    if (e.Type != "CompanionAnim")
      return;
    var states = e.ReadAs<List<AnimState>>();
    foreach (var st in states) {
      var loc = Game1.getLocationFromName(st.LocationName);
      if (loc == null)
        continue;
      foreach (var c in loc.characters) {
        if (c is CustomCompanion cc) {
          var tile = cc.Tile.ToPoint();
          if (tile.X == st.TileX && tile.Y == st.TileY) {
            cc.ApplyAnimationSync(st.Frame, st.Row);
          }
        }
      }
    }
  }
  private class AnimState {
    public string LocationName { get; set; }
    public int TileX { get; set; }
    public int TileY { get; set; }
    public int Frame { get; set; }
    public int Row { get; set; }
  }
}
