using System;
using System.Collections.Generic;
using System.Linq;
using Brackeys_2026.Enums;
using Brackeys_2026.SymptomSystem;

namespace Brackeys_2026.Systems;

public static class BriefingFile
{
    private static readonly Dictionary<SymptomType, string> Descriptions = new Dictionary<SymptomType, string>
    {
        { SymptomType.Sweating, "Breaks into a visible sweat" },
        { SymptomType.Coughing, "Develops a dry, persistent cough" },
        { SymptomType.Thirst, "Becomes noticeably thirsty, keeps eyeing water" },
        { SymptomType.Startled, "Startles easily at sudden noise or motion" },
    };
    
    public static List<SymptomEntry> Generate(Random random, IEnumerable<TestType> availableTests, int entryCount = 3)
    {
        var tests = availableTests.OrderBy(_ => random.Next()).Take(entryCount).ToList();
        var symptomPool = Enum.GetValues(typeof(SymptomType)).Cast<SymptomType>().OrderBy(_ => random.Next()).ToList();
 
        var entries = new List<SymptomEntry>();
        for (int i = 0; i < tests.Count; i++)
        {
            var symptom = symptomPool[i % symptomPool.Count];
            entries.Add(new SymptomEntry
            {
                Test = tests[i],
                Symptom = symptom,
                Description = Descriptions[symptom]
            });
        }
 
        return entries;
    }
}