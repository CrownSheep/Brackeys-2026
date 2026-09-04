using Brackeys_2026.Enums;
using Brackeys_2026.SymptomSystem;
using Brackeys_2026.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Brackeys_2026.Entities.Props;

public class RadioTv : EnvironmentalProp
{
    public override TestType Test => TestType.RadioTv;
    public override Keys BlendKey => Keys.E;
    public override Keys TriggerKey => Keys.F;
    public override string BlendPrompt => "[E] Watch Calmly";
    public override string TriggerPrompt => "[F] Blast Static";
    public override Color BodyColor => Color.MediumPurple;
 
    public RadioTv(Vector2 position, SymptomTestSystem testSystem, PlayerSuspicionSystem suspicionSystem)
        : base(position, 36, testSystem, suspicionSystem) { }
}