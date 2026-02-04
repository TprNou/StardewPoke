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
      Vector2 worldPos = this.Position - new Vector2(0, 2.0f * src.Height);
      Vector2 screenPos = Game1.GlobalToLocal(Game1.viewport, worldPos);
      float depth = (this.Position.Y + 64f) / 10000f;
      float scale = Game1.pixelZoom;
      b.Draw(_texture, screenPos, src, Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None,
             depth);
    }
    public override void ChooseAppearance(LocalizedContentManager content = null) {
      this.Portrait = null;
    }
  }
}
