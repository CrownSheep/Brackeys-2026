using System;
using System.Collections.Generic;
using Brackeys_2026.Entities.Enums;
using Humper;
using Humper.Responses;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Brackeys_2026.Entities;

public class Player : IGameEntity
{
    private const float MOVE_SPEED = 50f;
    private const float FRAME_TIME = 0.2f;
    private const int FRAMES_PER_DIRECTION = 4;
    private const int FOOT_HEIGHT = 10;

    public int DrawOrder { get; private set; }
    public Vector2 Position => new Vector2(box.X, box.Y - (frameHeight - FOOT_HEIGHT));
    public FacingDirection Facing { get; private set; } = FacingDirection.Down;
    public bool IsMoving { get; private set; }

    private readonly IBox box;

    private readonly Texture2D spriteSheet;
    private readonly int frameWidth;
    private readonly int frameHeight;
    private int currentFrame;
    private float animationTimer;
    
    private static readonly Dictionary<FacingDirection, int> DirectionRow = new Dictionary<FacingDirection, int>
    {
        { FacingDirection.Down, 0 },
        { FacingDirection.Left, 1 },
        { FacingDirection.Right, 2 },
        { FacingDirection.Up, 3 },
    };

    public Player(World world, Texture2D spriteSheet, Vector2 startPosition, int frameWidth = 16, int frameHeight = 32)
    {
        this.spriteSheet = spriteSheet ?? throw new ArgumentNullException(nameof(spriteSheet));
        this.frameWidth = frameWidth;
        this.frameHeight = frameHeight;
        
        float boxWidth = frameWidth * 0.6f;
        float boxX = startPosition.X + (frameWidth - boxWidth) / 2f;
        float boxY = startPosition.Y + frameHeight - FOOT_HEIGHT;

        box = world.Create(boxX, boxY, boxWidth, FOOT_HEIGHT);
    }

    public void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        Vector2 direction = ReadInput();
        IsMoving = direction != Vector2.Zero;

        if (IsMoving)
        {
            direction.Normalize();
            UpdateFacing(direction);
            Move(direction * MOVE_SPEED * dt);
        }

        UpdateAnimation(dt);
        
        DrawOrder = (int)(box.Y + box.Height);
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

        float targetX = box.X + delta.X;
        float targetY = box.Y + delta.Y;
        
        box.Move(targetX, targetY, (collision) => CollisionResponses.Slide);
    }

    private void UpdateAnimation(float dt)
    {
        if (!IsMoving)
        {
            currentFrame = 0;
            animationTimer = 0f;
            return;
        }

        animationTimer += dt;
        if (animationTimer >= FRAME_TIME)
        {
            animationTimer -= FRAME_TIME;
            currentFrame = (currentFrame + 1) % FRAMES_PER_DIRECTION;
        }
    }

    public void Draw(SpriteBatch spriteBatch, GameTime gameTime)
    {
        int row = DirectionRow[Facing];
        var sourceRect = new Rectangle(currentFrame * frameWidth, row * frameHeight, frameWidth, frameHeight);

        spriteBatch.Draw(spriteSheet, Position, sourceRect, Color.White, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0f);
    }
}