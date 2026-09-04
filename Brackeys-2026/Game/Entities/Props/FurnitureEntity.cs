using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Brackeys_2026.Entities.Props;

public class FurnitureEntity : IGameEntity
{
    public int DrawOrder { get; }
 
    private readonly Texture2D _texture;
    private readonly Rectangle _sourceRect;
    private readonly Vector2 _drawPosition;
    private readonly Vector2 _scale;
    private readonly float _rotation;
    private readonly SpriteEffects _effects;

    public FurnitureEntity(Texture2D texture, Rectangle sourceRect, Vector2 position, Vector2 size, float rotationDegrees, SpriteEffects effects)
    {
        _texture = texture;
        _sourceRect = sourceRect;
        _effects = effects;
        _rotation = MathHelper.ToRadians(rotationDegrees);
 
        _drawPosition = new Vector2(position.X, position.Y - size.Y);
 
        _scale = new Vector2(
            sourceRect.Width > 0 ? size.X / sourceRect.Width : 1f,
            sourceRect.Height > 0 ? size.Y / sourceRect.Height : 1f);

        DrawOrder = (int)position.Y;
    }
 
    public void Update(GameTime gameTime)
    {
        
    }
 
    public void Draw(SpriteBatch spriteBatch, GameTime gameTime)
    {
        spriteBatch.Draw(_texture, _drawPosition, _sourceRect, Color.White, _rotation, Vector2.Zero, _scale, _effects, 0f);
    }
}