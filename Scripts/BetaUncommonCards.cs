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
public sealed class U01() : BetaCard("U01", 1, 1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardDamage("Damage", 6), new DynamicVar("Rate", 2)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Rate"].UpgradeValueBy(1);
    }

    protected override decimal AttackBonus(bool blue, bool red, Creature? target) =>
        State.Generated * Number("Rate");

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, AttackAmount(play, play.Target));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U02() : BetaCard("U02", 1, 1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 4), new CardDamage("Damage", 6)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(4);
    }

    protected override decimal AttackBonus(bool blue, bool red, Creature? target) =>
        State.FansPlayed;

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, AttackAmount(play, play.Target));
        if (State.FansThisTurn == 0) return;
        if (Blue(play)) await Guard(play, Number("Block"));
        if (Red(play)) await EnemyDebuff<VulnerablePower>(ctx, play.Target, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U03() : BetaCard("U03", 1, 1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, dual: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardDamage("Damage", 5)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(4);
    }

    protected override decimal AttackBonus(bool blue, bool red, Creature? target) =>
        (blue ? Me.Block : 0);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, AttackAmount(play, play.Target));
        if (Red(play)) await EnemyDebuff<VulnerablePower>(ctx, play.Target, 2);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U04() : BetaCard("U04", 2, 2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 5), new CardDamage("Damage", 3)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, Number("Damage"), 5, repeatable: true);
        if (Blue(play)) await Guard(play, Number("Block"));
        if (Red(play)) await EnemyDebuff<VulnerablePower>(ctx, play.Target, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U05() : BetaCard("U05", 3, 3, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, melody: true, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 6), new CardDamage("Damage", 28), new CardDamage("Splash", 10)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(7);
        DynamicVars["Splash"].UpgradeValueBy(3);
    }

    protected override decimal AttackBonus(bool blue, bool red, Creature? target) =>
        (red ? 4 : 0);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        var others = Enemies.Where(enemy => enemy != play.Target).ToArray();
        await Hit(ctx, play, AttackAmount(play, play.Target));
        foreach (var enemy in others) await Hit(ctx, play, Number("Splash"), target: enemy);
        if (Blue(play)) await Guard(play, Number("Block"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U06() : BetaCard("U06", 1, 1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 4), new CardDamage("Damage", 6)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
    }

    protected override decimal AttackBonus(bool blue, bool red, Creature? target) =>
        Hand.Cards.OfType<BetaFan>().Count() * (red ? 4 : 3);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, AttackAmount(play, play.Target));
        if (Blue(play)) await Guard(play, Number("Block"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U07() : BetaCard("U07", 0, 0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, dual: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardDamage("Damage", 4)];

    protected override decimal AttackBonus(bool blue, bool red, Creature? target) =>
        (blue && Me.Block >= 12 ? 6 : 0) + (red && target?.HasPower<VulnerablePower>() == true ? 4 : 0);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        decimal damage = AttackAmount(play, play.Target);
        await Hit(ctx, play, damage);
        if (Up && damage > Number("Damage")) await Draw(ctx);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U08() : BetaCard("U08", 1, 1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 2), new CardDamage("Damage", 8)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
    }

    protected override decimal AttackBonus(bool blue, bool red, Creature? target) =>
        (red ? 2 : 0);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, AttackAmount(play, play.Target));
        if (State.SwitchedThisTurn) await Draw(ctx, 2);
        if (Blue(play)) await Guard(play, Number("Block"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U09() : BetaCard("U09", 2, 2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, dual: true, retain: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 8), new CardDamage("Damage", 16)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(5);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        bool attacking = play.Target != null && Attacking(play.Target);
        await Hit(ctx, play, Number("Damage"));
        await Guard(play, Number("Block"));
        if (attacking && Blue(play)) await EnemyDebuff<WeakPower>(ctx, play.Target, 2);
        if (attacking && Red(play)) await EnemyDebuff<PiercingWailPower>(ctx, play.Target, 3);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U10() : BetaCard("U10", 2, 2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies, melody: true, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 4), new CardDamage("Damage", 12)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
    }

    protected override decimal AttackBonus(bool blue, bool red, Creature? target) =>
        (blue ? Math.Floor(Me.Block / 2m) : 0);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await All(ctx, play, AttackAmount(play, play.Target));
        if (Blue(play)) await Guard(play, Number("Block"));
        if (Red(play)) foreach (var enemy in Enemies.ToArray()) await EnemyDebuff<VulnerablePower>(ctx, enemy, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U11() : BetaCard("U11", 0, 0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, melody: true, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 1), new CardDamage("Damage", 5)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(2);
    }

    protected override decimal AttackBonus(bool blue, bool red, Creature? target) =>
        (red ? 1 : 0);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, AttackAmount(play, play.Target));
        if (Blue(play)) await Guard(play, Number("Block"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U12() : BetaCard("U12", 1, 1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardDamage("Damage", 6), new DynamicVar("Rate", 2)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Rate"].UpgradeValueBy(1);
    }

    protected override decimal AttackBonus(bool blue, bool red, Creature? target) =>
        State.LowReprises * Number("Rate");

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, AttackAmount(play, play.Target));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U13() : BetaCard("U13", 0, 0, CardType.Skill, CardRarity.Uncommon, TargetType.Self, exhaust: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Fans", 1)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Fans"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Fans(ctx, Count("Fans"));
        await NextEnergy(ctx, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U14() : BetaCard("U14", 1, 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Cards", 2)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Cards"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Draw(ctx, Count("Cards"));
        var card = (await SelectHand(ctx, CardSelectorPrefs.ExhaustSelectionPrompt, 0, 1)).FirstOrDefault();
        if (card == null) return;
        await CardCmd.Exhaust(ctx, card);
        if (card.Type is CardType.Status or CardType.Curse) await Energy();
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U15() : BetaCard("U15", 0, 0, CardType.Skill, CardRarity.Uncommon, TargetType.Self, exhaust: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Fans", 1)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Fans"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await ExhaustHand(ctx, 1);
        await State.Recover(Count("Fans"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U16() : BetaCard("U16", 2, 2, CardType.Skill, CardRarity.Uncommon, TargetType.Self, melody: true, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 3), new DynamicVar("Fans", 3)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Fans"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Fans(ctx, Count("Fans"));
        if (Blue(play)) await Guard(play, Number("Block"));
        if (Red(play)) await RandomHit(ctx, 5);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U17() : BetaCard("U17", 1, 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 3)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Block"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        for (int i = 0; i < (Blue(play) ? 3 : 2); i++) await Guard(play, Number("Block"));
        if (Red(play)) await Draw(ctx);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U18() : BetaCard("U18", 2, 2, CardType.Skill, CardRarity.Uncommon, TargetType.Self, melody: true, dual: true, retain: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 15)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Block"].UpgradeValueBy(5);
    }

    protected override decimal BlockBonus(bool blue, bool red) => (blue ? 2 : 0);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play, BlockAmount(play));
        if (Red(play)) await NextDraw(ctx, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U19() : BetaCard("U19", 1, 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, dual: true, exhaust: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 3), new DynamicVar("Strength", 2)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Strength"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Buff<StrengthPower>(ctx, Number("Strength"));
        if (Blue(play)) await Guard(play, Number("Block"));
        if (Red(play)) await RandomHit(ctx, 3);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U20() : BetaCard("U20", 0, 0, CardType.Skill, CardRarity.Uncommon, TargetType.Self, retain: true, exhaust: true)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        if (await BetaChoice.YesNo(ctx, Owner, "switch")) await Switch(ctx);
        await BetaChoice.RemoveDebuff(ctx, Owner);
        if (Up) await Draw(ctx);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U21() : BetaCard("U21", 1, 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Cards", 2)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Cards"].UpgradeValueBy(1);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Switch(ctx);
        await Draw(ctx, Count("Cards"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U22() : BetaCard("U22", 1, 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 6)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
    }

    protected override decimal BlockBonus(bool blue, bool red) => (blue ? 3 : 0) + (red ? 3 * State.AttacksThisTurn : 0);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play, BlockAmount(play));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U23() : BetaCard("U23", 1, 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 4)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
    }

    protected override decimal BlockBonus(bool blue, bool red) => (blue ? 2 : 0);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play, BlockAmount(play));
        if (Hand.Cards.Count < BetaCombat.HandLimit)
        {
            var pile = PileType.Draw.GetPile(Owner);
            var card = (await CardSelectCmd.FromCombatPile(ctx, pile, Owner,
                new CardSelectorPrefs(BetaChoice.Prompt("melody"), 1), c => c is BetaCard { IsMelody: true })).FirstOrDefault();
            if (card != null) { await CardPileCmd.Add(card, PileType.Hand); card.GiveSingleTurnRetain(); }
        }
        if (Red(play)) await NextEnergy(ctx, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U24() : BetaCard("U24", 1, 0, CardType.Skill, CardRarity.Uncommon, TargetType.Self, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 6)];

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        if (State.MelodyCost == 0) await State.Reprise(ctx, 2);
        else await Guard(play, Number("Block"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U25() : BetaCard("U25", 2, 2, CardType.Skill, CardRarity.Uncommon, TargetType.Self, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("ExtraBlock", 3), new CardBlock("Block", 12)];

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        if (State.Melody == null) await Guard(play, Number("Block"));
        else await State.Reprise(ctx);
        if (Up) await Guard(play, Number("ExtraBlock"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U26() : BetaCard("U26", 3, 3, CardType.Skill, CardRarity.Uncommon, TargetType.Self, melody: true, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("ExtraBlock", 5), new CardBlock("Block", 10)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play, Number("Block"));
        await Guard(play, Number("Block"));
        if (Blue(play)) await Guard(play, Number("ExtraBlock"));
        if (Red(play)) await Draw(ctx);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U27() : BetaCard("U27", 1, 1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        State.Activate(this);
        return Task.CompletedTask;
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U28() : BetaCard("U28", 1, 0, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        State.Activate(this);
        return Task.CompletedTask;
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U29() : BetaCard("U29", 1, 1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        State.Activate(this);
        return Task.CompletedTask;
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U30() : BetaCard("U30", 1, 0, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        State.Activate(this);
        await Buff<DexterityPower>(ctx, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U31() : BetaCard("U31", 1, 0, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        State.Activate(this);
        await Buff<StrengthPower>(ctx, 1);
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U32() : BetaCard("U32", 1, 0, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        State.Activate(this);
        return Task.CompletedTask;
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U33() : BetaCard("U33", 1, 1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        State.Activate(this);
        return Task.CompletedTask;
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U34() : BetaCard("U34", 1, 0, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        State.Activate(this);
        return Task.CompletedTask;
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class U35() : BetaCard("U35", 1, 1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        State.Activate(this);
        return Task.CompletedTask;
    }
}
