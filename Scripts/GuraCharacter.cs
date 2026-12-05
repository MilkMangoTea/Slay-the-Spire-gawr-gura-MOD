using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Characters;
using STS2RitsuLib.Scaffolding.Content;

namespace Gura;

[RegisterCharacter]
public sealed class GuraCharacter : ModCharacterTemplate<GuraCardPool, GuraRelicPool, GuraPotionPool>
{
    public override Color NameColor => new("56C7F2");
    public override CharacterGender Gender => CharacterGender.Feminine;
    public override int StartingHp => 72;
    public override int StartingGold => 99;
    public override Color MapDrawingColor => new("18799C");
    public override string CustomArmPointingTexturePath => "res://Gura/character/HandPoint.png";
    public override string CustomArmRockTexturePath => "res://Gura/character/HandRock.png";
    public override string CustomArmPaperTexturePath => "res://Gura/character/HandPaper.png";
    public override string CustomArmScissorsTexturePath => "res://Gura/character/HandScissors.png";
    public override string CustomRestSiteAnimPath => "res://Gura/character/Rest.png";
    public override string CustomMerchantAnimPath => "res://Gura/character/Shop.png";
    public override float AttackAnimDelay => 0.15f;
    public override float CastAnimDelay => 0.25f;
    public override bool RequiresEpochAndTimeline => false;
    public override string CustomCharacterSelectSfx => GuraSounds.SelectEvent;
    public override string CustomCharacterSelectBgPath => "res://Gura/character/select.tscn";
    public override string CustomCharacterSelectIconPath => "res://Gura/character/icon.png";
    public override string CustomIconTexturePath => CustomCharacterSelectIconPath;
    public override string CustomIconOutlineTexturePath => "res://Gura/character/outline.png";
    public override string CustomIconPath => CustomCharacterSelectIconPath;
    public override string CustomVisualsPath => "res://Gura/character/combat.png";
    public override string PlaceholderCharacterId => "silent";
    public override List<string> GetArchitectAttackVfx() => ModelDb.Character<Silent>().GetArchitectAttackVfx();
}

public sealed class GuraCardPool : TypeListCardPoolModel
{
    public override string Title => "gura";
    public override string EnergyColorName => "silent";
    public override Color DeckEntryCardColor => new("2384AE");
    private static readonly Lazy<Material> Frame = new(() => STS2RitsuLib.Utils.MaterialUtils.CreateReplaceHueShaderMaterial(0.12f, 0.52f, 0.72f));
    public override Material PoolFrameMaterial => Frame.Value;
    public override Color EnergyOutlineColor => new("073456");
    public override bool IsColorless => false;
}

public sealed class GuraRelicPool : TypeListRelicPoolModel
{
    public override string EnergyColorName => "silent";
}

public sealed class GuraPotionPool : TypeListPotionPoolModel
{
    public override string EnergyColorName => "silent";
}
