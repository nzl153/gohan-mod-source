using Godot;
using GohanMod.GohanCode.Cards.Token;
using GohanMod.GohanCode.Forms;
using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace GohanMod.GohanCode.Pets;

/// <summary>召唤和预览共用这里的血量、超赛和伤害计算。基础值与学识系数在 GohanBalance 的能力段。</summary>
public static class GotenSummonHelper
{
    private static readonly Vector2 OffsetFromGohan = new(190f, -75f);

    public static int CalculateGotenHp(Player player) =>
        GohanBalance.GotenBaseHp
        + GohanGrowth.GetStudy(player) * GohanBalance.GotenHpStudyNumerator / GohanBalance.GotenHpStudyDenominator;

    public static bool IsSuperSaiyanByStudy(Player player) =>
        GohanGrowth.GetStudy(player) >= GohanBalance.GotenSuperSaiyanStudyThreshold;

    public static int CalculateGotenAttackDamage(Player player, bool isSuperSaiyan)
    {
        var baseDamage = GohanBalance.GotenAttackBaseDamage
            + GohanGrowth.GetStudy(player) / GohanBalance.GotenAttackStudyDivisor;
        return isSuperSaiyan ? baseDamage * GohanBalance.GotenSuperSaiyanAttackMultiplier : baseDamage;
    }

    public static async Task<Creature> SummonAsync(
        PlayerChoiceContext choiceContext,
        Player summoner,
        CardModel sourceCard)
    {
        var combatState = summoner?.Creature.CombatState;
        if (combatState == null
            || !CombatManager.Instance.IsInProgress
            || !summoner.Creature.IsAlive
            || GohanFormState.IsGotenPresent(summoner.Creature)
            || GohanFormState.HasGotenDiedThisCombat(summoner.Creature))
        {
            return null;
        }

        var hp = CalculateGotenHp(summoner);
        var isSuperSaiyan = IsSuperSaiyanByStudy(summoner);

        var monster = (GotenPet)ModelDb.Monster<GotenPet>().ToMutable();
        var goten = combatState.CreateCreature(monster, summoner.Creature.Side, null);
        // 在 AddPet 实例化视觉节点之前先写入最大/当前生命，既能让 CreateCustomVisuals 直接按血量选普通/超赛立绘，
        // 也避免调用 CreatureCmd.Heal（悟天不可回血）。
        goten.SetMaxHpInternal(hp);
        goten.SetCurrentHpInternal(hp);

        await PlayerCmd.AddPet(goten, summoner);
        await PowerCmd.Apply<GotenGuardPower>(choiceContext, goten, 1m, summoner.Creature, sourceCard);
        if (isSuperSaiyan)
        {
            await PowerCmd.Apply<GotenSuperSaiyanPower>(choiceContext, goten, 1m, summoner.Creature, sourceCard);
        }

        SetupVisualNode(summoner, goten);

        // 召唤当回合立刻给 1 张「悟天攻击」，之后每回合抽牌前由 GotenGuardPower 照常发放。
        if (summoner.Creature.IsAlive && goten.IsAlive && CombatManager.Instance.IsInProgress)
        {
            var attackCard = combatState.CreateCard<GohanGotenAttack>(summoner);
            await CardPileCmd.AddGeneratedCardToCombat(attackCard, PileType.Hand, summoner);
        }

        return goten;
    }

    private static void SetupVisualNode(Player summoner, Creature goten)
    {
        var room = NCombatRoom.Instance;
        var gotenNode = room?.GetCreatureNode(goten);
        if (gotenNode == null)
        {
            return;
        }

        gotenNode.TrackBlockStatus(summoner.Creature);
#if STS2_V113
        gotenNode.SetIsInteractable(true, changeVisibilityImmediately: true);
#else
        gotenNode.ToggleIsInteractable(true);
#endif

        var gohanNode = room.GetCreatureNode(summoner.Creature);
        if (gohanNode != null && LocalContext.IsMe(summoner))
        {
            // 和亡灵契约师的奥斯提一样站在悟饭右上方。
            gotenNode.Position = gohanNode.Position + new Vector2(gohanNode.Hitbox.Size.X * 0.5f, 0f) + OffsetFromGohan;
        }

        // 原版只在转身那一刻翻已有的宠物；悟饭已经转向左边后才召唤的悟天要补翻一次。
        if (summoner.Creature.GetPower<SurroundedPower>() is { Facing: SurroundedPower.Direction.Left }
            && gotenNode.Body is { } body && body.Scale.X > 0f)
        {
            body.Scale *= new Vector2(-1f, 1f);
        }

        GohanMod.GohanCode.Presentation.GotenPresenter.Attach(gotenNode, goten);
        if (GotenPet.FindSprite(gotenNode) is { } gotenSprite)
        {
            var presenter = GohanMod.GohanCode.Presentation.GotenPresenter.Find(gotenNode);
            GohanMod.GohanCode.Fx.GohanStoryFx.GotenDrop(gotenNode.Visuals, gotenSprite, gotenSprite.Position,
                () => { if (GodotObject.IsInstanceValid(presenter)) presenter.StartBreathing(); });
            GohanMod.GohanCode.Presentation.GohanSfx.Play(gotenNode.Visuals, "goten_land", -6f, 0.28f);
        }

        gotenNode.Modulate = new Color(1f, 1f, 1f, 0f);
        var tween = gotenNode.CreateTween();
        tween.TweenProperty(gotenNode, "modulate:a", 1f, 0.3);
    }
}
