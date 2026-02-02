using Microsoft.Xna.Framework;
using System;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Monsters;
using StardewValley.Pathfinding;

namespace StardewPoke;

public class ModEntry : Mod {
  private FollowerManager _manager = new FollowerManager();
  private bool _active;
  private AssetInjection _assets;
  private NpcSummoner _summoner;
  private SpriteMateSummoner _mateSummoner;
  private int _summonCooldown;

  public override void Entry(IModHelper helper) {
    Helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
    _assets = new AssetInjection(Helper, Monitor);
    _summoner = new NpcSummoner(Monitor);
    _mateSummoner = new SpriteMateSummoner(Monitor);
    Helper.Events.World.DebrisListChanged += OnDebrisListChanged;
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
          _mateSummoner.SummonAt(player.currentLocation, tile * 1f);
          _summonCooldown = 10;
          break;
        }
      }
    }
  }
}
