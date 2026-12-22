using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Common;

public class GohanLetGo() : GohanCard(GohanBalance.LetGoCost, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    private const string PotentialCostKey = "PotentialCost";
    private const string ExhaustCountKey = "ExhaustCount";

    protected override string ArtName => "gohan_let_go";

    public override int ExplicitRequiredPotential => DynamicVars[PotentialCostKey].IntValue;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(PotentialCostKey, GohanBalance.LetGoPotentialCost),
        new DynamicVar(ExhaustCountKey, GohanBalance.LetGoExhaustCount),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromKeyword(CardKeyword.Exhaust),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PotentialPower.SpendAsync(choiceContext, Owner.Creature, DynamicVars[PotentialCostKey].IntValue, this);
        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        var maxCount = DynamicVars[ExhaustCountKey].IntValue;
        var minCount = IsUpgraded ? 0 : maxCount;
        var selected = (await CardSelectCmd.FromHand(
            choiceContext,
            Owner,
            new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, minCount, maxCount),
            null,
            this)).ToList();

        foreach (var card in selected)
        {
            if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
            {
                break;
            }

            await CardCmd.Exhaust(choiceContext, card);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars[ExhaustCountKey].UpgradeValueBy(
            GohanBalance.LetGoUpgradeMaxExhaustCount - GohanBalance.LetGoExhaustCount);
    }
}
