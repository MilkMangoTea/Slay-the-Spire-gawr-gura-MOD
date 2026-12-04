using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.addons.mega_text;

namespace Gura;

[HarmonyPatch(typeof(NCard), "UpdatePortrait")]
internal static class TextCardPortrait
{
    private const string PlaceholderName = "GuraTextPortrait";

    private static void Postfix(NCard __instance, TextureRect ____portrait, TextureRect ____ancientPortrait,
        MegaLabel ____titleLabel)
    {
        bool useText = __instance.Model is BetaCard { IllustrationPath: null };
        bool ancient = __instance.Model?.Rarity == CardRarity.Ancient;
        var active = ancient ? ____ancientPortrait : ____portrait;
        var inactive = ancient ? ____portrait : ____ancientPortrait;

        inactive.GetNodeOrNull<Control>(PlaceholderName)?.Hide();
        var panel = active.GetNodeOrNull<ColorRect>(PlaceholderName);
        if (!useText)
        {
            panel?.Hide();
            return;
        }

        active.Texture = null;
        if (__instance.Visibility != ModelVisibility.Visible)
        {
            panel?.Hide();
            return;
        }

        if (panel == null)
        {
            panel = new ColorRect
            {
                Name = PlaceholderName,
                Color = new Color("142433"),
                MouseFilter = Control.MouseFilterEnum.Ignore,
                ClipContents = true,
            };
            active.AddChild(panel);
            panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            if (ancient) panel.AnchorBottom = 0.54f;
            var label = new Label
            {
                Name = "CardName",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            panel.AddChild(label);
            label.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            label.OffsetLeft = 26;
            label.OffsetRight = -26;
            label.OffsetTop = 12;
            label.OffsetBottom = -12;
            label.AddThemeFontOverride("font", ____titleLabel.GetThemeFont("font"));
            label.AddThemeColorOverride("font_color", new Color("FFF1D6"));
        }

        var title = panel.GetNode<Label>("CardName");
        title.Text = __instance.Model!.Title;
        const int maxFontSize = 50;
        float textWidth = title.GetThemeFont("font").GetStringSize(title.Text, fontSize: maxFontSize).X;
        int fittedSize = textWidth > 0 ? (int)(maxFontSize * (active.Size.X - 60) / textWidth) : maxFontSize;
        title.AddThemeFontSizeOverride("font_size", Math.Clamp(fittedSize, 35, maxFontSize));
        panel.Show();
    }
}
