using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Gura;

[RegisterPower]
public sealed class CardAbility : ModPowerTemplate
{
    internal BetaCard? Card { get; set; }
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;
    public override string CustomIconPath => Card is { } card
        ? $"res://Gura/powers/Ability{card.Code}.png" : "res://Gura/powers/Rhythm.png";
    public override string CustomBigIconPath => CustomIconPath;
    public override LocString Title => Card?.TitleLocString ?? base.Title;
    public override LocString Description
    {
        get
        {
            var description = base.Description;
            description.Add("Effect", Card?.GetDescriptionForPile(PileType.None) ?? "");
            return description;
        }
    }
}
