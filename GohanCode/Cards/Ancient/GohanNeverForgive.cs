using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Ancient;

/// <summary>奥罗巴斯的远古之牙通过 ITranscendenceCard 将「愤怒」替换为此牌。</summary>
public class GohanNeverForgive() : GohanCard(GohanBalance.NeverForgiveCost, CardType.Skill, CardRarity.Ancient, TargetType.Self)
{
    private const string PotentialKey = "Potential";

    protected override string ArtName => "gohan_never_forgive";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<PotentialPower>(PotentialKey, GohanBalance.NeverForgivePotentialGain),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PotentialPower.AddAsync(choiceContext, Owner.Creature, DynamicVars[PotentialKey].IntValue, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[PotentialKey].UpgradeValueBy(GohanBalance.NeverForgiveUpgradePotentialBonus);
    }
}
