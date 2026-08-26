using System;
using Brackeys_2026.Entities;
using Brackeys_2026.Entities.Managers;
using Humper;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Brackeys_2026;

public class Game1 : Game
{
    protected GraphicsDeviceManager graphics;
    protected SpriteBatch spriteBatch;

    private EntityManager entityManager;
    
    private World collisionWorld;
    
    private const int MAP_WIDTH_IN_PIXELS = (int)(1920 / RENDER_SCALE);
    private const int MAP_HEIGHT_IN_PIXELS = (int)(1080 / RENDER_SCALE);
    
    private const float RENDER_SCALE = 3f;

    private Player player;

    public Game1()
    {
        graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";

        graphics.SupportedOrientations = DisplayOrientation.LandscapeLeft | DisplayOrientation.LandscapeRight;
        if (TitleContainer.Platform == TitlePlatform.iOS)
            graphics.IsFullScreen = true;
    }

    protected override void Initialize()
    {
        entityManager = new EntityManager();
        
        collisionWorld = new World(MAP_WIDTH_IN_PIXELS, MAP_HEIGHT_IN_PIXELS);

        CreateMapBoundaries();
        
        graphics.PreferredBackBufferWidth = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Width;
        graphics.PreferredBackBufferHeight = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Height;
        graphics.IsFullScreen = true;
        graphics.ApplyChanges();

        base.Initialize();
    }

    protected override void LoadContent()
    {
        spriteBatch = new SpriteBatch(GraphicsDevice);
        
        Texture2D playerTexture = Content.Load<Texture2D>("Sprites/player");

        var startPosition = new Vector2(MAP_WIDTH_IN_PIXELS / 2f, MAP_HEIGHT_IN_PIXELS / 2f);
        player = new Player(collisionWorld, playerTexture, startPosition);

        entityManager.AddEntity(player);
    }

    protected override void UnloadContent()
    {
        
    }

    protected override void Update(GameTime gameTime)
    {
        entityManager.UpdateEntities(gameTime);

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);

        var transform = Matrix.CreateScale(RENDER_SCALE);

        spriteBatch.Begin(sortMode: SpriteSortMode.Deferred, blendState: BlendState.AlphaBlend, samplerState: SamplerState.PointClamp, transformMatrix: transform);

        entityManager.DrawEntities(spriteBatch, gameTime);

        spriteBatch.End();

        base.Draw(gameTime);
    }
    
    private void CreateMapBoundaries()
    {
        const int wallThickness = 16;

        collisionWorld.Create(0, -wallThickness, MAP_WIDTH_IN_PIXELS, wallThickness); // top
        collisionWorld.Create(0, MAP_HEIGHT_IN_PIXELS, MAP_WIDTH_IN_PIXELS, wallThickness); // bottom
        collisionWorld.Create(-wallThickness, 0, wallThickness, MAP_HEIGHT_IN_PIXELS); // left
        collisionWorld.Create(MAP_WIDTH_IN_PIXELS, 0, wallThickness, MAP_HEIGHT_IN_PIXELS); // right
    }
}