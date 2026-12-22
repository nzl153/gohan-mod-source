using BaseLib.Utils;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Common;

public class GohanTremblingFist()
    : GohanDualCard(
        GohanBalance.TremblingFistCost,
        CardType.Attack,
        CardRarity.Common,
        timidTarget: TargetType.Self,
        awakenedTarget: TargetType.AnyEnemy)
{
    private const string ExhaustCountKey = "ExhaustCount";

    protected override string ArtName => "gohan_trembling_fist";
    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(GohanBalance.TremblingFistTimidDraw),
        new DynamicVar(ExhaustCountKey, GohanBalance.TremblingFistTimidExhaust),
        new DamageVar(GohanBalance.TremblingFistAwakenedDamage, ValueProp.Move),
        new BlockVar(GohanBalance.TremblingFistAwakenedBlock, ValueProp.Move),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromKeyword(CardKeyword.Exhaust),
    ];

    protected override async Task OnPlayTimid(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        var chosen = (await CardSelectCmd.FromHand(
            choiceContext,
            Owner,
            new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, DynamicVars[ExhaustCountKey].IntValue),
            null,
            this)).FirstOrDefault();

        if (chosen != null)
        {
            await CardCmd.Exhaust(choiceContext, chosen);
        }
    }

    protected override async Task OnPlayAwakened(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = ResolveSingleEnemyTarget(cardPlay.Target);
        if (target != null)
        {
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, cardPlay)
                .Targeting(target)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);
        }

        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await CommonActions.CardBlock(this, cardPlay);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(GohanBalance.TremblingFistUpgradeCost - GohanBalance.TremblingFistCost);
    }
}
