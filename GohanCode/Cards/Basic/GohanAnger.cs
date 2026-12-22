using BaseLib.Abstracts;
using GohanMod.GohanCode.Cards.Ancient;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace GohanMod.GohanCode.Cards.Basic;

/// <summary>奥罗巴斯的远古之牙通过 ITranscendenceCard 将此牌替换为「绝对不饶恕你」。</summary>
public class GohanAnger() : GohanCard(GohanBalance.AngerCost, CardType.Skill, CardRarity.Basic, TargetType.Self), ITranscendenceCard
{
    private const string PotentialKey = "Potential";

    protected override string ArtName => "gohan_anger";

    public CardModel GetTranscendenceTransformedCard() => ModelDb.Card<GohanNeverForgive>();

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<PotentialPower>(PotentialKey, GohanBalance.AngerPotentialGain),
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
        DynamicVars[PotentialKey].UpgradeValueBy(GohanBalance.AngerUpgradePotentialBonus);
    }
}
