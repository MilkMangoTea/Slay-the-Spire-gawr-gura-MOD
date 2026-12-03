using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Unlocks;

namespace Gura;

// Basic cards alone cannot populate a shop or a three-card reward. Keep the
// character's catalog independent and retire this fallback once rewards exist.
[HarmonyPatch(typeof(CardPoolModel), nameof(CardPoolModel.GetUnlockedCards))]
internal static class PrototypeRewards
{
    private static void Postfix(CardPoolModel __instance, UnlockState unlockState,
        CardMultiplayerConstraint multiplayerConstraint, ref IEnumerable<CardModel> __result)
    {
        if (__instance is not GuraCardPool) return;
        var own = __result.ToArray();
        if (own.Any(card => card.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare)) return;
        var loans = ModelDb.CardPool<SilentCardPool>().GetUnlockedCards(unlockState, multiplayerConstraint)
            .Where(card => card.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare);
        __result = own.Concat(loans);
    }
}
