using System;
using System.Collections.Generic;

namespace StardewPoke {
  public enum ShowdownEventType {
    Started,
    Turn,
    Move,
    Damage,
    Faint,
    Win,
    Message,
    Request,
    Unknown
  }
  public class ShowdownEvent {
    public ShowdownEventType Type { get; set; }
    public string Raw { get; set; }
    public Dictionary<string, string> Data { get; set; } = new Dictionary<string, string>();
  }
}
