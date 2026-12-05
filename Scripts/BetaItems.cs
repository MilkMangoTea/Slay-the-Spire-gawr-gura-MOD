using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Saves.Runs;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Gura;

public abstract class BetaRelic(RelicRarity rarity) : ModRelicTemplate
{
    public override RelicRarity Rarity => rarity;
    public override string CustomIconPath => "res://Gura/relics/SharkTooth.png";
    public override string CustomIconOutlinePath => "res://Gura/relics/SharkToothOutline.png";
    public override string CustomBigIconPath => CustomIconPath;
}

[RegisterRelic(typeof(GuraRelicPool))]
public sealed class AtlantisCrown() : BetaRelic(RelicRarity.Ancient)
{
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (player != Owner || BetaCombat.For(player) is not { } combat) return;
        Flash();
        await combat.Generate(context, player.PlayerCombatState?.TurnNumber == 1 ? 2 : 1);
    }
}

[RegisterRelic(typeof(GuraRelicPool))]
public sealed class ChumbudPlush() : BetaRelic(RelicRarity.Common);

[RegisterRelic(typeof(GuraRelicPool))]
public sealed class BloopRelic() : BetaRelic(RelicRarity.Uncommon)
{
    public override string CustomIconPath => "res://Gura/relics/Bloop.png";
    public override string CustomIconOutlinePath => "res://Gura/relics/BloopOutline.png";
}

[RegisterRelic(typeof(GuraRelicPool))]
public sealed class AtlantisTrident() : BetaRelic(RelicRarity.Rare);

[RegisterRelic(typeof(GuraRelicPool))]
public sealed class DoubleMirror() : BetaRelic(RelicRarity.Uncommon);

[RegisterRelic(typeof(GuraRelicPool))]
public sealed class SharkMicrophone() : BetaRelic(RelicRarity.Common);

[RegisterRelic(typeof(GuraRelicPool))]
public sealed class ReflectRecord() : BetaRelic(RelicRarity.Rare);

[RegisterRelic(typeof(GuraRelicPool))]
public sealed class ARelic() : BetaRelic(RelicRarity.Shop);

[RegisterRelic(typeof(GuraRelicPool))]
public sealed class NewJourney() : BetaRelic(RelicRarity.Rare)
{
    public override string CustomIconPath => "res://Gura/relics/NewJourney.png";
    public override string CustomIconOutlinePath => "res://Gura/relics/NewJourneyOutline.png";
    private bool reborn;
    public override bool IsUsedUp => Reborn;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new HealVar(50)];

    [SavedProperty]
    public bool Reborn
    {
        get => reborn;
        set
        {
            AssertMutable();
            reborn = value;
            if (value) Status = RelicStatus.Disabled;
        }
    }

    public override bool ShouldDieLate(Creature creature) => creature != Owner.Creature || Reborn;

    public override async Task AfterPreventingDeath(Creature creature)
    {
        Flash();
        Reborn = true;
        await CreatureCmd.Heal(creature, Math.Max(1, decimal.Floor(creature.MaxHp * DynamicVars.Heal.BaseValue / 100)));
        BattleAppearance.Refresh(creature);
    }
}

public abstract class BetaPotion(PotionRarity rarity) : ModPotionTemplate
{
    public override PotionRarity Rarity => rarity;
    public override TargetType TargetType => TargetType.Self;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
}

[RegisterPotion(typeof(GuraPotionPool))]
public sealed class FanPotion() : BetaPotion(PotionRarity.Common)
{
    protected override async Task OnUse(PlayerChoiceContext context, Creature? target)
    {
        if (BetaCombat.For(Owner) is { } combat) await combat.Generate(context, 3);
    }
}

[RegisterPotion(typeof(GuraPotionPool))]
public sealed class MirrorPotion() : BetaPotion(PotionRarity.Uncommon)
{
    protected override async Task OnUse(PlayerChoiceContext context, Creature? target)
    {
        if (BetaCombat.For(Owner) is not { } combat) return;
        if (await BetaChoice.YesNo(context, Owner, "switch")) await combat.SetRed(context, !combat.Red, null);
        await PowerCmd.Apply<StrengthPower>(context, Owner.Creature, 2, Owner.Creature, null);
    }
}

[RegisterPotion(typeof(GuraPotionPool))]
public sealed class EncorePotion() : BetaPotion(PotionRarity.Rare)
{
    protected override async Task OnUse(PlayerChoiceContext context, Creature? target)
    {
        if (BetaCombat.For(Owner) is not { } combat) return;
        int count = PileType.Hand.GetPile(Owner).Cards.Count;
        foreach (var card in await BetaChoice.Hand(context, Owner, this, CardSelectorPrefs.ExhaustSelectionPrompt, 0, count))
            await CardCmd.Exhaust(context, card);
        await combat.Reprise(context, 2);
    }
}
