using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Gura;

[HarmonyPatch(typeof(NCreature))]
internal static class BattleAppearance
{
    [HarmonyPostfix, HarmonyPatch(nameof(NCreature._Ready))]
    private static void OnReady(NCreature __instance) => Update(__instance, __instance.Entity.IsDead);

    [HarmonyPostfix, HarmonyPatch(nameof(NCreature.StartDeathAnim))]
    private static void OnDeath(NCreature __instance, ref float __result)
    {
        if (Update(__instance, true) is not { } sprite) return;
        sprite.Rotation = -0.12f;
        var fall = sprite.CreateTween();
        fall.TweenProperty(sprite, "rotation", 0f, 0.24).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        __result = Mathf.Max(__result, 0.24f);
    }

    [HarmonyPostfix, HarmonyPatch(nameof(NCreature.StartReviveAnim))]
    private static void OnRevive(NCreature __instance) => Update(__instance, false);

    internal static void Refresh(Creature owner)
    {
        if (NCombatRoom.Instance?.GetCreatureNode(owner) is { } node) Update(node, owner.IsDead);
    }

    private static Sprite2D? Update(NCreature node, bool fallen)
    {
        if (node.Entity.Player is not { Character: GuraCharacter } player ||
            node.Visuals?.GetNodeOrNull<Sprite2D>("%Visuals") is not { } sprite) return null;
        bool saba = player.Relics.OfType<NewJourney>().Any(r => r.Reborn);
        bool red = player.Creature.HasPower<RedForm>();
        string skin = (saba, red, fallen) switch
        {
            (true, _, true) => "DownSaba",
            (true, _, false) => "saba",
            (_, true, true) => "DownRed",
            (_, true, false) => "red",
            (_, _, true) => "DownBlue",
            _ => "combat"
        };
        string path = $"res://Gura/character/{skin}.png";
        if (sprite.Texture?.ResourcePath == path) return null;
        sprite.Texture = GD.Load<Texture2D>(path);
        if (!fallen) sprite.Rotation = 0;
        return sprite;
    }
}
