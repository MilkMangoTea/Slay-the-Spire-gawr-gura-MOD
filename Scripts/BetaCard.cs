using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Keywords;

namespace Gura;

public abstract partial class BetaCard(string code, int cost, int upgradedCost, CardType type, CardRarity rarity,
    TargetType target, bool melody = false, bool dual = false, bool retain = false, bool exhaust = false,
    bool block = false) : ModCardTemplate(Math.Max(0, cost), type, rarity, target, showInCardLibrary: code != "Choice")
{
    public string Code { get; } = code;
    public bool IsMelody => melody;
    public bool DualBranch => dual && !(this is C09 && IsUpgraded);
    public int PrintedCost => EnergyCost.CostsX ? -1 : EnergyCost.GetWithModifiers(CostModifiers.None);
    public override bool GainsBlock => block;
    protected override bool HasEnergyCostX => cost == -1;
    internal string? IllustrationPath => Code switch
    {
        "B01" => "res://Gura/cards/ReefStrike.png",
        "B02" => "res://Gura/cards/ReefDefend.png",
        "B03" => "res://Gura/cards/TridentThrust.png",
        "B04" => "res://Gura/cards/TideReflection.png",
        "C01" => "res://Gura/cards/SharkHello.png",
        "C02" => "res://Gura/cards/SnapBite.png",
        "C03" => "res://Gura/cards/ReefHunt.png",
        "C04" => "res://Gura/cards/SharkMarch.png",
        "C05" => "res://Gura/cards/TidalSweep.png",
        "C06" => "res://Gura/cards/AbyssalLunge.png",
        "C07" => "res://Gura/cards/BaredFangs.png",
        "C08" => "res://Gura/cards/TailFinSlap.png",
        "C09" => "res://Gura/cards/SingAlong.png",
        "C10" => "res://Gura/cards/Slipstream.png",
        "C11" => "res://Gura/cards/FirstMeeting.png",
        "C12" => "res://Gura/cards/EverydayStream.png",
        "C13" => "res://Gura/cards/BackOnAir.png",
        "C14" => "res://Gura/cards/MemeWave.png",
        "C15" => "res://Gura/cards/AgainstTheCurrent.png",
        "C16" => "res://Gura/cards/ReturnToCalm.png",
        "C17" => "res://Gura/cards/SharkShuffle.png",
        "C18" => "res://Gura/cards/CountryTide.png",
        "C19" => "res://Gura/cards/SoftHumming.png",
        "C20" => "res://Gura/cards/DeepLullaby.png",
        "U01" => "res://Gura/cards/DiehardSupport.png",
        "U02" => "res://Gura/cards/CheeringRiposte.png",
        "U03" => "res://Gura/cards/CrushingDepth.png",
        "U04" => "res://Gura/cards/RendingFrenzy.png",
        "U05" => "res://Gura/cards/AbyssalBeast.png",
        "U06" => "res://Gura/cards/FanMeet.png",
        "U07" => "res://Gura/cards/CheeringBeat.png",
        "U08" => "res://Gura/cards/MirrorAmbush.png",
        "U09" => "res://Gura/cards/Downbeat.png",
        "U10" => "res://Gura/cards/Wavebreaker.png",
        "U11" => "res://Gura/cards/OffKey.png",
        "U12" => "res://Gura/cards/MelodicCombo.png",
        "U13" => "res://Gura/cards/StreamTeaser.png",
        "U14" => "res://Gura/cards/HighlightCut.png",
        "U15" => "res://Gura/cards/SharkMath.png",
        "U16" => "res://Gura/cards/KaraokeNight.png",
        "U17" => "res://Gura/cards/FoamBarrier.png",
        "U18" => "res://Gura/cards/HoodRetreat.png",
        "U19" => "res://Gura/cards/VocalWarmup.png",
        "U20" => "res://Gura/cards/Reversal.png",
        "U21" => "res://Gura/cards/MirrorWalk.png",
        "U22" => "res://Gura/cards/ChatCheers.png",
        "U23" => "res://Gura/cards/Soundcheck.png",
        "U24" => "res://Gura/cards/ChoirRehearsal.png",
        "U25" => "res://Gura/cards/HarmonyLine.png",
        "U26" => "res://Gura/cards/OceanHibernation.png",
        "U27" => "res://Gura/cards/ChumbudClub.png",
        "U28" => "res://Gura/cards/LoyalViewer.png",
        "U29" => "res://Gura/cards/CallAndResponse.png",
        "U30" => "res://Gura/cards/StillHeart.png",
        "U31" => "res://Gura/cards/HuntingInstinct.png",
        "U32" => "res://Gura/cards/OtherSelf.png",
        "U33" => "res://Gura/cards/BloodScent.png",
        "U34" => "res://Gura/cards/RhythmAce.png",
        "U35" => "res://Gura/cards/Accompaniment.png",
        "R01" => "res://Gura/cards/ArenaConcert.png",
        "R02" => "res://Gura/cards/BestAudience.png",
        "R03" => "res://Gura/cards/GreatWave.png",
        "R04" => "res://Gura/cards/ScarletTempest.png",
        "R05" => "res://Gura/cards/CrimsonDread.png",
        "R06" => "res://Gura/cards/CrossedTides.png",
        "R07" => "res://Gura/cards/FinalNumber.png",
        "R08" => "res://Gura/cards/SharkDebut.png",
        "R09" => "res://Gura/cards/AfterTheShow.png",
        "R10" => "res://Gura/cards/AnniversaryStream.png",
        "R11" => "res://Gura/cards/DeepSeaShelter.png",
        "R12" => "res://Gura/cards/Unmasked.png",
        "R13" => "res://Gura/cards/SoaringVoice.png",
        "R14" => "res://Gura/cards/EncoreCurtain.png",
        "R15" => "res://Gura/cards/Improvisation.png",
        "R16" => "res://Gura/cards/AshAgain.png",
        "R17" => "res://Gura/cards/MillionSubscribers.png",
        "R18" => "res://Gura/cards/WorldTour.png",
        "R19" => "res://Gura/cards/SharkBrigade.png",
        "R20" => "res://Gura/cards/Atlantis.png",
        "R21" => "res://Gura/cards/ScarletSovereign.png",
        "R22" => "res://Gura/cards/TwoFacedIdol.png",
        "R23" => "res://Gura/cards/ReflectSong.png",
        "R24" => "res://Gura/cards/SingleOnRepeat.png",
        "R25" => "res://Gura/cards/LingeringEcho.png",
        "M01" => "res://Gura/cards/KingDuet.png",
        "M02" => "res://Gura/cards/PhoenixEncore.png",
        "M03" => "res://Gura/cards/ArtistSupport.png",
        "M04" => "res://Gura/cards/TimeTravel.png",
        "M05" => "res://Gura/cards/MythCollab.png",
        "A01" => "res://Gura/cards/TrueTrident.png",
        "A02" => "res://Gura/cards/TwinSong.png",
        "T01" => "res://Gura/cards/ChumbudFan.png",
        _ => null,
    };
    public override string? CustomPortraitPath => IllustrationPath ?? base.CustomPortraitPath;
    public override CardMultiplayerConstraint MultiplayerConstraint => Code.StartsWith('M')
        ? CardMultiplayerConstraint.MultiplayerOnly : CardMultiplayerConstraint.None;
    public override IEnumerable<CardKeyword> CanonicalKeywords
    {
        get
        {
            if (melody && ModKeywordRegistry.TryGetCardKeyword("GURA_MELODY", out var keyword)) yield return keyword;
            if (retain) yield return CardKeyword.Retain;
            if (exhaust) yield return CardKeyword.Exhaust;
        }
    }

    protected Creature Me => Owner.Creature;
    protected BetaCombat State => BetaCombat.For(Owner)!;
    protected IReadOnlyList<Creature> Enemies => CombatState?.HittableEnemies ?? [];
    protected CardPile Hand => PileType.Hand.GetPile(Owner);
    protected bool Up => IsUpgraded;
    protected decimal Number(string name) => DynamicVars[name].BaseValue;
    protected int Count(string name) => DynamicVars[name].IntValue;

    protected override void OnUpgrade()
    {
        if (upgradedCost != cost) EnergyCost.UpgradeBy(upgradedCost - cost);
        UpgradeNumbers();
    }

    protected virtual void UpgradeNumbers() { }

    protected sealed override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var state = State ?? await BetaCombat.Ensure(context, Owner);
        if (state == null) return;
        var resolvedPlay = await state.BeforeMelody(context, this, play);
        if (resolvedPlay == null) return;
        state.PrepareBranches(this, resolvedPlay);
        try { await Resolve(context, resolvedPlay); }
        finally { state.FinishBranches(resolvedPlay); }
    }

    internal Task Resolve(PlayerChoiceContext context, CardPlay play) => ResolveEffects(context, play);
    protected abstract Task ResolveEffects(PlayerChoiceContext ctx, CardPlay play);
    protected bool Blue(CardPlay play) => State.Branches(play).Blue;
    protected bool Red(CardPlay play) => State.Branches(play).Red;

    protected async Task Hit(PlayerChoiceContext ctx, CardPlay play, decimal damage, int hits = 1, Creature? target = null, bool repeatable = false)
    {
        bool reprise = State.IsReprise(play) && (target == null || target == play.Target);
        target = reprise ? State.GetRepriseTarget(play) : target ?? play.Target;
        if (target?.IsAlive != true || hits <= 0) return;
        if (repeatable && State.Red && !play.IsAutoPlay && play.IsFirstInSeries) hits += State.BonusHits;
        while (hits > 0 && target != null)
        {
            var attack = await DamageCmd.Attack(damage).WithHitCount(hits).FromCard(this, play)
                .Targeting(target).WithHitFx("vfx/vfx_attack_slash").Execute(ctx);
            int landed = attack.Results.Count();
            if (!reprise || landed == 0 || target.IsAlive || CombatManager.Instance.IsEnding) break;
            hits -= landed;
            if (hits > 0) target = State.GetRepriseTarget(play);
        }
    }

    protected async Task All(PlayerChoiceContext ctx, CardPlay play, decimal damage)
    {
        if (Enemies.Count == 0) return;
        await DamageCmd.Attack(damage).FromCard(this, play).TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_slash").Execute(ctx);
    }

    protected Task<decimal> Guard(CardPlay play, decimal amount, Creature? target = null) =>
        CreatureCmd.GainBlock(target ?? Me, amount, ValueProp.Move, play);
    protected Task NextEnergy(PlayerChoiceContext ctx, int amount, Creature? target = null) =>
        Buff<EnergyNextTurnPower>(ctx, amount, target);
    protected Task NextDraw(PlayerChoiceContext ctx, int amount) => Buff<DrawCardsNextTurnPower>(ctx, amount);
    protected Task Buff<T>(PlayerChoiceContext ctx, decimal amount, Creature? target = null) where T : PowerModel =>
        PowerCmd.Apply<T>(ctx, target ?? Me, amount, Me, this);
    protected Task EnemyDebuff<T>(PlayerChoiceContext ctx, Creature? target, decimal amount) where T : PowerModel =>
        target?.IsAlive == true ? Buff<T>(ctx, amount, target) : Task.CompletedTask;
    protected Task Draw(PlayerChoiceContext ctx, int amount = 1) => CardPileCmd.Draw(ctx, amount, Owner);
    protected Task Energy(int amount = 1) => PlayerCmd.GainEnergy(amount, Owner);
    protected Task Fans(PlayerChoiceContext ctx, int amount, bool upgraded = false) => State.Generate(ctx, amount, upgraded);
    protected async Task ApplyAbility(PlayerChoiceContext ctx)
    {
        var power = (CardAbility)ModelDb.Power<CardAbility>().ToMutable();
        power.Card = this;
        // v0.115.0 added the forceIfDead parameter. Pass it explicitly so the
        // compiled call cannot bind to the removed two-argument overload.
        VfxCmd.PlayOnCreatureCenter(Me, VfxCmd.starryImpactVfx, false);
        await CreatureCmd.TriggerAnim(Me, "PowerUp", Owner.Character.PowerUpAnimDelay);
        await PowerCmd.Apply(ctx, power, Me, 1, Me, this);
    }

    protected Task Switch(PlayerChoiceContext ctx) => State.SetRed(ctx, !State.Red, this);
    protected Task Form(PlayerChoiceContext ctx, bool red) => State.SetRed(ctx, red, this);
    protected Task RandomHit(PlayerChoiceContext ctx, int amount) => RandomDamage(ctx, Owner, amount);
    internal static async Task RandomDamage(PlayerChoiceContext ctx, Player player, int amount)
    {
        var enemies = player.Creature.CombatState?.HittableEnemies;
        if (enemies == null || enemies.Count == 0) return;
        var target = player.RunState.Rng.CombatTargets.NextItem(enemies);
        if (target != null)
            await CreatureCmd.Damage(ctx, target, amount, ValueProp.Unpowered, player.Creature, null, null);
    }

    protected static bool Attacking(Creature target) =>
        target.Monster?.NextMove.Intents.Any(intent => intent is AttackIntent) == true;
    protected Task<IReadOnlyList<CardModel>> SelectHand(PlayerChoiceContext ctx, LocString prompt, int min, int max,
        Func<CardModel, bool>? filter = null) => BetaChoice.Hand(ctx, Owner, this, prompt, min, max, filter);
    protected async Task DiscardOne(PlayerChoiceContext ctx)
    {
        var chosen = await SelectHand(ctx, CardSelectorPrefs.DiscardSelectionPrompt, 0, 1);
        if (chosen.Count != 0) await CardCmd.Discard(ctx, chosen);
    }

    protected async Task ExhaustHand(PlayerChoiceContext ctx, int count)
    {
        foreach (var card in await SelectHand(ctx, CardSelectorPrefs.ExhaustSelectionPrompt, 0, count))
            await CardCmd.Exhaust(ctx, card);
    }
}
