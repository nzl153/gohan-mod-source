using BaseLib.Abstracts;
using GohanMod.GohanCode.Cards.Token;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Powers;

/// <summary>
/// 悟天守护（照原版 Osty 的 <see cref="DieForYouPower"/>）：
/// 1) 替主人悟饭承接未被格挡的受加成攻击伤害（溢出伤害由引擎自动传导给悟饭）；
/// 2) 每回合抽牌前发放「悟天攻击」；
/// 3) 悟天阵亡后标记本场不可再召唤，并给存活悟饭狂暴；悟饭阵亡时随同退场。
/// </summary>
public sealed class GotenGuardPower : CustomPowerModel
{
    private const string RageGainKey = "RageGain";

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override bool ShouldPlayVfx => false;

    public override string CustomPackedIconPath =>
        GohanAssets.PowerIconOrFallback("goten_guard", ModelDb.Power<DieForYouPower>().PackedIconPath);

    public override string CustomBigIconPath =>
        GohanAssets.PowerBigIconOrFallback("goten_guard", ModelDb.Power<DieForYouPower>().ResolvedBigIconPath);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(RageGainKey, GohanBalance.GotenDeathRageGain),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<GohanRagePower>(),
    ];

    public override Creature ModifyUnblockedDamageTarget(
        Creature target,
        decimal amount,
        ValueProp props,
        Creature dealer)
    {
        if (target != Owner.PetOwner?.Creature || Owner.IsDead || !props.IsPoweredAttack())
        {
            return target;
        }

        return Owner;
    }

    public override bool ShouldAllowHitting(Creature creature) => creature.IsAlive;

    public override async Task BeforeHandDraw(
        Player player,
        PlayerChoiceContext choiceContext,
        ICombatState combatState)
    {
        if (player != Owner.PetOwner
            || !Owner.IsAlive
            || !player.Creature.IsAlive
            || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        Flash();
        var extraCount = 0;
        if (player.Creature.GetPower<KnowledgeIsPowerPower>() is { } kip)
        {
            extraCount = kip.Amount * GohanBalance.KnowledgeIsPowerExtraGotenAttacks;
        }

        var count = GohanBalance.GotenAttackCardsPerTurn + extraCount;
        var cards = new List<CardModel>(count);
        for (var i = 0; i < count; i++)
        {
            cards.Add(combatState.CreateCard<GohanGotenAttack>(player));
        }

        await CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Hand, player);
    }

#if STS2_V113
    public override async Task AfterDeath(
        PlayerChoiceContext choiceContext,
        Creature creature,
        CardModel source,
        bool wasRemovalPrevented,
        float deathAnimLength)
#else
    public override async Task AfterDeath(
        PlayerChoiceContext choiceContext,
        Creature creature,
        bool wasRemovalPrevented,
        float deathAnimLength)
#endif
    {
        if (wasRemovalPrevented)
        {
            return;
        }

        var gohan = Owner.PetOwner?.Creature;
        if (gohan == null)
        {
            return;
        }

        if (creature == Owner)
        {
            PotentialTrackerPower.MarkGotenDied(gohan);
            if (gohan.IsAlive && CombatManager.Instance.IsInProgress)
            {
                await GohanRagePower.AddAsync(choiceContext, gohan, GohanBalance.GotenDeathRageGain);
            }

            return;
        }

        // 悟饭阵亡时，照原版 Osty 一起退场（不加狂暴）。
        if (creature == gohan && Owner.IsAlive)
        {
            await CreatureCmd.Kill(Owner, force: true);
        }
    }
}
