using BaseLib.Utils;
using GohanMod.GohanCode.Cards.Status;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Common;

public class GohanPickUpRock()
    : GohanCard(GohanBalance.PickUpRockCost, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override string ArtName => "gohan_pick_up_rock";
    protected override string PlaceholderArtName => "gohan_rest_and_recover";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(GohanBalance.PickUpRockDamage, ValueProp.Move),
        new CardsVar(GohanBalance.PickUpRockDiscard),
        new PowerVar<WeakPower>(GohanBalance.PickUpRockWeak),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromCard<GohanFear>(),
        HoverTipFactory.FromPower<WeakPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CommonActions.CardAttack(this, cardPlay).Execute(choiceContext);

        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        // 参照官方 DaggerThrow / Survivor：手牌为空时 FromHandForDiscard 直接返回空集，不弹窗。
        var chosen = (await CardSelectCmd.FromHandForDiscard(
            choiceContext,
            Owner,
            new CardSelectorPrefs(CardSelectorPrefs.DiscardSelectionPrompt, DynamicVars.Cards.IntValue),
            null,
            this)).FirstOrDefault();

        if (chosen == null)
        {
            return;
        }

        await CardCmd.Discard(choiceContext, chosen);
        if (chosen is GohanFear && cardPlay.Target is { IsAlive: true } target)
        {
            await PowerCmd.Apply<WeakPower>(choiceContext, target, DynamicVars["WeakPower"].BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(GohanBalance.PickUpRockUpgradeDamageBonus);
    }
}
