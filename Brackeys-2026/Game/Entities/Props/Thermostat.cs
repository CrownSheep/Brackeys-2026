using Brackeys_2026.Enums;
using Brackeys_2026.SymptomSystem;
using Brackeys_2026.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Brackeys_2026.Entities.Props;

public class Thermostat : EnvironmentalProp
{
    public override TestType Test => TestType.Thermostat;
    public override Keys BlendKey => Keys.E;
    public override Keys TriggerKey => Keys.F;
    public override string BlendPrompt => "[E] Adjust Temperature";
    public override string TriggerPrompt => "[F] Jam Thermostat";
    public override Color BodyColor => Color.OrangeRed;
 
    public Thermostat(Vector2 position, SymptomTestSystem testSystem, PlayerSuspicionSystem suspicionSystem)
        : base(position, 36, testSystem, suspicionSystem) { }
}