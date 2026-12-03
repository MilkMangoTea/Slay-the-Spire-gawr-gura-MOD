using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Unlocks;

namespace Gura;

// The first wave fills common and uncommon slots. Keep rare-only rewards usable
// until the character has enough original rare cards for a three-card offer.
[HarmonyPatch(typeof(CardPoolModel), nameof(CardPoolModel.GetUnlockedCards))]
internal static class PrototypeRewards
{
    private static void Postfix(CardPoolModel __instance, UnlockState unlockState,
        CardMultiplayerConstraint multiplayerConstraint, ref IEnumerable<CardModel> __result)
    {
        if (__instance is not GuraCardPool) return;
        var own = __result.ToArray();
        if (own.Count(card => card.Rarity == CardRarity.Rare) >= 3) return;
        var rareCards = ModelDb.CardPool<SilentCardPool>().GetUnlockedCards(unlockState, multiplayerConstraint)
            .Where(card => card.Rarity == CardRarity.Rare);
        __result = own.Concat(rareCards);
    }
}
