using GohanMod.GohanCode.Cards.Status;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanFlashBy()
    : GohanCard(GohanBalance.FlashByCost, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
{
    private const string FearCountKey = "FearCount";

    protected override string ArtName => "gohan_flash_by";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<WeakPower>(GohanBalance.FlashByWeak),
        new DynamicVar(FearCountKey, GohanBalance.FlashByFearCount),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<WeakPower>(),
        HoverTipFactory.FromCard<GohanFear>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var enemies = CombatState?.HittableEnemies.Where(static e => e.IsAlive).ToList();
        if (enemies is { Count: > 0 })
        {
            await PowerCmd.Apply<WeakPower>(choiceContext, enemies, DynamicVars["WeakPower"].BaseValue, Owner.Creature, this);
        }

        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await GohanFearHelper.AddFearAsync(Owner, PileType.Hand, DynamicVars[FearCountKey].IntValue);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(GohanBalance.FlashByUpgradeCost - GohanBalance.FlashByCost);
    }
}
