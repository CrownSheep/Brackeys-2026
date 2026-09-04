using System;
using System.Collections.Generic;
using System.Linq;
using Brackeys_2026.Clipboard;
using Brackeys_2026.Entities;
using Brackeys_2026.Enums;
using Brackeys_2026.SymptomSystem;
using Brackeys_2026.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Brackeys_2026;

public enum RoundOutcome
{
    InProgress,
    Won,
    LostSecurityCalled,
    LostCarrierEscaped
}


public class GameManager
{
    public RoundOutcome Outcome { get; private set; } = RoundOutcome.InProgress;

    public List<Patient> Patients { get; }
    public SymptomTestSystem TestSystem { get; }
    public PlayerSuspicionSystem SuspicionSystem { get; }
    public CalloutSystem CalloutSystem { get; }
    public ClipboardUI Clipboard { get; }
    public List<SymptomEntry> Briefing { get; }
    
    private const double RedHerringAssignChance = 0.35;

    public GameManager(List<Patient> patients, Vector2 doorsPosition, Random random)
    {
        Patients = patients;
        
        var carrier = patients[random.Next(patients.Count)];
        carrier.IsCarrier = true;

        var allTests = Enum.GetValues(typeof(TestType)).Cast<TestType>().ToList();
        Briefing = BriefingFile.Generate(random, allTests, entryCount: 3);
        
        foreach (var entry in Briefing)
            carrier.AssignSymptom(entry.Test, entry.Symptom);
        
        var symptomValues = Enum.GetValues(typeof(SymptomType)).Cast<SymptomType>().ToList();
        foreach (var patient in patients.Where(p => !p.IsCarrier))
        {
            foreach (var entry in Briefing)
            {
                if (random.NextDouble() < RedHerringAssignChance)
                    patient.AssignSymptom(entry.Test, symptomValues[random.Next(symptomValues.Count)]);
            }
        }

        TestSystem = new SymptomTestSystem(patients, Briefing);
        SuspicionSystem = new PlayerSuspicionSystem();
        CalloutSystem = new CalloutSystem(patients, doorsPosition, random);
        Clipboard = new ClipboardUI(Briefing, TestSystem, patients);

        SuspicionSystem.SecurityCalled += () => Outcome = RoundOutcome.LostSecurityCalled;
        CalloutSystem.CarrierReachedDoors += _ => Outcome = RoundOutcome.LostCarrierEscaped;
    }
    
    public bool TryAdministerCure(Patient target)
    {
        if (Outcome != RoundOutcome.InProgress)
            return false;

        if (!Clipboard.CanAdministerCure(target))
            return false;

        target.IsCured = true;

        if (target.IsCarrier)
            Outcome = RoundOutcome.Won;

        return true;
    }
    
    public void Update(GameTime gameTime, Vector2 playerPosition, bool playerBlending, bool playerStandingOver,
        Viewport viewport)
    {
        if (Outcome != RoundOutcome.InProgress)
            return;

        SuspicionSystem.Update(gameTime, playerBlending, playerStandingOver);
        CalloutSystem.Update(gameTime);
        Clipboard.Update(gameTime, viewport);

        // Patient.Update(GameTime) (movement/animation) already runs via
        // EntityManager - this pass only handles each patient's passive
        // symptom timers, which need the player's position for the
        // observed-symptom proximity check.
        foreach (var patient in Patients)
            patient.UpdatePassiveSymptoms(gameTime, playerPosition);
    }

    public bool IsPlayerNearAnySeatedPatient(Vector2 playerPosition, float radius = 28f)
    {
        return Patients.Any(p => p.Activity != PatientActivity.WalkingToDoors
                                 && Vector2.Distance(p.Position, playerPosition) < radius);
    }
}