using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace Gura;

[RegisterCard(typeof(GuraCardPool))]
public sealed class C01() : BetaCard("C01", 1, 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, dual: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 6)];

    protected override void UpgradeNumbers() => DynamicVars["Damage"].UpgradeValueBy(2);

    protected override decimal AttackBonus(bool blue, bool red, Creature? target) =>
        red ? 2 * Math.Min(6, State.Generated) : 0;

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, AttackAmount(play, play.Target));
        if (Blue(play)) await Fans(ctx, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C02() : BetaCard("C02", 1, 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 5), new CardBlock("Block", 5)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(2);
        DynamicVars["Block"].UpgradeValueBy(2);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, Number("Damage"));
        if (Blue(play)) await Guard(play, Number("Block"));
        if (Red(play)) await Hit(ctx, play, Number("Damage"), repeatable: true);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C03() : BetaCard("C03", 1, 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, dual: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 7), new DynamicVar("Stacks", 1)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(1);
        DynamicVars["Stacks"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, Number("Damage"));
        if (Blue(play)) await EnemyDebuff<WeakPower>(ctx, play.Target, Number("Stacks"));
        if (Red(play)) await EnemyDebuff<VulnerablePower>(ctx, play.Target, Number("Stacks"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C04() : BetaCard("C04", 1, 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, melody: true, dual: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 7)];

    protected override void UpgradeNumbers() => DynamicVars["Damage"].UpgradeValueBy(2);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, Number("Damage"));
        if (Blue(play)) await Fans(ctx, 1, Up);
        if (Red(play)) await Draw(ctx);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C05() : BetaCard("C05", 1, 1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 6), new CardBlock("Block", 3)];

    protected override void UpgradeNumbers() => DynamicVars["Damage"].UpgradeValueBy(3);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await All(ctx, play, Number("Damage"));
        if (Blue(play)) await Guard(play, Number("Block"));
        if (Red(play) && Enemies.Count > 0)
        {
            int lowestHp = Enemies.Min(enemy => enemy.CurrentHp);
            var tied = Enemies.Where(enemy => enemy.CurrentHp == lowestHp).ToArray();
            var target = tied.Length == 1 ? tied[0] : Owner.RunState.Rng.CombatTargets.NextItem(tied);
            await EnemyDebuff<VulnerablePower>(ctx, target, 1);
        }
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C06() : BetaCard("C06", 2, 2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, melody: true, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 14), new CardBlock("Block", 5), new CardDamage("Splash", 6)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(4);
        DynamicVars["Splash"].UpgradeValueBy(2);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        var mainTarget = play.Target;
        await Hit(ctx, play, Number("Damage"));
        if (Blue(play)) await Guard(play, Number("Block"));
        if (Red(play))
            foreach (var enemy in Enemies.Where(enemy => enemy != mainTarget).ToArray())
                await Hit(ctx, play, Number("Splash"), target: enemy);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C07() : BetaCard("C07", 1, 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 8)];

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        bool changed = !State.Red;
        await Form(ctx, true);
        await Hit(ctx, play, Number("Damage"));
        if (Up && changed) await Draw(ctx);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C08() : BetaCard("C08", 0, 0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 4)];

    protected override void UpgradeNumbers() => DynamicVars["Damage"].UpgradeValueBy(2);

    protected override decimal AttackBonus(bool blue, bool red, Creature? target) =>
        2 * Math.Min(4, State.FansPlayed / 3);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, AttackAmount(play, play.Target));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C09() : BetaCard("C09", 1, 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, dual: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 6)];

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, Number("Damage"));
        if (State.Melody is not { PrintedCost: <= 1 } melody) return;
        if (Up || (Blue(play) && melody.Type == CardType.Skill) || (Red(play) && melody.Type == CardType.Attack))
            await State.Reprise(ctx);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C10() : BetaCard("C10", 1, 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 9), new DynamicVar("Cards", 1)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(1);
        DynamicVars["Cards"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, Number("Damage"));
        await Draw(ctx, Count("Cards"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C11() : BetaCard("C11", 1, 1, CardType.Skill, CardRarity.Common, TargetType.Self, dual: true)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Fans(ctx, 1, Up);
        if (Blue(play)) await State.Recover(1);
        if (Red(play)) State.DiscountNextAttack();
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C12() : BetaCard("C12", 1, 1, CardType.Skill, CardRarity.Common, TargetType.Self, melody: true)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Fans(ctx, 2, Up);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C13() : BetaCard("C13", 1, 1, CardType.Skill, CardRarity.Common, TargetType.Self, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardBlock("Block", 4)];

    protected override void UpgradeNumbers() => DynamicVars["Block"].UpgradeValueBy(2);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play, Number("Block"));
        await State.Recover(1, Up);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C14() : BetaCard("C14", 1, 1, CardType.Skill, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Stacks", 1)];

    protected override void UpgradeNumbers() => DynamicVars["Stacks"].UpgradeValueBy(1);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        foreach (var enemy in Enemies.ToArray())
        {
            await EnemyDebuff<WeakPower>(ctx, enemy, Number("Stacks"));
            await EnemyDebuff<VulnerablePower>(ctx, enemy, Number("Stacks"));
        }
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C15() : BetaCard("C15", 2, 2, CardType.Skill, CardRarity.Common, TargetType.Self, melody: true, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardBlock("Block", 4)];

    protected override void UpgradeNumbers() => DynamicVars["Block"].UpgradeValueBy(1);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        for (int i = 0; i < (Blue(play) ? 4 : 3); i++) await Guard(play, Number("Block"));
        if (Red(play)) await NextEnergy(ctx, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C16() : BetaCard("C16", 1, 1, CardType.Skill, CardRarity.Common, TargetType.Self, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardBlock("Block", 8)];

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        bool changed = State.Red;
        await Form(ctx, false);
        await Guard(play, Number("Block"));
        if (Up && changed) await State.Recover(1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C17() : BetaCard("C17", 0, 0, CardType.Skill, CardRarity.Common, TargetType.Self, melody: true, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardBlock("Block", 2)];

    protected override void UpgradeNumbers() => DynamicVars["Block"].UpgradeValueBy(1);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play, Number("Block"));
        if (Blue(play)) await Guard(play, Number("Block"));
        if (Red(play)) await Buff<SharkShuffleStrength>(ctx, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C18() : BetaCard("C18", 1, 1, CardType.Skill, CardRarity.Common, TargetType.Self, melody: true, dual: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Cards", 1)];

    protected override void UpgradeNumbers() => DynamicVars["Cards"].UpgradeValueBy(1);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Draw(ctx, Count("Cards"));
        if (Blue(play)) await State.Recover(1);
        if (Red(play)) await NextEnergy(ctx, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C19() : BetaCard("C19", 1, 1, CardType.Skill, CardRarity.Common, TargetType.Self, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardBlock("Block", 4)];

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play, Number("Block"));
        if (State.MelodyCost <= (Up ? 2 : 1)) await State.Reprise(ctx);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class C20() : BetaCard("C20", 1, 1, CardType.Skill, CardRarity.Common, TargetType.Self, melody: true, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardBlock("Block", 6), new DynamicVar("BlockRate", 2), new DynamicVar("Rate", 4)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["BlockRate"].UpgradeValueBy(1);
        DynamicVars["Rate"].UpgradeValueBy(1);
    }

    protected override decimal BlockBonus(bool blue, bool red) =>
        blue ? Math.Min(3, Hand.Cards.OfType<BetaFan>().Count()) * Number("BlockRate") : 0;

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play, BlockAmount(play));
        if (!Red(play)) return;
        var fans = Hand.Cards.OfType<BetaFan>().Take(3).ToArray();
        if (fans.Length == 0) return;
        foreach (var fan in fans)
            if (fan.Pile == Hand) await CardCmd.Exhaust(ctx, fan);
        await CreatureCmd.Damage(ctx, Enemies.ToArray(), fans.Length * Number("Rate"), ValueProp.Unpowered, Me, this, play);
    }
}

[RegisterPower]
public sealed class SharkShuffleStrength : GuraTemporaryStrength
{
    public override AbstractModel OriginModel => ModelDb.Card<C17>();
}
