using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using MegaCrit.Sts2.Core.ValueProps;

namespace Gura;

[RegisterCard(typeof(GuraCardPool))]
public sealed class M01() : BetaCard("M01", 1, 1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 5), new CardDamage("Damage", 8)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        var ally = await BetaChoice.Ally(ctx, Owner);
        await Hit(ctx, play, Number("Damage"));
        if (ally?.Player is not { } player) return;
        if (Blue(play)) await Guard(play, Number("Block"), ally);
        if (Red(play)) await CardPileCmd.Draw(ctx, player);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class M02() : BetaCard("M02", 1, 1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyAlly)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Cards", 1)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Cards"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Target != null) await NextEnergy(ctx, 1, play.Target);
        await Draw(ctx, Count("Cards"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class M03() : BetaCard("M03", 1, 1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        State.Activate(this);
        return Task.CompletedTask;
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class M04() : BetaCard("M04", 2, 2, CardType.Skill, CardRarity.Rare, TargetType.AnyAlly, exhaust: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Stats", 2)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Stats"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Target == null) return;
        await Buff<StrengthPower>(ctx, Number("Stats"), play.Target);
        await Buff<DexterityPower>(ctx, Number("Stats"), play.Target);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class M05() : BetaCard("M05", 1, 1, CardType.Skill, CardRarity.Rare, TargetType.AnyAlly)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Cards", 2)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Cards"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        if (State.MelodyCost <= 1) await State.Reprise(ctx);
        if (play.Target?.Player is { } player) await CardPileCmd.Draw(ctx, Count("Cards"), player);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class A01() : BetaCard("A01", 1, 1, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 5), new CardDamage("Damage", 12)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(4);
    }

    protected override decimal AttackBonus(bool blue, bool red, Creature? target) =>
        (red ? 5 : 0);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, AttackAmount(play, play.Target));
        if (Blue(play)) await Guard(play, Number("Block"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
[RegisterDustyTomeCard(typeof(GuraCharacter))]
public sealed class A02() : BetaCard("A02", 2, 1, CardType.Power, CardRarity.Ancient, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        State.Activate(this);
        return Task.CompletedTask;
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class BetaFan() : BetaCard("T01", 0, 0, CardType.Skill, CardRarity.Token, TargetType.Self, retain: true, exhaust: true, block: true)
{
    public override int MaxUpgradeLevel => 0;
    public override bool CanBeGeneratedInCombat => false;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(4, ValueProp.Move)];

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play, Number("Block"));
    }
}
