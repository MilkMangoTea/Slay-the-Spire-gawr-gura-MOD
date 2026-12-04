using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace Gura;

[HarmonyPatch(typeof(CardPoolModel), nameof(CardPoolModel.GetUnlockedCards))]
internal static class BetaRewards
{
    private static void Postfix(CardPoolModel __instance, CardMultiplayerConstraint multiplayerConstraint, ref IEnumerable<CardModel> __result)
    {
        if (__instance is GuraCardPool)
            __result = __result.OfType<BetaCard>().Where(card => card.Code != "Choice" && (multiplayerConstraint != CardMultiplayerConstraint.SingleplayerOnly || card.MultiplayerConstraint != CardMultiplayerConstraint.MultiplayerOnly));
    }
}
