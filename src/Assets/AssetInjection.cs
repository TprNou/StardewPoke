using System;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley.GameData.Characters;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using System.Collections.Concurrent;

namespace StardewPoke {
  public class AssetInjection {
    private readonly IModHelper _helper;
    private readonly IMonitor _monitor;
    public const string NpcInternalId = "TprNou.sdv.mods.StardewPoke_Mate";
    public const string NpcDisplayName = "Poke Mate";
    private const string RuntimeHorsePrefix = "Mods/TprNou.sdv.mods.StardewPoke/SummonedHorse/";
    private static readonly ConcurrentDictionary<string, Texture2D> _runtimeTextures =
        new ConcurrentDictionary<string, Texture2D>();

    public AssetInjection(IModHelper helper, IMonitor monitor) {
      _helper = helper;
      _monitor = monitor;
      _helper.Events.Content.AssetRequested += OnAssetRequested;
    }

    public static string RegisterRuntimeTexture(Texture2D texture) {
      string key = RuntimeHorsePrefix + Guid.NewGuid().ToString("N");
      _runtimeTextures[key] = texture;
      return key;
    }

    private void OnAssetRequested(object sender, AssetRequestedEventArgs e) {
      const bool DisableGameDataInjection = true;
      try {
        if (!DisableGameDataInjection && e.NameWithoutLocale.IsEquivalentTo("Data/Characters")) {
          e.Edit(asset => {
            var dict = asset.AsDictionary<string, CharacterData>().Data;
            if (!dict.ContainsKey(NpcInternalId)) {
              var data = new CharacterData {
                DisplayName = NpcDisplayName,
                Gender = StardewValley.Gender.Undefined,
                Age = StardewValley.GameData.Characters.NpcAge.Adult,
                Manner = StardewValley.GameData.Characters.NpcManner.Neutral,
                SocialAnxiety = StardewValley.GameData.Characters.NpcSocialAnxiety.Neutral,
                Optimism = StardewValley.GameData.Characters.NpcOptimism.Neutral,
                BirthSeason = StardewValley.Season.Spring,
                BirthDay = 7,
                HomeRegion = "Town",
                IsDarkSkinned = false,
                CanSocialize = "true",
                CanBeRomanced = false,
                CanReceiveGifts = true,
                CanGreetNearbyCharacters = true,
                Calendar = StardewValley.GameData.Characters.CalendarBehavior.AlwaysShown,
                SocialTab = StardewValley.GameData.Characters.SocialTabBehavior.UnknownUntilMet
              };
              dict[NpcInternalId] = data;
            }
          });
        } else if (!DisableGameDataInjection &&
                   e.NameWithoutLocale.IsEquivalentTo("Data/NPCGiftTastes")) {
          e.Edit(asset => {
            var dict = asset.AsDictionary<string, string>().Data;
            if (!dict.ContainsKey(NpcInternalId)) {
              dict[NpcInternalId] = "love 20/like 16/neutral -7/dislike -5/hate -4";
            }
          });
        } else if (!DisableGameDataInjection &&
                   e.NameWithoutLocale.IsEquivalentTo($"Characters/Dialogue/{NpcInternalId}")) {
          e.Edit(asset => {
            var dialog = asset.AsDictionary<string, string>().Data;
            if (!dialog.ContainsKey("Introduction"))
              dialog["Introduction"] = "嘿！我听说你喜欢韭葱，我们一定能成为好朋友。";
            if (!dialog.ContainsKey("fall_1"))
              dialog["fall_1"] = "秋天的风总让我想起丰收的味道。";
            if (!dialog.ContainsKey("leaveConversation"))
              dialog["leaveConversation"] = "回头见！";
          });
        } else if (e.NameWithoutLocale.BaseName.StartsWith(RuntimeHorsePrefix,
                                                           StringComparison.Ordinal)) {
          string assetKey = e.NameWithoutLocale.BaseName;
          if (_runtimeTextures.TryGetValue(assetKey, out var tex) && tex != null) {
            e.LoadFrom(() => CloneTexture(tex, assetKey), AssetLoadPriority.Exclusive);
          }
        }
      } catch (Exception ex) {
        _monitor.Log($"Asset injection error: {ex}", LogLevel.Warn);
      }
    }

    private static Texture2D CloneTexture(Texture2D source, string nameForDebug = null) {
      if (source == null)
        return null;
      var device = Game1.graphics?.GraphicsDevice;
      if (device == null)
        return source;
      var clone = new Texture2D(device, source.Width, source.Height);
      try {
        var data = new Microsoft.Xna.Framework.Color[source.Width * source.Height];
        source.GetData(data);
        clone.SetData(data);
      } catch {
      }
      try {
        clone.Name = string.IsNullOrEmpty(nameForDebug) ? source.Name : nameForDebug;
      } catch {
      }
      return clone;
    }
  }
}
