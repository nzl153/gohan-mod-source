using BaseLib.Utils;
using GohanMod.GohanCode.Cards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Future.Cards;

public class GohanFutureCoverRetreat()
    : GohanCard(GohanBalance.FutureCoverRetreatCost, CardType.Skill, CardRarity.Token, TargetType.Self)
{
    private const string ResolveKey = "Resolve";

    protected override string ArtName => "gohan_future_cover_retreat";
    protected override string PlaceholderArtName => "gohan_shield_ally";

    public override bool GainsBlock => true;
    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(GohanBalance.FutureCoverRetreatBlock, ValueProp.Move),
        new PowerVar<ResolvePower>(ResolveKey, GohanBalance.FutureCoverRetreatResolveGain),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<ResolvePower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CommonActions.CardBlock(this, cardPlay);
        if (Owner.Creature.IsAlive && CombatManager.Instance.IsInProgress)
        {
            await ResolvePower.AddAsync(choiceContext, Owner.Creature, DynamicVars[ResolveKey].IntValue, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(GohanBalance.FutureCoverRetreatUpgradeBlockBonus);
    }
}
