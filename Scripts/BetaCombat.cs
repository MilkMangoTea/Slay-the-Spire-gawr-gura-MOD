using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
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
            await PowerCmd.Apply<BetaCombat>(context, player.Creature, 1, player.Creature, null);
    }
}

[RegisterPower]
public sealed class BetaCombat : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomIconPath => "res://Gura/powers/Rhythm.png";
    public override string CustomBigIconPath => CustomIconPath;
    public bool Red { get; private set; }
    public bool SwitchedThisTurn { get; private set; }
    public bool PlayedMelodyThisTurn { get; private set; }
    public int Generated { get; private set; }
    public int FansPlayed { get; private set; }
    public int FansThisTurn { get; private set; }
    public int AttacksThisTurn { get; private set; }
    public int LowReprises { get; private set; }
    public BetaCard? Melody { get; private set; }
    public int? MelodyCost => Melody?.PrintedCost;
    private HashSet<string> UsedThisTurn { get; set; } = [];
    private HashSet<string> UsedThisBattle { get; set; } = [];
    private Dictionary<string, List<BetaCard>> powers = [];
    private Dictionary<BetaCard, int> progress = [];
    private Dictionary<CardPlay, (bool Blue, bool Red)> branchOverrides = [];
    private Dictionary<CardModel, (int Count, bool Random)> pendingRecovery = [];
    private int bonusReprises;

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        UsedThisTurn = new(UsedThisTurn);
        UsedThisBattle = new(UsedThisBattle);
        powers = powers.ToDictionary(pair => pair.Key, pair => pair.Value.ToList());
        progress = new(progress);
        branchOverrides = new(branchOverrides);
        pendingRecovery = new(pendingRecovery);
    }

    public override async Task AfterCardExhausted(PlayerChoiceContext context, CardModel card, bool causedByEthereal)
    {
        if (!pendingRecovery.Remove(card, out var recovery)) return;
        await Recover(recovery.Count);
        if (recovery.Random) await Recover(1, random: true);
    }

    private int accompaniment;
    private int zeroEnergyCards;
    private int recordReprises;

    public string HudText => $"{(Red ? "\u2666" : "\u25c6")} {Melody?.Title ?? "\u2014"}";
    public override int DisplayAmount => Red ? 2 : 1;
    public override LocString Description
    {
        get
        {
            var description = base.Description;
            description.Add("Form", new LocString("powers", Id.Entry + (Red ? ".red" : ".blue")).GetFormattedText());
            description.Add("Melody", Melody?.Title ?? "��");
            description.Add("Generated", Generated);
            description.Add("Played", FansPlayed);
            var active = powers.Values.SelectMany(cards => cards).Select(card => card.Title).ToArray();
            description.Add("Active", active.Length == 0 ? "��" : string.Join(", ", active));
            return description;
        }
    }
    internal Player Player => Owner.Player!;
    internal static BetaCombat? For(Player player) => player.Creature.GetPower<BetaCombat>();
    internal IEnumerable<BetaCard> Cards(string id) =>
        powers.TryGetValue(id, out var cards) ? cards : [];
    internal bool Has(string id) => powers.ContainsKey(id);

    internal void Activate(BetaCard card)
    {
        if (!powers.TryGetValue(card.Code, out var cards)) powers[card.Code] = cards = [];
        cards.Add(card);
    }

    private bool Advance(BetaCard card, int threshold)
    {
        int count = progress.GetValueOrDefault(card) + 1;
        progress[card] = count % threshold;
        return count % threshold == 0;
    }

    // Cancel the inactive native modifier and add it to the active stat.
    // The actual Strength/Dexterity powers keep their original stacks and expiration.
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && props.IsPoweredAttack()
            ? (Red ? Owner.GetPower<DexterityPower>()?.Amount ?? 0 : -(Owner.GetPower<StrengthPower>()?.Amount ?? 0))
            : 0;

    public override decimal ModifyBlockAdditive(Creature target, decimal amount, ValueProp props,
        CardModel? cardSource, CardPlay? cardPlay)
    {
        if ((cardSource == null ? target != Owner : cardSource.Owner.Creature != Owner)
            || !props.IsPoweredCardOrMonsterMoveBlock()) return 0;
        decimal formAdjustment = Red ? -(Owner.GetPower<DexterityPower>()?.Amount ?? 0) :
            Owner.GetPower<StrengthPower>()?.Amount ?? 0;
        return formAdjustment + (cardSource is BetaFan ? FanBlockBonus : 0);
    }

    internal async Task SetRed(PlayerChoiceContext context, bool red, CardModel? source)
    {
        if (Red == red) return;
        Red = red;
        SwitchedThisTurn = true;
        InvokeDisplayAmountChanged();
        if (Has("R23") && UsedThisTurn.Add("R23")) UsedThisTurn.Add("R23-prime");
        foreach (var card in Cards("U32"))
        {
            await PlayerCmd.GainEnergy(1, Player);
            if (Advance(card, 2)) await PowerCmd.Apply<StrengthPower>(context, Owner, 1, Owner, source);
        }
        if (Player.Relics.Any(r => r is DoubleMirror) && UsedThisBattle.Add("L06"))
        {
            await PlayerCmd.GainEnergy(1, Player);
            await CardPileCmd.Draw(context, Player);
        }
        foreach (var card in Cards("R22"))
            await PowerCmd.Apply<StrengthPower>(context, Owner, 1, Owner, source);
    }

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) =>
        card.Owner != Player || card is not R14 || PlayedMelodyThisTurn;

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        bool discount = card.Owner == Player && card is U25 && MelodyCost <= 1 && originalCost > 1;
        modifiedCost = discount ? 1 : originalCost;
        return discount;
    }

    internal (bool Blue, bool Red) Branches(CardPlay play) =>
        branchOverrides.TryGetValue(play, out var branches) ? branches : (!Red, Red);

    internal async Task PrepareBranches(PlayerChoiceContext context, BetaCard card, CardPlay play)
    {
        if (!card.DualBranch || play.IsAutoPlay || !play.IsFirstInSeries) return;
        bool both = UsedThisTurn.Remove("R23-prime");
        if (!both && !UsedThisTurn.Contains("L05") && Player.Relics.Any(r => r is AtlantisTrident))
        {
            if (await BetaChoice.YesNo(context, Player, "borrow"))
            {
                UsedThisTurn.Add("L05");
                both = true;
            }
        }
        if (both) branchOverrides.Add(play, (true, true));
    }

    public override Task AfterPlayerTurnStartEarly(PlayerChoiceContext context, Player player)
    {
        if (player != Player) return Task.CompletedTask;
        FansThisTurn = 0;
        AttacksThisTurn = 0;
        SwitchedThisTurn = false;
        PlayedMelodyThisTurn = false;
        UsedThisTurn.Clear();
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (player != Player) return;
        foreach (var card in Cards("R18")) await Generate(context, card.IsUpgraded ? 3 : 2);
    }

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext context, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner) || SwitchedThisTurn) return;
        int count = Cards(Red ? "U31" : "U30").Count();
        if (count == 0) return;
        if (Red) await PowerCmd.Apply<StrengthPower>(context, Owner, count, Owner, null);
        else await PowerCmd.Apply<DexterityPower>(context, Owner, count, Owner, null);
    }

    public override bool ShouldClearBlock(Creature creature) =>
        creature != Owner || Red || !Has("R20");

    public override async Task AfterPreventingBlockClear(AbstractModel preventer, Creature creature)
    {
        if (preventer != this || creature != Owner || Cards("R20").Any(c => c.IsUpgraded)) return;
        await CreatureCmd.LoseBlock(new ThrowingPlayerChoiceContext(), Owner,
            Owner.Block - Math.Floor(Owner.Block / 2m), Owner);
    }

    private async Task<int> AddFans(int count, PileType pile)
    {
        if (count < 1 || Owner.CombatState == null || !CombatManager.Instance.IsInProgress) return 0;
        var cards = Enumerable.Range(0, count)
            .Select(_ => Owner.CombatState.CreateCard(ModelDb.Card<BetaFan>(), Player)).ToArray();
        var results = await CardPileCmd.AddGeneratedCardsToCombat(cards, pile, Player);
        int added = results.Count(result => result.success);
        Generated += added;
        return added;
    }

    internal async Task Generate(PlayerChoiceContext context, int count, int toExhaust = 0)
    {
        int added = await AddFans(count, PileType.Hand) + await AddFans(toExhaust, PileType.Exhaust);
        if (added == 0) return;
        SfxCmd.Play(GuraSounds.FanGeneratedEvent);
        if (Player.Relics.Any(r => r is ChumbudPlush) && UsedThisBattle.Add("L03"))
            await AddFans(2, PileType.Hand);
        if (Has("U27") && UsedThisTurn.Add("U27"))
            await AddFans(Cards("U27").Sum(card => card.IsUpgraded ? 2 : 1), PileType.Hand);
    }

    internal async Task<int> Recover(int count, bool random = false)
    {
        int recovered = 0;
        var hand = PileType.Hand.GetPile(Player);
        var exhaust = PileType.Exhaust.GetPile(Player);
        while (count-- > 0 && hand.Cards.Count < HandLimit)
        {
            var candidates = exhaust.Cards.OfType<BetaFan>();
            var fan = random ? Player.RunState.Rng.CombatCardSelection.NextItem(candidates) : candidates.FirstOrDefault();
            if (fan == null) break;
            if ((await CardPileCmd.Add(fan, PileType.Hand)).success) recovered++;
        }
        return recovered;
    }

    internal static int HandLimit => CardPile.MaxCardsInHand;
    private int FanBlockBonus => Cards("R17").Sum(card => Generated / (card.IsUpgraded ? 4 : 5));

    internal async Task Reprise(PlayerChoiceContext context, int count = 1, Creature? preferredTarget = null)
    {
        for (int i = 0; i < count && Melody != null; i++)
        {
            var melody = Melody;
            int extra = melody.PrintedCost >= 2 ? bonusReprises : 0;
            if (extra > 0) bonusReprises = 0;
            for (int part = 0; part <= extra; part++)
                await RepeatOnce(context, melody, preferredTarget, fromRecord: false);
        }
    }

    private async Task RepeatOnce(PlayerChoiceContext context, BetaCard melody, Creature? preferredTarget, bool fromRecord)
    {
        if (Owner.CombatState == null || CombatManager.Instance.IsEnding) return;
        Creature? target = melody.TargetType == TargetType.AnyEnemy
            ? await BetaChoice.Enemy(context, Player, preferredTarget)
            : null;
        if (melody.TargetType == TargetType.AnyEnemy && target == null) return;
        await melody.Resolve(context, new CardPlay
        {
            Card = melody, Player = Player, Target = target, IsAutoPlay = true, PlayIndex = 0, PlayCount = 1,
            ResultPile = PileType.None, Resources = default
        });
        if (melody.PrintedCost <= 1)
        {
            LowReprises++;
            foreach (var card in Cards("U34")) await CardPileCmd.Draw(context, Player);
            foreach (var card in Cards("R25"))
            {
                int amount = card.IsUpgraded ? 4 : 3;
                await CreatureCmd.GainBlock(Owner, amount, ValueProp.Unpowered, null);
                await BetaCard.RandomDamage(context, Player, amount);
            }
        }
        else if (accompaniment > 0)
        {
            await BetaCard.RandomDamage(context, Player, accompaniment);
            await CreatureCmd.GainBlock(Owner, accompaniment, ValueProp.Unpowered, null);
        }
        if (!fromRecord && Player.Relics.Any(r => r is ReflectRecord) && ++recordReprises % 3 == 0)
            await RepeatOnce(context, melody, preferredTarget, fromRecord: true);
    }

    internal async Task BeforeMelody(PlayerChoiceContext context, BetaCard card, CardPlay play)
    {
        if (!card.IsMelody || play.IsAutoPlay || !play.IsFirstInSeries || !Has("A02")) return;
        if (Melody != null && Melody.Id != card.Id && UsedThisTurn.Add("A02"))
            await Reprise(context, preferredTarget: play.Target);
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Player != Player) return;
        branchOverrides.Remove(play);
        if (play.Card.Type == CardType.Attack)
        {
            AttacksThisTurn++;
            if (Red)
                foreach (var card in Cards("U33"))
                    if (Advance(card, card.IsUpgraded ? 2 : 3))
                    {
                        await PowerCmd.Apply<StrengthPower>(context, Owner, 1, Owner, card);
                        await CreatureCmd.GainBlock(Owner, 5, ValueProp.Unpowered, null);
                    }
        }
        if (play.Card is BetaFan)
        {
            FansPlayed++;
            FansThisTurn++;
            foreach (var card in Cards("U28"))
                if (Advance(card, 2)) await CardPileCmd.Draw(context, Player);
            foreach (var card in Cards("U29"))
                await BetaCard.RandomDamage(context, Player, card.IsUpgraded ? 5 : 3);
            int recover = Cards("R19").Count(card => Advance(card, card.IsUpgraded ? 2 : 3));
            bool random = Player.Relics.Any(r => r is BloopRelic) && (FansPlayed == 1 || FansPlayed % 5 == 0);
            if (recover != 0 || random)
            {
                if (play.ResultPile == PileType.Exhaust)
                {
                    var pending = pendingRecovery.GetValueOrDefault(play.Card);
                    pendingRecovery[play.Card] = (pending.Count + recover, pending.Random || random);
                }
                else
                {
                    await Recover(recover);
                    if (random) await Recover(1, random: true);
                }
            }
            foreach (var card in Cards("M03"))
                if (FansThisTurn == 1 && Owner.CombatState is { } combat)
                    foreach (var ally in combat.Players.Where(p => p != Player))
                        await CreatureCmd.GainBlock(ally.Creature, card.IsUpgraded ? 6 : 4, ValueProp.Unpowered, null);
        }
        if (play.IsFirstInSeries && play.Resources.EnergySpent == 0 &&
            Player.Relics.Any(r => r is ARelic) && ++zeroEnergyCards % 3 == 0)
            await CardPileCmd.Draw(context, Player);
        if (play.Card is not BetaCard { IsMelody: true } melody || play.IsAutoPlay || !play.IsFirstInSeries) return;

        Melody = melody;
        PlayedMelodyThisTurn = true;
        InvokeDisplayAmountChanged();
        if (Player.Relics.Any(r => r is SharkMicrophone) && UsedThisBattle.Add("L07"))
        {
            if (melody.PrintedCost <= 1) await CardPileCmd.Draw(context, Player);
            else await PowerCmd.Apply<DrawCardsNextTurnPower>(context, Owner, 2, Owner, melody);
        }
        if (melody.PrintedCost < 2) return;
        foreach (var card in Cards("U35"))
        {
            await PowerCmd.Apply<EnergyNextTurnPower>(context, Owner, 1, Owner, melody);
            accompaniment += card.IsUpgraded ? 3 : 2;
        }
        bonusReprises += Cards("R24").Count();
    }
}
