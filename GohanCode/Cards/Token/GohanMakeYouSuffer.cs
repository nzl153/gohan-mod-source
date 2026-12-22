using BaseLib.Utils;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Token;

/// <summary>沙鲁期潜力爆发变身超二时发放。</summary>
public class GohanMakeYouSuffer() : GohanCard(GohanBalance.MakeYouSufferCost, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy)
{
    private const string TormentKey = "Torment";

    protected override string ArtName => "gohan_make_you_suffer";
    protected override string PlaceholderArtName => "gohan_angry_headbutt";

    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(GohanBalance.MakeYouSufferDamage, ValueProp.Move),
        new PowerVar<TormentPower>(TormentKey, GohanBalance.MakeYouSufferBonusPercent),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<TormentPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Target == null)
        {
            return;
        }

        await CommonActions.CardAttack(this, cardPlay).Execute(choiceContext);

        if (cardPlay.Target.IsAlive && CombatManager.Instance.IsInProgress)
        {
            await PowerCmd.Apply<TormentPower>(
                choiceContext,
                cardPlay.Target,
                DynamicVars[TormentKey].IntValue,
                Owner.Creature,
                this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars[TormentKey].UpgradeValueBy(GohanBalance.MakeYouSufferUpgradeBonusPercent);
    }
}
