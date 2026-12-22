using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using GohanMod.GohanCode.Fx;
using GohanMod.GohanCode.Presentation;
using GohanCharacter = GohanMod.GohanCode.Character.Gohan;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace GohanMod.GohanCode.Patches;

// 锻造：原版在三拍上各放一组火花。悟饭的牌就在同一拍、同一位置换成白色电弧。
// 篝火锻造、奖励升级、战斗中升级三处都走这里；联机里别人锻造的那份没有牌的信息，保持原版。
[HarmonyPatch(typeof(NCardSmithVfx), "PlaySubParticles")]
public static class GohanSmithVfxPatch
{
    private static readonly AccessTools.FieldRef<NCardSmithVfx, List<CardModel>> Cards =
        AccessTools.FieldRefAccess<NCardSmithVfx, List<CardModel>>("_cards");

    private static readonly AccessTools.FieldRef<NCardSmithVfx, NCard> CardNode =
        AccessTools.FieldRefAccess<NCardSmithVfx, NCard>("_cardNode");

    private static readonly AccessTools.FieldRef<NCardSmithVfx, bool> WillPlaySfx =
        AccessTools.FieldRefAccess<NCardSmithVfx, bool>("_willPlaySfx");

    public static bool Prefix(NCardSmithVfx __instance, Node node)
    {
        var card = CardNode(__instance)?.Model ?? Cards(__instance).FirstOrDefault();
        if (card?.Owner?.Character is not GohanCharacter)
        {
            return true;
        }

        var emitters = node.GetChildren().OfType<GpuParticles2D>().ToList();
        var at = emitters.Count > 0
            ? emitters.Aggregate(Vector2.Zero, (sum, p) => sum + p.GlobalPosition) / emitters.Count
            : __instance.GlobalPosition;
        var beat = node.Name.ToString() switch { "Spark1" => 1, "Spark2" => 2, _ => 3 };
        GohanRestSiteFx.SmithBeat(__instance, at, beat);
        // 原版打铁声照响，第三下再叠一声电流；战斗里原版本来就不出声，跟着不响。
        if (beat == 3 && WillPlaySfx(__instance))
        {
            GohanSfx.Play(__instance.GetTree().Root, "smith_spark", -8f);
        }

        return false;
    }
}

// 回血：保留原版音效和去色过渡，烟换成脚下暖光、热气和头顶的一碗饭，再垫一层暖色和声。
[HarmonyPatch(typeof(HealRestSiteOption), nameof(HealRestSiteOption.DoLocalPostSelectVfx))]
public static class GohanRestHealVfxPatch
{
    private const string ModelNodeName = "GohanStaticModel";

    // 篝火立绘在 2048 贴图里的头顶高度（量出来的）；脚底都在 94.4%。
    private static readonly Dictionary<string, float> HeadTop = new()
    {
        ["rest_namek.png"] = 0.238f,
        ["rest_cell.png"] = 0.154f,
    };

    private static readonly AccessTools.FieldRef<RestSiteOption, Player> Owner =
        AccessTools.FieldRefAccess<RestSiteOption, Player>("<Owner>k__BackingField");

    public static bool Prefix(HealRestSiteOption __instance, CancellationToken ct, ref Task __result)
    {
        var owner = Owner(__instance);
        var room = NRestSiteRoom.Instance;
        var character = room?.Characters.FirstOrDefault(c => c.Player == owner);
        var model = character?.FindChild(ModelNodeName, true, false) as Sprite2D;
        if (model?.Texture == null || owner?.Character is not GohanCharacter)
        {
            return true;
        }

        var rect = model.GetRect();
        var top = HeadTop.GetValueOrDefault(model.Texture.ResourcePath.GetFile(), 0.062f);
        var feet = model.ToGlobal(new Vector2(rect.GetCenter().X, rect.Position.Y + rect.Size.Y * 0.944f));
        var head = model.ToGlobal(new Vector2(rect.GetCenter().X, rect.Position.Y + rect.Size.Y * top)) + new Vector2(0f, -45f);
        __result = Play(room, feet, head, ct);
        return false;
    }

    private static async Task Play(NRestSiteRoom room, Vector2 feet, Vector2 head, CancellationToken ct)
    {
        HealRestSiteOption.PlayRestSiteHealSfx();
        GohanSfx.Play(room, "rest_warm", -9f);
        GohanRestSiteFx.Rest(room, feet, head);
        room.AddChildSafely(NDesaturateTransitionVfx.Create());
        await Cmd.CustomScaledWait(1.5f, 2.5f, ignoreCombatEnd: false, ct);
    }
}
