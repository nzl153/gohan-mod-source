using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Presentation;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Uncommon;

/// <summary>永久伤害增量写回牌组本体，随卡牌存档。</summary>
public class GohanMasenko()
    : GohanDualCard(
        GohanBalance.MasenkoCost,
        CardType.Attack,
        CardRarity.Uncommon,
        timidTarget: TargetType.AnyEnemy,
        awakenedTarget: TargetType.AllEnemies)
{
    private const string TimidDamageKey = "TimidDamage";
    private const string AwakenedDamageKey = "AwakenedDamage";
    private const string IncreaseKey = "Increase";

    private int _bonusDamage;

    protected override string ArtName => "gohan_masenko";

    private bool IsCellOrLater => IsMutable && Owner != null && GohanGrowth.GetAge(Owner) >= GohanAge.Cell;

    [SavedProperty]
    public int BonusDamage
    {
        get => _bonusDamage;
        set
        {
            AssertMutable();
            _bonusDamage = value;
            UpdateDamageVars();
        }
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords =>
    [
        CardKeyword.Exhaust,
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(TimidDamageKey, GohanBalance.MasenkoTimidDamage, ValueProp.Move),
        new DamageVar(AwakenedDamageKey, GohanBalance.MasenkoAwakenedDamage, ValueProp.Move),
        new IntVar(IncreaseKey, GohanBalance.MasenkoPermanentDamageGain),
        new PowerVar<VulnerablePower>(GohanBalance.MasenkoCellVulnerable),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<VulnerablePower>(),
    ];

    protected override void AddExtraArgsToDescription(LocString description)
    {
        base.AddExtraArgsToDescription(description);
        description.Add("IsCellOrLater", IsCellOrLater ? 1 : 0);
    }

    protected override async Task OnPlayTimid(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = ResolveSingleEnemyTarget(cardPlay.Target);
        if (target != null)
        {
            if (cardPlay.Target == null && !IsResolvingBothFaces)
            {
                GohanCombatPresentation.OnUntargetedMasenkoResolved(Owner.Creature, target);
            }

            await DamageCmd.Attack(DynamicVars[TimidDamageKey].BaseValue)
                .FromCard(this, cardPlay)
                .Targeting(target)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);

            if (IsCellOrLater && target.IsAlive && CombatManager.Instance.IsInProgress)
            {
                await PowerCmd.Apply<VulnerablePower>(
                    choiceContext,
                    target,
                    DynamicVars["VulnerablePower"].BaseValue,
                    Owner.Creature,
                    this);
            }
        }

        if (!IsResolvingBothFaces)
        {
            ApplyPermanentGrowth();
        }
    }

    protected override async Task OnPlayAwakened(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var combatState = CombatState;
        if (combatState != null)
        {
            await DamageCmd.Attack(DynamicVars[AwakenedDamageKey].BaseValue)
                .FromCard(this, cardPlay)
                .TargetingAllOpponents(combatState)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);

            if (IsCellOrLater && CombatManager.Instance.IsInProgress && CombatState != null)
            {
                var enemies = CombatState.HittableEnemies.Where(static e => e.IsAlive).ToList();
                if (enemies.Count > 0)
                {
                    await PowerCmd.Apply<VulnerablePower>(
                        choiceContext,
                        enemies,
                        DynamicVars["VulnerablePower"].BaseValue,
                        Owner.Creature,
                        this);
                }
            }
        }

        ApplyPermanentGrowth();
    }

    protected override void OnUpgrade()
    {
        DynamicVars[TimidDamageKey].UpgradeValueBy(GohanBalance.MasenkoTimidDamageUpgrade);
        DynamicVars[AwakenedDamageKey].UpgradeValueBy(GohanBalance.MasenkoAwakenedDamageUpgrade);
    }

    protected override void AfterDowngraded()
    {
        UpdateDamageVars();
    }

    private void ApplyPermanentGrowth()
    {
        var gain = DynamicVars[IncreaseKey].IntValue;
        BuffFromPlay(gain);
        (DeckVersion as GohanMasenko)?.BuffFromPlay(gain);
    }

    private void BuffFromPlay(int extraDamage)
    {
        BonusDamage += extraDamage;
    }

    private void UpdateDamageVars()
    {
        var timidUpgrade = IsUpgraded ? GohanBalance.MasenkoTimidDamageUpgrade : 0;
        var awakenedUpgrade = IsUpgraded ? GohanBalance.MasenkoAwakenedDamageUpgrade : 0;
        DynamicVars[TimidDamageKey].BaseValue = GohanBalance.MasenkoTimidDamage + timidUpgrade + _bonusDamage;
        DynamicVars[AwakenedDamageKey].BaseValue = GohanBalance.MasenkoAwakenedDamage + awakenedUpgrade + _bonusDamage;
    }
}
