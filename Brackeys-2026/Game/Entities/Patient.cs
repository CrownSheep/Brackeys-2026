using System;
using System.Collections.Generic;
using Brackeys_2026.Enums;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;

namespace Brackeys_2026.Entities;

/// <summary>
/// A waiting-room NPC. One patient per round is secretly the pathogen
/// carrier; SymptomTestSystem decides how each patient reacts when a
/// test is triggered.
/// </summary>
/// <summary>
/// A waiting-room NPC. Each patient has a fixed personal symptom profile
/// (see AssignSymptom) that surfaces on its own over time - a symptom the
/// patient is assigned for a given test quietly flickers into view every
/// so often regardless of what the player does. Triggering the matching
/// environmental test doesn't create a fresh random chance; it just pulls
/// that patient's next scheduled flare-up sooner ("accelerates" it - see
/// AccelerateSymptom). This makes the room feel alive even before the
/// player touches anything, and rewards paying attention passively as
/// well as actively testing.
/// </summary>
public class Patient : IGameEntity
{
    // ---- Config ---------------------------------------------------------
    private const float BaseWalkSpeed = 20f; // pixels/second baseline - matches Player's MoveSpeed
    private const float FrameTime = 0.3f; // seconds per animation frame
    private const int FramesPerDirection = 4; // columns in the spritesheet

    public int DrawOrder { get; private set; }
    public Vector2 Position { get; private set; }
    public Vector2 SeatPosition { get; }

    public bool IsCarrier { get; internal set; }
    public bool IsCured { get; set; }
    public bool HasBeenCalled { get; private set; }

    /// <summary>Visually distinguishes patients from each other - assign from a curated, well-separated palette, not raw random RGB.</summary>
    public Color AssignedColor { get; }

    public PatientActivity Activity { get; private set; } = PatientActivity.Sitting;
    public FacingDirection Facing { get; private set; } = FacingDirection.Down;
    public bool IsMoving { get; private set; }

    // Symptom currently being displayed above the patient's head (null = none).
    public SymptomType? CurrentReaction { get; private set; }
    private float _reactionTimer;
    private const float ReactionDisplayDuration = 2.5f;

    // The player's own manual record of which symptoms they believe
    // they've seen on this patient - set ONLY by ToggleObservedSymptom
    // (clicking a checkbox in the clipboard). Nothing else writes to
    // this; the game never auto-logs a symptom just because it appeared.
    public HashSet<SymptomType> ObservedSymptoms { get; } = new HashSet<SymptomType>();

    private Vector2 _walkTarget;
    
    public IReadOnlyDictionary<TestType, SymptomType> AssignedSymptoms => _assignedSymptoms;

    private readonly Dictionary<TestType, SymptomType> _assignedSymptoms = new Dictionary<TestType, SymptomType>();
    private readonly Dictionary<TestType, float> _symptomTimers = new Dictionary<TestType, float>();

    private const float MinPassiveInterval = 20f;
    private const float MaxPassiveInterval = 45f;
    private const float MinAcceleratedDelay = 1.5f;
    private const float MaxAcceleratedDelay = 4f;

    private enum WanderPhase
    {
        None,
        GoingToTarget,
        Interacting,
        ReturningToSeat
    }

    private WanderPhase _wanderPhase = WanderPhase.None;

    private readonly Random _random;
    private List<Vector2> _pointsOfInterest = new List<Vector2>();
    private RectangleF? _roomBounds;
    private Vector2 _wanderTarget;
    private float _wanderCooldown;
    private float _interactTimer;
    
    private readonly float _walkSpeed;
    private readonly float _restlessness;

    private const float MinWanderInterval = 6f;
    private const float MaxWanderInterval = 16f;
    private const float MinInteractDuration = 2f;
    private const float MaxInteractDuration = 5f;
    
    private const float FidgetChance = 0.5f;
    private const float FidgetRadius = 6f;
    private const float FidgetDuration = 1.5f;
    
    private const float RandomRoamChance = 0.5f;
    private const float RoamPauseMin = 1f;
    private const float RoamPauseMax = 3f;
    
    private const float ArrivalJitter = 5f;

    // ---- Rendering -----------------------------------------------------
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

    private const int ReactionIconSize = 6;

    private static readonly Dictionary<SymptomType, Color> ReactionColors = new Dictionary<SymptomType, Color>
    {
        { SymptomType.Sweating, Color.PaleVioletRed },
        { SymptomType.Coughing, Color.Green },
        { SymptomType.Thirst, Color.Blue },
        { SymptomType.Startled, Color.Red },
    };

    public Patient(Texture2D spriteSheet, Vector2 seatPosition, Color assignedColor, Random random = null,
        int frameWidth = 16, int frameHeight = 32)
    {
        SeatPosition = seatPosition;
        Position = seatPosition;
        AssignedColor = assignedColor;
        _spriteSheet = spriteSheet ?? throw new ArgumentNullException(nameof(spriteSheet));
        _frameWidth = frameWidth;
        _frameHeight = frameHeight;
        _random = random ?? new Random();

        _walkSpeed = BaseWalkSpeed * RandomRange(0.8f, 1.2f);
        _restlessness = RandomRange(0.7f, 1.4f);
        _wanderCooldown = RandomRange(MinWanderInterval, MaxWanderInterval) * _restlessness;
    }
    
    public void SetPointsOfInterest(IEnumerable<Vector2> points)
    {
        _pointsOfInterest = new List<Vector2>(points);
    }
    
    public void SetRoomBounds(RectangleF bounds)
    {
        _roomBounds = bounds;
    }
    
    public void AssignSymptom(TestType test, SymptomType symptom)
    {
        _assignedSymptoms[test] = symptom;
        _symptomTimers[test] = RandomRange(MinPassiveInterval, MaxPassiveInterval);
    }
    
    public void AccelerateSymptom(TestType test)
    {
        if (!_assignedSymptoms.ContainsKey(test))
            return;

        float acceleratedDelay = RandomRange(MinAcceleratedDelay, MaxAcceleratedDelay);
        if (!_symptomTimers.TryGetValue(test, out float current) || current > acceleratedDelay)
            _symptomTimers[test] = acceleratedDelay;
    }

    private float RandomRange(float min, float max) => min + (float)_random.NextDouble() * (max - min);

    public void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        IsMoving = false;

        if (Activity == PatientActivity.WalkingToDoors)
            MoveToward(_walkTarget, dt);
        else
            UpdateWanderBehavior(dt);

        UpdateAnimation(dt);

        if (_reactionTimer > 0f)
        {
            _reactionTimer -= dt;
            if (_reactionTimer <= 0f)
                CurrentReaction = null;
        }

        DrawOrder = (int)Position.Y;
    }
    
    public void UpdatePassiveSymptoms(GameTime gameTime, Vector2 playerPosition)
    {
        if (_assignedSymptoms.Count == 0)
            return;

        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        
        foreach (var test in new List<TestType>(_symptomTimers.Keys))
        {
            _symptomTimers[test] -= dt;
            if (_symptomTimers[test] <= 0f)
            {
                ShowReaction(_assignedSymptoms[test], test, playerPosition);
                _symptomTimers[test] = RandomRange(MinPassiveInterval, MaxPassiveInterval);
            }
        }
    }
    
    private void UpdateWanderBehavior(float dt)
    {
        switch (_wanderPhase)
        {
            case WanderPhase.None:
                _wanderCooldown -= dt;
                if (_wanderCooldown <= 0f)
                    StartNewWanderCycle();
                break;

            case WanderPhase.GoingToTarget:
                MoveToward(_wanderTarget, dt);
                if (Vector2.Distance(Position, _wanderTarget) < 2f)
                {
                    _interactTimer = RandomRange(MinInteractDuration, MaxInteractDuration);
                    _wanderPhase = WanderPhase.Interacting;
                    SetIdleActivity(PatientActivity.Standing);
                }

                break;

            case WanderPhase.Interacting:
                _interactTimer -= dt;
                if (_interactTimer <= 0f)
                {
                    _wanderTarget = SeatPosition;
                    _wanderPhase = WanderPhase.ReturningToSeat;
                    SetIdleActivity(PatientActivity.Wandering);
                }

                break;

            case WanderPhase.ReturningToSeat:
                MoveToward(_wanderTarget, dt);
                if (Vector2.Distance(Position, _wanderTarget) < 2f)
                {
                    Position = SeatPosition;
                    _wanderPhase = WanderPhase.None;
                    _wanderCooldown = RandomRange(MinWanderInterval, MaxWanderInterval) * _restlessness;
                    SetIdleActivity(PatientActivity.Sitting);
                }

                break;
        }
    }

    private void StartNewWanderCycle()
    {
        if (_random.NextDouble() < FidgetChance)
        {
            Vector2 offset = new Vector2(
                RandomRange(-FidgetRadius, FidgetRadius),
                RandomRange(-FidgetRadius, FidgetRadius));

            _wanderTarget = SeatPosition + offset;
            _interactTimer = FidgetDuration;
            _wanderPhase = WanderPhase.GoingToTarget;
            SetIdleActivity(PatientActivity.Fidgeting);
            return;
        }
        
        bool preferRandomRoam = _random.NextDouble() < RandomRoamChance || _pointsOfInterest.Count == 0;

        if (preferRandomRoam && _roomBounds.HasValue)
        {
            var bounds = _roomBounds.Value;
            _wanderTarget = new Vector2(RandomRange(bounds.Left, bounds.Right), RandomRange(bounds.Top, bounds.Bottom));
            _interactTimer = RandomRange(RoamPauseMin, RoamPauseMax);
            _wanderPhase = WanderPhase.GoingToTarget;
            SetIdleActivity(PatientActivity.Wandering);
            return;
        }

        if (_pointsOfInterest.Count == 0)
        {
            _wanderTarget = SeatPosition;
            _interactTimer = FidgetDuration;
            _wanderPhase = WanderPhase.GoingToTarget;
            SetIdleActivity(PatientActivity.Fidgeting);
            return;
        }

        var basePoint = _pointsOfInterest[_random.Next(_pointsOfInterest.Count)];
        var jitter = new Vector2(RandomRange(-ArrivalJitter, ArrivalJitter),
            RandomRange(-ArrivalJitter, ArrivalJitter));

        _wanderTarget = basePoint + jitter;
        _wanderPhase = WanderPhase.GoingToTarget;
        SetIdleActivity(PatientActivity.Wandering);
    }

    private void MoveToward(Vector2 target, float dt)
    {
        Vector2 toTarget = target - Position;
        float distance = toTarget.Length();
        if (distance < 2f)
        {
            Position = target;
            return;
        }

        toTarget.Normalize();
        UpdateFacing(toTarget);
        IsMoving = true;
        Position += toTarget * _walkSpeed * dt;
    }

    private void UpdateFacing(Vector2 direction)
    {
        if (Math.Abs(direction.X) > Math.Abs(direction.Y))
            Facing = direction.X < 0 ? FacingDirection.Left : FacingDirection.Right;
        else if (direction.Y != 0)
            Facing = direction.Y < 0 ? FacingDirection.Up : FacingDirection.Down;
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
    
    public void ShowReaction(SymptomType symptom, TestType causedBy, Vector2 playerPosition)
    {
        CurrentReaction = symptom;
        _reactionTimer = ReactionDisplayDuration;
    }
    
    public void ToggleObservedSymptom(SymptomType symptom)
    {
        if (!ObservedSymptoms.Remove(symptom))
            ObservedSymptoms.Add(symptom);
    }

    public void SendToDoors(Vector2 doorsPosition)
    {
        HasBeenCalled = true;
        Activity = PatientActivity.WalkingToDoors;
        _walkTarget = doorsPosition;
        _wanderPhase = WanderPhase.None;
    }

    public void ReturnToSeat()
    {
        Activity = PatientActivity.Sitting;
        Position = SeatPosition;
        _wanderPhase = WanderPhase.None;
        _wanderCooldown = RandomRange(MinWanderInterval, MaxWanderInterval) * _restlessness;
    }

    public void SetIdleActivity(PatientActivity activity)
    {
        if (Activity != PatientActivity.WalkingToDoors)
            Activity = activity;
    }

    public void Draw(SpriteBatch spriteBatch, GameTime gameTime)
    {
        int row = DirectionRow[Facing];
        var sourceRect = new Rectangle(_currentFrame * _frameWidth, row * _frameHeight, _frameWidth, _frameHeight);

        Color tint = IsCarrier && IsCured ? Color.DimGray : AssignedColor;

        spriteBatch.Draw(
            _spriteSheet,
            Position,
            sourceRect,
            tint,
            0f,
            Vector2.Zero,
            1f,
            SpriteEffects.None,
            0f);
        
        var markerRect = new RectangleF(Position.X + _frameWidth / 2f - 3f, Position.Y + _frameHeight - 3f, 6f, 3f);
        spriteBatch.FillRectangle(markerRect, AssignedColor);
        spriteBatch.DrawRectangle(markerRect, Color.Black, 1f);

        if (CurrentReaction.HasValue)
        {
            var color = ReactionColors[CurrentReaction.Value];
            var iconRect = new RectangleF(
                Position.X + _frameWidth / 2f - ReactionIconSize / 2f,
                Position.Y - ReactionIconSize - 4f,
                ReactionIconSize,
                ReactionIconSize);

            spriteBatch.FillRectangle(iconRect, color);
            spriteBatch.DrawRectangle(iconRect, Color.Black, 1f);
        }
    }
}