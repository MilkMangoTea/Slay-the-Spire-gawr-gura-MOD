using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;

namespace Gura;

[RegisterCard(typeof(GuraCardPool))]
public sealed class U01() : BetaCard("U01", 1, 1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 9)];

    protected override void UpgradeNumbers() => DynamicVars["Damage"].UpgradeValueBy(3);

    protected override decimal AttackBonus(bool blue, bool red, Creature? target) =>
        3 * Math.Min(4, Hand.Cards.Concat(PileType.Exhaust.GetPile(Owner).Cards).Count(card => card is BetaFan { IsUpgraded: true }));

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, AttackAmount(play, play.Target));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U02() : BetaCard("U02", 1, 1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 7)];

    protected override void UpgradeNumbers() => DynamicVars["Damage"].UpgradeValueBy(2);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        int hits = 1 + Math.Min(2, State.FansThisTurn);
        await Hit(ctx, play, Number("Damage"), hits, repeatable: hits > 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U03() : BetaCard("U03", 1, 1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 8)];

    protected override void UpgradeNumbers() => DynamicVars["Damage"].UpgradeValueBy(3);

    protected override decimal AttackBonus(bool blue, bool red, Creature? target) =>
        blue ? Math.Min(10, Me.Block / 2) : 0;

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Target is not { IsAlive: true } target) return;
        var attack = await DamageCmd.Attack(AttackAmount(play, target)).FromCard(this, play)
            .Targeting(target).WithHitFx("vfx/vfx_attack_slash").Execute(ctx);
        int hpLost = attack.Results.SelectMany(hit => hit)
            .Where(result => result.Receiver == target).Sum(result => result.UnblockedDamage);
        if (Red(play)) await Guard(play, Math.Min(10, hpLost));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U04() : BetaCard("U04", 2, 2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 3), new CardBlock("Block", 8)];

    protected override void UpgradeNumbers() => DynamicVars["Damage"].UpgradeValueBy(1);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, Number("Damage"), 3, repeatable: !Red(play));
        if (Blue(play)) await Guard(play, Number("Block"));
        if (Red(play)) await Hit(ctx, play, Number("Damage"), 2, repeatable: true);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U05() : BetaCard("U05", 3, 3, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies, melody: true, dual: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 15), new DynamicVar("Loss", 5), new CardDamage("ExtraDamage", 3)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
        DynamicVars["Loss"].UpgradeValueBy(3);
        DynamicVars["ExtraDamage"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await All(ctx, play, Number("Damage"));
        if (Blue(play))
            foreach (var enemy in Enemies.ToArray())
                await EnemyDebuff<AbyssalBeastStrengthDown>(ctx, enemy, Number("Loss"));
        if (Red(play))
            for (int i = 0; i < 2; i++) await All(ctx, play, Number("ExtraDamage"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U06() : BetaCard("U06", 1, 1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, dual: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 7)];

    protected override void UpgradeNumbers() => DynamicVars["Damage"].UpgradeValueBy(3);

    protected override decimal AttackBonus(bool blue, bool red, Creature? target) =>
        red ? 3 * Math.Min(3, Hand.Cards.OfType<BetaFan>().Count()) : 0;

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, AttackAmount(play, play.Target));
        if (Blue(play) && Hand.Cards.OfType<BetaFan>().Count() >= 2) await Draw(ctx);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U07() : BetaCard("U07", 0, 0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, melody: true, dual: true)
{
    public override TargetType TargetType => IsMutable && Owner is { } owner &&
        BetaCombat.For(owner) is { } state && (state.Red || state.BothBranchesReady)
            ? TargetType.AnyEnemy : TargetType.Self;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 6)];

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        if (Blue(play)) await State.Recover(1, Up);
        if (Red(play))
        {
            await Hit(ctx, play, Number("Damage"));
            if (Up) await EnemyDebuff<VulnerablePower>(ctx, play.Target, 1);
        }
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U08() : BetaCard("U08", 1, 1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, dual: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 8)];

    protected override void UpgradeNumbers() => DynamicVars["Damage"].UpgradeValueBy(3);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, Number("Damage"));
        if (!State.SwitchedThisTurn) return;
        if (Blue(play)) await Draw(ctx);
        if (Red(play)) await NextEnergy(ctx, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U09() : BetaCard("U09", 1, 1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 6)];

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, Number("Damage"));
        if (State.FansThisTurn >= 2 && State.MelodyCost <= (Up ? 2 : 1)) await State.Reprise(ctx);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U10() : BetaCard("U10", 2, 2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies, melody: true, dual: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 12)];

    protected override void UpgradeNumbers() => DynamicVars["Damage"].UpgradeValueBy(3);

    protected override decimal AttackBonus(bool blue, bool red, Creature? target) =>
        blue ? Math.Min(8, Me.Block / 2) : 0;

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await All(ctx, play, AttackAmount(play, null));
        if (Red(play))
            foreach (var enemy in Enemies.ToArray())
                await EnemyDebuff<VulnerablePower>(ctx, enemy, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U11() : BetaCard("U11", 0, 0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, melody: true, dual: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 4), new DynamicVar("Stacks", 1)];

    protected override void UpgradeNumbers() => DynamicVars["Stacks"].UpgradeValueBy(1);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, Number("Damage"));
        if (Blue(play)) await EnemyDebuff<WeakPower>(ctx, play.Target, Number("Stacks"));
        if (Red(play)) await EnemyDebuff<VulnerablePower>(ctx, play.Target, Number("Stacks"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U12() : BetaCard("U12", 1, 1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardDamage("Damage", 7)];

    protected override void UpgradeNumbers() => DynamicVars["Damage"].UpgradeValueBy(3);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, Number("Damage"));
        if (State.MelodyCost <= 1) await State.Reprise(ctx);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U13() : BetaCard("U13", 0, 0, CardType.Skill, CardRarity.Uncommon, TargetType.Self, exhaust: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Energy", 1)];

    protected override void UpgradeNumbers() => DynamicVars["Energy"].UpgradeValueBy(1);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Fans(ctx, 1, Up);
        await NextEnergy(ctx, Count("Energy"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U14() : BetaCard("U14", 1, 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Cards", 2)];

    protected override void UpgradeNumbers() => DynamicVars["Cards"].UpgradeValueBy(1);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Draw(ctx, Count("Cards"));
        var chosen = (await SelectHand(ctx, CardSelectorPrefs.ExhaustSelectionPrompt, 0, 1)).FirstOrDefault();
        if (chosen == null || chosen.Pile != Hand) return;
        await CardCmd.Exhaust(ctx, chosen);
        if (chosen.Type is CardType.Status or CardType.Curse) await Energy();
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U15() : BetaCard("U15", 0, 0, CardType.Skill, CardRarity.Uncommon, TargetType.Self, exhaust: true)
{
    protected override void UpgradeNumbers() => AddKeyword(CardKeyword.Retain);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        var fans = await SelectHand(ctx, CardSelectorPrefs.ExhaustSelectionPrompt, 0, 2, card => card is BetaFan);
        foreach (var fan in fans)
        {
            if (fan.Pile?.Type != PileType.Hand) continue;
            await CardCmd.Exhaust(ctx, fan);
            await Energy();
        }
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U16() : BetaCard("U16", 2, 2, CardType.Skill, CardRarity.Uncommon, TargetType.Self, melody: true)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Fans(ctx, 3, Up);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U17() : BetaCard("U17", 1, 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, melody: true, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardBlock("Block", 3)];

    protected override void UpgradeNumbers() => DynamicVars["Block"].UpgradeValueBy(1);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        for (int i = 0; i < (Blue(play) ? 3 : 2); i++) await Guard(play, Number("Block"));
        if (Red(play)) await Fans(ctx, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U18() : BetaCard("U18", 2, 2, CardType.Skill, CardRarity.Uncommon, TargetType.Self, melody: true, dual: true, retain: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardBlock("Block", 13), new DynamicVar("Energy", 1)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Block"].UpgradeValueBy(4);
        DynamicVars["Energy"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play, Number("Block"));
        if (Blue(play)) State.RetainBlock();
        if (Red(play)) await NextEnergy(ctx, Count("Energy"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U19() : BetaCard("U19", 1, 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, exhaust: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Strength", 2)];

    protected override void UpgradeNumbers() => DynamicVars["Strength"].UpgradeValueBy(1);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Buff<StrengthPower>(ctx, Number("Strength") + (State.SwitchedThisTurn ? 1 : 0));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U20() : BetaCard("U20", 0, 0, CardType.Skill, CardRarity.Uncommon, TargetType.Self, retain: true, exhaust: true)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        if (await BetaChoice.YesNo(ctx, Owner, "switch")) await Switch(ctx);
        if (Me.GetPower<FrailPower>() is { } frail) await PowerCmd.Remove(frail);
        if (Me.GetPower<VulnerablePower>() is { } vulnerable) await PowerCmd.Remove(vulnerable);
        if (Up && Me.GetPower<WeakPower>() is { } weak) await PowerCmd.Remove(weak);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U21() : BetaCard("U21", 1, 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Cards", 2)];

    protected override void UpgradeNumbers() => DynamicVars["Cards"].UpgradeValueBy(1);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Switch(ctx);
        await Draw(ctx, Count("Cards"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U22() : BetaCard("U22", 0, 0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Fans", 2)];

    protected override void UpgradeNumbers() => DynamicVars["Fans"].UpgradeValueBy(1);

    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        State.CheerFans(Count("Fans"));
        return Task.CompletedTask;
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U23() : BetaCard("U23", 1, 0, CardType.Skill, CardRarity.Uncommon, TargetType.Self, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardBlock("Block", 4)];

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        bool found = false;
        if (Blue(play)) found = await FindMelody(ctx, CardType.Skill);
        if (Red(play)) found = await FindMelody(ctx, CardType.Attack) || found;
        if (!found) await Guard(play, Number("Block"));
    }

    private async Task<bool> FindMelody(PlayerChoiceContext ctx, CardType type)
    {
        var options = PileType.Draw.GetPile(Owner).Cards.Where(card => card is BetaCard { IsMelody: true } && card.Type == type);
        var selected = await FetchToHand(ctx, Owner, options, "melody");
        if (selected == null) return false;
        CardCmd.ApplySingleTurnRetain(selected);
        return true;
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U24() : BetaCard("U24", 1, 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardBlock("Block", 4), new DynamicVar("Times", 1)];

    protected override void UpgradeNumbers() => DynamicVars["Times"].UpgradeValueBy(1);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play, Number("Block"));
        if (State.MelodyCost <= 1) await State.Reprise(ctx, Count("Times"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U25() : BetaCard("U25", 2, 2, CardType.Skill, CardRarity.Uncommon, TargetType.Self, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardBlock("Block", 5)];

    protected override void UpgradeNumbers() => AddKeyword(CardKeyword.Retain);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play, Number("Block"));
        await State.Reprise(ctx);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U26() : BetaCard("U26", 3, 3, CardType.Skill, CardRarity.Uncommon, TargetType.Self, melody: true, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardBlock("Block", 10)];

    protected override void UpgradeNumbers() => DynamicVars["Block"].UpgradeValueBy(3);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        for (int i = 0; i < (Blue(play) ? 3 : 2); i++) await Guard(play, Number("Block"));
        if (Red(play)) await NextEnergy(ctx, 2);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U27() : BetaCard("U27", 1, 1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play) => ApplyAbility(ctx);
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U28() : BetaCard("U28", 1, 1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play) => ApplyAbility(ctx);
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U29() : BetaCard("U29", 1, 1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("FixedDamage", 3)];

    protected override void UpgradeNumbers() => DynamicVars["FixedDamage"].UpgradeValueBy(2);

    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play) => ApplyAbility(ctx);
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U30() : BetaCard("U30", 1, 1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Dexterity", 1)];

    protected override void UpgradeNumbers() => DynamicVars["Dexterity"].UpgradeValueBy(1);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await ApplyAbility(ctx);
        await Buff<DexterityPower>(ctx, Number("Dexterity"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U31() : BetaCard("U31", 1, 1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Strength", 1)];

    protected override void UpgradeNumbers() => DynamicVars["Strength"].UpgradeValueBy(1);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await ApplyAbility(ctx);
        await Buff<StrengthPower>(ctx, Number("Strength"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U32() : BetaCard("U32", 2, 1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play) => ApplyAbility(ctx);
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U33() : BetaCard("U33", 1, 1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play) => ApplyAbility(ctx);
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U34() : BetaCard("U34", 1, 1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Cards", 1)];

    protected override void UpgradeNumbers() => DynamicVars["Cards"].UpgradeValueBy(1);

    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play) => ApplyAbility(ctx);
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U35() : BetaCard("U35", 1, 1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Energy", 1)];

    protected override void UpgradeNumbers() => DynamicVars["Energy"].UpgradeValueBy(1);

    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play) => ApplyAbility(ctx);
}

[RegisterPower]
public sealed class AbyssalBeastStrengthDown : GuraTemporaryStrength
{
    public override AbstractModel OriginModel => ModelDb.Card<U05>();
    protected override bool IsPositive => false;
}
