using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Gura;

public abstract partial class BetaCard
{
    internal (bool Red, decimal StrengthGain)? PreviewStats { get; private set; }

    protected virtual decimal AttackBonus(bool blue, bool red, Creature? target) => 0;
    protected virtual decimal BlockBonus(bool blue, bool red) => 0;

    protected decimal AttackAmount(CardPlay play, Creature? target) =>
        Number("Damage") + AttackBonus(Blue(play), Red(play), target);
    protected decimal BlockAmount(CardPlay play) =>
        Number("Block") + BlockBonus(Blue(play), Red(play));

    // Use the same branch math as ResolveEffects. An optional form choice is unknown until made.
    private decimal PreviewAmount(string name, decimal printed, Creature? target, CardPreviewMode mode, bool attack)
    {
        bool actualRed = State.Red;
        bool form = this switch
        {
            C07 => true,
            C16 => false,
            R06 when name is "SecondDamage" or "Block" => !actualRed,
            _ => actualRed
        };
        bool both = DualBranch && State.BothBranchesReady;
        bool blue = both || !form;
        bool red = both || form;
        decimal gain = actualRed != form ? State.StrengthOnSwitch : 0;
        if (this is U19 && !attack) gain += Number("Strength");
        var previous = PreviewStats;
        PreviewStats = (form, gain);
        try
        {
            if (!attack)
            {
                decimal amount = printed;
                if (name == "Block") amount += BlockBonus(blue, red);
                if (name == "TotalBlock")
                {
                    int units = this is C05 ? Enemies.Count(Attacking) : EnergyCost.GetAmountToSpend();
                    if (units == 0) return 0;
                    amount = 2 * units;
                }
                decimal BlockFor(Creature recipient) =>
                    Hook.ModifyBlock(CombatState!, recipient, amount, ValueProp.Move, this, null, out _);
                if (this is M01)
                {
                    var recipients = CombatState!.Players.Where(p => p != Owner && p.Creature.IsAlive);
                    var blocks = recipients.Select(p => decimal.Floor(BlockFor(p.Creature))).Distinct().Take(2).ToArray();
                    return blocks.Length == 1 ? blocks[0] : printed;
                }
                return BlockFor(Me);
            }

            decimal DamageAt(Creature? enemy)
            {
                decimal amount = printed;
                if (name == "Damage") amount += AttackBonus(blue, red, enemy);
                if (name == "TotalDamage")
                {
                    decimal block = PreviewAmount("Block", Number("Block"), null, mode, false);
                    amount = Me.Block + decimal.Floor(block);
                }
                return Hook.ModifyDamage(Owner.RunState, CombatState, enemy, Me, amount, ValueProp.Move,
                    this, null, ModifyDamageHookType.All, enemy == null ? CardPreviewMode.Normal : mode, out _);
            }

            if (name == "Splash" || (target == null && mode == CardPreviewMode.MultiCreatureTargeting))
            {
                // A single number can include target modifiers only if all recipients agree.
                var hits = Enemies.Where(e => name != "Splash" || e != target).Select(DamageAt)
                    .Select(decimal.Floor).Distinct().Take(2).ToArray();
                return hits.Length == 1 ? hits[0] : DamageAt(null);
            }
            return DamageAt(target);
        }
        finally
        {
            PreviewStats = previous;
        }
    }

    protected sealed class CardDamage(string name, decimal value) : DamageVar(name, value, ValueProp.Move)
    {
        public override void UpdateCardPreview(CardModel card, CardPreviewMode mode,
            Creature? target, bool runGlobalHooks)
        {
            base.UpdateCardPreview(card, mode, target, false);
            if (runGlobalHooks && card is BetaCard { State: not null } beta)
                PreviewValue = beta.PreviewAmount(Name, BaseValue, target, mode, true);
            else if (runGlobalHooks) base.UpdateCardPreview(card, mode, target, true);
        }
    }

    protected sealed class CardBlock(string name, decimal value) : BlockVar(name, value, ValueProp.Move)
    {
        public override void UpdateCardPreview(CardModel card, CardPreviewMode mode,
            Creature? target, bool runGlobalHooks)
        {
            base.UpdateCardPreview(card, mode, target, false);
            if (runGlobalHooks && card is BetaCard { State: not null } beta)
                PreviewValue = beta.PreviewAmount(Name, BaseValue, target, mode, false);
            else if (runGlobalHooks) base.UpdateCardPreview(card, mode, target, true);
        }
    }
}
