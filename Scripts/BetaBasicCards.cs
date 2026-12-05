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
[RegisterCharacterStarterCard(typeof(GuraCharacter), 4)]
public sealed class B01() : BetaCard("B01", 1, 1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardDamage("Damage", 6)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, Number("Damage"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
[RegisterCharacterStarterCard(typeof(GuraCharacter), 4)]
public sealed class B02() : BetaCard("B02", 1, 1, CardType.Skill, CardRarity.Basic, TargetType.Self, block: true)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Defend];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 5)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play, Number("Block"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
[RegisterCharacterStarterCard(typeof(GuraCharacter), 1)]
[RegisterArchaicToothTranscendence(typeof(A01))]
public sealed class B03() : BetaCard("B03", 1, 1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy, dual: true, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 3), new CardDamage("Damage", 9)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
    }

    protected override decimal AttackBonus(bool blue, bool red, Creature? target) =>
        (red ? 3 : 0);

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, AttackAmount(play, play.Target));
        if (Blue(play)) await Guard(play, Number("Block"));
    }
}

[RegisterCard(typeof(GuraCardPool))]
[RegisterCharacterStarterCard(typeof(GuraCharacter), 1)]
public sealed class B04() : BetaCard("B04", 1, 1, CardType.Skill, CardRarity.Basic, TargetType.Self, block: true)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardBlock("Block", 6)];

    protected override void UpgradeNumbers()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
    }

    protected override async Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play)
    {
        if (await BetaChoice.YesNo(ctx, Owner, "switch")) await Switch(ctx);
        await Guard(play, Number("Block"));
    }
}
