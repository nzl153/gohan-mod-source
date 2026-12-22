using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanProtectMyFriends()
    : GohanCard(GohanBalance.ProtectMyFriendsCost, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    private const string PotentialKey = "Potential";
    private const string LimitKey = "Limit";

    protected override string ArtName => "gohan_protect_my_friends";
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<ProtectMyFriendsPower>(PotentialKey, GohanBalance.ProtectMyFriendsPotential),
        new DynamicVar(LimitKey, GohanBalance.ProtectMyFriendsPerTurnLimit),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<ProtectMyFriendsPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[PotentialKey].BaseValue,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(GohanBalance.ProtectMyFriendsUpgradeCost - GohanBalance.ProtectMyFriendsCost);
    }
}
