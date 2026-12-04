using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.CardLibrary;
using MegaCrit.Sts2.Core.Saves;

namespace Gura;

// The library checks profile discovery for searching and opening a detail view as well as rendering.
[HarmonyPatch(typeof(NCardLibraryGrid), nameof(NCardLibraryGrid.RefreshVisibility))]
internal static class GuraCardLibrary
{
    private static void Prefix()
    {
        var progress = SaveManager.Instance.Progress;
        foreach (var card in ModelDb.CardPool<GuraCardPool>().AllCards.OfType<BetaCard>())
            if (card.ShouldShowInCardLibrary) progress.MarkCardAsSeen(card.Id);
    }
}
