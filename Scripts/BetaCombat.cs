using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.Content.Patches;

namespace Gura;

[HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCombatStart))]
internal static class BetaCombatStart
{
    private static async Task Postfix(Task __result, ICombatState? combatState)
    {
        await __result;
        if (combatState == null) return;
        var context = new ThrowingPlayerChoiceContext();
        foreach (var player in combatState.Players.Where(p => p.Character is GuraCharacter))
        {
            await PowerCmd.Apply<BlueForm>(context, player.Creature, 1, player.Creature, null);
            await PowerCmd.Apply<BetaCombat>(context, player.Creature, 1, player.Creature, null);
        }
    }
}

[RegisterPower]
public sealed class BetaCombat : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomIconPath => "res://Gura/powers/Rhythm.png";
    public override string CustomBigIconPath => CustomIconPath;
    protected override bool IsVisibleInternal => !IsMutable || Owner?.Player?.Character is GuraCharacter;

    internal Player Player => Owner.Player!;
    public bool Red => Owner.HasPower<RedForm>();
    public bool SwitchedThisTurn { get; private set; }
    public bool PlayedMelodyThisTurn { get; private set; }
    public int Generated { get; private set; }
    public int FansPlayed { get; private set; }
    public int FansThisTurn { get; private set; }
    public int AttacksThisTurn { get; private set; }
    public int LowReprises { get; private set; }
    public BetaCard? Melody { get; private set; }
    public int? MelodyCost => Melody?.PrintedCost;
    private bool performedLastTurn, performedHighThisTurn, reflectStrengthPending;
    private bool retainBlock, firstGenerationBonus, firstFanStrength, fifthFanStrength, usedMirror, usedMicrophone;
    private int tridentUses, branchCredits, recordReprises, attackDiscounts, duetCredits;

    // Track each applied power separately, even if two applications came from the same card.
    private Dictionary<(CardAbility Power, string Event), int> turnCounts = [];
    private HashSet<CardPlay> dualPlays = [];
    private HashSet<CardPlay> redAttackPlays = [];
    private Dictionary<CardModel, int> fansAwaitingExhaust = [];
    private List<int> cheers = [];
    private CardPlay? duetPlay;
    private AttackCommand? duetFirstAttack;
    private CardPlay? reprisePlay;
    private Creature? repriseTarget;

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        turnCounts = new(turnCounts);
        dualPlays = new(dualPlays);
        redAttackPlays = new(redAttackPlays);
        fansAwaitingExhaust = new(fansAwaitingExhaust);
        cheers = new(cheers);
    }

    public override LocString Description
    {
        get
        {
            var description = base.Description;
            description.Add("Melody", Melody?.Title ?? "—");
            description.Add("Generated", Generated);
            description.Add("Played", FansPlayed);
            var active = IsMutable ? Owner?.Powers.OfType<CardAbility>().Select(p => p.Card?.Title).ToArray() : null;
            description.Add("Active", active is { Length: > 0 } ? string.Join(", ", active) : "—");
            return description;
        }
    }

    internal static BetaCombat? For(Player player) => player.Creature.GetPower<BetaCombat>();
    internal static async Task<BetaCombat?> Ensure(PlayerChoiceContext ctx, Player recipient, CardModel? source = null)
    {
        if (For(recipient) is { } state) return state;
        await PowerCmd.Apply<BetaCombat>(ctx, recipient.Creature, 1, source?.Owner.Creature ?? recipient.Creature, source, silent: true);
        return For(recipient);
    }

    private CardAbility[] Abilities(string code) =>
        Owner.Powers.OfType<CardAbility>().Where(p => p.Card?.Code == code).ToArray();
    internal int BonusHits => Abilities("R21").Length;
    private int Advance(CardAbility power, string trigger = "")
    {
        var key = (power, trigger);
        return turnCounts[key] = turnCounts.GetValueOrDefault(key) + 1;
    }

    internal bool BothBranchesReady => branchCredits > 0 || (tridentUses < 2 && Player.GetRelic<AtlantisTrident>() != null);
    internal int StrengthOnSwitch => Abilities("U32").Concat(Abilities("R22")).Count(p => !turnCounts.ContainsKey((p, "")));
    internal (bool Blue, bool Red) Branches(CardPlay play) => dualPlays.Contains(play) ? (true, true) : (!Red, Red);

    internal void PrepareBranches(BetaCard card, CardPlay play)
    {
        if (!card.DualBranch || play.IsAutoPlay || !play.IsFirstInSeries || card.Rarity == CardRarity.Token) return;
        if (tridentUses < 2 && Player.GetRelic<AtlantisTrident>() is { } trident)
        {
            tridentUses++;
            trident.Flash();
        }
        else if (branchCredits > 0) branchCredits--;
        else return;
        dualPlays.Add(play);
    }

    internal void FinishBranches(CardPlay play) => dualPlays.Remove(play);

    internal async Task SetRed(PlayerChoiceContext ctx, bool red, CardModel? source)
    {
        if (Player.Character is not GuraCharacter || Red == red) return;
        if (red)
        {
            await PowerCmd.Remove<BlueForm>(Owner);
            await PowerCmd.Apply<RedForm>(ctx, Owner, 1, Owner, source);
        }
        else
        {
            await PowerCmd.Remove<RedForm>(Owner);
            await PowerCmd.Apply<BlueForm>(ctx, Owner, 1, Owner, source);
            ResetRedCombo();
        }
        BattleAppearance.Refresh(Owner);
        SwitchedThisTurn = true;
        if (source is B04 && !reflectStrengthPending) reflectStrengthPending = true;

        foreach (var power in Abilities("R23"))
            if (Advance(power) == 1 || power.Card!.IsUpgraded) branchCredits++;
        foreach (var power in Abilities(red ? "U31" : "U30"))
        {
            if (Advance(power) != 1) continue;
            if (red) await BetaCard.RandomDamage(ctx, Player, 4);
            else await CreatureCmd.GainBlock(Owner, 4, ValueProp.Unpowered, null);
        }
        foreach (var power in Abilities("U32"))
        {
            if (Advance(power) != 1) continue;
            await PlayerCmd.GainEnergy(1, Player);
            await PowerCmd.Apply<MirrorStrength>(ctx, Owner, 1, Owner, power.Card);
        }
        foreach (var power in Abilities("R22"))
        {
            if (Advance(power) != 1) continue;
            if (red) await PowerCmd.Apply<StrengthPower>(ctx, Owner, 1, Owner, power.Card);
            else await PowerCmd.Apply<DexterityPower>(ctx, Owner, 1, Owner, power.Card);
        }
        if (!usedMirror && Player.GetRelic<DoubleMirror>() is { } mirror)
        {
            usedMirror = true;
            mirror.Flash();
            await PlayerCmd.GainEnergy(1, Player);
            await CardPileCmd.Draw(ctx, Player);
        }
    }

    internal void RetainBlock() => retainBlock = true;
    public override bool ShouldClearBlock(Creature creature) =>
        creature != Owner || !(retainBlock || (!Red && Abilities("R20").Length != 0));
    public override async Task AfterPreventingBlockClear(AbstractModel preventer, Creature creature)
    {
        if (creature != Owner || preventer != this || retainBlock || Abilities("R20").Any(p => p.Card!.IsUpgraded)) return;
        await CreatureCmd.LoseBlock(new ThrowingPlayerChoiceContext(), Owner, Owner.Block - decimal.Floor(Owner.Block / 2m), Owner);
    }
    public override Task AfterBlockCleared(Creature creature)
    {
        if (creature == Owner) retainBlock = false;
        return Task.CompletedTask;
    }

    public override async Task BeforeSideTurnStart(PlayerChoiceContext ctx, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner)) return;
        performedLastTurn = PlayedMelodyThisTurn;
        PlayedMelodyThisTurn = performedHighThisTurn = SwitchedThisTurn = false;
        FansThisTurn = AttacksThisTurn = branchCredits = attackDiscounts = 0;
        turnCounts.Clear();
        cheers.Clear();
        if (reflectStrengthPending)
        {
            reflectStrengthPending = false;
            await PowerCmd.Apply<StrengthPower>(ctx, Owner, 1, Owner, null);
        }
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx, Player player)
    {
        if (player != Player) return;
        foreach (var power in Abilities("R18")) await Generate(ctx, 1, power.Card!.IsUpgraded);
    }
    public override async Task AfterPlayerTurnStartLate(PlayerChoiceContext ctx, Player player)
    {
        if (player != Player) return;
        if (performedLastTurn)
            foreach (var power in Abilities("R25")) await Reprise(ctx);
        int inHand = PileType.Hand.GetPile(Player).Cards.OfType<BetaFan>().Count();
        foreach (var power in Abilities("R17"))
            if (inHand >= (power.Card!.IsUpgraded ? 2 : 3)) await PlayerCmd.GainEnergy(1, Player);
    }

    public override Task AfterSideTurnEndLate(PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            branchCredits = attackDiscounts = 0;
            cheers.Clear();
            RefreshCosts();
        }
        return Task.CompletedTask;
    }

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) =>
        card.Owner != Player || card is not R14 || PlayedMelodyThisTurn;

    private void RefreshCosts()
    {
        foreach (var card in PileType.Hand.GetPile(Player).Cards)
            if (card.Type == CardType.Attack || card is U25) card.InvokeEnergyCostChanged();
    }
    internal void DiscountNextAttack()
    {
        attackDiscounts++;
        RefreshCosts();
    }
    public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card.Owner != Player || card.EnergyCost.CostsX || originalCost <= 0) return false;
        if (card is U25 && performedHighThisTurn) modifiedCost--;
        if (card.Type == CardType.Attack) modifiedCost = Math.Max(0, modifiedCost - attackDiscounts);
        return modifiedCost != originalCost;
    }

    private void ResetRedCombo()
    {
        redAttackPlays.Clear();
        foreach (var p in Abilities("U33")) turnCounts.Remove((p, "streak"));
    }
    public override Task BeforeCardPlayed(CardPlay play)
    {
        if (play.Player != Player || !play.IsFirstInSeries) return Task.CompletedTask;
        if (!play.IsAutoPlay)
        {
            if (Red && play.Card.Type == CardType.Attack) redAttackPlays.Add(play);
            else ResetRedCombo();
            if (duetCredits > 0 && play.Card.Type == CardType.Attack)
            {
                duetCredits--;
                duetPlay = play;
                duetFirstAttack = null;
            }
        }
        if (attackDiscounts > 0 && !play.IsAutoPlay && play.Card.Type == CardType.Attack && !play.Card.EnergyCost.CostsX)
        {
            int credits = attackDiscounts;
            attackDiscounts = 0;
            if (play.Card.EnergyCost.GetAmountToSpend() == 0) attackDiscounts = credits;
            else RefreshCosts();
        }
        return Task.CompletedTask;
    }

    public override Task BeforeAttack(AttackCommand command)
    {
        if (duetPlay != null && duetFirstAttack == null && (command.Attacker == Owner || command.Attacker?.PetOwner == Player) &&
            command.CardPlay is { IsAutoPlay: false, IsFirstInSeries: true } play && play.Card == duetPlay.Card)
            duetFirstAttack = command;
        return Task.CompletedTask;
    }
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if ((dealer != Owner && dealer?.PetOwner != Player) || cardSource?.Type != CardType.Attack ||
            cardSource.Owner != Player || !props.IsPoweredAttack()) return 0;
        if (cardPlay == null) return duetCredits > 0 ? 6 : 0;
        return duetFirstAttack?.CardPlay == cardPlay && !duetFirstAttack.Results.Any() ? 6 : 0;
    }
    internal static async Task GrantAttackBonus(PlayerChoiceContext ctx, Player recipient, CardModel source)
    {
        if (await Ensure(ctx, recipient, source) is { } state) state.duetCredits++;
    }

    internal static async Task GenerateFor(PlayerChoiceContext ctx, Player recipient, int count, bool upgraded = false)
    {
        if (await Ensure(ctx, recipient) is { } state) await state.Generate(ctx, count, upgraded);
    }

    private async Task<int> AddFans(int count, bool upgraded)
    {
        if (count < 1 || Owner.CombatState == null || CombatManager.Instance.IsEnding) return 0;
        var cards = Enumerable.Range(0, count).Select(_ => Owner.CombatState.CreateCard(ModelDb.Card<BetaFan>(), Player)).ToArray();
        foreach (var card in cards)
            if (upgraded && card.IsUpgradable) CardCmd.Upgrade(card);
        var result = await CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Hand, Player);
        int added = result.Count(r => r.success);
        Generated += added;
        return added;
    }

    internal async Task Generate(PlayerChoiceContext ctx, int count, bool upgraded = false)
    {
        if (await AddFans(count, upgraded) == 0) return;
        SfxCmd.Play(GuraSounds.FanGeneratedEvent);
        if (!firstGenerationBonus && Player.GetRelic<ChumbudPlush>() is { } plush)
        {
            firstGenerationBonus = true;
            plush.Flash();
            await AddFans(1, false);
        }
        foreach (var power in Abilities("U27"))
        {
            if (Advance(power) != 1 || await AddFans(1, power.Card!.IsUpgraded) == 0) continue;
            await FixedDamageAll(ctx, 4);
        }
        if (!fifthFanStrength && Generated >= 5 && Player.GetRelic<BloopRelic>() is { } bloop)
        {
            fifthFanStrength = true;
            bloop.Flash();
            await PowerCmd.Apply<StrengthPower>(ctx, Owner, 1, Owner, null);
        }
        InvokeDisplayAmountChanged();
    }

    private async Task FixedDamageAll(PlayerChoiceContext ctx, int damage)
    {
        if (Owner.CombatState is { HittableEnemies.Count: > 0 } combat)
            await CreatureCmd.Damage(ctx, combat.HittableEnemies.ToArray(), damage, ValueProp.Unpowered, Owner, null, null);
    }

    internal async Task<int> Recover(int count, bool upgrade = false)
    {
        int recovered = 0;
        var hand = PileType.Hand.GetPile(Player);
        var exhaust = PileType.Exhaust.GetPile(Player);
        // Use a stable snapshot; an effect that exhausts this entity again must not add it to this recovery.
        foreach (var fan in exhaust.Cards.OfType<BetaFan>().Take(count).ToArray())
        {
            if (hand.Cards.Count >= HandLimit || CombatManager.Instance.IsEnding) break;
            if (fan.Pile != exhaust || !(await CardPileCmd.Add(fan, PileType.Hand)).success || fan.Pile != hand) continue;
            recovered++;
            if (upgrade && fan.IsUpgradable) CardCmd.Upgrade(fan);
        }
        return recovered;
    }
    internal static int HandLimit => CardPile.MaxCardsInHand;
    internal void CheerFans(int count) => cheers.Add(count);

    public override async Task AfterCardExhausted(PlayerChoiceContext ctx, CardModel card, bool causedByEthereal)
    {
        if (!fansAwaitingExhaust.Remove(card, out int plays)) return;
        while (plays-- > 0 && !CombatManager.Instance.IsEnding) await RewardFanPlay(ctx);
    }

    private async Task RewardFanPlay(PlayerChoiceContext ctx)
    {
        int cheering = cheers.Count;
        for (int i = cheers.Count - 1; i >= 0; i--)
            if (--cheers[i] == 0) cheers.RemoveAt(i);
        if (cheering > 0) await PowerCmd.Apply<CheeringStrength>(ctx, Owner, cheering, Owner, null);
        foreach (var power in Abilities("U28"))
            if (Advance(power) <= (power.Card!.IsUpgraded ? 2 : 1)) await CardPileCmd.Draw(ctx, Player);
        foreach (var power in Abilities("U29"))
        {
            if (Advance(power) != 2) continue;
            await PowerCmd.Apply<StrengthPower>(ctx, Owner, 1, Owner, power.Card);
            await FixedDamageAll(ctx, power.Card!.IsUpgraded ? 5 : 3);
        }
        if (!firstFanStrength && Player.GetRelic<BloopRelic>() is { } bloop)
        {
            firstFanStrength = true;
            bloop.Flash();
            await PowerCmd.Apply<StrengthPower>(ctx, Owner, 1, Owner, null);
        }
        foreach (var power in Abilities("R19"))
            if (Advance(power) == (power.Card!.IsUpgraded ? 2 : 3)) await Recover(1);
    }

    private Creature? RandomEnemy()
    {
        var enemies = Owner.CombatState?.HittableEnemies;
        return enemies?.Count > 0 ? Player.RunState.Rng.CombatTargets.NextItem(enemies) : null;
    }

    internal bool IsReprise(CardPlay play) => play == reprisePlay;
    internal Creature? GetRepriseTarget(CardPlay play)
    {
        if (!IsReprise(play)) return play.Target;
        if (repriseTarget?.IsAlive != true || Owner.CombatState?.HittableEnemies.Contains(repriseTarget) != true)
            repriseTarget = RandomEnemy();
        return repriseTarget;
    }

    internal async Task<bool> Reprise(PlayerChoiceContext ctx, int count = 1)
    {
        if (Melody is not { } melody) return false;
        bool succeeded = false;
        for (int i = 0; i < count; i++)
        {
            if (!await RepeatOnce(ctx, melody)) break;
            succeeded = true;
            if (Player.GetRelic<ReflectRecord>() is { } record && ++recordReprises % 3 == 0)
            {
                record.Flash();
                await RepeatOnce(ctx, melody);
            }
        }
        return succeeded;
    }

    private async Task<bool> RepeatOnce(PlayerChoiceContext ctx, BetaCard melody)
    {
        if (CombatManager.Instance.IsEnding || Owner.IsDead || Owner.CombatState is not { HittableEnemies.Count: > 0 }) return false;
        bool needsEnemy = melody is U07 ? Red : melody.TargetType == TargetType.AnyEnemy;
        var target = needsEnemy ? RandomEnemy() : null;
        if (needsEnemy && target == null) return false;
        var play = new CardPlay
        {
            Card = melody, Player = Player, Target = target, IsAutoPlay = true, PlayIndex = 0, PlayCount = 1,
            ResultPile = PileType.None, Resources = default
        };
        reprisePlay = play;
        repriseTarget = target;
        try { await melody.Resolve(ctx, play); }
        finally { reprisePlay = null; repriseTarget = null; }
        if (melody.PrintedCost is 0 or 1)
        {
            LowReprises++;
            foreach (var power in Abilities("U34"))
                if (Advance(power) == 1) await CardPileCmd.Draw(ctx, power.Card!.IsUpgraded ? 2 : 1, Player);
        }
        foreach (var power in Abilities("M05"))
            if (Advance(power, "reprise") == 1)
                foreach (var ally in Allies())
                    await TeamSupport.Grant(ctx, ally, power.Card!, energy: 0, draw: power.Card!.IsUpgraded ? 2 : 1);
        return true;
    }

    internal async Task<CardPlay?> BeforeMelody(PlayerChoiceContext ctx, BetaCard card, CardPlay play)
    {
        if (!card.IsMelody || play.IsAutoPlay || !play.IsFirstInSeries || Melody == null || Melody.Id == card.Id) return play;
        bool reprised = false;
        foreach (var power in Abilities("A02"))
            if (Advance(power) == 1) reprised |= await Reprise(ctx);
        if (!reprised) return play;
        if (CombatManager.Instance.IsEnding || Owner.CombatState is not { HittableEnemies.Count: > 0 } combat) return null;
        if (play.Target == null || play.Target.Side == Owner.Side || combat.HittableEnemies.Contains(play.Target)) return play;
        var target = RandomEnemy();
        return target == null ? null : new CardPlay
        {
            Card = card, Player = Player, Target = target, Resources = play.Resources, ResultPile = play.ResultPile,
            IsAutoPlay = play.IsAutoPlay, PlayCount = play.PlayCount, PlayIndex = play.PlayIndex
        };
    }

    private IEnumerable<Player> Allies() => Owner.CombatState?.Players.Where(p => p != Player && p.Creature.IsAlive) ?? [];
    public override async Task AfterCardPlayed(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Player != Player) return;
        if (play == duetPlay) { duetPlay = null; duetFirstAttack = null; }
        if (!play.IsAutoPlay && play.IsFirstInSeries && play.Card.Type == CardType.Attack)
        {
            AttacksThisTurn++;
            if (redAttackPlays.Remove(play) && Red)
                foreach (var power in Abilities("U33"))
                {
                    if (Advance(power, "streak") != (power.Card!.IsUpgraded ? 2 : 3) || Advance(power, "reward") != 1) continue;
                    await PowerCmd.Apply<StrengthPower>(ctx, Owner, 1, Owner, power.Card);
                    await CreatureCmd.GainBlock(Owner, 5, ValueProp.Unpowered, null);
                }
        }
        if (play.Card is BetaFan)
        {
            FansPlayed++;
            FansThisTurn++;
            if (play.ResultPile == PileType.Exhaust)
                fansAwaitingExhaust[play.Card] = fansAwaitingExhaust.GetValueOrDefault(play.Card) + 1;
            else await RewardFanPlay(ctx);
            InvokeDisplayAmountChanged();
        }
        if (play.Card is not BetaCard { IsMelody: true } melody || play.IsAutoPlay || !play.IsFirstInSeries) return;

        Melody = melody;
        PlayedMelodyThisTurn = true;
        bool high = melody.PrintedCost is 2 or 3;
        if (high) { performedHighThisTurn = true; RefreshCosts(); }
        InvokeDisplayAmountChanged();
        if (!usedMicrophone && Player.GetRelic<SharkMicrophone>() is { } microphone)
        {
            usedMicrophone = true;
            microphone.Flash();
            if (high) await PlayerCmd.GainEnergy(1, Player);
            else await Generate(ctx, 1);
        }
        foreach (var power in Abilities("M05"))
            if (Advance(power, "performance") == 1)
                foreach (var ally in Allies())
                    await TeamSupport.Grant(ctx, ally, power.Card!, energy: 1, draw: 0);
        if (!high) return;
        foreach (var power in Abilities("U35"))
            if (Advance(power) == 1) await PowerCmd.Apply<EnergyNextTurnPower>(ctx, Owner, power.Card!.IsUpgraded ? 2 : 1, Owner, power.Card);
        foreach (var power in Abilities("R24"))
            if (Advance(power) == 1) await Reprise(ctx);
    }
}

public abstract class GuraTemporaryStrength : TemporaryStrengthPower, IModPowerAssetOverrides
{
    public PowerAssetProfile AssetProfile => PowerAssetProfile.Empty;
    public string? CustomIconPath => ModelDb.Power<StrengthPower>().IconPath;
    public string? CustomBigIconPath => ModelDb.Power<StrengthPower>().ResolvedBigIconPath;
}

[RegisterPower]
public sealed class MirrorStrength : GuraTemporaryStrength
{
    public override AbstractModel OriginModel => ModelDb.Card<U32>();
}

[RegisterPower]
public sealed class CheeringStrength : GuraTemporaryStrength
{
    public override AbstractModel OriginModel => ModelDb.Card<U22>();
}

[RegisterPower]
public sealed class TeamSupport : ModPowerTemplate
{
    // Multiplayer owners can be in different stages of setup. An R25 reprise during
    // setup must never add the new cards to a teammate's current opening hand.
    private Dictionary<int, (int Energy, int Draw)> byTurn = [];
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomIconPath => "res://Gura/powers/AbilityM05.png";
    public override string CustomBigIconPath => CustomIconPath;
    public override LocString Title => ModelDb.Card<M05>().TitleLocString;
    public override LocString Description
    {
        get
        {
            var text = base.Description;
            text.Add("Energy", byTurn.Values.Sum(p => p.Energy));
            text.Add("Draw", byTurn.Values.Sum(p => p.Draw));
            return text;
        }
    }
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        byTurn = new(byTurn);
    }

    internal static async Task Grant(PlayerChoiceContext ctx, Player recipient, BetaCard source, int energy, int draw)
    {
        if (recipient.PlayerCombatState == null) return;
        int nextTurn = recipient.PlayerCombatState.TurnNumber + 1;
        if (!recipient.Creature.HasPower<TeamSupport>())
            await PowerCmd.Apply<TeamSupport>(ctx, recipient.Creature, 1, source.Owner.Creature, source);
        if (recipient.Creature.GetPower<TeamSupport>() is not { } power) return;
        var pending = power.byTurn.GetValueOrDefault(nextTurn);
        power.byTurn[nextTurn] = (pending.Energy + energy, pending.Draw + draw);
        power.InvokeDisplayAmountChanged();
    }

    public override Task AfterEnergyReset(Player player)
    {
        if (player.Creature != Owner) return Task.CompletedTask;
        int energy = byTurn.GetValueOrDefault(player.PlayerCombatState!.TurnNumber).Energy;
        return energy > 0 ? PlayerCmd.GainEnergy(energy, player) : Task.CompletedTask;
    }
    public override decimal ModifyHandDraw(Player player, decimal count) => player.Creature == Owner
        ? count + byTurn.GetValueOrDefault(player.PlayerCombatState!.TurnNumber).Draw : count;
    public override async Task AfterPlayerTurnStartEarly(PlayerChoiceContext ctx, Player player)
    {
        if (player.Creature != Owner || !byTurn.Remove(player.PlayerCombatState!.TurnNumber)) return;
        if (byTurn.Count == 0) await PowerCmd.Remove(this);
        else InvokeDisplayAmountChanged();
    }
}
