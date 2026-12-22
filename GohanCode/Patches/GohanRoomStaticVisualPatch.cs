using System.Collections;
using Godot;
using HarmonyLib;
using GohanMod.GohanCode.Growth;
using GohanCharacter = GohanMod.GohanCode.Character.Gohan;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Events.Custom;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace GohanMod.GohanCode.Patches;

/// <summary>
/// 商店、假商人事件与休息处静态立绘替换。
/// 悟饭继承 PlaceholderCharacterModel("ironclad")，原生商店/休息处场景会实例化铁甲战士的 SpineSprite；
/// 本补丁隐藏占位 Spine，按当前年龄和路线挂对应的休息/商店立绘（2048 画布，基线对齐卡卡罗特）。
/// </summary>
[HarmonyPatch]
public static class GohanRoomStaticVisualPatch
{
    private const string ModelNodeName = "GohanStaticModel";

    // 尺寸与偏移参照卡卡罗特（2048 画布基线），实机按需微调。
    private static readonly Vector2 MerchantPos = new(-70f, -195f);
    private static readonly Vector2 MerchantScale = new(0.192f, 0.192f);

    // 假商人事件的 CharacterContainer 自带 1.75x 缩放且偏低。
    private static readonly Vector2 FakeMerchantPos = new(-38.9f, -140f);
    private static readonly Vector2 FakeMerchantScale = new(0.1097f, 0.1097f);

    private static readonly Vector2 RestSitePos = new(175f, -52f);
    private static readonly Vector2 RestSiteScale = new(0.29f, 0.29f);

    [HarmonyPatch(typeof(NMerchantRoom), "_Ready")]
    [HarmonyPostfix]
    public static void MerchantPostfix(NMerchantRoom __instance)
    {
        try
        {
            var players = Traverse.Create(__instance).Field("_players").GetValue<IList>();
            var visuals = __instance.PlayerVisuals;
            if (players == null || visuals == null)
            {
                return;
            }

            var count = Math.Min(players.Count, visuals.Count);
            for (var i = 0; i < count; i++)
            {
                if (players[i] is Player player && IsGohan(player) && LoadTexture(player, "shop") is { } texture)
                {
                    HideDirectSpineChildren(visuals[i]);
                    MountStaticSprite(visuals[i], texture, MerchantPos, MerchantScale);
                }
            }
        }
        catch (Exception ex)
        {
            // 纯表现层补丁，失败不中断商店房间加载。
            GD.PrintErr($"[Gohan] Merchant static visual patch failed: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(NFakeMerchant), "_Ready")]
    [HarmonyPostfix]
    public static void FakeMerchantPostfix(NFakeMerchant __instance)
    {
        try
        {
            var players = Traverse.Create(__instance).Field("_players").GetValue<IList>();
            var container = Traverse.Create(__instance).Field("_characterContainer").GetValue<Control>();
            if (players == null || container == null || players.Count != 1
                || players[0] is not Player player || !IsGohan(player) || LoadTexture(player, "shop") is not { } texture)
            {
                return;
            }

            foreach (var child in container.GetChildren())
            {
                if (child is Node2D visual)
                {
                    HideDescendantsExceptStaticModel(visual);
                    MountStaticSprite(visual, texture, FakeMerchantPos, FakeMerchantScale);
                    return;
                }
            }
        }
        catch (Exception ex)
        {
            // 纯表现层补丁，失败不中断假商人事件加载。
            GD.PrintErr($"[Gohan] FakeMerchant static visual patch failed: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(NRestSiteRoom), "_Ready")]
    [HarmonyPostfix]
    public static void RestSitePostfix(NRestSiteRoom __instance)
    {
        try
        {
            foreach (var character in __instance.Characters)
            {
                if (!IsGohan(character?.Player) || LoadTexture(character.Player, "rest") is not { } texture)
                {
                    continue;
                }

                var root = ResolveControlRoot(character);
                if (root == null)
                {
                    continue;
                }

                HideDirectSpineChildren(character);
                MountStaticSprite(root, texture, RestSitePos, RestSiteScale);
            }
        }
        catch (Exception ex)
        {
            // 纯表现层补丁，失败不中断休息处加载。
            GD.PrintErr($"[Gohan] RestSite static visual patch failed: {ex.Message}");
        }
    }

    private static bool IsGohan(Player player) => player?.Character is GohanCharacter;

    private static Texture2D LoadTexture(Player player, string scene)
    {
        var form = GohanGrowth.GetAge(player) switch
        {
            GohanAge.Namek => "namek",
            GohanAge.Cell => "cell",
            _ => GohanGrowth.GetRoute(player) switch
            {
                GohanRoute.Scholar => "scholar",
                GohanRoute.Fighter => "fighter",
                _ => "highschool",
            },
        };
        return ResourceLoader.Load<Texture2D>($"res://Gohan/Images/Charui/{scene}_{form}.png");
    }

    private static Control ResolveControlRoot(NRestSiteCharacter character) =>
        character.GetNodeOrNull<Control>("ControlRoot")
        ?? AccessTools.Field(typeof(NRestSiteCharacter), "_controlRoot")?.GetValue(character) as Control;

    private static void MountStaticSprite(Node parent, Texture2D texture, Vector2 position, Vector2 scale)
    {
        var sprite = parent.GetNodeOrNull<Sprite2D>(ModelNodeName);
        if (sprite == null)
        {
            sprite = new Sprite2D { Name = ModelNodeName };
            parent.AddChild(sprite);
        }

        sprite.Visible = true;
        sprite.Position = position;
        sprite.Scale = scale;
        sprite.ZIndex = 0;
        sprite.Texture = texture;
    }

    private static void HideDirectSpineChildren(Node root)
    {
        foreach (var child in root.GetChildren())
        {
            if (child is Node2D node && node.GetClass() == "SpineSprite")
            {
                node.Visible = false;
            }
        }
    }

    private static void HideDescendantsExceptStaticModel(Node root)
    {
        var stack = new Stack<Node>();
        foreach (var child in root.GetChildren())
        {
            stack.Push(child);
        }

        while (stack.Count > 0)
        {
            var node = stack.Pop();
            if (node.Name != ModelNodeName && node is CanvasItem canvasItem)
            {
                canvasItem.Visible = false;
            }

            foreach (var child in node.GetChildren())
            {
                stack.Push(child);
            }
        }
    }
}
