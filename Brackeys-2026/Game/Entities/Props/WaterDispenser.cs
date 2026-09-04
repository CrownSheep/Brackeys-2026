using Brackeys_2026.Enums;
using Brackeys_2026.SymptomSystem;
using Brackeys_2026.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;


namespace Brackeys_2026.Entities.Props;
 
public class WaterDispenser : EnvironmentalProp
{
    public override TestType Test => TestType.WaterDispenser;
    public override Keys BlendKey => Keys.E;
    public override Keys TriggerKey => Keys.F;
    public override string BlendPrompt => "[E] Drink Water";
    public override string TriggerPrompt => "[F] Jam Valve";
    public override Color BodyColor => Color.DeepSkyBlue;
 
    public WaterDispenser(Vector2 position, SymptomTestSystem testSystem, PlayerSuspicionSystem suspicionSystem)
        : base(position, 36f, testSystem, suspicionSystem) { }
}