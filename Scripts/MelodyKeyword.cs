using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using STS2RitsuLib.Keywords;

namespace Gura;

// The 0.111 client also builds hover-tip keys from the numeric enum value.
[HarmonyPatch]
internal static class MelodyKeyword
{
    private static MethodBase TargetMethod() => AccessTools.Method(
        typeof(CardKeyword).Assembly.GetType("MegaCrit.Sts2.Core.Entities.Cards.CardKeywordExtensions", true),
        "GetLocKeyPrefix");

    private static void Postfix(CardKeyword keyword, ref string __result)
    {
        if (ModKeywordRegistry.TryGetCardKeyword("GURA_MELODY", out var melody) && keyword == melody)
            __result = "GURA_MELODY";
    }
}
