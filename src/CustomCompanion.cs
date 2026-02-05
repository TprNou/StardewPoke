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

      // 绘制调试图形
      b.Draw(Game1.staminaRect, new Rectangle(left, baselineActual, width, 1), Color.Red);
      b.Draw(Game1.staminaRect, new Rectangle(left, top, 1, height), Color.Green);
      b.Draw(Game1.staminaRect, new Rectangle(left + width, top, 1, height), Color.Green);

      // 绘制黄点（StandingPixel） - 现在应该位于贴图底部中点
      var sp = standingPixelScreenPos;
      b.Draw(Game1.staminaRect, new Rectangle((int)sp.X - 5, (int)sp.Y, 10, 1), Color.Yellow);
      b.Draw(Game1.staminaRect, new Rectangle((int)sp.X, (int)sp.Y - 5, 1, 10), Color.Yellow);

      // 可选：绘制中心参考线
      int centerX = left + width / 2;
      b.Draw(Game1.staminaRect, new Rectangle(centerX - 5, top, 10, 1), Color.Blue);
      b.Draw(Game1.staminaRect, new Rectangle(centerX, top, 1, height), Color.Blue);
    }
    public override void ChooseAppearance(LocalizedContentManager content = null) {
      this.Portrait = null;
    }
  }
}
