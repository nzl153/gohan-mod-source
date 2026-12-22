using GohanMod.GohanCode.Cards.Status;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Common;

public class GohanHesitation() : GohanCard(GohanBalance.HesitationCost, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    private const string FearCountKey = "FearCount";

    protected override string ArtName => "gohan_hesitation";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new EnergyVar(GohanBalance.HesitationEnergy),
        new CardsVar(GohanBalance.HesitationDraw),
        new DynamicVar(FearCountKey, GohanBalance.HesitationFearCount),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        EnergyHoverTip,
        HoverTipFactory.FromCard<GohanFear>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await GohanFearHelper.AddFearAsync(Owner, PileType.Hand, DynamicVars[FearCountKey].IntValue);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(GohanBalance.HesitationUpgradeDrawBonus);
    }
}
