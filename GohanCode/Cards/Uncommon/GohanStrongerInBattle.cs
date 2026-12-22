using GohanMod.GohanCode.Cards.Status;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanStrongerInBattle()
    : GohanCard(GohanBalance.StrongerInBattleCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    private const string FearBonusKey = "FearBonus";

    protected override string ArtName => "gohan_stronger_in_battle";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<StrengthPower>(GohanBalance.StrongerInBattleBaseTempStrength),
        new DynamicVar(FearBonusKey, GohanBalance.StrongerInBattleFearBonusTempStrength),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromCard<GohanFear>(),
        HoverTipFactory.FromKeyword(CardKeyword.Exhaust),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var exhausted = await GohanFearHelper.ExhaustAllFearFromHandAsync(choiceContext, Owner);
        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        var totalStrength = DynamicVars.Strength.BaseValue + exhausted * DynamicVars[FearBonusKey].BaseValue;
        await PowerCmd.Apply<GohanTemporaryStrengthPower>(
            choiceContext,
            Owner.Creature,
            totalStrength,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(GohanBalance.StrongerInBattleUpgradeCost - GohanBalance.StrongerInBattleCost);
    }
}
