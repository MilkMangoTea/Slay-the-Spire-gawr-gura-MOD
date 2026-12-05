using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Gura;

[HarmonyPatch(typeof(NCreature), nameof(NCreature._Ready))]
internal static class BattleAppearance
{
    private static void Postfix(NCreature __instance) => Update(__instance);

    internal static void Refresh(Creature owner)
    {
        if (NCombatRoom.Instance?.GetCreatureNode(owner) is { } node) Update(node);
    }

    private static void Update(NCreature node)
    {
        if (node.Entity.Player is not { Character: GuraCharacter } player ||
            node.Visuals?.GetNodeOrNull<Sprite2D>("%Visuals") is not { } sprite) return;
        string path = player.Relics.OfType<NewJourney>().Any(r => r.Reborn) ? "res://Gura/character/saba.png"
            : player.Creature.HasPower<RedForm>() ? "res://Gura/character/red.png" : "res://Gura/character/combat.png";
        if (sprite.Texture?.ResourcePath != path) sprite.Texture = GD.Load<Texture2D>(path);
    }
}
