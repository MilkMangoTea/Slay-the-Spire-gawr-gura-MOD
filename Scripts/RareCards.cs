using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Gura;

[RegisterCard(typeof(GuraCardPool))]
public sealed class ReefChorus() : ModCardTemplate(1, CardType.Skill, CardRarity.Rare, TargetType.Self, showInCardLibrary: false)
{
    public override string CustomPortraitPath => "res://Gura/cards/ReefChorus.png";
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(6, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        var fans = Owner.Creature.GetPower<Chumbuds>();
        if (fans == null) return;
        int committed = fans.Amount;
        await PowerCmd.Remove(fans);
        await CreatureCmd.GainBlock(Owner.Creature, 3 * committed, ValueProp.Unpowered, null);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class RedCurrent() : ModCardTemplate(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, showInCardLibrary: false)
{
    public override string CustomPortraitPath => "res://Gura/cards/RedCurrent.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(20, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, play).Targeting(play.Target!)
            .WithHitFx("vfx/vfx_dramatic_stab").Execute(ctx);
        await Bloodlust.Gain(ctx, Owner.Creature, 2, this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6);
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class LastMeasure() : ModCardTemplate(1, CardType.Skill, CardRarity.Rare, TargetType.Self, showInCardLibrary: false), IOnBeatCard
{
    public override string CustomPortraitPath => "res://Gura/cards/LastMeasure.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    public async Task OnBeat(PlayerChoiceContext ctx) => await PlayerCmd.GainEnergy(1, Owner);
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}
