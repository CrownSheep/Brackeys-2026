using System;
using Microsoft.Xna.Framework;

namespace Brackeys_2026.Systems;

public enum SuspicionTier
{
    Calm,
    Noticed,
    Nervous,
    Critical
}

public class PlayerSuspicionSystem
{
    public float Suspicion { get; private set; }
    public const float MaxSuspicion = 100f;

    private const float TamperGain = 18f;
    private const float BlendActionRelief = 6f;
    private const float StandingOverGainPerSecond = 10f;
    private const float SittingDecayPerSecond = 8f;
    private const float PassiveDecayPerSecond = 2f; // slow drift down even when just standing around idle

    public event Action SecurityCalled;

    private bool _securityTriggered;

    public SuspicionTier Tier =>
        Suspicion >= 75f ? SuspicionTier.Critical :
        Suspicion >= 45f ? SuspicionTier.Nervous :
        Suspicion >= 20f ? SuspicionTier.Noticed :
        SuspicionTier.Calm;
    
    public void RegisterTamper() => Add(TamperGain);
    
    public void RegisterBlendAction() => Add(-BlendActionRelief);
    
    public void Update(GameTime gameTime, bool isSittingOrReading, bool isStandingOverPatient)
    {
        if (_securityTriggered)
            return;

        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        if (isStandingOverPatient)
            Add(StandingOverGainPerSecond * dt);
        else if (isSittingOrReading)
            Add(-SittingDecayPerSecond * dt);
        else
            Add(-PassiveDecayPerSecond * dt);
    }

    private void Add(float amount)
    {
        Suspicion = MathHelper.Clamp(Suspicion + amount, 0f, MaxSuspicion);

        if (Suspicion >= MaxSuspicion && !_securityTriggered)
        {
            _securityTriggered = true;
            SecurityCalled?.Invoke();
        }
    }
}