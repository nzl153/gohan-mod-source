using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Uncommon;

/// <summary>先处理空抽牌堆，再取顶牌并走联机选牌。</summary>
public class GohanSenseKi()
    : GohanCard(GohanBalance.SenseKiCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override string ArtName => "gohan_sense_ki";
    protected override string PlaceholderArtName => "gohan_full_concentration";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(GohanBalance.SenseKiLookCount),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CardPileCmd.ShuffleIfNecessary(choiceContext, Owner);
        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        var lookCount = DynamicVars.Cards.IntValue;
        var drawPile = PileType.Draw.GetPile(Owner);
        var topCards = drawPile.Cards.Take(lookCount).ToList();
        if (topCards.Count == 0)
        {
            return;
        }

        var chosen = await CardSelectCmd.FromSimpleGrid(
            choiceContext,
            topCards,
            Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, GohanBalance.SenseKiPickCount));

        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        // 选牌时其他玩家的队列仍在跑，候选可能已被移走，只处理还在抽牌堆里的
        await CardPileCmd.Add(chosen.Where(drawPile.Cards.Contains).ToList(), PileType.Hand);

        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        var toDiscard = topCards.Except(chosen).Where(drawPile.Cards.Contains).ToList();
        if (toDiscard.Count > 0)
        {
            await CardCmd.Discard(choiceContext, toDiscard);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(GohanBalance.SenseKiUpgradeLookBonus);
    }
}
