using GohanMod.GohanCode.Cards.Status;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanHoldOn()
    : GohanCard(GohanBalance.HoldOnCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    private const string FearCountKey = "FearCount";

    protected override string ArtName => "gohan_piccolos_cape";
    public override bool CanBeGeneratedInCombat => false;

    public override IEnumerable<CardKeyword> CanonicalKeywords =>
    [
        CardKeyword.Exhaust,
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HealVar(GohanBalance.HoldOnHeal),
        new DynamicVar(FearCountKey, GohanBalance.HoldOnFearCount),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromCard<GohanFear>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);
        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await GohanFearHelper.AddFearAsync(Owner, PileType.Hand, DynamicVars[FearCountKey].IntValue);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Heal.UpgradeValueBy(GohanBalance.HoldOnUpgradeHealBonus);
    }
}
