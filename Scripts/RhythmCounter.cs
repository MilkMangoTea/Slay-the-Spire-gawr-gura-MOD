using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace Gura;

[HarmonyPatch(typeof(NEnergyCounter), nameof(NEnergyCounter._Ready))]
internal static class RhythmCounter
{
    private static void Postfix(NEnergyCounter __instance, Player ____player)
    {
        if (____player.Character is not GuraCharacter) return;
        var owner = ____player.Creature;
        var energy = __instance.GetNode<Control>("Label");
        var label = new Label
        {
            Name = "GuraFormAndMelody",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = energy.Position + new Vector2(energy.Size.X + 6, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Modulate = new Color("A4E7FF")
        };
        label.AddThemeFontSizeOverride("font_size", 22);
        label.AddThemeConstantOverride("outline_size", 4);
        BetaCombat? state = null;

        void Refresh()
        {
            label.Text = state == null ? "" : state.HudText;
        }
        void Attach(PowerModel power)
        {
            if (power is not BetaCombat next || next == state) return;
            if (state != null) state.DisplayAmountChanged -= Refresh;
            state = next;
            state.DisplayAmountChanged += Refresh;
            Refresh();
        }
        void Detach(PowerModel power)
        {
            if (power != state || state == null) return;
            state.DisplayAmountChanged -= Refresh;
            state = null;
            Refresh();
        }
        __instance.AddChild(label);
        owner.PowerApplied += Attach;
        owner.PowerRemoved += Detach;
        if (owner.GetPower<BetaCombat>() is { } existing) Attach(existing);
        label.TreeExiting += () =>
        {
            owner.PowerApplied -= Attach;
            owner.PowerRemoved -= Detach;
            if (state != null) state.DisplayAmountChanged -= Refresh;
        };
    }
}
