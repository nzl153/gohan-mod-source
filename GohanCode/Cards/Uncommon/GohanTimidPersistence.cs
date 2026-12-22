using BaseLib.Utils;
using GohanMod.GohanCode.Cards.Status;
using GohanMod.GohanCode.Cards.Token;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanTimidPersistence()
    : GohanCard(GohanBalance.TimidPersistenceCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    private const string TransformCountKey = "TransformCount";

    protected override string ArtName => "gohan_timid_persistence";
    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(GohanBalance.TimidPersistenceBlock, ValueProp.Move),
        new DynamicVar(TransformCountKey, GohanBalance.TimidPersistenceTransformCount),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromCard<GohanFear>(),
        HoverTipFactory.FromCard<GohanCourage>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CommonActions.CardBlock(this, cardPlay);
        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await GohanFearHelper.TransformFearInHandToCourageAsync(Owner, DynamicVars[TransformCountKey].IntValue);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(GohanBalance.TimidPersistenceUpgradeBlockBonus);
    }
}
