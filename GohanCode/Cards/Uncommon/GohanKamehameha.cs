using GohanMod.GohanCode.Growth;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanKamehameha()
    : GohanCard(GohanBalance.KamehamehaCost, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override string ArtName => "gohan_kamehameha";

    // 成年由战后成长结算，战斗中不会变，出牌排队时目标类型不会中途切换。
    private bool IsAdult => IsMutable && Owner != null && GohanGrowth.GetAge(Owner) >= GohanAge.Adult;

    public override TargetType TargetType => IsAdult ? TargetType.AllEnemies : TargetType.AnyEnemy;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(GohanBalance.KamehamehaDamage, ValueProp.Move),
    ];

    protected override void AddExtraArgsToDescription(LocString description)
    {
        description.Add("IsAdult", IsAdult ? 1 : 0);
    }

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var attack = DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay);
        if (IsAdult)
        {
            attack = attack.TargetingAllOpponents(CombatState);
        }
        else if (cardPlay.Target != null)
        {
            attack = attack.Targeting(cardPlay.Target);
        }
        else
        {
            return;
        }

        await attack.WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(GohanBalance.KamehamehaUpgradeDamageBonus);
    }
}
