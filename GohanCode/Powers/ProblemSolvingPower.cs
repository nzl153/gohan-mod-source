using BaseLib.Abstracts;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace GohanMod.GohanCode.Powers;

/// <summary>
/// 战后学习的「解题思路」：本场第一张实际付费打出、耗能至少 2 的牌少 1 费，打完抽 1 张，只一次。
/// 减费走 Late 钩子，排在学识线等普通减费之后，看的是当前实际耗能；X 费牌引擎不走全局钩子，天然不参与。
/// 只在 SpendResources 付费时认领：浏览、弃置、消耗、取消出牌都不会扣次数，复制和重放不付费也不会触发。
/// </summary>
public sealed class ProblemSolvingPower : CustomPowerModel
{
    private sealed class SolveData
    {
        public bool Probing;
        public CardModel Armed;
        public CardModel Solved;
    }

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("problem_solving");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("problem_solving");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("MinCost", GohanBalance.GrowthBonusSolveMinCost),
        new DynamicVar("Reduction", GohanBalance.GrowthBonusSolveCostReduction),
        new CardsVar(GohanBalance.GrowthBonusSolveDraw),
    ];

    protected override object InitInternalData() => new SolveData();

    public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        var data = GetInternalData<SolveData>();
        if (data.Probing || data.Solved != null || card.Owner?.Creature != Owner
            || originalCost < GohanBalance.GrowthBonusSolveMinCost)
        {
            return false;
        }

        modifiedCost = originalCost - GohanBalance.GrowthBonusSolveCostReduction;
        return true;
    }

    // 付费前去掉自己的减免算一次原价，记下这张牌；随后的 AfterEnergySpent 就是它真的付了降价后的费用。
    private void ArmBeforeSpend(CardModel card)
    {
        var data = GetInternalData<SolveData>();
        if (data.Solved != null)
        {
            return;
        }

        data.Probing = true;
        var cost = card.EnergyCost.GetWithModifiers(CostModifiers.All);
        data.Probing = false;
        data.Armed = cost >= GohanBalance.GrowthBonusSolveMinCost ? card : null;
    }

    public override Task AfterEnergySpent(CardModel card, int amount)
    {
        var data = GetInternalData<SolveData>();
        if (data.Solved == null && data.Armed == card)
        {
            data.Solved = card;
            Flash();
        }

        data.Armed = null;
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var data = GetInternalData<SolveData>();
        if (data.Solved == null || cardPlay.Card != data.Solved || !cardPlay.IsFirstInSeries || cardPlay.IsAutoPlay)
        {
            return;
        }

        await CardPileCmd.Draw(choiceContext, GohanBalance.GrowthBonusSolveDraw, Owner.Player);
        await PowerCmd.Remove(this);
    }

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.SpendResources))]
    internal static class SpendResourcesPatch
    {
        [HarmonyPrefix]
        private static void Prefix(CardModel __instance) =>
            __instance.Owner.Creature.GetPower<ProblemSolvingPower>()?.ArmBeforeSpend(__instance);
    }
}
