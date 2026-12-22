using GohanMod.GohanCode.Cards.Status;
using GohanMod.GohanCode.Cards.Token;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace GohanMod.GohanCode.Cards;

/// <summary>
/// 「害怕」状态牌的统一生成、消耗与转化辅助。
/// </summary>
public static class GohanFearHelper
{
    // 击杀最后一个敌人后出牌还在结算，IsInProgress 仍为真；这时生成牌会进不了牌堆却照样触发生成钩子。
    private static bool CombatEnding => CombatManager.Instance.IsOverOrEnding;

    public static async Task AddFearAsync(
        Player owner,
        PileType pileType,
        int count = 1,
        CardPilePosition? position = null)
    {
        if (owner == null || count <= 0 || !owner.Creature.IsAlive || CombatEnding)
        {
            return;
        }

        var resolvedPosition = position ?? (pileType == PileType.Draw
            ? CardPilePosition.Random
            : CardPilePosition.Bottom);

        await CardPileCmd.AddToCombatAndPreview<GohanFear>(
            owner.Creature,
            pileType,
            count,
            owner,
            resolvedPosition);
        Presentation.GohanCombatPresentation.OnFearGained(owner.Creature);
    }

    public static int CountFearInHand(Player owner)
    {
        if (owner?.PlayerCombatState == null)
        {
            return 0;
        }

        return PileType.Hand.GetPile(owner).Cards.Count(static c => c is GohanFear);
    }

    public static int CountFearInCombatPiles(Player owner)
    {
        if (owner?.PlayerCombatState == null)
        {
            return 0;
        }

        return PileType.Hand.GetPile(owner).Cards.Count(static c => c is GohanFear)
            + PileType.Draw.GetPile(owner).Cards.Count(static c => c is GohanFear)
            + PileType.Discard.GetPile(owner).Cards.Count(static c => c is GohanFear);
    }

    public static async Task<int> ExhaustAllFearFromHandAsync(PlayerChoiceContext choiceContext, Player owner)
    {
        if (owner == null || !owner.Creature.IsAlive || CombatEnding)
        {
            return 0;
        }

        var fears = PileType.Hand.GetPile(owner).Cards.Where(static c => c is GohanFear).ToList();
        return await ExhaustCardsAsync(choiceContext, owner, fears);
    }

    /// <summary>
    /// 按手牌 → 抽牌堆 → 弃牌堆的确定性顺序消耗这三个牌堆里的所有「害怕」。
    /// </summary>
    public static async Task<int> ExhaustAllFearFromCombatPilesAsync(PlayerChoiceContext choiceContext, Player owner)
    {
        if (owner?.PlayerCombatState == null || !owner.Creature.IsAlive || CombatEnding)
        {
            return 0;
        }

        var fears = new List<CardModel>();
        fears.AddRange(PileType.Hand.GetPile(owner).Cards.Where(static c => c is GohanFear));
        fears.AddRange(PileType.Draw.GetPile(owner).Cards.Where(static c => c is GohanFear));
        fears.AddRange(PileType.Discard.GetPile(owner).Cards.Where(static c => c is GohanFear));
        return await ExhaustCardsAsync(choiceContext, owner, fears);
    }

    public static async Task<int> ExhaustFearFromHandAsync(
        PlayerChoiceContext choiceContext,
        Player owner,
        int maxCount,
        bool optional = false,
        CardModel source = null)
    {
        if (owner == null || maxCount <= 0 || !owner.Creature.IsAlive || CombatEnding)
        {
            return 0;
        }

        var handFears = PileType.Hand.GetPile(owner).Cards.Where(static c => c is GohanFear).ToList();
        if (handFears.Count == 0)
        {
            return 0;
        }

        var limit = Math.Min(maxCount, handFears.Count);
        if (!optional)
        {
            // 「害怕」张张完全同质且不可升级，强制消耗时按手牌确定性顺序直接消耗，避免多余弹窗。
            return await ExhaustCardsAsync(choiceContext, owner, handFears.Take(limit));
        }

        var selected = (await CardSelectCmd.FromHand(
            choiceContext,
            owner,
            new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 0, limit),
            static c => c is GohanFear,
            source)).ToList();

        return await ExhaustCardsAsync(choiceContext, owner, selected);
    }

    public static async Task<int> TransformFearInHandToCourageAsync(Player owner, int maxCount = int.MaxValue)
    {
        var combatState = owner?.Creature.CombatState;
        if (combatState == null || maxCount <= 0 || !owner.Creature.IsAlive || CombatEnding)
        {
            return 0;
        }

        var fears = PileType.Hand.GetPile(owner).Cards
            .Where(static c => c is GohanFear)
            .Take(maxCount)
            .ToList();
        if (fears.Count == 0)
        {
            return 0;
        }

        // 引擎边记索引边移除原牌，倒序交过去勇气才落回各自原来的位置。
        var transformations = Enumerable.Reverse(fears)
            .Select(f => new CardTransformation(f, combatState.CreateCard<GohanCourage>(owner)))
            .ToList();
        var results = await CardCmd.Transform(transformations, null);
        return results.Count(static r => r.success);
    }

    /// <summary>
    /// 三个牌堆所有「害怕」变成「勇气」：抽牌堆和弃牌堆里的直接消耗并在手牌生成等量勇气，手牌里的就地转化。
    /// </summary>
    public static async Task<int> TransformAllFearInCombatPilesToCourageAsync(PlayerChoiceContext choiceContext, Player owner)
    {
        var combatState = owner?.Creature.CombatState;
        if (combatState == null || !owner.Creature.IsAlive || CombatEnding)
        {
            return 0;
        }

        var nonHandFears = new List<CardModel>();
        nonHandFears.AddRange(PileType.Draw.GetPile(owner).Cards.Where(static c => c is GohanFear));
        nonHandFears.AddRange(PileType.Discard.GetPile(owner).Cards.Where(static c => c is GohanFear));
        var exhaustedNonHand = await ExhaustCardsAsync(choiceContext, owner, nonHandFears);

        var transformedHand = await TransformFearInHandToCourageAsync(owner);

        if (exhaustedNonHand > 0 && owner.Creature.IsAlive && !CombatEnding)
        {
            var generated = new List<CardModel>(exhaustedNonHand);
            for (var i = 0; i < exhaustedNonHand; i++)
            {
                generated.Add(combatState.CreateCard<GohanCourage>(owner));
            }

            await CardPileCmd.AddGeneratedCardsToCombat(generated, PileType.Hand, owner);
        }

        return transformedHand + exhaustedNonHand;
    }

    private static async Task<int> ExhaustCardsAsync(
        PlayerChoiceContext choiceContext,
        Player owner,
        IEnumerable<CardModel> cards)
    {
        var exhausted = 0;
        foreach (var card in cards)
        {
            if (!owner.Creature.IsAlive || CombatEnding)
            {
                break;
            }

            if (await CardCmd.Exhaust(choiceContext, card) != null)
            {
                exhausted++;
            }
        }

        return exhausted;
    }
}
