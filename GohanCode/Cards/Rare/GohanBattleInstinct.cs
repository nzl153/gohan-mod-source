using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Rare;

public class GohanBattleInstinct()
    : GohanCard(GohanBalance.BattleInstinctCost, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    private const string MultiplierKey = "Multiplier";

    protected override string ArtName => "gohan_battle_instinct";

    // StrengthPower 已为 Move 攻击加过一次力量，这里只补上剩余倍率。
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(GohanBalance.BattleInstinctBaseDamage),
        new ExtraDamageVar(GohanBalance.BattleInstinctStrengthMultiplier - 1),
        new IntVar(MultiplierKey, GohanBalance.BattleInstinctStrengthMultiplier),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(
            static (card, _) => card.Owner.Creature.GetPowerAmount<StrengthPower>()),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<StrengthPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Target == null)
        {
            return;
        }

        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.ExtraDamage.UpgradeValueBy(GohanBalance.BattleInstinctUpgradeMultiplierBonus);
        DynamicVars[MultiplierKey].UpgradeValueBy(GohanBalance.BattleInstinctUpgradeMultiplierBonus);
    }
}
