using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Gura;

[HarmonyPatch]
internal static class SabaAppearance
{
    private static bool IsReborn(Player? player) =>
        player is { Character: GuraCharacter } && player.GetRelic<NewJourney>()?.Reborn == true;

    [HarmonyPostfix, HarmonyPatch(typeof(Creature), nameof(Creature.Name), MethodType.Getter)]
    private static void Name(Creature __instance, ref string __result)
    {
        if (IsReborn(__instance.Player))
            __result = RunManager.Instance.IsSingleplayerOrFakeMultiplayer ? "Saba" : $"{__result} (Saba)";
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NRestSiteCharacter), nameof(NRestSiteCharacter.Create))]
    private static void AtCamp(NRestSiteCharacter __result, Player player)
    {
        if (IsReborn(player)) ReplacePortrait(__result, "Rest", "RestSaba");
    }

    // The game puts the local player first, then appends each visual in that same order.
    [HarmonyPostfix, HarmonyPatch(typeof(NMerchantRoom), "AfterRoomIsLoaded")]
    private static void AtMerchant(NMerchantRoom __instance, List<Player> ____players)
    {
        for (int i = 0; i < __instance.PlayerVisuals.Count; i++)
            if (IsReborn(____players[i])) ReplacePortrait(__instance.PlayerVisuals[i], "Shop", "ShopSaba");
    }

    private static void ReplacePortrait(Node root, string normal, string saba)
    {
        string path = $"res://Gura/character/{normal}.png";
        var body = root.FindChildren("*", nameof(Sprite2D), recursive: true, owned: false)
            .OfType<Sprite2D>().FirstOrDefault(sprite => sprite.Texture?.ResourcePath == path);
        if (body != null) body.Texture = GD.Load<Texture2D>($"res://Gura/character/{saba}.png");
    }
}
