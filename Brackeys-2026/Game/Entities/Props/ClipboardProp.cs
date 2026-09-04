using Brackeys_2026.Enums;
using Brackeys_2026.SymptomSystem;
using Brackeys_2026.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Brackeys_2026.Entities.Props;

public class ClipboardProp : EnvironmentalProp
{
    public override TestType Test => TestType.Clipboard;
    public override Keys BlendKey => Keys.E;
    public override Keys TriggerKey => Keys.F;
    public override string BlendPrompt => "[E] Pick Up Clipboard";
    public override string TriggerPrompt => "[F] Drop Clipboard Loudly";
    public override Color BodyColor => Color.Goldenrod;
 
    public ClipboardProp(Vector2 position, SymptomTestSystem testSystem, PlayerSuspicionSystem suspicionSystem)
        : base(position, 36f, testSystem, suspicionSystem) { }
}