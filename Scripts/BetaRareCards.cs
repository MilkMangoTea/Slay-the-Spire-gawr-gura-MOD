using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;

namespace Gura;

[RegisterCard(typeof(GuraCardPool))]
public sealed class R01() : BetaCard("R01", 2, 2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies, melody: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 14), new DynamicVar("BaseDamage", 14)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(4);
        DynamicVars["BaseDamage"].UpgradeValueBy(4);
    }

    protected override decimal AttackBonus(bool blue, bool red, Creature? target) =>
        2 * Math.Min(6, State.Generated);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await All(ctx, play, AttackAmount(play, null));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R02() : BetaCard("R02", 2, 2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 8)];

    protected override void UpgradeNumbers() => AddKeyword(CardKeyword.Retain);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        int hits = 2;
        if (Hand.Cards.Any(card => card is BetaFan)) hits++;
        if (State.FansThisTurn > 0) hits++;
        await Hit(ctx, play, Number("Damage"), hits, repeatable: true);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R03() : BetaCard("R03", 2, 2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies, melody: true, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardBlock("Block", 7), new CardDamage("TotalDamage", 0), new CardDamage("RedDamage", 16)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
        DynamicVars["RedDamage"].UpgradeValueBy(4);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play, Number("Block"));
        if (Blue(play)) await All(ctx, play, Math.Min(24, Me.Block));
        if (Red(play)) await All(ctx, play, Number("RedDamage"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R04() : BetaCard("R04", -1, -1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 4), new CardBlock("Block", 4)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(2);
        DynamicVars["Block"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        int x = ResolveEnergyXValue();
        if (x <= 0) return;
        await Hit(ctx, play, Number("Damage"), x, repeatable: x > 1 && !Red(play));
        if (Blue(play))
            for (int i = 0; i < x; i++) await Guard(play, Number("Block"));
        if (Red(play)) await Hit(ctx, play, Number("Damage"), 2, repeatable: true);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R05() : BetaCard("R05", 2, 2, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies, melody: true, dual: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Vulnerable", 2)];

    protected override void UpgradeNumbers() => DynamicVars["Vulnerable"].UpgradeValueBy(1);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        if (Blue(play))
            foreach (var enemy in Enemies.ToArray())
            {
                await EnemyDebuff<CrimsonDreadStrengthDown>(ctx, enemy, 4);
                if (Up) await EnemyDebuff<WeakPower>(ctx, enemy, 1);
            }
        if (Red(play))
        {
            await Buff<CrimsonDreadStrength>(ctx, 2);
            foreach (var enemy in Enemies.ToArray())
                await EnemyDebuff<VulnerablePower>(ctx, enemy, Number("Vulnerable"));
        }
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R06() : BetaCard("R06", 2, 2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 10), new CardDamage("SecondDamage", 10)];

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
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R07() : BetaCard("R07", 3, 3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, melody: true, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 8), new CardBlock("Block", 4)];

    protected override decimal AttackBonus(bool blue, bool red, Creature? target) =>
        Up && red ? 1 : 0;

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        decimal damage = AttackAmount(play, play.Target);
        await Hit(ctx, play, damage, 3, repeatable: !Red(play));
        if (Blue(play))
            for (int i = 0; i < (Up ? 3 : 2); i++) await Guard(play, Number("Block"));
        if (Red(play)) await Hit(ctx, play, damage, repeatable: true);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R08() : BetaCard("R08", 0, 0, CardType.Skill, CardRarity.Rare, TargetType.Self, exhaust: true)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => base.CanonicalKeywords.Append(CardKeyword.Innate);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Fans(ctx, 3, Up);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R09() : BetaCard("R09", 2, 2, CardType.Skill, CardRarity.Rare, TargetType.Self, exhaust: true)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        var snapshot = PileType.Exhaust.GetPile(Owner).Cards.OfType<BetaFan>().Take(4).ToArray();
        foreach (var fan in snapshot)
        {
            if (CombatManager.Instance.IsOverOrEnding || Me.IsDead) break;
            if (fan.Pile?.Type is not (PileType.Exhaust or PileType.Hand)) continue;
            if (fan.Keywords.Contains(CardKeyword.Unplayable) ||
                !Hook.ShouldPlay(CombatState!, fan, out _, AutoPlayType.Default)) continue;
            if (fan.TargetType == TargetType.AnyEnemy && Enemies.Count == 0) continue;
            if (Up && fan.IsUpgradable) CardCmd.Upgrade(fan);
            await CardCmd.AutoPlay(ctx, fan, null);
        }
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R10() : BetaCard("R10", 2, 2, CardType.Skill, CardRarity.Rare, TargetType.Self, melody: true)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Fans(ctx, 2, true);
        IEnumerable<CardModel> cards = Hand.Cards;
        if (Up) cards = cards.Concat(PileType.Exhaust.GetPile(Owner).Cards);
        foreach (var fan in cards.OfType<BetaFan>().Where(card => card.IsUpgradable).ToArray())
            CardCmd.Upgrade(fan);
        await State.Recover(1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R11() : BetaCard("R11", 2, 1, CardType.Skill, CardRarity.Rare, TargetType.Self, retain: true, exhaust: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardBlock("Block", 12)];

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play, Number("Block"));
        await ExhaustHand(ctx, Hand.Cards.Count);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R12() : BetaCard("R12", 0, 0, CardType.Skill, CardRarity.Rare, TargetType.Self, exhaust: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Energy", 1)];

    protected override void UpgradeNumbers() => DynamicVars["Energy"].UpgradeValueBy(1);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Switch(ctx);
        await Energy(Count("Energy"));
        await Draw(ctx, 2);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R13() : BetaCard("R13", 2, 1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        bool highCost = State.MelodyCost >= 2;
        if (await State.Reprise(ctx) && highCost) await NextEnergy(ctx, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R14() : BetaCard("R14", 0, 0, CardType.Skill, CardRarity.Rare, TargetType.Self, retain: true, exhaust: true, block: true)
{
    public override bool GainsBlock => IsUpgraded;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardBlock("Block", 5)];

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        if (await State.Reprise(ctx) && Up) await Guard(play, Number("Block"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R15() : BetaCard("R15", 1, 0, CardType.Skill, CardRarity.Rare, TargetType.Self, dual: true, exhaust: true)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        var options = PileType.Draw.GetPile(Owner).Cards.Concat(PileType.Discard.GetPile(Owner).Cards)
            .Where(card => !card.EnergyCost.CostsX);
        var card = await FetchToHand(ctx, Owner, options, "retrieve");
        if (card == null) return;
        if ((Blue(play) && card.Type == CardType.Skill) || (Red(play) && card.Type == CardType.Attack))
            card.EnergyCost.AddThisTurn(-1, true);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R16() : BetaCard("R16", 2, 1, CardType.Skill, CardRarity.Rare, TargetType.Self, exhaust: true)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        var eligible = PileType.Exhaust.GetPile(Owner).Cards.Where(card => card is not (BetaFan or R16));
        await FetchToHand(ctx, Owner, eligible, "recoverCard");
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R17() : BetaCard("R17", 2, 2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await ApplyAbility(ctx);
        await Fans(ctx, 2);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R18() : BetaCard("R18", 2, 2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await ApplyAbility(ctx);
        await Fans(ctx, 3, Up);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R19() : BetaCard("R19", 1, 1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await ApplyAbility(ctx);
        await State.Recover(1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R20() : BetaCard("R20", 2, 2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play) => ApplyAbility(ctx);
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R21() : BetaCard("R21", 2, 1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play) => ApplyAbility(ctx);
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R22() : BetaCard("R22", 2, 1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await ApplyAbility(ctx);
        if (await BetaChoice.YesNo(ctx, Owner, "switch")) await Switch(ctx);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R23() : BetaCard("R23", 2, 2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play) => ApplyAbility(ctx);
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R24() : BetaCard("R24", 2, 1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play) => ApplyAbility(ctx);
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class R25() : BetaCard("R25", 3, 2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play) => ApplyAbility(ctx);
}

[RegisterPower]
public sealed class CrimsonDreadStrength : GuraTemporaryStrength
{
    public override AbstractModel OriginModel => ModelDb.Card<R05>();
}

[RegisterPower]
public sealed class CrimsonDreadStrengthDown : GuraTemporaryStrength
{
    public override AbstractModel OriginModel => ModelDb.Card<R05>();
    protected override bool IsPositive => false;
}
