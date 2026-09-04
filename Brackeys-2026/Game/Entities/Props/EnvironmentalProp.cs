using Brackeys_2026.Enums;
using Brackeys_2026.SymptomSystem;
using Brackeys_2026.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended;

namespace Brackeys_2026.Entities.Props;

/// <summary>
/// Base class for the 4 interactable room props. Each prop offers a
/// "blend in" action (harmless, relieves a little suspicion) and a
/// "trigger" action (runs the actual environmental test, and reads as
/// tampering if anyone notices).
/// </summary>
public abstract class EnvironmentalProp : IGameEntity
{
    public int DrawOrder { get; protected set; }
    public Vector2 Position { get; }
    public float InteractionRadius { get; }

    public abstract TestType Test { get; }
    public abstract Keys BlendKey { get; }
    public abstract Keys TriggerKey { get; }
    public abstract string BlendPrompt { get; }
    public abstract string TriggerPrompt { get; }
    public abstract Color BodyColor { get; }

    protected const int Size = 28;
    private bool _isPlayerInRange;

    protected readonly SymptomTestSystem TestSystem;
    protected readonly PlayerSuspicionSystem SuspicionSystem;

    private KeyboardState _previousKeyboard;

    protected EnvironmentalProp(Vector2 position, float interactionRadius, SymptomTestSystem testSystem,
        PlayerSuspicionSystem suspicionSystem)
    {
        Position = position;
        InteractionRadius = interactionRadius;
        TestSystem = testSystem;
        SuspicionSystem = suspicionSystem;
    }

    public bool IsPlayerInRange(Vector2 playerPosition) =>
        Vector2.Distance(playerPosition, Position) <= InteractionRadius;
    
    public void HandleInput(Vector2 playerPosition)
    {
        _isPlayerInRange = IsPlayerInRange(playerPosition);

        if (!_isPlayerInRange)
        {
            _previousKeyboard = Keyboard.GetState();
            return;
        }

        var keyboard = Keyboard.GetState();

        if (keyboard.IsKeyDown(BlendKey) && !_previousKeyboard.IsKeyDown(BlendKey))
            OnBlend();

        if (keyboard.IsKeyDown(TriggerKey) && !_previousKeyboard.IsKeyDown(TriggerKey))
            OnTrigger();

        _previousKeyboard = keyboard;
    }

    protected virtual void OnBlend()
    {
        SuspicionSystem?.RegisterBlendAction();
    }

    protected virtual void OnTrigger()
    {
        TestSystem.TriggerTest(Test);
        SuspicionSystem?.RegisterTamper();
    }

    public virtual void Update(GameTime gameTime)
    {
    }

    public virtual void Draw(SpriteBatch spriteBatch, GameTime gameTime)
    {
        var rect = new RectangleF(Position.X - Size / 2f, Position.Y - Size / 2f, Size, Size);
        spriteBatch.FillRectangle(rect, BodyColor);
        spriteBatch.DrawRectangle(rect, _isPlayerInRange ? Color.White : Color.Black, _isPlayerInRange ? 2f : 1f);
    }
}