using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Gura;

[RegisterCard(typeof(GuraCardPool))]
public sealed class ShoalShelter() : ModCardTemplate(1, CardType.Skill, CardRarity.Common, TargetType.Self, showInCardLibrary: false)
{
    public override string CustomPortraitPath => "res://Gura/cards/ShoalShelter.png";

    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(8, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await Chumbuds.Gain(ctx, Owner.Creature, 2, this);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class Breakwater() : ModCardTemplate(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, showInCardLibrary: false)
{
    public override string CustomPortraitPath => "res://Gura/cards/Breakwater.png";

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(9, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var enemy = play.Target!;
        if (enemy.Block > 0)
            await CreatureCmd.LoseBlock(ctx, enemy, Math.Min(6, enemy.Block), Owner.Creature);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, play).Targeting(enemy)
            .WithHitFx("vfx/vfx_dramatic_stab").Execute(ctx);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

internal interface IOnBeatCard
{
    Task OnBeat(PlayerChoiceContext ctx);
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class OffbeatBite() : ModCardTemplate(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, showInCardLibrary: false), IOnBeatCard
{
    public override string CustomPortraitPath => "res://Gura/cards/OffbeatBite.png";

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, play).Targeting(play.Target!)
            .WithHitFx("vfx/vfx_attack_slash").Execute(ctx);
    }

    public async Task OnBeat(PlayerChoiceContext ctx) => await CardPileCmd.Draw(ctx, Owner);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class FrontRow() : ModCardTemplate(1, CardType.Power, CardRarity.Uncommon, TargetType.Self, showInCardLibrary: false)
{
    public override string CustomPortraitPath => "res://Gura/cards/FrontRow.png";

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Guard", 4)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PowerCmd.Apply<FrontRowPower>(ctx, Owner.Creature, DynamicVars["Guard"].BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars["Guard"].UpgradeValueBy(2);
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class BloodInTheWater() : ModCardTemplate(1, CardType.Power, CardRarity.Uncommon, TargetType.Self, showInCardLibrary: false)
{
    public override string CustomPortraitPath => "res://Gura/cards/BloodInTheWater.png";

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PowerCmd.Apply<ScentPower>(ctx, Owner.Creature, 2, Owner.Creature, this);
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class Encore() : ModCardTemplate(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, showInCardLibrary: false), IOnBeatCard
{
    public override string CustomPortraitPath => "res://Gura/cards/Encore.png";

    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(8, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    }

    public async Task OnBeat(PlayerChoiceContext ctx)
    {
        var discard = PileType.Discard.GetPile(Owner);
        if (!discard.Cards.Any(card => card.Type == CardType.Attack)) return;
        var selected = await CardSelectCmd.FromCombatPile(ctx, discard, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1), card => card.Type == CardType.Attack);
        if (selected.FirstOrDefault() is { } attack)
            await CardPileCmd.Add(attack, PileType.Draw, CardPilePosition.Top);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}
