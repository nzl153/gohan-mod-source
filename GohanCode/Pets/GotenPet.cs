using BaseLib.Abstracts;
using BaseLib.Extensions;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace GohanMod.GohanCode.Pets;

/// <summary>
/// 孙悟天（野比饭专属召唤随从，参照原版亡灵契约师的 Osty 机制）：
/// 无自身回合行动；通过 <see cref="Powers.GotenGuardPower"/> 替悟饭挡伤害并每回合发「悟天攻击」。
/// 登场时按生命值选择普通或超级赛亚人立绘。
/// </summary>
public sealed class GotenPet : CustomMonsterModel
{
    private const float TargetDisplayHeight = 230f;
    public const string SpriteName = "GotenSprite";

    public static Sprite2D FindSprite(NCreature node) =>
        node?.Visuals?.GetNodeOrNull<Node2D>("%Visuals")?.GetNodeOrNull<Sprite2D>(SpriteName);

    public override int MinInitialHp => 1;
    public override int MaxInitialHp => 1;
    public override bool HasDeathSfx => false;
    public override bool ShouldShowInCompendium => false;

#if STS2_V113
    public override bool IsInteractable => true;
#endif

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var idle = new MoveState("NOTHING_MOVE", static _ => Task.CompletedTask);
        idle.FollowUpState = idle;
        return new MonsterMoveStateMachine([idle], idle);
    }

    public override NCreatureVisuals CreateCustomVisuals()
    {
        var isSuperSaiyan = IsMutable
            && (Creature.PetOwner != null
                ? GotenSummonHelper.IsSuperSaiyanByStudy(Creature.PetOwner)
                : Creature.MaxHp >= GohanBalance.GotenBaseHp
                    + GohanBalance.GotenSuperSaiyanStudyThreshold * GohanBalance.GotenHpStudyNumerator / GohanBalance.GotenHpStudyDenominator);
        var texture = LoadStandTexture(isSuperSaiyan);

        var visuals = new NCreatureVisuals { Name = "GotenVisual" };

        // 原版包围转身翻的是 %Visuals 的缩放；立绘放在它下面，呼吸和落地动画改立绘自己的缩放就不会把转身盖掉。
        var body = new Node2D();
        visuals.AddUnique(body, "Visuals");

        var sprite = new Sprite2D { Name = SpriteName, ZIndex = 0 };
        if (texture != null)
        {
            sprite.Texture = texture;
            var size = texture.GetSize();
            var scale = size.Y > 0f ? TargetDisplayHeight / size.Y : 0.36f;
            sprite.Scale = new Vector2(scale, scale);
            sprite.Position = new Vector2(0f, -TargetDisplayHeight * 0.5f);
        }

        body.AddChild(sprite);

        var bounds = new Control
        {
            Position = new Vector2(-90f, -235f),
            Size = new Vector2(180f, 235f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        visuals.AddUnique(bounds, "Bounds");

        var centerPos = new Marker2D { Position = new Vector2(0f, -115f) };
        visuals.AddUnique(centerPos, "CenterPos");

        var intentPos = new Marker2D { Position = new Vector2(0f, -262f) };
        visuals.AddUnique(intentPos, "IntentPos");

        return visuals;
    }

    private static Texture2D LoadStandTexture(bool isSuperSaiyan)
    {
        if (isSuperSaiyan && ResourceLoader.Exists(GohanAssets.GotenSuperSaiyanStand))
        {
            return ResourceLoader.Load<Texture2D>(GohanAssets.GotenSuperSaiyanStand);
        }

        if (ResourceLoader.Exists(GohanAssets.GotenStand))
        {
            return ResourceLoader.Load<Texture2D>(GohanAssets.GotenStand);
        }

        return ResourceLoader.Exists(GohanAssets.NamekStand)
            ? ResourceLoader.Load<Texture2D>(GohanAssets.NamekStand)
            : null;
    }
}
