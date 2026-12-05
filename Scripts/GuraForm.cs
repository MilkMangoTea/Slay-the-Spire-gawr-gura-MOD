using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Gura;

public abstract class GuraForm : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public abstract override string CustomIconPath { get; }
    public override string CustomBigIconPath => CustomIconPath;
    public override bool ShouldPlayVfx => false;

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !props.IsPoweredAttack()) return 0;
        var preview = (cardSource as BetaCard)?.PreviewStats;
        bool red = preview?.Red ?? (this is RedForm);
        return red ? (Owner.GetPower<DexterityPower>()?.Amount ?? 0) + (preview?.StrengthGain ?? 0)
            : -(Owner.GetPower<StrengthPower>()?.Amount ?? 0);
    }

    public override decimal ModifyBlockAdditive(Creature target, decimal amount, ValueProp props,
        CardModel? cardSource, CardPlay? cardPlay)
    {
        if ((cardSource?.Owner.Creature ?? target) != Owner || !props.IsPoweredCardOrMonsterMoveBlock()) return 0;
        var preview = (cardSource as BetaCard)?.PreviewStats;
        bool red = preview?.Red ?? (this is RedForm);
        return red ? -(Owner.GetPower<DexterityPower>()?.Amount ?? 0)
            : (Owner.GetPower<StrengthPower>()?.Amount ?? 0) + (preview?.StrengthGain ?? 0);
    }
}

[RegisterPower]
public sealed class BlueForm : GuraForm
{
    public override string CustomIconPath => "res://Gura/powers/BlueForm.png";
}

[RegisterPower]
public sealed class RedForm : GuraForm
{
    public override string CustomIconPath => "res://Gura/powers/RedForm.png";
}
