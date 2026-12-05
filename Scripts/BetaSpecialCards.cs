using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace Gura;

[RegisterCard(typeof(GuraCardPool))]
public sealed class M01() : BetaCard("M01", 1, 1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyAlly)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        if (State.Melody == null || (!Up && State.Melody.Type != CardType.Attack)) return;
        if (await State.Reprise(ctx) && play.Target is { IsAlive: true, Player: { } ally } && ally != Owner)
            await BetaCombat.GrantAttackBonus(ctx, ally, this);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class M02() : BetaCard("M02", 1, 1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyAlly)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        int count = await State.Recover(2);
        if (count > 0 && play.Target is { IsAlive: true, Player: { } ally } && ally != Owner)
            await BetaCombat.GenerateFor(ctx, ally, count, Up);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class M03() : BetaCard("M03", 1, 0, CardType.Skill, CardRarity.Uncommon, TargetType.AnyAlly)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Target is { IsAlive: true, Player: { } ally } && ally != Owner)
        {
            var cards = await BetaChoice.Hand(ctx, ally, this, CardSelectorPrefs.UpgradeSelectionPrompt, 1, 1, card => card.IsUpgradable);
            if (cards.FirstOrDefault() is { } card && card.IsUpgradable) CardCmd.Upgrade(card);
        }
        await Fans(ctx, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class M04() : BetaCard("M04", 1, 0, CardType.Skill, CardRarity.Rare, TargetType.AnyAlly, exhaust: true)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Target is not { IsAlive: true, Player: { } ally } || ally == Owner) return;
        var options = PileType.Discard.GetPile(ally).Cards.Where(card => !card.EnergyCost.CostsX);
        var card = await FetchToHand(ctx, ally, options, "retrieve", Owner);
        card?.EnergyCost.SetUntilPlayed(0, true);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class M05() : BetaCard("M05", 2, 2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play) => ApplyAbility(ctx);
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class A01() : BetaCard("A01", 1, 1, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 8), new CardBlock("Block", 7)];

    protected override void UpgradeNumbers() => DynamicVars["Damage"].UpgradeValueBy(3);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, Number("Damage"));
        if (Blue(play)) await Guard(play, Number("Block"));
        if (Red(play)) await Hit(ctx, play, Number("Damage"), repeatable: true);
    }
}

[RegisterCard(typeof(GuraCardPool))]
[RegisterDustyTomeCard(typeof(GuraCharacter))]
public sealed class A02() : BetaCard("A02", 2, 1, CardType.Power, CardRarity.Ancient, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play) => ApplyAbility(ctx);
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class BetaFan() : BetaCard("T01", 0, 0, CardType.Skill, CardRarity.Token, TargetType.Self, dual: true, retain: true, exhaust: true, block: true)
{
    public override bool CanBeGeneratedInCombat => false;
    public override TargetType TargetType => IsMutable && Owner is { } owner && BetaCombat.For(owner)?.Red == true
        ? TargetType.AnyEnemy : TargetType.Self;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("BlueBlock", 4), new DynamicVar("RedBlock", 2), new DynamicVar("FixedDamage", 3)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["BlueBlock"].UpgradeValueBy(2);
        DynamicVars["RedBlock"].UpgradeValueBy(1);
        DynamicVars["FixedDamage"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        if (!State.Red)
        {
            await CreatureCmd.GainBlock(Me, Number("BlueBlock"), ValueProp.Unpowered, play);
            return;
        }
        await CreatureCmd.GainBlock(Me, Number("RedBlock"), ValueProp.Unpowered, play);
        if (play.Target is { IsAlive: true } target)
            await CreatureCmd.Damage(ctx, target, Number("FixedDamage"), ValueProp.Unpowered, Me, this, play);
    }
}
