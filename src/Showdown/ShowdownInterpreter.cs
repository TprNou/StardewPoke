using System;
using System.Collections.Generic;
using StardewPoke.I18n;

namespace StardewPoke {
  public class ShowdownInterpreter {
    private string _lang = "default";
    private readonly TranslationService _translationService;

    public ShowdownInterpreter(TranslationService translationService) {
      _translationService = translationService;
    }

    public void SetLanguage(string lang) {
      _lang = string.IsNullOrWhiteSpace(lang) ? "default" : lang;
    }
    private BattleText Bt => ModEntry.Instance?.GetBattleText(_lang);

    private string F(string key, params string[] args) {
      var format = Bt?.Get(key);
      if (string.IsNullOrEmpty(format)) {
          return args != null && args.Length > 0 ? args[0] : string.Empty;
      }
      try {
        return string.Format(format, args);
      } catch {
        return format;
      }
    }
    private string A(string key, Dictionary<string, string> args = null) {
      var bt = Bt;
      if (bt == null)
        return string.Empty;
      return bt.Format(key, args);
    }
    private bool Has(string key) {
      var bt = Bt;
      return bt != null && !string.IsNullOrEmpty(bt.Get(key));
    }
    private static readonly HashSet<string> _ignore = new HashSet<string>(
        StringComparer.OrdinalIgnoreCase) { "t:",   "gametype", "player",   "gen",
                                            "tier", "",         "teamsize", "upkeep" };
    private static string ShortName(string id) {
      var i = id.IndexOf(":");
      if (i >= 0)
        return id.Substring(i + 2);
      return id;
    }
    private static string StripHeader(string s, string header) {
      if (string.IsNullOrEmpty(s))
        return string.Empty;
      if (s.StartsWith(header, StringComparison.OrdinalIgnoreCase))
        return s.Substring(header.Length).TrimStart();
      return s;
    }
    private static Dictionary<string, string> ParseTags(string[] parts, int startIndex) {
      var tags = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
      for (int i = startIndex; i < parts.Length; i++) {
        var p = parts[i];
        if (string.IsNullOrEmpty(p))
          continue;
        if (string.Equals(p, "[fail]", StringComparison.OrdinalIgnoreCase)) {
          tags["fail"] = "1";
          continue;
        }
        if (string.Equals(p, "[already]", StringComparison.OrdinalIgnoreCase)) {
          tags["already"] = "1";
          continue;
        }
        if (string.Equals(p, "[eat]", StringComparison.OrdinalIgnoreCase)) {
          tags["eat"] = "1";
          continue;
        }
        if (string.Equals(p, "[use]", StringComparison.OrdinalIgnoreCase)) {
          tags["use"] = "1";
          continue;
        }
        if (string.Equals(p, "[weaken]", StringComparison.OrdinalIgnoreCase)) {
          tags["weaken"] = "1";
          continue;
        }
        if (p.StartsWith("[still]", StringComparison.OrdinalIgnoreCase)) {
          tags["still"] = "1";
          continue;
        }
        if (p.StartsWith("[from] ", StringComparison.OrdinalIgnoreCase))
          tags["from"] = p.Substring(7);
        else if (p.StartsWith("[of] ", StringComparison.OrdinalIgnoreCase))
          tags["of"] = p.Substring(5);
        else if (p.StartsWith("[msg] ", StringComparison.OrdinalIgnoreCase))
          tags["msg"] = p.Substring(6);
      }
      return tags;
    }
    private string StatName(string statId) {
      if (string.IsNullOrWhiteSpace(statId))
        return string.Empty;
      var id = statId.Trim().ToLowerInvariant();
      var bt = Bt;
      var name = bt?.Get($"{id}.statName");
      if (!string.IsNullOrEmpty(name))
        return name;
      return statId;
    }
    private string SideToTeamLabel(string side) {
      if (string.IsNullOrWhiteSpace(side))
        return string.Empty;
      if (side.StartsWith("p1", StringComparison.OrdinalIgnoreCase))
        return Bt?.Get("team_my") ?? "My side";
      if (side.StartsWith("p2", StringComparison.OrdinalIgnoreCase))
        return Bt?.Get("team_opp") ?? "Opponent side";
      return side;
    }
    public IEnumerable<ShowdownEvent> Parse(string text) {
      var list = new List<ShowdownEvent>();
      if (string.IsNullOrEmpty(text))
        return list;
      foreach (var line in text.Split('\n')) {
        if (!line.StartsWith("|")) {
          list.Add(
              new ShowdownEvent { Type = ShowdownEventType.Message, Raw = F("message", line) });
          continue;
        }
        var parts = line.Split('|');
        if (parts.Length < 2)
          continue;
        var cmd = parts[1];
        if (_ignore.Contains(cmd))
          continue;
        var ev = new ShowdownEvent { Raw = line };
        switch (cmd) {
          case "start":
            ev.Type = ShowdownEventType.Started;
            ev.Raw = A("battle.start");
            break;
          case "error":
            ev.Type = ShowdownEventType.Message;
            var errMsg = parts.Length > 2 ? parts[2] : "";
            if (errMsg.StartsWith("[Invalid choice]")) {
               errMsg = "无效的选择: " + errMsg.Substring(16);
            } else if (errMsg.StartsWith("[Unavailable choice]")) {
               errMsg = "不可用的选择: " + errMsg.Substring(20);
            } else {
               errMsg = "错误: " + errMsg;
            }
            ev.Raw = errMsg;
            break;
          case "":
            continue;
          case "turn":
            ev.Type = ShowdownEventType.Turn;
            if (parts.Length > 2)
              ev.Data["turn"] = parts[2];
            ev.Raw = F("turn", parts.Length > 2 ? parts[2] : "");
            break;
          case "drag":
            ev.Type = ShowdownEventType.Message; // drag is treated as message or switch depending on context, but here it updates pokemon
            // Note: drag logic might need to be consistent with switch if we want to update sprites too. 
            // The original code set it to Message. Let's keep it Message for now but check if it should be Switch.
            // Actually, for sprite update, we need the event to carry species info.
            // Let's change Type to Switch so ShowdownBattleMenu can pick it up easily, or keep Message and ensure ShowdownBattleMenu handles it.
            // The user only complained about "switch" sprite update, but "drag" is also a switch.
            // However, changing Type might have side effects. Let's stick to modifying the text first.
            // Wait, if I change Type to Switch, I can reuse the logic in ShowdownBattleMenu.
            // But let's look at ShowdownInterpreter.cs again. "switch" sets Type = Switch. "drag" sets Type = Message.
            // If I want "drag" to update sprites, I should probably set it to Switch or handle it in Menu.
            // For now, let's fix the text format.
            
            if (parts.Length > 2)
              ev.Data["who"] = parts[2];
            if (parts.Length > 3)
              ev.Data["species"] = parts[3].Split(',')[0];
            
            var dragPlayer = (parts.Length > 2 && parts[2].Length >= 2) ? parts[2].Substring(0, 2).ToUpper() : "??";
            var dragNickname = ShortName(parts.Length > 2 ? parts[2] : "");
            var dragSpecies = ev.Data.TryGetValue("species", out var dsp) ? dsp : "";
            var translatedDragSpecies = _translationService?.GetPokemonName(dragSpecies) ??
                                    (ev.Data.TryGetValue("species", out var dsp2) ? dsp2 : "");

             // If nickname is the same as species (English), use the translated species name
            if (string.Equals(dragNickname, dragSpecies, StringComparison.OrdinalIgnoreCase)) {
                dragNickname = translatedDragSpecies;
            } else {
                 dragNickname = _translationService?.GetPokemonName(dragNickname) ?? dragNickname;
            }

            ev.Raw = F("drag", dragPlayer, dragNickname);
            break;
          case "detailschange":
            ev.Type = ShowdownEventType.Message;
            if (parts.Length > 2)
              ev.Data["who"] = parts[2];
            if (parts.Length > 3)
              ev.Data["species"] = parts[3].Split(',')[0];
            var translatedSpeciesDetails =
                _translationService?.GetPokemonName(
                    ev.Data.TryGetValue("species", out var nsp) ? nsp : "") ??
                (ev.Data.TryGetValue("species", out var nsp2) ? nsp2 : "");
            ev.Raw =
                F("details", ShortName(parts.Length > 2 ? parts[2] : ""), translatedSpeciesDetails);
            break;
          case "move":
            ev.Type = ShowdownEventType.Move;
            if (parts.Length > 2)
              ev.Data["who"] = parts[2];
            if (parts.Length > 3)
              ev.Data["move"] = parts[3];
            var target = parts.Length > 4 ? parts[4] : "";
            var translatedTarget =
                _translationService?.GetPokemonName(ShortName(target)) ?? ShortName(target);
            var tail = string.IsNullOrEmpty(target) ? "" : (" → " + translatedTarget);
            var translatedMove =
                _translationService?.GetMoveName(parts.Length > 3 ? parts[3] : "") ??
                (parts.Length > 3 ? parts[3] : "");
            var translatedPokemon =
                _translationService?.GetPokemonName(ShortName(parts[2])) ?? ShortName(parts[2]);
            ev.Raw = F("move", translatedPokemon, translatedMove, tail);
            break;
          case "cant":
            ev.Type = ShowdownEventType.Message;
            var cantPokemon =
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                ShortName(parts.Length > 2 ? parts[2] : "");
            var cantReason = parts.Length > 3 ? parts[3] : "";
            var cantMove = parts.Length > 4 ? parts[4] : "";
            if (string.Equals(cantReason, "nopp", StringComparison.OrdinalIgnoreCase)) {
              cantMove = StripHeader(cantMove, "move:");
              var translatedCantMove = _translationService?.GetMoveName(cantMove) ?? cantMove;
              ev.Raw =
                  A("nopp.cant", new Dictionary<string, string> { { "POKEMON", cantPokemon },
                                                                  { "MOVE", translatedCantMove } });
            } else if (string.Equals(cantReason, "recharge", StringComparison.OrdinalIgnoreCase)) {
              ev.Raw =
                  A("recharge.cant", new Dictionary<string, string> { { "POKEMON", cantPokemon } });
            } else if (string.Equals(cantReason, "flinch", StringComparison.OrdinalIgnoreCase)) {
              ev.Raw =
                  A("flinch.cant", new Dictionary<string, string> { { "POKEMON", cantPokemon } });
            } else {
              var mv = StripHeader(cantMove, "move:");
              var translatedMv = _translationService?.GetMoveName(mv) ?? mv;
              if (!string.IsNullOrEmpty(mv)) {
                 // cant uses {0}, {1} placeholders
                 ev.Raw = F("cant", cantPokemon, translatedMv, ""); 
              } else {
                 ev.Raw = A("cantNoMove", new Dictionary<string, string> { { "POKEMON", cantPokemon } });
              }
              if (string.IsNullOrEmpty(ev.Raw)) {
                var mvTail = string.IsNullOrEmpty(translatedMv) ? "" : ("：" + translatedMv);
                ev.Raw = F("cant", cantPokemon, cantReason, mvTail);
              }
            }
            break;
          case "-damage":
            ev.Type = ShowdownEventType.Damage;
            if (parts.Length > 2)
              ev.Data["who"] = parts[2];
            if (parts.Length > 3)
              ev.Data["hp"] = parts[3];
            var dmgPokemon =
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                ShortName(parts.Length > 2 ? parts[2] : "");
            var dmgTags = ParseTags(parts, 4);
            var dmgFrom = dmgTags.TryGetValue("from", out var df) ? df : "";
            var dmgOf = dmgTags.TryGetValue("of", out var dof) ? ShortName(dof) : "";
            var translatedDmgOf = _translationService?.GetPokemonName(dmgOf) ?? dmgOf;
            if (string.Equals(dmgFrom, "recoil", StringComparison.OrdinalIgnoreCase)) {
              ev.Raw =
                  A("recoil.damage", new Dictionary<string, string> { { "POKEMON", dmgPokemon } });
            } else if (string.Equals(dmgFrom, "confusion", StringComparison.OrdinalIgnoreCase)) {
              ev.Raw = A("confusion.damage");
            } else if (dmgFrom.StartsWith("item:", StringComparison.OrdinalIgnoreCase) &&
                       !string.IsNullOrEmpty(dmgOf)) {
              ev.Raw =
                  A("damageFromPokemon",
                    new Dictionary<string, string> { { "POKEMON", dmgPokemon },
                                                     { "SOURCE", translatedDmgOf },
                                                     { "ITEM", StripHeader(dmgFrom, "item:") } });
            } else if (dmgFrom.StartsWith("item:", StringComparison.OrdinalIgnoreCase)) {
              ev.Raw = A("damageFromItem", new Dictionary<string, string> {
                { "POKEMON", dmgPokemon }, { "ITEM", StripHeader(dmgFrom, "item:") }
              });
            } else if (dmgFrom.StartsWith("move:", StringComparison.OrdinalIgnoreCase)) {
              var translatedDamageMove =
                  _translationService?.GetMoveName(StripHeader(dmgFrom, "move:")) ??
                  StripHeader(dmgFrom, "move:");
              ev.Raw = A("damageFromPartialTrapping",
                         new Dictionary<string, string> { { "POKEMON", dmgPokemon },
                                                          { "MOVE", translatedDamageMove } });
            } else {
              // damage key uses {0}, {1} placeholders
              ev.Raw = F("damage", dmgPokemon, parts.Length > 3 ? parts[3] : "");
            }
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = F("damage", dmgPokemon, parts.Length > 3 ? parts[3] : "");
            break;
          case "-heal":
            ev.Type = ShowdownEventType.Damage;
            if (parts.Length > 2)
              ev.Data["who"] = parts[2];
            if (parts.Length > 3)
              ev.Data["hp"] = parts[3];
            var healPokemon =
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                ShortName(parts.Length > 2 ? parts[2] : "");
            var healTags = ParseTags(parts, 4);
            var healFrom = healTags.TryGetValue("from", out var hf) ? hf : "";
            var healOf = healTags.TryGetValue("of", out var hof) ? ShortName(hof) : "";
            var translatedHealOf = _translationService?.GetPokemonName(healOf) ?? healOf;
            if (string.Equals(healFrom, "drain", StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrEmpty(healOf)) {
              ev.Raw = A("drain.heal",
                         new Dictionary<string, string> { { "SOURCE", translatedHealOf } });
            } else if (healFrom.IndexOf("Z-Power", StringComparison.OrdinalIgnoreCase) >= 0) {
              ev.Raw = A("healFromZEffect",
                         new Dictionary<string, string> { { "POKEMON", healPokemon } });
            } else if (!string.IsNullOrEmpty(healFrom)) {
              var effect =
                  StripHeader(StripHeader(StripHeader(healFrom, "move:"), "ability:"), "item:");
              var translatedEffect = _translationService?.GetMoveName(effect) ?? effect;
              ev.Raw = A("healFromEffect",
                         new Dictionary<string, string> { { "POKEMON", healPokemon },
                                                          { "EFFECT", translatedEffect } });
            } else {
              // heal key uses {0}, {1} placeholders
              ev.Raw = F("heal", healPokemon, parts.Length > 3 ? parts[3] : "");
            }
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = F("heal", healPokemon, parts.Length > 3 ? parts[3] : "");
            break;
          case "-miss":
            ev.Type = ShowdownEventType.Message;
            var translatedMissPokemon =
                _translationService?.GetPokemonName(ShortName(parts.Length > 3 ? parts[3] : "")) ??
                ShortName(parts.Length > 3 ? parts[3] : "");
            if (parts.Length > 3) {
              // miss key uses {0}, {1} placeholders, so we skip A and use F below
            } else {
              var translatedMissSource = _translationService?.GetPokemonName(
                                             ShortName(parts.Length > 2 ? parts[2] : "")) ??
                                         ShortName(parts.Length > 2 ? parts[2] : "");
              ev.Raw = A("missNoPokemon",
                         new Dictionary<string, string> { { "SOURCE", translatedMissSource } });
            }
            if (string.IsNullOrEmpty(ev.Raw)) {
              var missTarget = parts.Length > 3 ? (" → " + translatedMissPokemon) : "";
              var translatedMissSource = _translationService?.GetPokemonName(
                                             ShortName(parts.Length > 2 ? parts[2] : "")) ??
                                         ShortName(parts.Length > 2 ? parts[2] : "");
              ev.Raw = F("miss", translatedMissSource, missTarget);
            }
            break;
          case "-crit":
            ev.Type = ShowdownEventType.Message;
            if (parts.Length > 2) {
              var translatedCritPokemon =
                  _translationService?.GetPokemonName(ShortName(parts[2])) ?? ShortName(parts[2]);
              ev.Raw = A("critSpread",
                         new Dictionary<string, string> { { "POKEMON", translatedCritPokemon } });
            }
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = A("crit");
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = F("crit");
            break;
          case "-supereffective":
            ev.Type = ShowdownEventType.Message;
            if (parts.Length > 2) {
              var translatedSuperEffectivePokemon =
                  _translationService?.GetPokemonName(ShortName(parts[2])) ?? ShortName(parts[2]);
              ev.Raw = A("superEffectiveSpread",
                         new Dictionary<string, string> { { "POKEMON",
                                                            translatedSuperEffectivePokemon } });
            }
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = A("superEffective");
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = F("supereffective");
            break;
          case "-resisted":
            ev.Type = ShowdownEventType.Message;
            if (parts.Length > 2) {
              var translatedResistedPokemon =
                  _translationService?.GetPokemonName(ShortName(parts[2])) ?? ShortName(parts[2]);
              ev.Raw =
                  A("resistedSpread",
                    new Dictionary<string, string> { { "POKEMON", translatedResistedPokemon } });
            }
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = A("resisted");
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = F("resisted");
            break;
          case "-immune":
            ev.Type = ShowdownEventType.Message;
            var translatedImmunePokemon =
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                ShortName(parts.Length > 2 ? parts[2] : "");
            if (parts.Length > 2)
              ev.Raw = A("immune",
                         new Dictionary<string, string> { { "POKEMON", translatedImmunePokemon } });
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = A("immuneNoPokemon");
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = F("immune", translatedImmunePokemon);
            break;
          case "-activate":
            ev.Type = ShowdownEventType.Message;
            var actPokemon =
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                ShortName(parts.Length > 2 ? parts[2] : "");
            var actEffect = parts.Length > 3 ? parts[3] : "";
            if (string.Equals(actEffect, "struggle", StringComparison.OrdinalIgnoreCase)) {
              ev.Raw = A("struggle.activate");
            } else if (actEffect.IndexOf("Dynamax", StringComparison.OrdinalIgnoreCase) >= 0) {
              ev.Raw =
                  A("dynamax.block", new Dictionary<string, string> { { "POKEMON", actPokemon } });
            } else {
              var nestedKey = $"{actEffect}.activate";
              if (Has(nestedKey))
                ev.Raw = A(nestedKey, new Dictionary<string, string> { { "POKEMON", actPokemon } });
              var effect =
                  StripHeader(StripHeader(StripHeader(actEffect, "move:"), "ability:"), "item:");
              var translatedEffect = _translationService?.GetMoveName(effect) ?? effect;
              if (string.IsNullOrEmpty(ev.Raw))
                ev.Raw =
                    A("activate", new Dictionary<string, string> { { "EFFECT", translatedEffect },
                                                                   { "POKEMON", actPokemon } });
            }
            break;
          case "-item":
            ev.Type = ShowdownEventType.Message;
            var itemPokemon =
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                ShortName(parts.Length > 2 ? parts[2] : "");
            var itemName = parts.Length > 3 ? StripHeader(parts[3], "item:") : "";
            var itemTags = ParseTags(parts, 4);
            var itemFrom = itemTags.TryGetValue("from", out var ifrom) ? ifrom : "";
            var itemOf = itemTags.TryGetValue("of", out var iof) ? ShortName(iof) : "";
            var translatedItemOf = _translationService?.GetPokemonName(itemOf) ?? itemOf;
            if (itemTags.ContainsKey("weaken")) {
              ev.Raw =
                  A("activateWeaken", new Dictionary<string, string> { { "POKEMON", itemPokemon },
                                                                       { "ITEM", itemName } });
            } else if (itemTags.ContainsKey("use")) {
              ev.Raw =
                  A("activateItem", new Dictionary<string, string> { { "POKEMON", itemPokemon },
                                                                     { "ITEM", itemName } });
            } else if (!string.IsNullOrEmpty(itemOf) &&
                       (itemFrom.IndexOf("Thief", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        itemFrom.IndexOf("Covet", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        itemFrom.IndexOf("Magician", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        itemFrom.IndexOf("Pickpocket", StringComparison.OrdinalIgnoreCase) >= 0)) {
              ev.Raw = A("takeItem", new Dictionary<string, string> {
                { "POKEMON", itemPokemon }, { "SOURCE", translatedItemOf }, { "ITEM", itemName }
              });
            } else {
              ev.Raw =
                  A("activateItem", new Dictionary<string, string> { { "POKEMON", itemPokemon },
                                                                     { "ITEM", itemName } });
            }
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = F("item", itemPokemon, itemName);
            break;
          case "-enditem":
            ev.Type = ShowdownEventType.Message;
            var endItemPokemon =
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                ShortName(parts.Length > 2 ? parts[2] : "");
            var endItemName = parts.Length > 3 ? StripHeader(parts[3], "item:") : "";
            var endItemTags = ParseTags(parts, 4);
            if (endItemTags.ContainsKey("weaken")) {
              ev.Raw =
                  A("eatItemWeaken", new Dictionary<string, string> { { "POKEMON", endItemPokemon },
                                                                      { "ITEM", endItemName } });
            } else if (endItemTags.ContainsKey("eat")) {
              ev.Raw = A("eatItem", new Dictionary<string, string> { { "POKEMON", endItemPokemon },
                                                                     { "ITEM", endItemName } });
            } else {
              ev.Raw =
                  A("removeItem", new Dictionary<string, string> { { "POKEMON", endItemPokemon },
                                                                   { "ITEM", endItemName } });
            }
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = F("enditem", endItemPokemon, endItemName);
            break;
          case "-ability":
            ev.Type = ShowdownEventType.Message;
            var abilityPokemon =
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                ShortName(parts.Length > 2 ? parts[2] : "");
            var abilityName = parts.Length > 3 ? StripHeader(parts[3], "ability:") : "";
            var abilityTags = ParseTags(parts, 4);
            var abilityOf = abilityTags.TryGetValue("of", out var aof) ? ShortName(aof) : "";
            var translatedAbilityOf = _translationService?.GetPokemonName(abilityOf) ?? abilityOf;
            if (!string.IsNullOrEmpty(abilityOf)) {
              ev.Raw = A("activateAbilityOn",
                         new Dictionary<string, string> { { "POKEMON", abilityPokemon },
                                                          { "ABILITY", abilityName },
                                                          { "SOURCE", translatedAbilityOf } });
            } else {
              ev.Raw = A("activateAbility",
                         new Dictionary<string, string> { { "POKEMON", abilityPokemon },
                                                          { "ABILITY", abilityName } });
            }
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = F("ability", abilityPokemon, abilityName);
            break;
          case "-endability":
            ev.Type = ShowdownEventType.Message;
            var endAbilityPokemon =
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                ShortName(parts.Length > 2 ? parts[2] : "");
            ev.Raw = A("endAbility",
                       new Dictionary<string, string> { { "POKEMON", endAbilityPokemon } });
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = F("endability", endAbilityPokemon);
            break;
          case "-start":
            ev.Type = ShowdownEventType.Message;
            var startPokemon =
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                ShortName(parts.Length > 2 ? parts[2] : "");
            var startEffect = parts.Length > 3 ? parts[3] : "";
            var startTags = ParseTags(parts, 4);
            if (startEffect.IndexOf("Dynamax", StringComparison.OrdinalIgnoreCase) >= 0) {
              ev.Raw = A("dynamax.start",
                         new Dictionary<string, string> { { "POKEMON", startPokemon } });
            } else {
              if (string.Equals(startEffect, "confusion", StringComparison.OrdinalIgnoreCase) &&
                  startTags.ContainsKey("already")) {
                ev.Raw = A("confusion.alreadyStarted",
                           new Dictionary<string, string> { { "POKEMON", startPokemon } });
              } else if (string.Equals(startEffect, "confusion",
                                       StringComparison.OrdinalIgnoreCase) &&
                         startTags.TryGetValue("from", out var fromFatigue) &&
                         string.Equals(fromFatigue, "fatigue",
                                       StringComparison.OrdinalIgnoreCase)) {
                ev.Raw = A("confusion.startFromFatigue",
                           new Dictionary<string, string> { { "POKEMON", startPokemon } });
              } else {
                var nestedKey = $"{startEffect}.start";
                if (Has(nestedKey))
                  ev.Raw =
                      A(nestedKey, new Dictionary<string, string> { { "POKEMON", startPokemon } });
              }
              if (string.IsNullOrEmpty(ev.Raw))
                ev.Raw = A("start", new Dictionary<string, string> {
                  { "EFFECT",
                    StripHeader(StripHeader(StripHeader(startEffect, "move:"), "ability:"),
                                "item:") },
                  { "POKEMON", startPokemon }
                });
            }
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = F("volatile_start", startPokemon, startEffect);
            break;
          case "-end":
            ev.Type = ShowdownEventType.Message;
            var endPokemon =
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                ShortName(parts.Length > 2 ? parts[2] : "");
            var endEffect = parts.Length > 3 ? parts[3] : "";
            var endTags = ParseTags(parts, 4);
            if (endEffect.IndexOf("Dynamax", StringComparison.OrdinalIgnoreCase) >= 0) {
              ev.Raw =
                  A("dynamax.end", new Dictionary<string, string> { { "POKEMON", endPokemon } });
            } else {
              if (string.Equals(endEffect, "confusion", StringComparison.OrdinalIgnoreCase) &&
                  endTags.TryGetValue("from", out var endFrom) &&
                  endFrom.StartsWith("item:", StringComparison.OrdinalIgnoreCase)) {
                ev.Raw = A("confusion.endFromItem", new Dictionary<string, string> {
                  { "POKEMON", endPokemon }, { "ITEM", StripHeader(endFrom, "item:") }
                });
              } else {
                var nestedKey = $"{endEffect}.end";
                if (Has(nestedKey))
                  ev.Raw =
                      A(nestedKey, new Dictionary<string, string> { { "POKEMON", endPokemon } });
              }
              if (string.IsNullOrEmpty(ev.Raw))
                ev.Raw = A("end", new Dictionary<string, string> {
                  { "EFFECT", StripHeader(StripHeader(StripHeader(endEffect, "move:"), "ability:"),
                                          "item:") },
                  { "POKEMON", endPokemon }
                });
            }
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = F("volatile_end", endPokemon, endEffect);
            break;
          case "-prepare":
            ev.Type = ShowdownEventType.Message;
            var preparePokemon =
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                ShortName(parts.Length > 2 ? parts[2] : "");
            var prepareMove = _translationService?.GetMoveName(parts.Length > 3 ? parts[3] : "") ??
                              (parts.Length > 3 ? parts[3] : "");
            ev.Raw = F("prepare", preparePokemon, prepareMove);
            break;
          case "-formechange":
            ev.Type = ShowdownEventType.Message;
            var formeChangePokemon =
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                ShortName(parts.Length > 2 ? parts[2] : "");
            var formeChangeSpecies = _translationService?.GetPokemonName(
                                         parts.Length > 3 ? parts[3].Split(',')[0] : "") ??
                                     (parts.Length > 3 ? parts[3].Split(',')[0] : "");
            ev.Raw = F("formechange", formeChangePokemon, formeChangeSpecies);
            break;
          case "-mega":
            ev.Type = ShowdownEventType.Message;
            var megaPokemon =
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                ShortName(parts.Length > 2 ? parts[2] : "");
            var megaItem = parts.Length > 3 ? StripHeader(parts[3], "item:") : "";
            if (string.IsNullOrEmpty(megaItem))
              ev.Raw =
                  A("megaNoItem", new Dictionary<string, string> { { "POKEMON", megaPokemon } });
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = A("mega", new Dictionary<string, string> { { "POKEMON", megaPokemon },
                                                                  { "ITEM", megaItem } });
            break;
          case "-primal":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = A("primal", new Dictionary<string, string> {
              { "POKEMON",
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                    ShortName(parts.Length > 2 ? parts[2] : "") }
            });
            break;
          case "-zpower":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = A("zPower", new Dictionary<string, string> {
              { "POKEMON",
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                    ShortName(parts.Length > 2 ? parts[2] : "") }
            });
            break;
          case "-zbroken":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = A("zBroken", new Dictionary<string, string> {
              { "POKEMON",
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                    ShortName(parts.Length > 2 ? parts[2] : "") }
            });
            break;
          case "-terastallize":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = A("terastallize", new Dictionary<string, string> {
              { "POKEMON", ShortName(parts.Length > 2 ? parts[2] : "") },
              { "TYPE", parts.Length > 3 ? parts[3] : "" }
            });
            break;
          case "-transform":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = A("transform", new Dictionary<string, string> {
              { "POKEMON", ShortName(parts.Length > 2 ? parts[2] : "") }
            });
            break;
          case "-typechange":
            ev.Type = ShowdownEventType.Message;
            var tcPokemon = ShortName(parts.Length > 2 ? parts[2] : "");
            var tcType = parts.Length > 3 ? parts[3] : "";
            var tcTags = ParseTags(parts, 4);
            var tcFrom = tcTags.TryGetValue("from", out var tcf) ? tcf : "";
            if (!string.IsNullOrEmpty(tcFrom)) {
              ev.Raw = A("typeChangeFromEffect", new Dictionary<string, string> {
                { "POKEMON", tcPokemon },
                { "TYPE", tcType },
                { "EFFECT", StripHeader(StripHeader(tcFrom, "ability:"), "move:") }
              });
            } else {
              ev.Raw = A("typeChange", new Dictionary<string, string> { { "POKEMON", tcPokemon },
                                                                        { "TYPE", tcType } });
            }
            break;
          case "-typeadd":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = A("typeAdd", new Dictionary<string, string> {
              { "POKEMON", ShortName(parts.Length > 2 ? parts[2] : "") },
              { "TYPE", parts.Length > 3 ? parts[3] : "" }
            });
            break;
          case "faint":
            ev.Type = ShowdownEventType.Faint;
            if (parts.Length > 2)
              ev.Data["who"] = parts[2];
            var faintPokemon =
                _translationService?.GetPokemonName(ShortName(parts[2])) ?? ShortName(parts[2]);
            ev.Raw = F("faint", faintPokemon);
            break;
          case "win":
            ev.Type = ShowdownEventType.Win;
            if (parts.Length > 2)
              ev.Data["winner"] = parts[2];
            ev.Raw = F("win", parts.Length > 2 ? parts[2] : "");
            break;
          case "tie":
            ev.Type = ShowdownEventType.Win;
            ev.Raw = F("tie");
            break;
          case "request":
            ev.Type = ShowdownEventType.Request;
            if (parts.Length > 2)
              ev.Data["json"] = parts[2];
            ev.Raw = string.Empty;
            break;
          case "switch":
            ev.Type = ShowdownEventType.Switch;
            if (parts.Length > 2)
              ev.Data["who"] = parts[2];
            if (parts.Length > 3)
              ev.Data["species"] = parts[3].Split(',')[0];
            
            var switchPlayer = (parts.Length > 2 && parts[2].Length >= 2) ? parts[2].Substring(0, 2).ToUpper() : "??";
            var switchNickname = ShortName(parts.Length > 2 ? parts[2] : "");
            var switchSpecies = ev.Data.TryGetValue("species", out var ssp) ? ssp : "";
            var translatedSwitchSpecies =
                _translationService?.GetPokemonName(switchSpecies) ??
                (ev.Data.TryGetValue("species", out var ssp2) ? ssp2 : "");
            
            // If nickname is the same as species (English), use the translated species name
            if (string.Equals(switchNickname, switchSpecies, StringComparison.OrdinalIgnoreCase)) {
                switchNickname = translatedSwitchSpecies;
            } else {
                // Also try to translate the nickname directly if it matches a known pokemon name
                switchNickname = _translationService?.GetPokemonName(switchNickname) ?? switchNickname;
            }

            ev.Raw =
                F("switch", switchPlayer, switchNickname);
            break;
          case "weather":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = F("weather", parts.Length > 2 ? parts[2] : "");
            break;
          case "-message":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = F("message", parts.Length > 2 ? parts[2] : "");
            break;
          case "-hint":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = F("message", parts.Length > 2 ? parts[2] : "");
            break;
          case "-status":
            ev.Type = ShowdownEventType.Message;
            var statusPokemon =
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                ShortName(parts.Length > 2 ? parts[2] : "");
            ev.Raw = F("status", statusPokemon, parts.Length > 3 ? parts[3] : "");
            break;
          case "-curestatus":
            ev.Type = ShowdownEventType.Message;
            var cureStatusPokemon =
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                ShortName(parts.Length > 2 ? parts[2] : "");
            ev.Raw = F("curestatus", cureStatusPokemon, parts.Length > 3 ? parts[3] : "");
            break;
          case "-cureteam":
            ev.Type = ShowdownEventType.Message;
            var cureTeamPokemon =
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                ShortName(parts.Length > 2 ? parts[2] : "");
            ev.Raw = F("cureteam", cureTeamPokemon);
            break;
          case "-boost":
            ev.Type = ShowdownEventType.Message;
            var boostPokemon =
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                ShortName(parts.Length > 2 ? parts[2] : "");
            var boostStat = parts.Length > 3 ? parts[3] : "";
            var boostAmtStr = parts.Length > 4 ? parts[4] : "1";
            int.TryParse(boostAmtStr, out var boostAmt);
            var boostTags = ParseTags(parts, 5);
            var boostFrom = boostTags.TryGetValue("from", out var bf) ? bf : "";
            if (boostFrom.IndexOf("Z-Power", StringComparison.OrdinalIgnoreCase) >= 0 &&
                string.Equals(boostStat, "stats", StringComparison.OrdinalIgnoreCase)) {
              ev.Raw = A("boostMultipleFromZEffect",
                         new Dictionary<string, string> { { "POKEMON", boostPokemon } });
              break;
            }
            var boostKey = boostAmt switch {
              0 => "boost0",
              2 => "boost2",
              3 => "boost3",
              _ => "boost"
            };
            if (boostFrom.StartsWith("item:", StringComparison.OrdinalIgnoreCase)) {
              boostKey = boostAmt switch {
                2 => "boost2FromItem",
                3 => "boost3FromItem",
                _ => "boostFromItem"
              };
            } else if (boostFrom.IndexOf("Z-Power", StringComparison.OrdinalIgnoreCase) >= 0) {
              boostKey = boostAmt switch {
                2 => "boost2FromZEffect",
                3 => "boost3FromZEffect",
                _ => "boostFromZEffect"
              };
            }
            if (boostKey == "boost") {
                 ev.Raw = F("boost", boostPokemon, StatName(boostStat), boostAmtStr);
            } else {
                ev.Raw =
                    A(boostKey,
                      new Dictionary<string, string> { { "POKEMON", boostPokemon },
                                                       { "STAT", StatName(boostStat) },
                                                       { "ITEM", StripHeader(boostFrom, "item:") } });
            }
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = F("boost", boostPokemon, boostStat, boostAmtStr);
            break;
          case "-unboost":
            ev.Type = ShowdownEventType.Message;
            var unboostPokemon =
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                ShortName(parts.Length > 2 ? parts[2] : "");
            var unboostStat = parts.Length > 3 ? parts[3] : "";
            var unboostAmtStr = parts.Length > 4 ? parts[4] : "1";
            int.TryParse(unboostAmtStr, out var unboostAmt);
            var unboostTags = ParseTags(parts, 5);
            if (unboostTags.ContainsKey("fail")) {
              if (string.IsNullOrWhiteSpace(unboostStat) ||
                  string.Equals(unboostStat, "stats", StringComparison.OrdinalIgnoreCase)) {
                ev.Raw = A("unboost.fail",
                           new Dictionary<string, string> { { "POKEMON", unboostPokemon } });
              } else {
                ev.Raw = A("unboost.failSingular",
                           new Dictionary<string, string> { { "POKEMON", unboostPokemon },
                                                            { "STAT", StatName(unboostStat) } });
              }
              break;
            }
            var unboostFrom = unboostTags.TryGetValue("from", out var ubf) ? ubf : "";
            var unboostKey = unboostAmt switch {
              0 => "unboost0",
              2 => "unboost2",
              3 => "unboost3",
              _ => "unboost"
            };
            if (unboostFrom.StartsWith("item:", StringComparison.OrdinalIgnoreCase)) {
              unboostKey = unboostAmt switch {
                2 => "unboost2FromItem",
                3 => "unboost3FromItem",
                _ => "unboostFromItem"
              };
            }
            if (unboostKey == "unboost") {
                ev.Raw = F("unboost", unboostPokemon, StatName(unboostStat), unboostAmtStr);
            } else {
                ev.Raw =
                    A(unboostKey,
                      new Dictionary<string, string> { { "POKEMON", unboostPokemon },
                                                       { "STAT", StatName(unboostStat) },
                                                       { "ITEM", StripHeader(unboostFrom, "item:") } });
            }
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = F("unboost", unboostPokemon, unboostStat, unboostAmtStr);
            break;
          case "-setboost":
            ev.Type = ShowdownEventType.Message;
            var setBoostPokemon =
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                ShortName(parts.Length > 2 ? parts[2] : "");
            ev.Raw = F("setboost", setBoostPokemon, parts.Length > 3 ? parts[3] : "",
                       parts.Length > 4 ? parts[4] : "0");
            break;
          case "-clearboost":
            ev.Type = ShowdownEventType.Message;
            var cbPokemon =
                _translationService?.GetPokemonName(ShortName(parts.Length > 2 ? parts[2] : "")) ??
                ShortName(parts.Length > 2 ? parts[2] : "");
            var cbTags = ParseTags(parts, 3);
            var cbFrom = cbTags.TryGetValue("from", out var cbf) ? cbf : "";
            if (cbFrom.IndexOf("Z-Power", StringComparison.OrdinalIgnoreCase) >= 0) {
              ev.Raw = A("clearBoostFromZEffect",
                         new Dictionary<string, string> { { "POKEMON", cbPokemon } });
            } else {
              ev.Raw = A("clearBoost", new Dictionary<string, string> { { "POKEMON", cbPokemon } });
            }
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = F("clearboost", cbPokemon);
            break;
          case "-clearallboost":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = A("clearAllBoost");
            break;
          case "-swapboost":
            ev.Type = ShowdownEventType.Message;
            var swapPokemon = ShortName(parts.Length > 2 ? parts[2] : "");
            var swapKind = parts.Length > 3 ? parts[3] : "";
            if (string.Equals(swapKind, "offensive", StringComparison.OrdinalIgnoreCase))
              ev.Raw = A("swapOffensiveBoost",
                         new Dictionary<string, string> { { "POKEMON", swapPokemon } });
            else if (string.Equals(swapKind, "defensive", StringComparison.OrdinalIgnoreCase))
              ev.Raw = A("swapDefensiveBoost",
                         new Dictionary<string, string> { { "POKEMON", swapPokemon } });
            else
              ev.Raw =
                  A("swapBoost", new Dictionary<string, string> { { "POKEMON", swapPokemon } });
            break;
          case "-copyboost":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = A("copyBoost", new Dictionary<string, string> {
              { "POKEMON", ShortName(parts.Length > 2 ? parts[2] : "") },
              { "TARGET", ShortName(parts.Length > 3 ? parts[3] : "") }
            });
            break;
          case "-invertboost":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = A("invertBoost", new Dictionary<string, string> {
              { "POKEMON", ShortName(parts.Length > 2 ? parts[2] : "") }
            });
            break;
          case "-hitcount":
            ev.Type = ShowdownEventType.Message;
            var hitCount = parts.Length > 3 ? parts[3] : (parts.Length > 2 ? parts[2] : "");
            ev.Raw = string.Equals(hitCount, "1", StringComparison.OrdinalIgnoreCase)
                         ? A("hitCountSingular")
                         : A("hitCount", new Dictionary<string, string> { { "NUMBER", hitCount } });
            break;
          case "-notarget":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = A("noTarget");
            break;
          case "-ohko":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = A("ohko");
            break;
          case "-combine":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = A("combine");
            break;
          case "-center":
            ev.Type = ShowdownEventType.Message;
            ev.Raw = A("center");
            break;
          case "-fail":
            ev.Type = ShowdownEventType.Message;
            if (parts.Length > 2 && parts[2].IndexOf(":", StringComparison.Ordinal) >= 0 &&
                string.Join("|", parts).IndexOf("Dynamax", StringComparison.OrdinalIgnoreCase) >=
                    0) {
              ev.Raw = A("dynamax.fail",
                         new Dictionary<string, string> { { "POKEMON", ShortName(parts[2]) } });
            }
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = A("fail");
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = F("fail", ShortName(parts.Length > 2 ? parts[2] : ""), "", "");
            break;
          case "-fieldstart":
            ev.Type = ShowdownEventType.Message;
            var fsEffect = parts.Length > 2 ? parts[2] : "";
            var translatedFsEffect =
                _translationService?.GetMoveName(StripHeader(fsEffect, "move:")) ??
                StripHeader(fsEffect, "move:");
            ev.Raw = A("startFieldEffect",
                       new Dictionary<string, string> { { "EFFECT", translatedFsEffect } });
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = F("fieldstart", translatedFsEffect);
            break;
          case "-fieldend":
            ev.Type = ShowdownEventType.Message;
            var feEffect = parts.Length > 2 ? parts[2] : "";
            var translatedFeEffect =
                _translationService?.GetMoveName(StripHeader(feEffect, "move:")) ??
                StripHeader(feEffect, "move:");
            ev.Raw = A("endFieldEffect",
                       new Dictionary<string, string> { { "EFFECT", translatedFeEffect } });
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = F("fieldend", translatedFeEffect);
            break;
          case "-terrainstart":
            ev.Type = ShowdownEventType.Message;
            var terrainStartEffect =
                _translationService?.GetMoveName(parts.Length > 2 ? parts[2] : "") ??
                (parts.Length > 2 ? parts[2] : "");
            ev.Raw = F("terrainstart", terrainStartEffect);
            break;
          case "-terrainend":
            ev.Type = ShowdownEventType.Message;
            var terrainEndEffect =
                _translationService?.GetMoveName(parts.Length > 2 ? parts[2] : "") ??
                (parts.Length > 2 ? parts[2] : "");
            ev.Raw = F("terrainend", terrainEndEffect);
            break;
          case "-sidestart":
            ev.Type = ShowdownEventType.Message;
            var ssSide = parts.Length > 2 ? parts[2] : "";
            var ssEffect = parts.Length > 3 ? parts[3] : "";
            var translatedSsEffect =
                _translationService?.GetMoveName(StripHeader(ssEffect, "move:")) ??
                StripHeader(ssEffect, "move:");
            ev.Raw = A("startTeamEffect",
                       new Dictionary<string, string> { { "TEAM", SideToTeamLabel(ssSide) },
                                                        { "EFFECT", translatedSsEffect } });
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = F("sidestart", ssSide, translatedSsEffect);
            break;
          case "-sideend":
            ev.Type = ShowdownEventType.Message;
            var seSide = parts.Length > 2 ? parts[2] : "";
            var seEffect = parts.Length > 3 ? parts[3] : "";
            var translatedSeEffect =
                _translationService?.GetMoveName(StripHeader(seEffect, "move:")) ??
                StripHeader(seEffect, "move:");
            ev.Raw = A("endTeamEffect",
                       new Dictionary<string, string> { { "TEAM", SideToTeamLabel(seSide) },
                                                        { "EFFECT", translatedSeEffect } });
            if (string.IsNullOrEmpty(ev.Raw))
              ev.Raw = F("sideend", seSide, translatedSeEffect);
            break;
          default:
            ev.Type = ShowdownEventType.Unknown;
            ev.Data["cmd"] = cmd;
            ev.Raw = F("unknown", cmd);
            break;
        }
        list.Add(ev);
      }
      return list;
    }
  }
}
