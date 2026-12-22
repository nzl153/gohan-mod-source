using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanCalmDown()
    : GohanCard(GohanBalance.CalmDownCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override string ArtName => "gohan_calm_down";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(GohanBalance.CalmDownDraw),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var bonusDraw = DynamicVars.Cards.IntValue;
        var handCount = PileType.Hand.GetPile(Owner).Cards.Count;
        if (handCount > 0)
        {
            var selected = (await CardSelectCmd.FromHandForDiscard(
                choiceContext,
                Owner,
                new CardSelectorPrefs(SelectionScreenPrompt, 0, handCount),
                null,
                this)).ToList();

            if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
            {
                return;
            }

            if (selected.Count > 0)
            {
                await CardCmd.DiscardAndDraw(choiceContext, selected, selected.Count + bonusDraw);
                return;
            }
        }

        // CardCmd.DiscardAndDraw 在弃牌列表为空时会直接返回不抽牌，选 0 张或无手牌时单独走抽牌。
        await CardPileCmd.Draw(choiceContext, bonusDraw, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(GohanBalance.CalmDownUpgradeDrawBonus);
    }
}
