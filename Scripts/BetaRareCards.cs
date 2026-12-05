using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;

namespace Gura;

[RegisterCard(typeof(GuraCardPool))]
public sealed class R01() : BetaCard("R01", 2, 2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardDamage("Damage", 8), new DynamicVar("Rate", 2)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Rate"].UpgradeValueBy(1);
    }

    protected override decimal AttackBonus(bool blue, bool red, Creature? target) =>
        State.Generated * Number("Rate");

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await All(ctx, play, AttackAmount(play, play.Target));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R02() : BetaCard("R02", 2, 2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardDamage("Damage", 8)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
    }

    protected override decimal AttackBonus(bool blue, bool red, Creature? target) =>
        State.FansPlayed;

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, AttackAmount(play, play.Target), 2, repeatable: true);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R03() : BetaCard("R03", 2, 2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardDamage("TotalDamage", 0), new CardBlock("Block", 6)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Block"].UpgradeValueBy(4);
    }

    protected override decimal BlockBonus(bool blue, bool red) => (blue ? 4 : 0);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play, BlockAmount(play));
        await All(ctx, play, Me.Block);
        if (Red(play)) foreach (var enemy in Enemies.ToArray()) await EnemyDebuff<VulnerablePower>(ctx, enemy, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R04() : BetaCard("R04", -1, -1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("TotalBlock", 0), new CardDamage("Damage", 4)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(2);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        int x = ResolveEnergyXValue();
        if (Blue(play) && play.Resources.EnergySpent > 0) await Guard(play, 2 * play.Resources.EnergySpent);
        await Hit(ctx, play, Number("Damage"), x + (Red(play) && x > 0 ? 1 : 0), repeatable: x > 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R05() : BetaCard("R05", 2, 2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardDamage("Damage", 10), new CardBlock("Block", 6), new DynamicVar("Loss", 4)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Loss"].UpgradeValueBy(2);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await All(ctx, play, Number("Damage"));
        foreach (var enemy in Enemies.ToArray())
        {
            await EnemyDebuff<PiercingWailPower>(ctx, enemy, Number("Loss"));
            if (Red(play)) await EnemyDebuff<VulnerablePower>(ctx, enemy, 1);
        }
        if (Blue(play)) await Guard(play, Number("Block"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R06() : BetaCard("R06", 2, 2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardDamage("SecondDamage", 10), new CardBlock("Block", 7), new CardDamage("Damage", 10)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
        DynamicVars["SecondDamage"].UpgradeValueBy(3);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, Number("Damage"));
        await Switch(ctx);
        await Hit(ctx, play, Number("SecondDamage"));
        if (Blue(play)) await Guard(play, Number("Block"));
        if (Red(play)) await EnemyDebuff<VulnerablePower>(ctx, play.Target, 2);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R07() : BetaCard("R07", 3, 3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, melody: true, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 7), new CardDamage("Damage", 11)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
    }

    protected override decimal AttackBonus(bool blue, bool red, Creature? target) =>
        (red ? 1 : 0);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, AttackAmount(play, play.Target), 3, repeatable: true);
        if (Blue(play)) await Guard(play, Number("Block"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R08() : BetaCard("R08", 2, 2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 6), new CardDamage("Damage", 24)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(8);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        var target = play.Target;
        if (target?.IsAlive != true) return;
        await Hit(ctx, play, Number("Damage"));
        if (target.IsDead) { await Energy(); await Draw(ctx, 2); }
        else
        {
            if (Blue(play)) await Guard(play, Number("Block"));
            if (Red(play)) await EnemyDebuff<VulnerablePower>(ctx, target, 2);
        }
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R09() : BetaCard("R09", 1, 0, CardType.Skill, CardRarity.Rare, TargetType.Self, exhaust: true)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await State.Recover(int.MaxValue);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R10() : BetaCard("R10", 2, 2, CardType.Skill, CardRarity.Rare, TargetType.Self, exhaust: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Fans", 4)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Fans"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Fans(ctx, Count("Fans"), Count("Fans"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R11() : BetaCard("R11", 2, 2, CardType.Skill, CardRarity.Rare, TargetType.Self, dual: true, retain: true, exhaust: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 20)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Block"].UpgradeValueBy(7);
    }

    protected override decimal BlockBonus(bool blue, bool red) => (blue ? 5 : 0);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play, BlockAmount(play));
        await ExhaustHand(ctx, Hand.Cards.Count);
        if (Red(play)) foreach (var enemy in Enemies.ToArray()) await EnemyDebuff<WeakPower>(ctx, enemy, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R12() : BetaCard("R12", 0, 0, CardType.Skill, CardRarity.Rare, TargetType.Self, exhaust: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Cards", 1)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Cards"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Switch(ctx);
        await Energy();
        await Draw(ctx, Count("Cards"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R13() : BetaCard("R13", 2, 1, CardType.Skill, CardRarity.Rare, TargetType.Self, exhaust: true)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await State.Reprise(ctx, State.MelodyCost >= 2 ? 2 : 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R14() : BetaCard("R14", 0, 0, CardType.Skill, CardRarity.Rare, TargetType.Self, retain: true, exhaust: true)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await State.Reprise(ctx);
        if (Up) await Draw(ctx);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R15() : BetaCard("R15", 1, 1, CardType.Skill, CardRarity.Rare, TargetType.Self, dual: true, exhaust: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Reduction", 1)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Reduction"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        if (Hand.Cards.Count >= BetaCombat.HandLimit) return;
        var options = PileType.Draw.GetPile(Owner).Cards.Concat(PileType.Discard.GetPile(Owner).Cards)
            .Where(card => !card.EnergyCost.CostsX).ToArray();
        if (options.Length == 0) return;
        var card = (await CardSelectCmd.FromSimpleGrid(ctx, options, Owner,
            new CardSelectorPrefs(BetaChoice.Prompt("retrieve"), 1))).FirstOrDefault();
        if (card == null) return;
        await CardPileCmd.Add(card, PileType.Hand);
        int reduction = Count("Reduction") + (Red(play) && card.Type == CardType.Attack ? 1 : 0);
        card.EnergyCost.SetThisTurn(Math.Max(0, card.EnergyCost.GetWithModifiers(CostModifiers.Local) - reduction), true);
        if (Blue(play)) card.GiveSingleTurnRetain();
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R16() : BetaCard("R16", 1, 0, CardType.Skill, CardRarity.Rare, TargetType.Self, dual: true, retain: true, exhaust: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 5)];

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        var card = (await SelectHand(ctx, BetaChoice.Prompt("discount"), 1, 1, c => !c.EnergyCost.CostsX)).FirstOrDefault();
        if (card != null) card.EnergyCost.SetThisCombat(Math.Max(0, card.EnergyCost.GetWithModifiers(CostModifiers.Local) - 1), true);
        if (Blue(play)) await Guard(play, Number("Block"));
        if (Red(play)) await Draw(ctx);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R17() : BetaCard("R17", 2, 2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        State.Activate(this);
        await Fans(ctx, 2);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R18() : BetaCard("R18", 2, 2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        State.Activate(this);
        await Fans(ctx, 2);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R19() : BetaCard("R19", 1, 1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        State.Activate(this);
        await State.Recover(1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R20() : BetaCard("R20", 2, 2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        State.Activate(this);
        return Task.CompletedTask;
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R21() : BetaCard("R21", 2, 1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        State.Activate(this);
        return Task.CompletedTask;
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R22() : BetaCard("R22", 2, 1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        State.Activate(this);
        return Task.CompletedTask;
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R23() : BetaCard("R23", 2, 1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        State.Activate(this);
        return Task.CompletedTask;
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R24() : BetaCard("R24", 2, 1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        State.Activate(this);
        return Task.CompletedTask;
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R25() : BetaCard("R25", 1, 1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        State.Activate(this);
        return Task.CompletedTask;
    }
}
