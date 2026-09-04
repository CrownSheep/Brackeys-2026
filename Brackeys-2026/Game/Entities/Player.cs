using System;
using System.Collections.Generic;
using Brackeys_2026.Enums;
using Humper;
using Humper.Responses;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Brackeys_2026.Entities;

public class Player : IGameEntity
{
    private const float MoveSpeed = 30f;
    private const float FrameTime = 0.17f;
    private const int FramesPerDirection = 4;
    private const int FootHeight = 10;
    
    public int DrawOrder { get; private set; }
    public Vector2 Position => new Vector2(_box.X, _box.Y - (_frameHeight - FootHeight));
    public FacingDirection Facing { get; private set; } = FacingDirection.Down;
    public bool IsMoving { get; private set; }
    
    public bool IsBlendingIn { get; private set; }
    
    private readonly IBox _box;
    
    private readonly Texture2D _spriteSheet;
    private readonly int _frameWidth;
    private readonly int _frameHeight;
    private int _currentFrame;
    private float _animationTimer;
    
    private static readonly Dictionary<FacingDirection, int> DirectionRow = new Dictionary<FacingDirection, int>
    {
        { FacingDirection.Down, 0 },
        { FacingDirection.Left, 1 },
        { FacingDirection.Right, 2 },
        { FacingDirection.Up, 3 },
    };

    public Player(World world, Texture2D spriteSheet, Vector2 startPosition, int frameWidth = 16, int frameHeight = 32)
    {
        _spriteSheet = spriteSheet ?? throw new ArgumentNullException(nameof(spriteSheet));
        _frameWidth = frameWidth;
        _frameHeight = frameHeight;
        
        float boxWidth = frameWidth;
        float boxX = startPosition.X + (frameWidth - boxWidth) / 2f;
        float boxY = startPosition.Y + frameHeight - FootHeight;

        _box = world.Create(boxX, boxY, boxWidth, FootHeight);
    }

    public void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        IsBlendingIn = Keyboard.GetState().IsKeyDown(Keys.Space);

        Vector2 direction = IsBlendingIn ? Vector2.Zero : ReadInput();
        IsMoving = direction != Vector2.Zero;

        if (IsMoving)
        {
            direction.Normalize();
            UpdateFacing(direction);
            Move(direction * MoveSpeed * dt);
        }

        UpdateAnimation(dt);
        
        DrawOrder = (int)(_box.Y + _box.Height);
    }

    private Vector2 ReadInput()
    {
        var state = Keyboard.GetState();
        Vector2 dir = Vector2.Zero;

        if (state.IsKeyDown(Keys.W) || state.IsKeyDown(Keys.Up)) dir.Y -= 1f;
        if (state.IsKeyDown(Keys.S) || state.IsKeyDown(Keys.Down)) dir.Y += 1f;
        if (state.IsKeyDown(Keys.A) || state.IsKeyDown(Keys.Left)) dir.X -= 1f;
        if (state.IsKeyDown(Keys.D) || state.IsKeyDown(Keys.Right)) dir.X += 1f;

        return dir;
    }

    private void UpdateFacing(Vector2 direction)
    {
        if (Math.Abs(direction.X) > Math.Abs(direction.Y))
            Facing = direction.X < 0 ? FacingDirection.Left : FacingDirection.Right;
        else if (direction.Y != 0)
            Facing = direction.Y < 0 ? FacingDirection.Up : FacingDirection.Down;
    }

    private void Move(Vector2 delta)
    {
        if (delta == Vector2.Zero)
            return;

        float targetX = _box.X + delta.X;
        float targetY = _box.Y + delta.Y;
        
        _box.Move(targetX, targetY, (collision) => CollisionResponses.Slide);
    }

    private void UpdateAnimation(float dt)
    {
        if (!IsMoving)
        {
            _currentFrame = 0;
            _animationTimer = 0f;
            return;
        }

        _animationTimer += dt;
        if (_animationTimer >= FrameTime)
        {
            _animationTimer -= FrameTime;
            _currentFrame = (_currentFrame + 1) % FramesPerDirection;
        }
    }

    public void Draw(SpriteBatch spriteBatch, GameTime gameTime)
    {
        int row = DirectionRow[Facing];
        var sourceRect = new Rectangle(_currentFrame * _frameWidth, row * _frameHeight, _frameWidth, _frameHeight);

        spriteBatch.Draw(
            _spriteSheet,
            Position,
            sourceRect,
            Color.White,
            0f,
            Vector2.Zero,
            1f,
            SpriteEffects.None,
            0f);
    }
}