using Microsoft.Xna.Framework;
using System;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;
using HarmonyLib;
using StardewValley.Monsters;
using StardewValley.Pathfinding;
using System.Collections.Generic;
using StardewModdingAPI.Utilities;
using Microsoft.Xna.Framework.Graphics;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using StardewPoke.I18n;

namespace StardewPoke;

public class ModEntry : Mod {
  public static IMonitor SMonitor;
  public static ModEntry Instance;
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
  private PokemonStorageManager _storage;
  private ShowdownService _showdownService;
  private BattleTextI18n _battleTextI18n;
  private TranslationService _translationService;

  public override void Entry(IModHelper helper) {
    Instance = this;
    SMonitor = Monitor;
    Helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
    Helper.Events.GameLoop.GameLaunched += OnGameLaunched;
    Helper.Events.Display.RenderingWorld += OnRenderingWorld;
    Helper.Events.Display.WindowResized += OnWindowResized;
    Helper.Events.Display.MenuChanged += OnMenuChanged;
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
    Helper.Events.GameLoop.SaveLoaded += OnSaveLoaded;
    Helper.Events.GameLoop.ReturnedToTitle += OnReturnedToTitle;
    Helper.Events.Content.LocaleChanged += OnLocaleChanged;
    _storage = new PokemonStorageManager(Helper);
    _battleTextI18n = new BattleTextI18n(Helper, Monitor);
    _translationService = new TranslationService(Monitor, Helper);
    _psConsole = new ShowdownConsoleRunner(Helper, Monitor, _translationService);
    try {
      var baseDir = System.IO.Path.Combine(Helper.DirectoryPath, "showdown");
      _showdownService = new ShowdownService(baseDir, _translationService);
      _showdownService.SetLanguage(GetLocale());
      _showdownService.Start();
    } catch { }
    try {
      var harmony = new Harmony(this.ModManifest.UniqueID);
      harmony.Patch(
        original: AccessTools.Method(typeof(GameMenu), nameof(GameMenu.getTabNumberFromName)),
        prefix: new HarmonyMethod(typeof(ModEntry), nameof(GetTabNumberFromNamePrefix))
      );
      harmony.Patch(
        original: AccessTools.Method(typeof(GameMenu), nameof(GameMenu.changeTab)),
        prefix: new HarmonyMethod(typeof(ModEntry), nameof(ChangeTabPrefix)),
        postfix: new HarmonyMethod(typeof(ModEntry), nameof(ChangeTabPostfix))
      );
      harmony.Patch(
        original: AccessTools.Method(typeof(AnimalPage), nameof(AnimalPage.performHoverAction), new Type[]{typeof(int), typeof(int)}),
        prefix: new HarmonyMethod(typeof(ModEntry), nameof(AnimalPagePerformHoverPrefix))
      );
      harmony.Patch(
        original: AccessTools.Method(typeof(AnimalPage), nameof(AnimalPage.draw), new Type[]{typeof(Microsoft.Xna.Framework.Graphics.SpriteBatch)}),
        prefix: new HarmonyMethod(typeof(ModEntry), nameof(AnimalPageDrawPrefix))
      );
      harmony.Patch(
        original: AccessTools.Method(typeof(IClickableMenu), nameof(IClickableMenu.gameWindowSizeChanged), new Type[]{typeof(Rectangle), typeof(Rectangle)}),
        postfix: new HarmonyMethod(typeof(ModEntry), nameof(GameWindowSizeChangedPostfix))
      );
    } catch (Exception ex) {
      Monitor.Log($"Harmony init failed: {ex}", LogLevel.Warn);
    }
    Helper.ConsoleCommands.Add("poke.party", "Show current party info", (name, args) => {
      var who = Game1.player;
      var party = _storage.GetParty(who);
      Monitor.Log($"Party({party.Party.Count}/{party.MaxSize}):", LogLevel.Info);
      foreach (var p in party.Party) {
        Monitor.Log($"- {p.Species} Lv{p.Level} Exp:{p.Experience}", LogLevel.Info);
      }
    });
    Helper.ConsoleCommands.Add("poke.pc", "显示当前玩家PC存储信息", (name, args) => {
      var who = Game1.player;
      var pc = _storage.GetPC(who);
      Monitor.Log($"PC存储({pc.Stored.Count}):", LogLevel.Info);
      foreach (var p in pc.Stored) {
        Monitor.Log($"- {p.Species} Lv{p.Level} Exp:{p.Experience}", LogLevel.Info);
      }
    });
    Helper.ConsoleCommands.Add("poke.detail", "显示当前玩家队伍首位宝可梦的详细信息", (name, args) => {
      var who = Game1.player;
      var party = _storage.GetParty(who);
      if (party.Party.Count == 0) {
        Monitor.Log("队伍为空。", LogLevel.Info);
        return;
      }
      var p = party.Party[0];
      var dex = SpeciesDex.Get(p.Species);
      string typeInfo = string.IsNullOrEmpty(p.Type2) ? p.Type1 : $"{p.Type1}/{p.Type2}";
      string moves = string.Join("、", p.Moves?.ConvertAll(m => m.Name) ?? new System.Collections.Generic.List<string>());
      string ivs = $"IV {p.IVs.HP}/{p.IVs.Attack}/{p.IVs.Defense}/{p.IVs.SpAttack}/{p.IVs.SpDefense}/{p.IVs.Speed}";
      string evs = $"EV {p.EVs.HP}/{p.EVs.Attack}/{p.EVs.Defense}/{p.EVs.SpAttack}/{p.EVs.SpDefense}/{p.EVs.Speed}";
      string baseStats = dex != null ? $"种族值 {dex.BaseStats.HP}/{dex.BaseStats.Attack}/{dex.BaseStats.Defense}/{dex.BaseStats.SpAttack}/{dex.BaseStats.SpDefense}/{dex.BaseStats.Speed}" : "种族值 未知";
      int CalcHP(int b, int iv, int ev, int lv) { return (int)Math.Floor((2 * b + iv + Math.Floor(ev / 4.0)) * lv / 100.0) + lv + 10; }
      int CalcOther(int b, int iv, int ev, int lv, double natureMul = 1.0) { return (int)Math.Floor((Math.Floor((2 * b + iv + Math.Floor(ev / 4.0)) * lv / 100.0) + 5) * natureMul); }
      int hp=0,atk=0,def=0,spa=0,spd=0,spe=0;
      if (dex != null) {
        hp = CalcHP(dex.BaseStats.HP, p.IVs.HP, p.EVs.HP, p.Level);
        atk = CalcOther(dex.BaseStats.Attack, p.IVs.Attack, p.EVs.Attack, p.Level);
        def = CalcOther(dex.BaseStats.Defense, p.IVs.Defense, p.EVs.Defense, p.Level);
        spa = CalcOther(dex.BaseStats.SpAttack, p.IVs.SpAttack, p.EVs.SpAttack, p.Level);
        spd = CalcOther(dex.BaseStats.SpDefense, p.IVs.SpDefense, p.EVs.SpDefense, p.Level);
        spe = CalcOther(dex.BaseStats.Speed, p.IVs.Speed, p.EVs.Speed, p.Level);
      }
      Monitor.Log($"名称：{p.Species} Lv{p.Level}", LogLevel.Info);
      Monitor.Log($"属性：{typeInfo} 性格：{p.Nature} 性别：{p.Gender}", LogLevel.Info);
      Monitor.Log($"{baseStats}", LogLevel.Info);
      Monitor.Log($"{ivs}", LogLevel.Info);
      Monitor.Log($"{evs}", LogLevel.Info);
      if (dex != null) Monitor.Log($"实数值 {hp}/{atk}/{def}/{spa}/{spd}/{spe}", LogLevel.Info);
      Monitor.Log($"技能：{moves}", LogLevel.Info);
    });
    Helper.ConsoleCommands.Add("poke.backup.save", "执行立即备份", (name, args) => {
      _storage.Backup();
      Monitor.Log("备份完成", LogLevel.Alert);
    });
    Helper.ConsoleCommands.Add("poke.backup.restore", "从备份恢复当前存档数据", (name, args) => {
      bool ok = _storage.RestoreLatest();
      Monitor.Log(ok ? "恢复成功" : "未发现备份或恢复失败", ok ? LogLevel.Alert : LogLevel.Warn);
    });
  }
  private void OnGameLaunched(object sender, GameLaunchedEventArgs e) {
    try {
      ResourceCache.Preload(Helper);
      Monitor.Log("资源已预加载。", LogLevel.Trace);
    } catch {}
  }

  private void OnLocaleChanged(object sender, StardewModdingAPI.Events.LocaleChangedEventArgs e) {
    try {
      _showdownService?.SetLanguage(GetLocale());
    } catch { }
  }

  private string GetLocale() {
    var locale = Helper?.Translation?.Locale;
    return string.IsNullOrWhiteSpace(locale) ? "default" : locale;
  }
  private void OnMenuChanged(object sender, MenuChangedEventArgs e) {
    if (e.NewMenu is GameMenu gm) {
      try {
        if (!gm.tabs.Any(t => t.name == "catalogue") && !gm.pages.Any(p => p is PokemonPartyPage)) {
          int insertIndex = 3;
          var page = new PokemonPartyPage(gm.xPositionOnScreen, gm.yPositionOnScreen, gm.width, gm.height, _storage, Game1.player);
          gm.pages.Insert(insertIndex, page);
          int baseX = gm.xPositionOnScreen + 256;
          var tab = new ClickableComponent(new Rectangle(baseX, gm.yPositionOnScreen + IClickableMenu.tabYPositionRelativeToMenuY + 64, 64, 64), "catalogue", "队伍");
          gm.tabs.Insert(insertIndex, tab);
          RecomputeTabs(gm);
          page.SyncWith(gm);
        }
      } catch (Exception ex) {
        Monitor.Log($"插入队伍页面失败: {ex}", LogLevel.Warn);
      }
    }
  }
  public static bool GetTabNumberFromNamePrefix(GameMenu __instance, string name, ref int __result) {
    int idx = __instance.tabs.FindIndex(t => t.name == name);
    if (idx >= 0) { __result = idx; return false; }
    return true;
  }
  public static void ChangeTabPostfix(GameMenu __instance) {
    var page = __instance.GetCurrentPage();
    if (page is MapPage) {
      __instance.invisible = true;
      __instance.width = 800 + IClickableMenu.borderWidth * 2 + 128;
      __instance.initializeUpperRightCloseButton();
    } else {
      __instance.invisible = false;
      __instance.width = 800 + IClickableMenu.borderWidth * 2;
      __instance.initializeUpperRightCloseButton();
    }
    try {
      EnsureCatalogueTab(__instance);
      RecomputeTabs(__instance);
      var pokePage = __instance.pages.OfType<PokemonPartyPage>().FirstOrDefault();
      pokePage?.SyncWith(__instance);
    } catch { }
  }
  public static void ChangeTabPrefix(GameMenu __instance, ref int whichTab) {
    int count = __instance.tabs?.Count ?? 0;
    if (count <= 0) {
      whichTab = 0;
      return;
    }
    if (whichTab < 0) whichTab = 0;
    if (whichTab >= count) whichTab = count - 1;
  }
  private static void EnsureAnimalPageInit(AnimalPage ap) {
    var upBtnField = AccessTools.Field(typeof(AnimalPage), "upButton");
    var downBtnField = AccessTools.Field(typeof(AnimalPage), "downButton");
    var spritesField = AccessTools.Field(typeof(AnimalPage), "sprites");
    var up = upBtnField.GetValue(ap);
    var down = downBtnField.GetValue(ap);
    var sprites = spritesField.GetValue(ap) as System.Collections.IList;
    if (up == null || down == null || sprites == null || sprites.Count == 0) {
      try {
        AccessTools.Method(typeof(AnimalPage), "init")?.Invoke(ap, null);
      } catch { }
    }
  }
  public static void AnimalPagePerformHoverPrefix(AnimalPage __instance, int x, int y) {
    EnsureAnimalPageInit(__instance);
  }
  public static void AnimalPageDrawPrefix(AnimalPage __instance, Microsoft.Xna.Framework.Graphics.SpriteBatch b) {
    EnsureAnimalPageInit(__instance);
  }
  private static void RecomputeTabs(GameMenu gm) {
    for (int i = 0; i < gm.tabs.Count; i++) {
      int x = gm.xPositionOnScreen + 64 * (i + 1);
      int y = gm.yPositionOnScreen + IClickableMenu.tabYPositionRelativeToMenuY + 64;
      gm.tabs[i].bounds = new Rectangle(x, y, 64, 64);
    }
  }
  private void OnWindowResized(object sender, StardewModdingAPI.Events.WindowResizedEventArgs e) {
    if (Game1.activeClickableMenu is GameMenu gm) {
      try {
        var curr = gm.GetCurrentPage();
        if (curr is MapPage) {
          gm.invisible = true;
          gm.width = 800 + IClickableMenu.borderWidth * 2 + 128;
          gm.initializeUpperRightCloseButton();
        } else {
          gm.invisible = false;
          gm.width = 800 + IClickableMenu.borderWidth * 2;
          gm.initializeUpperRightCloseButton();
        }
        int baseX = Game1.uiViewport.Width / 2 - (gm.width) / 2;
        int baseY = Game1.uiViewport.Height / 2 - (gm.height) / 2;
        gm.xPositionOnScreen = baseX;
        gm.yPositionOnScreen = baseY;
        EnsureCatalogueTab(gm);
        RecomputeTabs(gm);
        var pokePage = gm.pages.OfType<PokemonPartyPage>().FirstOrDefault();
        pokePage?.SyncWith(gm);
      } catch { }
    }
  }
  private static void EnsureCatalogueTab(GameMenu gm) {
    bool hasTab = gm.tabs.Any(t => t.name == "catalogue");
    bool hasPage = gm.pages.Any(p => p is PokemonPartyPage);
    if (!hasPage) {
      var page = new PokemonPartyPage(gm.xPositionOnScreen, gm.yPositionOnScreen, gm.width, gm.height, Instance.GetStorage(), Game1.player);
      int idx = Math.Min(3, gm.pages.Count);
      gm.pages.Insert(idx, page);
    }
    if (!hasTab) {
      int idx = Math.Min(3, gm.tabs.Count);
      var tab = new ClickableComponent(new Rectangle(gm.xPositionOnScreen + 64 * (idx + 1), gm.yPositionOnScreen + IClickableMenu.tabYPositionRelativeToMenuY + 64, 64, 64), "catalogue", "队伍");
      gm.tabs.Insert(idx, tab);
    }
  }
  public static void GameWindowSizeChangedPostfix(IClickableMenu __instance, Rectangle oldBounds, Rectangle newBounds) {
    if (__instance is GameMenu gm) {
      try {
        var curr = gm.GetCurrentPage();
        if (curr is MapPage) {
          gm.invisible = true;
          gm.width = 800 + IClickableMenu.borderWidth * 2 + 128;
          gm.initializeUpperRightCloseButton();
        } else {
          gm.invisible = false;
          gm.width = 800 + IClickableMenu.borderWidth * 2;
          gm.initializeUpperRightCloseButton();
        }
        EnsureCatalogueTab(gm);
        RecomputeTabs(gm);
        var pokePage = gm.pages.OfType<PokemonPartyPage>().FirstOrDefault();
        pokePage?.SyncWith(gm);
      } catch { }
    }
  }
  public PokemonStorageManager GetStorage() => _storage;
  public ShowdownService GetShowdownService() => _showdownService;
  public BattleText GetBattleText(string locale = null) => _battleTextI18n.Get(string.IsNullOrWhiteSpace(locale) ? GetLocale() : locale);
  public TranslationService GetTranslationService() => _translationService;
  private void OnSaveLoaded(object sender, SaveLoadedEventArgs e) {
    _storage?.Load();
    _summonCooldown = 0;
    _active = false;
    _manager.Clear();
  }
  private void OnReturnedToTitle(object sender, ReturnedToTitleEventArgs e) {
    try {
      _summonCooldown = 0;
      _active = false;
      _manager.Clear();
      _psConsole?.Stop();
    } catch {}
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
        if (id == 388 || id == 709) {
          StartWildBattle(player);
          break;
        }
      }
    }
  }
  private void StartWildBattle(Farmer player) {
    var partyData = _storage.GetParty(player);
    var pList = new List<Pokemon>();
    if (partyData.Party.Count == 0) {
      pList.Add(PokemonFactory.Create("Pikachu", 5));
    } else {
      foreach (var inst in partyData.Party) {
        var p = ConvertStored(inst);
        if (p != null) pList.Add(p);
      }
    }
    var rng = new Random();
    var wildSpecies = Catalogs.Species.Values.ElementAt(rng.Next(Catalogs.Species.Count));
    var wild = PokemonFactory.Create(wildSpecies.Name, Math.Max(3, (pList.Count > 0 ? pList[0].Level : 5)));
    Game1.activeClickableMenu = new ShowdownBattleMenu(pList, wild);
  }
  private static PokeType ParseType(string s) {
    if (string.IsNullOrWhiteSpace(s)) return PokeType.Normal;
    if (Enum.TryParse<PokeType>(s, true, out var t)) return t;
    return PokeType.Normal;
  }
  private static Pokemon ConvertStored(PokemonInstance inst) {
    if (inst == null || string.IsNullOrWhiteSpace(inst.Species)) return null;
    if (!Catalogs.Species.TryGetValue(inst.Species, out var sp)) {
      sp = new PokemonSpecies { Name = inst.Species, Type1 = ParseType(inst.Type1), Type2 = string.IsNullOrWhiteSpace(inst.Type2) ? null : ParseType(inst.Type2) };
    }
    var p = new Pokemon {
      Species = sp,
      Level = Math.Max(1, inst.Level),
      Gender = string.IsNullOrWhiteSpace(inst.Gender) ? "M" : inst.Gender,
      Status = inst.Status,
      BallType = inst.BallType,
      IVs = new IVs {
        HP = inst.IVs?.HP ?? 0, Attack = inst.IVs?.Attack ?? 0, Defense = inst.IVs?.Defense ?? 0, SpAttack = inst.IVs?.SpAttack ?? 0, SpDefense = inst.IVs?.SpDefense ?? 0, Speed = inst.IVs?.Speed ?? 0
      },
      EVs = new EVs {
        HP = inst.EVs?.HP ?? 0, Attack = inst.EVs?.Attack ?? 0, Defense = inst.EVs?.Defense ?? 0, SpAttack = inst.EVs?.SpAttack ?? 0, SpDefense = inst.EVs?.SpDefense ?? 0, Speed = inst.EVs?.Speed ?? 0
      },
      Nature = new Nature { Name = inst.Nature },
      Ability = new Ability { Name = "Unknown" }
    };
    p.Id = inst.Id;
    p.MoveSet.Moves.Clear();
    foreach (var m in inst.Moves ?? new System.Collections.Generic.List<MoveData>()) {
      if (m == null || string.IsNullOrWhiteSpace(m.Name)) continue;
      if (Catalogs.Moves.TryGetValue(m.Name, out var mv)) {
        var pp = m.PP > 0 ? m.PP : mv.MaxPP;
        p.MoveSet.Moves.Add(new Move { Name = mv.Name, MaxPP = pp, CurrentPP = pp });
      } else {
        var pp = m.PP > 0 ? m.PP : 20;
        p.MoveSet.Moves.Add(new Move { Name = m.Name, MaxPP = pp, CurrentPP = pp });
      }
    }
    if (p.MoveSet.Moves.Count == 0) {
      foreach (var id in sp.Learnset) {
        if (Catalogs.Moves.TryGetValue(id, out var mv)) {
          p.MoveSet.Moves.Add(new Move { Name = mv.Name, Type = mv.Type, Power = mv.Power, IsSpecial = mv.IsSpecial, MaxPP = mv.MaxPP, CurrentPP = mv.MaxPP });
          if (p.MoveSet.Moves.Count >= 4) break;
        }
      }
    }
    p.MaxHealth = PokemonFactory.CalculateStat(sp.BaseHP > 0 ? sp.BaseHP : 50, p.IVs.HP, p.EVs.HP, p.Level, true);
    p.CurrentHealth = Math.Min(Math.Max(1, inst.CurrentHP), p.MaxHealth);
    return p;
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
    _storage?.Save();
  }
  private void OnSaved(object sender, SavedEventArgs e) {
    _storage?.Backup();
  }
  private void OnModMessageReceived(object sender, ModMessageReceivedEventArgs e) {
    if (e.Type == "CompanionAnim") {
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
      return;
    }
    if (e.Type == "PokeCapture" && Game1.IsMasterGame) {
      var msg = e.ReadAs<CaptureMsg>();
      var loc = Game1.getLocationFromName(msg.LocationName);
      if (loc != null) {
        CustomCompanion found = null;
        foreach (var c in loc.characters) {
          if (c is CustomCompanion cc) {
            var tile = cc.Tile.ToPoint();
            if (tile.X == msg.TileX && tile.Y == msg.TileY) {
              found = cc;
              break;
            }
          }
        }
        var who = Game1.GetPlayer(msg.PlayerId, onlyOnline: true) ?? Game1.MasterPlayer;
        if (who != null) {
          var inst = new PokemonInstance { Id = Guid.NewGuid(), Species = msg.Species, Level = 5, Experience = 0, Moves = new List<MoveData>() };
          bool added = _storage.TryAddToParty(who, inst);
          if (!added)
            _storage.AddToPC(who, inst);
          _storage.Save();
        }
        if (found != null)
          loc.characters.Remove(found);
      }
      return;
    }
    if (e.Type == "PokeRelease" && Game1.IsMasterGame) {
      var msg = e.ReadAs<CaptureMsg>();
      var loc = Game1.getLocationFromName(msg.LocationName);
      if (loc != null) {
        CustomCompanion found = null;
        foreach (var c in loc.characters) {
          if (c is CustomCompanion cc) {
            var tile = cc.Tile.ToPoint();
            if (tile.X == msg.TileX && tile.Y == msg.TileY) {
              found = cc;
              break;
            }
          }
        }
        if (found != null)
          loc.characters.Remove(found);
      }
      return;
    }
  }
  private class AnimState {
    public string LocationName { get; set; }
    public int TileX { get; set; }
    public int TileY { get; set; }
    public int Frame { get; set; }
    public int Row { get; set; }
  }
  public class CaptureMsg {
    public string Species { get; set; }
    public string LocationName { get; set; }
    public int TileX { get; set; }
    public int TileY { get; set; }
    public long PlayerId { get; set; }
  }
}
