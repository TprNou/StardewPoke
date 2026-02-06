namespace StardewPoke {
  public class ModConfig {
    public int FrameIntervalMs { get; set; } = 200;
    public bool ShowdownEnabled { get; set; } = true;
    public string NodePath { get; set; } = @"C:\Program Files\nodejs\node.exe";
    public string AdapterPath { get; set; } = @"d:\WorkSpace\StardewPoke\tools\ps-battle-adapter.js";
    public bool ShowdownAutoDebug { get; set; } = false;
  }
}
