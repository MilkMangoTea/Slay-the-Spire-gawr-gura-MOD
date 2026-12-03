using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Gura;

[RegisterCard(typeof(GuraCardPool))]
[RegisterCharacterStarterCard(typeof(GuraCharacter), 4)]
public sealed class ReefStrike() : ModCardTemplate(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    public override string CustomPortraitPath => "res://Gura/cards/ReefStrike.png";

    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, play).Targeting(play.Target!).WithHitFx("vfx/vfx_attack_slash").Execute(ctx);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

[RegisterCard(typeof(GuraCardPool))]
[RegisterCharacterStarterCard(typeof(GuraCharacter), 4)]
public sealed class ReefDefend() : ModCardTemplate(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    public override string CustomPortraitPath => "res://Gura/cards/ReefDefend.png";

    public override bool GainsBlock => true;
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Defend];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

[RegisterCard(typeof(GuraCardPool))]
[RegisterCharacterStarterCard(typeof(GuraCharacter), 1)]
public sealed class RollCall() : ModCardTemplate(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    public override string CustomPortraitPath => "res://Gura/cards/RollCall.png";

    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(4, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await Chumbuds.Gain(ctx, Owner.Creature, 1, this);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

[RegisterCard(typeof(GuraCardPool))]
[RegisterCharacterStarterCard(typeof(GuraCharacter), 1)]
public sealed class TridentThrust() : ModCardTemplate(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    public override string CustomPortraitPath => "res://Gura/cards/TridentThrust.png";

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(8, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, play).Targeting(play.Target!).WithHitFx("vfx/vfx_dramatic_stab").Execute(ctx);
        var fans = Owner.Creature.GetPower<Chumbuds>();
        if (fans?.Amount >= 2)
        {
            await PowerCmd.ModifyAmount(ctx, fans, -2, Owner.Creature, this);
            await Bloodlust.Gain(ctx, Owner.Creature, 2, this);
        }
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}
