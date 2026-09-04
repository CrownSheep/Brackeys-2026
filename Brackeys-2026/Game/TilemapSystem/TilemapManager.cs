using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using MonoGame.Extended.Tilemaps;
using MonoGame.Extended.Tilemaps.Rendering;

namespace Brackeys_2026.TilemapSystem;

public class TilemapManager
{
    private const string AboveLayerPrefix = "Above";
    public const string SpawnTypeProperty = "spawnType";

    public HashSet<string> DataOnlyLayerNames { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Collisions",
        "Entities"
    };

    private Tilemap _tilemap;
    private TilemapSpriteBatchRenderer _renderer;

    public int WidthInPixels => (int)_tilemap.WorldBounds.Width;
    public int HeightInPixels => (int)_tilemap.WorldBounds.Height;

    public void Load(ContentManager content, string mapAssetName)
    {
        _tilemap = content.Load<Tilemap>(mapAssetName);

        _renderer = new TilemapSpriteBatchRenderer();
        _renderer.BlendState = BlendState.AlphaBlend;
        _renderer.LoadTilemap(_tilemap);
    }

    public void Update(GameTime gameTime)
    {
        _renderer.Update(gameTime);
    }

    public void DrawBelowLayers(SpriteBatch spriteBatch, OrthographicCamera camera)
    {
        DrawTileLayers(spriteBatch, camera, aboveOnly: false);
    }

    public void DrawAboveLayers(SpriteBatch spriteBatch, OrthographicCamera camera)
    {
        DrawTileLayers(spriteBatch, camera, aboveOnly: true);
    }

    private void DrawTileLayers(SpriteBatch spriteBatch, OrthographicCamera camera, bool aboveOnly)
    {
        var names = _tilemap.Layers
            .Where(l => l is TilemapTileLayer || l is TilemapObjectLayer)
            .Where(l => !DataOnlyLayerNames.Contains(l.Name))
            .Where(l => IsAboveLayer(l.Name) == aboveOnly)
            .Select(l => l.Name)
            .ToArray();

        if (names.Length > 0)
            _renderer.DrawLayers(spriteBatch, camera, names);
    }

    private static bool IsAboveLayer(string layerName)
    {
        return layerName != null && layerName.StartsWith(AboveLayerPrefix, StringComparison.OrdinalIgnoreCase);
    }
    
    public List<RectangleF> GetCollisionRectangles(string layerName = "Collisions")
    {
        var result = new List<RectangleF>();

        var layer = _tilemap.Layers.OfType<TilemapObjectLayer>().FirstOrDefault(l => l.Name == layerName);
        if (layer == null)
            return result;

        foreach (var rect in layer.GetObjects<TilemapRectangleObject>())
            result.Add(new RectangleF(rect.Position.X, rect.Position.Y, rect.Size.X, rect.Size.Y));

        return result;
    }
    
    public List<TilemapObject> GetObjects(string layerName = "Entities")
    {
        var layer = _tilemap.Layers.OfType<TilemapObjectLayer>().FirstOrDefault(l => l.Name == layerName);
        return layer != null ? layer.Objects.ToList() : new List<TilemapObject>();
    }

    public static string GetSpawnType(TilemapObject obj)
    {
        return obj.Properties.GetString(SpawnTypeProperty, "");
    }

    public struct TileObjectSprite
    {
        public Texture2D Texture;
        public Rectangle SourceRect;
        public Vector2 Position; // bottom-left anchor, as Tiled stores tile-objects
        public Vector2 Size;
        public float RotationDegrees;
        public SpriteEffects Effects;
    }
    
    public List<TileObjectSprite> GetTileObjectSprites(string layerName)
    {
        var result = new List<TileObjectSprite>();

        var layer = _tilemap.Layers.OfType<TilemapObjectLayer>().FirstOrDefault(l => l.Name == layerName);
        if (layer == null)
            return result;

        foreach (var tileObj in layer.GetObjects<TilemapTileObject>())
        {
            var tileset = _tilemap.Tilesets.GetTilesetForGid(tileObj.Id);
            if (tileset == null)
                continue;

            int localId = tileObj.Id - tileset.FirstGlobalId;

            tileset.GetRenderSource(localId, out Texture2D texture, out Rectangle sourceRect);
            
            result.Add(new TileObjectSprite
            {
                Texture = texture,
                SourceRect = sourceRect,
                Position = tileObj.Position,
                Size = new Vector2(tileObj.Size.X, tileObj.Size.Y),
                RotationDegrees = tileObj.Rotation,
            });
        }

        return result;
    }
}