using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Gura;

public abstract class BetaRelic(RelicRarity rarity) : ModRelicTemplate
{
    public override RelicRarity Rarity => rarity;
    public override string CustomIconPath => $"res://Gura/relics/{GetType().Name}.png";
    public override string CustomIconOutlinePath => $"res://Gura/relics/{GetType().Name}Outline.png";
    public override string CustomBigIconPath => CustomIconPath;
}

[RegisterRelic(typeof(GuraRelicPool))]
public sealed class AtlantisCrown() : BetaRelic(RelicRarity.Ancient)
{
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (player != Owner || BetaCombat.For(player) is not { } combat) return;
        Flash();
        await combat.Generate(context, 1);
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

// Older runs can still own this relic. Keep its model ID and effect out of new reward pools.
[RegisterRelic(typeof(DeprecatedRelicPool))]
public sealed class ARelic() : BetaRelic(RelicRarity.None)
{
    private int freeCardsPlayed;

    public override bool IsAllowed(IRunState runState) => false;

    public override Task BeforeCombatStart()
    {
        freeCardsPlayed = 0;
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Player != Owner || !play.IsFirstInSeries || play.Resources.EnergySpent != 0) return;
        if (++freeCardsPlayed % 3 != 0) return;
        Flash();
        await CardPileCmd.Draw(context, Owner);
    }
}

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
        GuraSounds.Play("saba_rebirth");
        BattleAppearance.Refresh(creature);
    }
}

public abstract class BetaPotion(PotionRarity rarity) : ModPotionTemplate
{
    public override PotionRarity Rarity => rarity;
    public override TargetType TargetType => TargetType.Self;
    public override string CustomImagePath => $"res://Gura/potions/{GetType().Name}.png";
    public override string CustomOutlinePath => $"res://Gura/potions/{GetType().Name}Outline.png";
    public override PotionUsage Usage => PotionUsage.CombatOnly;
}

[HarmonyPatch(typeof(PotionModel), nameof(PotionModel.LargeImagePath), MethodType.Getter)]
internal static class GuraPotionLargeImage
{
    private static bool Prefix(PotionModel __instance, ref string __result)
    {
        if (__instance is not BetaPotion potion) return true;
        __result = potion.CustomImagePath;
        return false;
    }
}

[RegisterPotion(typeof(GuraPotionPool))]
public sealed class FanPotion() : BetaPotion(PotionRarity.Common)
{
    protected override Task OnUse(PlayerChoiceContext context, Creature? target) => BetaCombat.GenerateFor(context, Owner, 2);
}

[RegisterPotion(typeof(GuraPotionPool))]
public sealed class MirrorPotion() : BetaPotion(PotionRarity.Uncommon)
{
    protected override async Task OnUse(PlayerChoiceContext context, Creature? target)
    {
        if (Owner.Character is GuraCharacter && BetaCombat.For(Owner) is { } combat && await BetaChoice.YesNo(context, Owner, "switch"))
            await combat.SetRed(context, !combat.Red, null);
        await PowerCmd.Apply<StrengthPower>(context, Owner.Creature, 2, Owner.Creature, null);
    }
}

[RegisterPotion(typeof(GuraPotionPool))]
public sealed class EncorePotion() : BetaPotion(PotionRarity.Rare)
{
    protected override async Task OnUse(PlayerChoiceContext context, Creature? target)
    {
        var hand = PileType.Hand.GetPile(Owner);
        if (hand.Cards.Count >= CardPile.MaxCardsInHand) return;
        var candidates = PileType.Draw.GetPile(Owner).Cards.OrderBy(card => card.Rarity).ThenBy(card => card.Id)
            .Concat(PileType.Discard.GetPile(Owner).Cards)
            .Where(card => card is BetaCard { IsMelody: true }).ToList();
        if (candidates.Count == 0) return;

        var prefs = new CardSelectorPrefs(BetaChoice.Prompt("melody"), 1);
        var selected = (await CardSelectCmd.FromSimpleGrid(context, candidates, Owner, prefs)).FirstOrDefault();
        if (selected?.Pile?.Type is not (PileType.Draw or PileType.Discard) || hand.Cards.Count >= CardPile.MaxCardsInHand) return;
        var added = await CardPileCmd.Add(selected, hand);
        if (!added.success || added.cardAdded.Pile != hand) return;
        added.cardAdded.EnergyCost.SetThisTurn(0, reduceOnly: true);
        added.cardAdded.InvokeEnergyCostChanged();
    }
}
