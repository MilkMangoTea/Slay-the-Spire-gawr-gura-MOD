using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Interop.AutoRegistration;

namespace Gura;

internal static class BetaChoice
{
    internal static LocString Prompt(string key) => new("cards", "GURA_PROMPT." + key);

    internal static async Task<IReadOnlyList<CardModel>> Hand(PlayerChoiceContext context, Player player,
        AbstractModel source, LocString prompt, int min, int max, Func<CardModel, bool>? filter = null)
    {
        int count = PileType.Hand.GetPile(player).Cards.Count(card => filter?.Invoke(card) ?? true);
        if (count == 0 || max == 0) return [];
        var prefs = new CardSelectorPrefs(prompt, Math.Min(count, min), Math.Min(count, max))
        {
            RequireManualConfirmation = min == 0 || min != max
        };
        return (await CardSelectCmd.FromHand(context, player, prefs, filter, source)).ToArray();
    }

    internal static async Task<bool> YesNo(PlayerChoiceContext context, Player player, string choice)
    {
        var option = choice switch
        {
            "borrow" => ModelDb.Card<BorrowBranch>().ToMutable(),
            "reprise" => ModelDb.Card<ChooseReprise>().ToMutable(),
            _ => ModelDb.Card<ChangeForm>().ToMutable()
        };
        option.Owner = player;
        return await CardSelectCmd.FromChooseACardScreen(context, [option], player, canSkip: true) != null;
    }

    internal static async Task RemoveDebuff(PlayerChoiceContext context, Player player)
    {
        var owner = player.Creature;
        var options = new Dictionary<CardModel, PowerModel>();
        if (owner.GetPower<WeakPower>() is { } weak) options.Add(ModelDb.Card<RemoveWeak>().ToMutable(), weak);
        if (owner.GetPower<FrailPower>() is { } frail) options.Add(ModelDb.Card<RemoveFrail>().ToMutable(), frail);
        if (owner.GetPower<VulnerablePower>() is { } vulnerable) options.Add(ModelDb.Card<RemoveVulnerable>().ToMutable(), vulnerable);
        if (options.Count == 0) return;
        foreach (var option in options.Keys) option.Owner = player;
        var selected = options.Count == 1 ? options.Keys.First() :
            await CardSelectCmd.FromChooseACardScreen(context, options.Keys.ToArray(), player);
        if (selected != null) await PowerCmd.Remove(options[selected]);
    }

    internal static async Task<Creature?> Enemy(PlayerChoiceContext context, Player player, Creature? preferred) =>
        await CreatureTarget(context, player, player.Creature.CombatState?.HittableEnemies ?? [], TargetType.AnyEnemy, preferred);

    internal static async Task<Creature?> Ally(PlayerChoiceContext context, Player player) =>
        await CreatureTarget(context, player,
            player.Creature.CombatState?.Players.Where(p => p != player && p.Creature.IsAlive)
                .Select(p => p.Creature).ToArray() ?? [], TargetType.AnyAlly, null);

    private static async Task<Creature?> CreatureTarget(PlayerChoiceContext context, Player player,
        IReadOnlyList<Creature> targets, TargetType type, Creature? preferred)
    {
        if (targets.Count <= 1) return targets.FirstOrDefault();


        var synchronizer = RunManager.Instance.PlayerChoiceSynchronizer;
        uint choiceId = synchronizer.ReserveChoiceId(player);
        await context.SignalPlayerChoiceBegun(player, PlayerChoiceOptions.None);
        try
        {
            int index;
            if (LocalContext.IsMe(player))
            {
                var manager = NTargetManager.Instance;
                manager.StartTargeting(type, NCombatRoom.Instance!.GetViewport().GetMousePosition(),
                    TargetMode.ClickMouseToTarget, null, node => node is NCreature creature && targets.Contains(creature.Entity));
                var node = await manager.SelectionFinished();
                index = node is NCreature selected ? Array.IndexOf(targets.ToArray(), selected.Entity) : -1;
                if (index < 0) index = preferred != null && targets.Contains(preferred)
                    ? Array.IndexOf(targets.ToArray(), preferred) : 0;
                synchronizer.SyncLocalChoice(player, choiceId, PlayerChoiceResult.FromIndex(index));
            }
            else
            {
                index = (await synchronizer.WaitForRemoteChoice(player, choiceId)).AsIndex();
            }
            return targets[index];
        }
        finally
        {
            await context.SignalPlayerChoiceEnded();
        }
    }
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class ChangeForm() : BetaOption
{
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class BorrowBranch() : BetaOption
{
}


[RegisterCard(typeof(GuraCardPool))]
public sealed class ChooseReprise() : BetaOption
{
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class RemoveWeak() : BetaOption
{
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class RemoveFrail() : BetaOption
{
}

[RegisterCard(typeof(GuraCardPool))]
public sealed class RemoveVulnerable() : BetaOption
{
}


public abstract class BetaOption() : BetaCard("Choice", 0, 0, CardType.Skill, CardRarity.Token, TargetType.Self)
{
    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;
    public override int MaxUpgradeLevel => 0;
    protected override Task ResolveEffects(PlayerChoiceContext context, CardPlay play) => Task.CompletedTask;
}
