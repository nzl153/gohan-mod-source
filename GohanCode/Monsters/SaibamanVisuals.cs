using GohanMod.GohanCode.Config;
using Godot;
using GohanMod.GohanCode.Fx;
using GohanMod.GohanCode.Presentation;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;

namespace GohanMod.GohanCode.Monsters;

/// <summary>栽培人的表现：换姿势图 + 补间动作 + 特效。只读状态，不改游戏逻辑。</summary>
public static class SaibamanVisuals
{
    private const string PoseRoot = "res://Gohan/Images/Monsters/saibaman/";

    private static Sprite2D Sprite(Creature creature) =>
        NCombatRoom.Instance?.GetCreatureNode(creature)?.Visuals?.GetNodeOrNull<Sprite2D>("Visuals/StaticModel");

    // 特效挂在战斗房上：怪物自爆死掉、节点被移走时特效还能播完。
    private static Node2D Layer()
    {
        if (NCombatRoom.Instance is not { } room)
        {
            return null;
        }

        if (room.GetNodeOrNull<Node2D>("GohanSaibaFx") is { } layer)
        {
            return layer;
        }

        layer = new Node2D { Name = "GohanSaibaFx", ZIndex = 50 };
        room.AddChild(layer);
        return layer;
    }

    private static void Pose(Sprite2D sprite, string pose)
    {
        var path = PoseRoot + pose + ".png";
        if (ResourceLoader.Exists(path))
        {
            sprite.Texture = ResourceLoader.Load<Texture2D>(path);
        }
    }

    private static Vector2 Center(Sprite2D s) => s.ToGlobal(s.GetRect().GetCenter());
    private static Vector2 Foot(Sprite2D s) => s.ToGlobal(new Vector2(s.GetRect().GetCenter().X, s.GetRect().End.Y));
    private static float Width(Sprite2D s) => s.GetRect().Size.X * s.GlobalScale.X;

    // 站位不同，破土和呼吸错开一点，不整齐划一。
    private static float Stagger(Creature creature) => creature.SlotName switch
    {
        "second" => 0.18f,
        "third" => 0.36f,
        _ => 0f,
    };

    public static void Emerge(Creature creature)
    {
        if (Layer() is not { } layer)
        {
            return;
        }

        if (Sprite(creature) is not { } sprite)
        {
            GD.PushWarning($"[Gohan] Saibaman {creature.SlotName}: missing Visuals/StaticModel at combat start.");
            return;
        }

        // 瞬时模式会跳过开战等待，第一张牌可能在破土动画结束前打出。
        sprite.SetMeta("rest", sprite.Position);
        var instant = SaveManager.Instance.PrefsSave.FastMode == FastModeType.Instant;
        var delay = instant ? 0f : Stagger(creature);
        if (instant)
        {
            Breathe(sprite);
        }
        else
        {
            BurstFromGround(sprite, layer, delay);
        }

        // 三只钻完，最后一只怪叫一声，克林接一句。
        if (creature.SlotName == "third")
        {
            GohanSfx.Play(layer, "saiba_screech", -4f, delay + 0.15f);
            if (GohanModConfig.DisableEnemyLines)
            {
                return;
            }

            GohanSfx.Play(layer, "krillin_saiba", -2f, delay + 1.2f);
            layer.GetTree().CreateTimer(delay + 1.2f).Timeout += () => GohanLineCaption.Show(Loc("GOHANMOD-SAIBAMAN_KRILLIN_NAME"), Loc("GOHANMOD-SAIBAMAN_KRILLIN_LINE"), new Color(1f, 0.74f, 0.32f), 2.6f, LocManager.Instance?.Language ?? "eng");
        }
    }

    private static void BurstFromGround(Sprite2D sprite, Node2D layer, float delay)
    {
        // 保持脚底贴地，用下蹲蓄力代替全透明等待，动画中断也能看见目标。
        var rest = sprite.Position;
        var scale = sprite.Scale;
        sprite.Scale = scale * new Vector2(1.06f, 0.76f);
        sprite.Position += Vector2.Down * sprite.GetRect().End.Y * (scale.Y - sprite.Scale.Y);

        var tw = sprite.CreateTween();
        tw.TweenCallback(Callable.From(() =>
        {
            GohanStoryFx.DirtBurst(layer, Foot(sprite), Width(sprite) * 0.8f, sprite.ZIndex);
            GohanSfx.Play(sprite, "fear_break", -10f);
        })).SetDelay(delay);
        tw.TweenProperty(sprite, "scale", scale, 0.12f);
        tw.Parallel().TweenProperty(sprite, "position", rest + Vector2.Up * 30f, 0.28f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tw.TweenProperty(sprite, "position", rest, 0.18f).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
        tw.TweenCallback(Callable.From(() => Breathe(sprite)));
    }

    private static string Loc(string key) => new LocString("gameplay_ui", key).GetRawText();

    private static Font FindFont(Node root)
    {
        foreach (var n in root.FindChildren("*", "Label", true, false))
        {
            if (n is Label l && l.IsVisibleInTree())
            {
                return l.GetThemeFont("font");
            }
        }

        return null;
    }

    private static void Breathe(Sprite2D sprite)
    {
        if (!GodotObject.IsInstanceValid(sprite))
        {
            return;
        }

        var scale = sprite.Scale;
        var tw = sprite.CreateTween().SetLoops();
        tw.TweenProperty(sprite, "scale", new Vector2(scale.X * 1.015f, scale.Y * 0.975f), 0.55f).SetTrans(Tween.TransitionType.Sine);
        tw.TweenProperty(sprite, "scale", scale, 0.55f).SetTrans(Tween.TransitionType.Sine);
    }

    private static Vector2 Rest(Sprite2D sprite) => sprite.HasMeta("rest") ? sprite.GetMeta("rest").AsVector2() : sprite.Position;

    public static void Lunge(Creature creature)
    {
        if (Sprite(creature) is not { } sprite)
        {
            return;
        }

        var rest = Rest(sprite);
        Pose(sprite, "attack");
        var tw = sprite.CreateTween();
        tw.TweenProperty(sprite, "position", rest + new Vector2(-110f, -20f), 0.1f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tw.TweenInterval(0.12f);
        tw.TweenProperty(sprite, "position", rest, 0.22f).SetTrans(Tween.TransitionType.Quad);
        tw.TweenCallback(Callable.From(() => Pose(sprite, "stand")));
    }

    public static void Spit(Creature creature, IReadOnlyList<Creature> targets)
    {
        if (Sprite(creature) is not { } sprite || Layer() is not { } layer)
        {
            return;
        }

        Pose(sprite, "attack");
        var mouth = sprite.ToGlobal(sprite.GetRect().GetCenter() + new Vector2(-sprite.GetRect().Size.X * 0.18f, -sprite.GetRect().Size.Y * 0.22f));
        foreach (var target in targets.Where(static t => t.IsAlive))
        {
            if (NCombatRoom.Instance?.GetCreatureNode(target) is { } node)
            {
                GohanStoryFx.AcidSpit(layer, mouth, node.GlobalPosition + new Vector2(0f, -140f), sprite.ZIndex);
            }
        }

        sprite.CreateTween().TweenCallback(Callable.From(() => Pose(sprite, "stand"))).SetDelay(0.45f);
    }

    public static void Hurt(Creature creature)
    {
        if (Sprite(creature) is not { } sprite)
        {
            return;
        }

        var rest = Rest(sprite);
        var tw = sprite.CreateTween();
        tw.TweenProperty(sprite, "self_modulate", new Color(3f, 3f, 3f), 0.03f);
        tw.Parallel().TweenProperty(sprite, "position", rest + new Vector2(14f, 0f), 0.04f);
        tw.TweenProperty(sprite, "self_modulate", Colors.White, 0.12f);
        tw.Parallel().TweenProperty(sprite, "position", rest, 0.12f);
    }

    public static void Grab(Creature creature)
    {
        if (Sprite(creature) is not { } sprite)
        {
            return;
        }

        Pose(sprite, "grab");
        sprite.SetMeta("grabbing", true);
        GohanStoryFx.GrabGlow(sprite);
        GohanSfx.Play(sprite, "orb_charge", -8f);
        GohanSfx.Play(sprite, "saiba_screech", -4f);
    }

    public static void Explode(Creature creature)
    {
        if (Sprite(creature) is not { } sprite || Layer() is not { } layer)
        {
            return;
        }

        GohanStoryFx.SelfDestruct(layer, Center(sprite), Width(sprite) * 1.6f, sprite.ZIndex);
        GohanSfx.Play(layer, "saiba_boom", -3f);
        GohanCombatPresentation.PlayImpactFeedback(ShakeStrength.Strong, ShakeDuration.Short, hitStop: true);
        sprite.Visible = false;
    }

    public static void SeedBurst(Creature target)
    {
        if (Layer() is not { } layer || NCombatRoom.Instance?.GetCreatureNode(target) is not { } node)
        {
            return;
        }

        GohanStoryFx.SeedPop(layer, node.GlobalPosition, 10);
        GohanSfx.Play(layer, "fear_break", -6f, 0.4f);
    }
    // 被自爆波及的玩家脚边留一个坑，一人只留一个；炸死时同一个坑里浮出趴着的小人，复活了再变回空坑。只贴图，不碰角色本身。
    public static void Crater(Creature target)
    {
        if (Layer() is not { } layer || NCombatRoom.Instance?.GetCreatureNode(target) is not { } node)
        {
            return;
        }

        var dead = target.IsDead;
        var nearMiss = !dead && target.CurrentHp * 4 <= target.MaxHp;
        var parent = node.GetParent();
        var name = $"GohanCrater_{node.GetInstanceId()}";
        if (parent.GetNodeOrNull<Sprite2D>(name) is not { } crater)
        {
            crater = new Sprite2D
            {
                Name = name,
                Texture = CraterTex(false),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                Modulate = Colors.Transparent,
            };
            // 插在这名玩家节点前面：画在地面之上、人物之下。
            parent.AddChild(crater);
            parent.MoveChild(crater, node.GetIndex());
            crater.GlobalPosition = node.GlobalPosition + new Vector2(110f, 6f);
            crater.GlobalScale = Vector2.One * (300f / crater.Texture.GetWidth());
            crater.CreateTween().TweenProperty(crater, "modulate", Colors.White, 0.35f);
        }

        if (dead && !crater.HasMeta("dead"))
        {
            crater.SetMeta("dead", true);
            Swap(crater, true);
            var tree = crater.GetTree();
            void Watch()
            {
                if (!GodotObject.IsInstanceValid(crater))
                {
                    tree.ProcessFrame -= Watch;
                }
                else if (target.IsAlive)
                {
                    tree.ProcessFrame -= Watch;
                    crater.RemoveMeta("dead");
                    Swap(crater, false);
                }
            }

            tree.ProcessFrame += Watch;
        }

        if (dead || nearMiss)
        {
            Caption(layer, crater.GlobalPosition + new Vector2(0f, -70f), dead ? "GOHANMOD-SAIBAMAN_CRATER_DEAD" : "GOHANMOD-SAIBAMAN_CRATER_CLOSE");
        }
    }

    public static void Shrug(Creature target)
    {
        if (Layer() is { } layer && NCombatRoom.Instance?.GetCreatureNode(target) is { } node)
        {
            Caption(layer, node.GlobalPosition + new Vector2(0f, -330f), "GOHANMOD-SAIBAMAN_KAKAROT_SHRUG");
        }
    }

    private static Texture2D CraterTex(bool pose) => ResourceLoader.Load<Texture2D>(PoseRoot + (pose ? "crater_pose.png" : "crater_empty.png"));

    // 两张图坑形一致，叠一层新图淡入再换掉，看起来是小人从坑里浮出来。
    private static void Swap(Sprite2D crater, bool pose)
    {
        var tex = CraterTex(pose);
        var top = new Sprite2D { Texture = tex, TextureFilter = crater.TextureFilter, Modulate = Colors.Transparent };
        crater.AddChild(top);
        top.Scale = Vector2.One * (crater.Texture.GetWidth() / (float)tex.GetWidth());
        var tw = top.CreateTween();
        tw.TweenProperty(top, "modulate", Colors.White, 0.4f);
        tw.TweenCallback(Callable.From(() =>
        {
            if (GodotObject.IsInstanceValid(crater))
            {
                var width = crater.Texture.GetWidth() * crater.Scale.X;
                crater.Texture = tex;
                crater.Scale = Vector2.One * (width / tex.GetWidth());
            }

            top.QueueFree();
        }));
    }

    private static void Caption(Node2D layer, Vector2 at, string key)
    {
        var label = new Label
        {
            Text = Loc(key),
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        if (FindFont(layer.GetTree().Root) is { } font)
        {
            label.AddThemeFontOverride("font", font);
        }

        label.AddThemeFontSizeOverride("font_size", 34);
        label.AddThemeColorOverride("font_color", new Color(1f, 0.94f, 0.8f));
        label.AddThemeColorOverride("font_outline_color", new Color(0.06f, 0.04f, 0.03f));
        label.AddThemeConstantOverride("outline_size", 10);
        var holder = new Node2D { ZIndex = 45, Modulate = Colors.Transparent };
        layer.AddChild(holder);
        holder.GlobalPosition = at;
        holder.GlobalScale = Vector2.One;
        holder.AddChild(label);
        label.ResetSize();
        label.Position = -label.Size / 2f;
        var tw = holder.CreateTween();
        tw.TweenInterval(0.5f);
        tw.TweenProperty(holder, "modulate", Colors.White, 0.3f);
        tw.Parallel().TweenProperty(holder, "position", holder.Position + new Vector2(0f, -16f), 0.3f);
        tw.TweenInterval(2.4f);
        tw.TweenProperty(holder, "modulate:a", 0f, 0.5f);
        tw.TweenCallback(Callable.From(holder.QueueFree));
    }
}
