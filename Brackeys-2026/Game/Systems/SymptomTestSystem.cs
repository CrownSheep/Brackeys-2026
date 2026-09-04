using System.Collections.Generic;
using System.Linq;
using Brackeys_2026.Entities;
using Brackeys_2026.Enums;
using Brackeys_2026.SymptomSystem;

namespace Brackeys_2026.Systems;

public class SymptomTestSystem
{
    private readonly List<Patient> _patients;
    private readonly List<SymptomEntry> _briefing;
    private readonly List<SymptomType> _watchedSymptoms;

    public IReadOnlyList<SymptomType> WatchedSymptoms => _watchedSymptoms;

    public SymptomTestSystem(List<Patient> patients, List<SymptomEntry> briefing)
    {
        _patients = patients;
        _briefing = briefing;
        _watchedSymptoms = briefing.Select(e => e.Symptom).Distinct().ToList();
    }
    
    public void TriggerTest(TestType test)
    {
        foreach (var patient in _patients)
        {
            if (patient.Activity == PatientActivity.WalkingToDoors)
                continue; // don't accelerate a reveal while they're walking to the doors

            patient.AccelerateSymptom(test);
        }
    }
    
    public int CountMatchingSymptoms(Patient patient)
    {
        return _watchedSymptoms.Count(s => patient.ObservedSymptoms.Contains(s));
    }

    public bool IsConfirmedSuspect(Patient patient, int? requiredMatches = null)
    {
        int required = requiredMatches ?? _watchedSymptoms.Count;
        return CountMatchingSymptoms(patient) >= required;
    }
}