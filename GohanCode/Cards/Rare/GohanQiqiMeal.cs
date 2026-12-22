using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Rare;

/// <summary>回血牌禁用战斗内随机生成。</summary>
public class GohanQiqiMeal()
    : GohanCard(GohanBalance.QiqiMealCost, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    private const string RegenPowerKey = nameof(GohanQiqiMealPower);

    protected override string ArtName => "gohan_qiqi_meal";
    public override bool CanBeGeneratedInCombat => false;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<GohanQiqiMealPower>(GohanBalance.QiqiMealRegen),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<GohanQiqiMealPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<GohanQiqiMealPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[RegenPowerKey].BaseValue,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        AddKeyword(CardKeyword.Retain);
    }
}
