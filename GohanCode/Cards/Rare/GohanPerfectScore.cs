using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace GohanMod.GohanCode.Cards.Rare;

public class GohanPerfectScore()
    : GohanCard(GohanBalance.PerfectScoreCost, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override string ArtName => "gohan_perfect_score";

    public override IEnumerable<CardKeyword> CanonicalKeywords =>
    [
        CardKeyword.Exhaust,
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<WeakPower>(GohanBalance.PerfectScoreWeak),
        new DynamicVar("StudyPerKill", GohanBalance.PerfectScoreStudyPerKill),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<WeakPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var enemies = CombatState?.HittableEnemies.Where(static e => e.IsAlive).ToList();
        if (enemies is { Count: > 0 })
        {
            await PowerCmd.Apply<WeakPower>(
                choiceContext,
                enemies,
                DynamicVars["WeakPower"].BaseValue,
                Owner.Creature,
                this);
        }

        if (Owner.Creature.IsAlive
            && CombatManager.Instance.IsInProgress
            && !PotentialTrackerPower.HasTriggeredPerfectScoreThisCombat(Owner.Creature))
        {
            await PowerCmd.Apply<PerfectScorePower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["WeakPower"].UpgradeValueBy(GohanBalance.PerfectScoreUpgradeWeakBonus);
    }
}
