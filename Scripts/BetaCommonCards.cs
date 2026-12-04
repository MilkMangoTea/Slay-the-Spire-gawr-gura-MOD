using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;

namespace Gura;

[RegisterCard(typeof(GuraCardPool))]
public sealed class C01() : BetaCard("C01", 1, 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Damage", 7)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, Number("Damage") + (Red(play) ? 2 : 0));
        await Fans(ctx, 1);
        if (Blue(play)) await Guard(play, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C02() : BetaCard("C02", 1, 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Damage", 4)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, Number("Damage") + (Red(play) ? 1 : 0), 2, repeatable: true);
        if (Blue(play)) await Guard(play, 3);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C03() : BetaCard("C03", 1, 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Damage", 8)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, Number("Damage"));
        await EnemyDebuff<WeakPower>(ctx, play.Target, 1);
        if (Blue(play)) await Guard(play, 3);
        if (Red(play)) await EnemyDebuff<VulnerablePower>(ctx, play.Target, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C04() : BetaCard("C04", 1, 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, melody: true, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Damage", 10)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, Number("Damage") + (Red(play) ? 2 : 0));
        if (Blue(play)) await Guard(play, 2);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C05() : BetaCard("C05", 1, 1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Damage", 8)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        var enemies = Enemies.ToArray();
        int attackers = enemies.Count(Attacking);
        foreach (var enemy in enemies)
            await Hit(ctx, play, Number("Damage") + (Red(play) && Attacking(enemy) ? 2 : 0), target: enemy);
        if (Blue(play) && attackers > 0) await Guard(play, 2 * attackers);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C06() : BetaCard("C06", 2, 2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, melody: true, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Damage", 20), new DynamicVar("Splash", 7)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(5);
        DynamicVars["Splash"].UpgradeValueBy(3);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        var others = Enemies.Where(enemy => enemy != play.Target).ToArray();
        await Hit(ctx, play, Number("Damage") + (Red(play) ? 4 : 0));
        foreach (var enemy in others) await Hit(ctx, play, Number("Splash"), target: enemy);
        if (Blue(play)) await Guard(play, 4);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C07() : BetaCard("C07", 1, 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Damage", 8)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Form(ctx, true);
        await Hit(ctx, play, Number("Damage"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C08() : BetaCard("C08", 0, 0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Damage", 4)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(2);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, Number("Damage") + (Red(play) ? 2 : 0));
        if (Blue(play)) await Guard(play, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C09() : BetaCard("C09", 1, 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, dual: true, block: true)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        var melody = State.Melody;
        if (melody is { Type: CardType.Attack, PrintedCost: <= 1 } && await BetaChoice.YesNo(ctx, Owner, "reprise"))
            await State.Reprise(ctx, preferredTarget: play.Target);
        else await Hit(ctx, play, 8);
        if (Blue(play)) await Guard(play, 3);
        if (Red(play)) await EnemyDebuff<VulnerablePower>(ctx, play.Target, 1);
        if (Up) await Draw(ctx);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C10() : BetaCard("C10", 1, 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Damage", 7)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, Number("Damage") + (Red(play) ? 2 : 0));
        await Draw(ctx);
        if (Blue(play)) await Guard(play, 2);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C11() : BetaCard("C11", 1, 1, CardType.Skill, CardRarity.Common, TargetType.Self, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Block", 4)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play, Number("Block") + (Blue(play) ? 1 : 0));
        await Fans(ctx, 1);
        if (Red(play)) await RandomHit(ctx, 2);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C12() : BetaCard("C12", 1, 1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Fans", 2)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Fans"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Fans(ctx, Count("Fans"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C13() : BetaCard("C13", 1, 0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        if (await State.Recover(2) == 2) await Draw(ctx);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C14() : BetaCard("C14", 1, 1, CardType.Skill, CardRarity.Common, TargetType.Self, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Block", 7)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play, Number("Block") + (Blue(play) ? 2 : 0));
        if (Red(play)) await NextEnergy(ctx, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C15() : BetaCard("C15", 2, 2, CardType.Skill, CardRarity.Common, TargetType.Self, melody: true, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Block", 4)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Block"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        for (int i = 0; i < (Blue(play) ? 4 : 3); i++) await Guard(play, Number("Block"));
        if (Red(play)) await NextDraw(ctx, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C16() : BetaCard("C16", 1, 1, CardType.Skill, CardRarity.Common, TargetType.Self, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Block", 8)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Form(ctx, false);
        await Guard(play, Number("Block"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C17() : BetaCard("C17", 0, 0, CardType.Skill, CardRarity.Common, TargetType.Self, melody: true, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Block", 3)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Block"].UpgradeValueBy(2);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play, Number("Block") + (Blue(play) ? 1 : 0));
        if (Red(play)) await RandomHit(ctx, 2);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C18() : BetaCard("C18", 1, 1, CardType.Skill, CardRarity.Common, TargetType.Self, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Cards", 2)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Cards"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Draw(ctx, Count("Cards") + (Red(play) ? 1 : 0));
        await DiscardOne(ctx);
        if (Blue(play)) await Guard(play, 2);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C19() : BetaCard("C19", 1, 1, CardType.Skill, CardRarity.Common, TargetType.Self, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Block", 5)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play, Number("Block"));
        if (State.MelodyCost == 2) await State.Reprise(ctx);
        else await Guard(play, 3);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C20() : BetaCard("C20", 1, 1, CardType.Skill, CardRarity.Common, TargetType.Self, melody: true, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Block", 7)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play, Number("Block") + (Blue(play) ? 2 : 0));
        if (Red(play)) await RandomHit(ctx, 3);
    }
}
