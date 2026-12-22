using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace GohanMod.GohanCode.Cards.Common;

public class GohanDoHomework()
    : GohanDualCard(GohanBalance.DoHomeworkCost, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    private const string StudyThresholdKey = "StudyThreshold";
    private const string BonusDrawKey = "BonusDraw";
    private const string AwakenedStrengthKey = "AwakenedStrength";

    protected override string ArtName => "gohan_do_homework";

    protected override bool ShouldGlowGoldInternal =>
        GohanCardRules.ResolveDualStance(Owner) == GohanStance.Timid
        && GohanGrowth.GetStudy(Owner) >= DynamicVars[StudyThresholdKey].IntValue;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(GohanBalance.DoHomeworkTimidDraw),
        new DynamicVar(StudyThresholdKey, GohanBalance.DoHomeworkStudyThreshold),
        new CardsVar(BonusDrawKey, GohanBalance.DoHomeworkBonusDraw),
        new GohanScalingVar(
            AwakenedStrengthKey,
            GohanBalance.DoHomeworkAwakenedTempStrength,
            static card => GohanGrowth.GetTrain(card.Owner) / GohanBalance.DoHomeworkTrainDivisor),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromKeyword(CardKeyword.Exhaust),
        HoverTipFactory.FromPower<StrengthPower>(),
    ];

    protected override async Task OnPlayTimid(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var drawCount = DynamicVars.Cards.BaseValue;
        if (GohanGrowth.GetStudy(Owner) >= DynamicVars[StudyThresholdKey].IntValue)
        {
            drawCount += DynamicVars[BonusDrawKey].BaseValue;
        }

        await CardPileCmd.Draw(choiceContext, drawCount, Owner);
    }

    protected override async Task OnPlayAwakened(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var chosen = (await CardSelectCmd.FromHand(
            choiceContext,
            Owner,
            new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, GohanBalance.DoHomeworkAwakenedExhaustCount),
            null,
            this)).FirstOrDefault();

        if (chosen != null)
        {
            await CardCmd.Exhaust(choiceContext, chosen);
        }

        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        var strength = ((GohanScalingVar)DynamicVars[AwakenedStrengthKey]).Calculate(this);
        await PowerCmd.Apply<GohanTemporaryStrengthPower>(
            choiceContext,
            Owner.Creature,
            strength,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(GohanBalance.DoHomeworkTimidDrawUpgrade);
        DynamicVars[AwakenedStrengthKey].UpgradeValueBy(GohanBalance.DoHomeworkAwakenedTempStrengthUpgrade);
    }
}
