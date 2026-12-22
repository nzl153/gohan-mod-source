using BaseLib.Abstracts;
using GohanMod.GohanCode.Cards.Token;
using GohanMod.GohanCode.Future;
using GohanMod.GohanCode.Growth;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace GohanMod.GohanCode.Powers;

/// <summary>悲愤攒满时优先在我方回合发牌。敌方回合保留层数，等我方回合抽牌前补发。</summary>
public sealed class GriefPower : CustomPowerModel
{
    private const string ThresholdKey = "Threshold";
    private const string PendingTearsKey = "PendingTears";
    private const string HasPendingTearsKey = "HasPendingTears";

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath =>
        GohanAssets.PowerIconOrFallback("grief", GohanAssets.PowerIcon("potential"));

    public override string CustomBigIconPath =>
        GohanAssets.PowerBigIconOrFallback("grief", GohanAssets.PowerBigIcon("potential"));

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(ThresholdKey, GohanBalance.GriefTearThreshold),
        new DynamicVar(PendingTearsKey, 0m),
        new DynamicVar(HasPendingTearsKey, 0m),
    ];

    public static async Task AddAsync(PlayerChoiceContext choiceContext, Creature target, int amount)
    {
        if (amount <= 0
            || !CombatManager.Instance.IsInProgress
            || !target.IsAlive
            || GohanFuture.IsActive(target)
            || GohanGrowth.GetAge(target.Player) != GohanAge.Cell)
        {
            return;
        }

        await PowerCmd.Apply<GriefPower>(choiceContext, target, amount, target, null);
    }

    public override Task AfterApplied(Creature applier, CardModel cardSource)
    {
        SyncPendingTearsVar();
        return Task.CompletedTask;
    }

    public override async Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext,
        PowerModel power,
        decimal amount,
        Creature applier,
        CardModel cardSource)
    {
        if (power != this)
        {
            return;
        }

        SyncPendingTearsVar();
        if (amount > 0 && CombatState?.CurrentSide == CombatSide.Player)
        {
            await ConvertReadyTearsAsync(choiceContext);
        }
    }

    // 敌方回合攒满的悲愤在此处（我方抽牌之前）统一兑现，不会被满手抽牌挤进弃牌堆。
    public override async Task BeforeHandDraw(
        Player player,
        PlayerChoiceContext choiceContext,
        ICombatState combatState)
    {
        if (player == Owner.Player)
        {
            await ConvertReadyTearsAsync(choiceContext);
        }
    }

    private async Task ConvertReadyTearsAsync(PlayerChoiceContext choiceContext)
    {
        var player = Owner.Player;
        var combatState = CombatState;
        if (player == null
            || combatState == null
            || !Owner.IsAlive
            || !CombatManager.Instance.IsInProgress
            || Amount < GohanBalance.GriefTearThreshold)
        {
            return;
        }

        // 只按手牌空位兑换，剩下的层数留到下次加层或下回合抽牌前再换。
        var count = Math.Min(Amount / GohanBalance.GriefTearThreshold, CardPile.MaxCardsInHand - PileType.Hand.GetPile(player).Cards.Count);
        if (count <= 0)
        {
            return;
        }

        var spent = count * GohanBalance.GriefTearThreshold;
        Flash();
        // 先扣层再发牌；扣到 0 时引擎会移除自身，因此前面已缓存 player 与 combatState。
        await PowerCmd.ModifyAmount(choiceContext, this, -spent, Owner, null);

        for (var i = 0; i < count; i++)
        {
            if (!player.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
            {
                break;
            }

            var tear = combatState.CreateCard<GohanRisingTears>(player);
            await CardPileCmd.AddGeneratedCardToCombat(tear, PileType.Hand, player);
        }
    }

    private void SyncPendingTearsVar()
    {
        var pending = Amount / GohanBalance.GriefTearThreshold;
        DynamicVars[PendingTearsKey].BaseValue = pending;
        DynamicVars[HasPendingTearsKey].BaseValue = pending > 0 ? 1m : 0m;
    }
}
