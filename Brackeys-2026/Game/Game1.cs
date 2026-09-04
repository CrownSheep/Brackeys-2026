using System;
using System.Collections.Generic;
using System.Linq;
using Brackeys_2026.Entities;
using Brackeys_2026.Entities.Managers;
using Brackeys_2026.Entities.Props;
using Brackeys_2026.TilemapSystem;
using Humper;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended;
using MonoGame.Extended.Tilemaps;
using MonoGame.Extended.ViewportAdapters;

namespace Brackeys_2026;

public class Game1 : Game
{
    protected GraphicsDeviceManager graphics;
    protected SpriteBatch spriteBatch;
    private SpriteFont uiFont;

    private EntityManager entityManager;
    private TilemapManager tilemap;
    
    private World collisionWorld;

    private int roomWidthInPixels;
    private int roomHeightInPixels;
    
    private BoxingViewportAdapter viewportAdapter;
    private OrthographicCamera camera;

    private Player player;
    private GameManager gameManager;

    private Thermostat thermostat;
    private WaterDispenser waterDispenser;
    private RadioTv radioTv;
    private ClipboardProp clipboardProp;

    private Vector2 doorsPosition;
    private readonly Random random = new Random();
    
    private static readonly Color[] PatientColorPalette =
    [
        Color.OrangeRed, Color.Gold, Color.LimeGreen, Color.DeepSkyBlue,
        Color.RoyalBlue, Color.MediumPurple, Color.HotPink, Color.Turquoise,
        Color.Chocolate, Color.YellowGreen, Color.Salmon, Color.MediumSeaGreen
    ];

    public Game1()
    {
        graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;

        graphics.SupportedOrientations = DisplayOrientation.LandscapeLeft | DisplayOrientation.LandscapeRight;
        
        graphics.PreferredBackBufferWidth = 960;
        graphics.PreferredBackBufferHeight = 960;
        graphics.IsFullScreen = false;
        graphics.ApplyChanges();

        Window.AllowUserResizing = true;
        Window.ClientSizeChanged += OnClientSizeChanged;
    }
    
    private void OnClientSizeChanged(object sender, EventArgs e)
    {
        if (roomWidthInPixels == 0 || GraphicsDevice == null)
            return;

        RebuildCamera();
    }

    private void RebuildCamera()
    {
        viewportAdapter = new BoxingViewportAdapter(Window, GraphicsDevice, roomWidthInPixels, roomHeightInPixels);
        camera = new OrthographicCamera(viewportAdapter);
        camera.LookAt(new Vector2(roomWidthInPixels / 2f, roomHeightInPixels / 2f));
    }

    protected override void Initialize()
    {
        entityManager = new EntityManager();
        
        base.Initialize();
    }

    protected override void LoadContent()
    {
        spriteBatch = new SpriteBatch(GraphicsDevice);

        tilemap = new TilemapManager();
        
        tilemap.Load(Content, "Maps/room");

        roomWidthInPixels = tilemap.WidthInPixels;
        roomHeightInPixels = tilemap.HeightInPixels;

        RebuildCamera();

        collisionWorld = new World(roomWidthInPixels, roomHeightInPixels);
        
        foreach (var rect in tilemap.GetCollisionRectangles())
            collisionWorld.Create(rect.X, rect.Y, rect.Width, rect.Height);
        
        CreateRoomBoundaries();
        
        Texture2D playerTexture = Content.Load<Texture2D>("Sprites/player");
        Texture2D patientTexture = Content.Load<Texture2D>("Sprites/npc");

        uiFont = Content.Load<SpriteFont>("Fonts/Default");
        
        const string furnitureLayerName = "Furniture";
        tilemap.DataOnlyLayerNames.Add(furnitureLayerName);

        foreach (var sprite in tilemap.GetTileObjectSprites(furnitureLayerName))
        {
            entityManager.AddEntity(new FurnitureEntity(
                sprite.Texture, sprite.SourceRect, sprite.Position, sprite.Size, sprite.RotationDegrees,
                sprite.Effects));
        }

        var mapObjects = tilemap.GetObjects();

        var playerStart = GetObjectPosition(mapObjects, "PlayerStart",
            new Vector2(roomWidthInPixels / 2f, roomHeightInPixels - 24f));
        doorsPosition = GetObjectPosition(mapObjects, "Doors", new Vector2(roomWidthInPixels / 2f, 12f));

        player = new Player(collisionWorld, playerTexture, playerStart);
        entityManager.AddEntity(player);

        var patients = SpawnPatients(patientTexture, mapObjects);
        
        gameManager = new GameManager(patients, doorsPosition, random);

        SpawnProps(mapObjects);

        var pointsOfInterest = new List<Vector2>
        {
            thermostat.Position,
            waterDispenser.Position,
            radioTv.Position,
            clipboardProp.Position
        };

        const float wanderInset = 12f;
        var roomBounds = new RectangleF(wanderInset, wanderInset, roomWidthInPixels - wanderInset * 2, roomHeightInPixels - wanderInset * 2);

        foreach (var patient in patients)
        {
            patient.SetPointsOfInterest(pointsOfInterest);
            patient.SetRoomBounds(roomBounds);
        }
    }
    
    private static Vector2 GetObjectPosition(List<TilemapObject> objects, string spawnType, Vector2 fallback)
    {
        var match = objects.FirstOrDefault(o => TilemapManager.GetSpawnType(o) == spawnType);
        return match != null ? match.Position : fallback;
    }

    private void SpawnProps(List<TilemapObject> mapObjects)
    {
        var tests = gameManager.TestSystem;
        var suspicion = gameManager.SuspicionSystem;
        
        var thermostatPos = GetObjectPosition(mapObjects, "Thermostat", new Vector2(24, 24));
        var waterPos = GetObjectPosition(mapObjects, "WaterDispenser", new Vector2(roomWidthInPixels - 24, 24));
        var radioPos = GetObjectPosition(mapObjects, "RadioTv", new Vector2(24, roomHeightInPixels - 24));
        var clipboardPos = GetObjectPosition(mapObjects, "Clipboard",
            new Vector2(roomWidthInPixels - 24, roomHeightInPixels - 24));

        thermostat = new Thermostat(thermostatPos, tests, suspicion);
        waterDispenser = new WaterDispenser(waterPos, tests, suspicion);
        radioTv = new RadioTv(radioPos, tests, suspicion);
        clipboardProp = new ClipboardProp(clipboardPos, tests, suspicion);

        entityManager.AddEntity(thermostat);
        entityManager.AddEntity(waterDispenser);
        entityManager.AddEntity(radioTv);
        entityManager.AddEntity(clipboardProp);
    }

    private List<Patient> SpawnPatients(Texture2D spriteSheet, List<TilemapObject> mapObjects)
    {
        var seatObjects = mapObjects.Where(o => TilemapManager.GetSpawnType(o) == "PatientSeat").ToList();
        const int fallbackSeatCount = 6;
        var patients = new List<Patient>();
        
        var shuffledColors = PatientColorPalette.OrderBy(_ => random.Next()).ToList();
        int colorIndex = 0;
        Color NextColor() => shuffledColors[colorIndex++ % shuffledColors.Count];

        if (seatObjects.Count == 0)
        {
            for (int i = 0; i < fallbackSeatCount; i++)
            {
                float x = 40 + (i % 3) * 40;
                float y = 64 + (i / 3) * 32;
                AddPatient(new Vector2(x, y), spriteSheet, NextColor(), patients);
            }

            return patients;
        }

        foreach (var seat in seatObjects)
            AddPatient(seat.Position, spriteSheet, NextColor(), patients);

        return patients;
    }

    private void AddPatient(Vector2 position, Texture2D spriteSheet, Color color, List<Patient> patients)
    {
        var patient = new Patient(spriteSheet, position, color, random);
        patients.Add(patient);
        entityManager.AddEntity(patient);
    }

    protected override void UnloadContent()
    {
        Content.Unload();
    }

    protected override void Update(GameTime gameTime)
    {
        tilemap.Update(gameTime);
        entityManager.UpdateEntities(gameTime);

        if (gameManager != null)
        {
            foreach (var prop in new EnvironmentalProp[] { thermostat, waterDispenser, radioTv, clipboardProp })
                prop.HandleInput(player.Position);

            bool standingOver = gameManager.IsPlayerNearAnySeatedPatient(player.Position);
            gameManager.Update(gameTime, player.Position, player.IsBlendingIn, standingOver, GraphicsDevice.Viewport);

            HandleCureInput();
        }

        base.Update(gameTime);
    }

    private KeyboardState _previousKeyboard;

    private void HandleCureInput()
    {
        var keyboard = Keyboard.GetState();
        
        if (keyboard.IsKeyDown(Keys.G) && !_previousKeyboard.IsKeyDown(Keys.G) &&
            gameManager.Clipboard.MarkedSuspect != null)
        {
            gameManager.TryAdministerCure(gameManager.Clipboard.MarkedSuspect);
        }

        _previousKeyboard = keyboard;
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);
        
        tilemap.DrawBelowLayers(spriteBatch, camera);

        spriteBatch.Begin(
            sortMode: SpriteSortMode.Deferred,
            blendState: BlendState.AlphaBlend,
            samplerState: SamplerState.PointClamp,
            transformMatrix: camera.GetViewMatrix());
        
        entityManager.DrawEntities(spriteBatch, gameTime);

        spriteBatch.End();

        spriteBatch.Begin(
            sortMode: SpriteSortMode.Deferred,
            blendState: BlendState.AlphaBlend,
            samplerState: SamplerState.PointClamp);

        gameManager.Clipboard.Draw(spriteBatch, uiFont, gameTime, GraphicsDevice.Viewport);

        spriteBatch.End();

        base.Draw(gameTime);
    }
    
    private void CreateRoomBoundaries()
    {
        const int wallThickness = 8;

        collisionWorld.Create(0, -wallThickness + 32, roomWidthInPixels, wallThickness); // top
        collisionWorld.Create(0, roomHeightInPixels, roomWidthInPixels - 32, wallThickness); // bottom
        collisionWorld.Create(-wallThickness, 0, wallThickness, roomHeightInPixels); // left
        collisionWorld.Create(roomWidthInPixels, 0, wallThickness, roomHeightInPixels); // right
    }
}