using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Gura;

[RegisterRelic(typeof(GuraRelicPool))]
[RegisterCharacterStarterRelic(typeof(GuraCharacter))]
public sealed class SharkTooth : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    public override string CustomIconPath => ModelDb.Relic<Akabeko>().IconPath;
    public override string CustomIconOutlinePath => "res://images/atlases/relic_outline_atlas.sprites/akabeko.tres";
    public override string CustomBigIconPath => ModelDb.Relic<Akabeko>().IconPath;

    public override async Task BeforeCombatStart()
    {
        Flash();
        await Chumbuds.Gain(new ThrowingPlayerChoiceContext(), Owner.Creature, 1, null);
    }
}

// Rhythm belongs to the character, including runs in which the starting relic is exchanged.
[HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCombatStart))]
internal static class GuraCombatStart
{
    private static async Task Postfix(Task __result, ICombatState? combatState)
    {
        await __result;
        if (combatState == null) return;
        foreach (var player in combatState.Players.Where(p => p.Character is GuraCharacter))
        {
            await PowerCmd.Apply<Rhythm>(new ThrowingPlayerChoiceContext(), player.Creature, 1, player.Creature, null);
        }
    }
}

[RegisterPower]
public sealed class Chumbuds : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<DexterityPower>().IconPath;
    public override string CustomBigIconPath => ModelDb.Power<DexterityPower>().ResolvedBigIconPath;

    public static async Task Gain(PlayerChoiceContext ctx, Creature owner, int amount, CardModel? source)
    {
        int toAdd = Math.Min(amount, 6 - (owner.GetPower<Chumbuds>()?.Amount ?? 0));
        if (toAdd > 0) await PowerCmd.Apply<Chumbuds>(ctx, owner, toAdd, owner, source);
    }

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
    {
        if (participants.Contains(Owner))
            await CreatureCmd.GainBlock(Owner, Math.Min(3, Amount), ValueProp.Unpowered, null);
    }
}

[RegisterPower]
public sealed class Bloodlust : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<StrengthPower>().IconPath;
    public override string CustomBigIconPath => ModelDb.Power<StrengthPower>().ResolvedBigIconPath;

    public static async Task Gain(PlayerChoiceContext ctx, Creature owner, int amount, CardModel? source)
    {
        if (owner.GetPower<Apex>() != null) return;
        var charge = owner.GetPower<Bloodlust>();
        if ((charge?.Amount ?? 0) + amount < 3)
            await PowerCmd.Apply<Bloodlust>(ctx, owner, amount, owner, source);
        else
        {
            if (charge != null) await PowerCmd.Remove(charge);
            await PowerCmd.Apply<Apex>(ctx, owner, 1, owner, source);
        }
    }
}

[RegisterPower]
public sealed class Apex : ModPowerTemplate
{
    private AttackCommand? firstAttack;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomIconPath => ModelDb.Power<VigorPower>().IconPath;
    public override string CustomBigIconPath => ModelDb.Power<VigorPower>().ResolvedBigIconPath;

    public override Task BeforeAttack(AttackCommand command)
    {
        if (firstAttack == null && command.Attacker == Owner && command.CardPlay?.Card.Type == CardType.Attack)
            firstAttack = command;
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || cardSource?.Type != CardType.Attack || !props.IsPoweredAttack()) return 0;
        if (cardPlay == null) return 4; // Hand preview
        return firstAttack?.CardPlay == cardPlay && !firstAttack.Results.Any() ? 4 : 0;
    }

    public override async Task AfterAttack(PlayerChoiceContext ctx, AttackCommand command)
    {
        if (command == firstAttack) await PowerCmd.Remove(this);
    }
}

[RegisterPower]
public sealed class Rhythm : ModPowerTemplate
{
    private HashSet<CardPlay>? penetratingAttacks;
    private int beats;
    private CardType? lastType;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override int DisplayAmount => beats;
    internal string CounterTextKey => (beats, lastType) switch
    {
        (0, _) => ".beat0",
        (1, CardType.Attack) => ".beat1Skill",
        (1, _) => ".beat1Attack",
        (2, CardType.Attack) => ".beat2Skill",
        (2, _) => ".beat2Attack",
        _ => ".beat3"
    };
    public override string CustomIconPath => ModelDb.Power<EnergyNextTurnPower>().IconPath;
    public override string CustomBigIconPath => ModelDb.Power<EnergyNextTurnPower>().ResolvedBigIconPath;

    public override LocString Description => new("powers", Id.Entry + (beats switch
    {
        1 or 2 => lastType == CardType.Attack ? ".nextSkill" : ".nextAttack",
        3 => ".complete",
        _ => ".description"
    }));

    public override Task AfterPlayerTurnStartEarly(PlayerChoiceContext ctx, Player player)
    {
        if (player.Creature == Owner)
        {
            beats = 0;
            lastType = null;
            InvokeDisplayAmountChanged();
        }
        return Task.CompletedTask;
    }

    public override Task AfterAttack(PlayerChoiceContext ctx, AttackCommand command)
    {
        if (command.Attacker == Owner && command.CardPlay is { Card.Type: CardType.Attack } play
            && command.Results.SelectMany(hit => hit).Any(r => r.Receiver.Side != Owner.Side && r.UnblockedDamage > 0))
            (penetratingAttacks ??= []).Add(play);
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Player.Creature != Owner) return;
        if (penetratingAttacks?.Remove(play) == true)
            await Bloodlust.Gain(ctx, Owner, 1, play.Card);
        if (beats == 3 || play.IsAutoPlay || !play.IsFirstInSeries) return;

        var type = play.Card.Type;
        if (type is CardType.Attack or CardType.Skill)
            beats = lastType == type ? 1 : beats + 1;
        else
            beats = 0;
        lastType = type;
        InvokeDisplayAmountChanged();
        if (beats == 3)
        {
            Flash();
            await Chumbuds.Gain(ctx, Owner, 1, play.Card);
            await CardPileCmd.Draw(ctx, play.Player);
            if (play.Card is IOnBeatCard finisher) await finisher.OnBeat(ctx);
        }
    }
}
