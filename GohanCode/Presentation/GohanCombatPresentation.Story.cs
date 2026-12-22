using Godot;
using GohanMod.GohanCode.Cards.Ancient;
using GohanMod.GohanCode.Cards.Rare;
using GohanMod.GohanCode.Cards.Token;
using GohanMod.GohanCode.Cards.Uncommon;
using GohanMod.GohanCode.Fx;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;

namespace GohanMod.GohanCode.Presentation;

// 剧情大牌接线。画面在 Fx/GohanStoryFx（离线预览同一份）。
public static partial class GohanCombatPresentation
{
    // 返回 true 表示这张牌整段演出由这里接管；攻击牌只加前摇，返回 false 继续走近战。
    private static bool TryPlayStory(GohanPresenter presenter, CardModel card)
    {
        if (presenter.GetParent() is not Node2D layer)
        {
            return false;
        }

        var model = presenter.Model;
        var center = BodyCenter(model);
        var size = BodySize(model);
        var foot = center + new Vector2(0f, size.Y * 0.47f);
        switch (card)
        {
            case GohanNeverForgive:
                presenter.HoldPose("transform", 1.6f);
                presenter.Aura(GohanAuraPlayback.Charge);
                GohanStoryFx.Menace(layer, model, foot, center, size, true);
                GohanSfx.Play(presenter, "rage_quake", -4f);
                PlayImpactFeedback(ShakeStrength.Medium, ShakeDuration.Normal, hitStop: false);
                return true;

            case GohanHandsOffPan:
                presenter.HoldPose("charge", 1.0f);
                presenter.Aura(GohanAuraPlayback.Charge);
                GohanStoryFx.Menace(layer, model, foot, center, size, false);
                GohanSfx.Play(presenter, "rage_quake", -6f);
                GohanMoveFx.KiaiWave(layer, center, new Color(1f, 0.75f, 0.45f));
                PlayImpactFeedback(ShakeStrength.Weak, ShakeDuration.Short, hitStop: false);
                return true;

            case GohanIsThatAll or GohanMakeYouSuffer:
                GohanStoryFx.Menace(layer, model, foot, center, size, false);
                GohanSfx.Play(presenter, "rage_quake", -8f);
                return false;

            case GohanGoodbyeToriyama:
                presenter.HoldPose("charge", 1.0f);
                GohanStoryFx.Phantom(layer, model, center, size);
                GohanSfx.Play(presenter, "phantom");
                return true;

            case GohanEntrancePose or GohanGreatSaiyamanArrives or GohanTransformSaiyaman:
                presenter.HoldPose("transform", 1.2f);
                GohanStoryFx.SentaiPose(layer, model, center, size, foot);
                GohanSfx.Play(presenter, "sentai_boom");
                PlayImpactFeedback(ShakeStrength.Weak, ShakeDuration.Short, hitStop: false);
                return true;

            case GohanFaceYourFear:
                presenter.HoldPose("charge", 1.0f);
                presenter.Aura(GohanAuraPlayback.Charge);
                GohanStoryFx.FearBreak(layer, model, center, size);
                GohanSfx.Play(presenter, "fear_break", -6f);
                return true;

            case GohanEndOfFear:
                GohanStoryFx.FearBreak(layer, model, center, size);
                GohanSfx.Play(presenter, "fear_break", -6f);
                return false;

            case GohanCellGames:
                presenter.HoldPose("transform", 1.4f);
                GohanStoryFx.CellRing(layer, model, foot, center, size);
                GohanSfx.Play(presenter, "hit_heavy", -4f, 0.2f);
                GohanSfx.Play(presenter, "rage_quake", -9f, 0.2f);
                Later(presenter, 0.2f, () => PlayImpactFeedback(ShakeStrength.Medium, ShakeDuration.Short, hitStop: false));
                return true;

            case GohanSixteensLastWords:
                presenter.HoldPose("transform", 1.6f);
                GohanStoryFx.SixteenWords(layer, model, center, size);
                GohanSfx.Play(presenter, "phantom", -10f);
                GohanSfx.Play(presenter, "rage_quake", -4f, 0.75f);
                Later(presenter, 0.75f, () =>
                {
                    presenter.Aura(GohanAuraPlayback.Charge);
                    PlayImpactFeedback(ShakeStrength.Weak, ShakeDuration.Short, hitStop: false);
                });
                return true;

            case GohanGokusTrust:
                presenter.HoldPose("charge", 1.5f);
                GohanStoryFx.GokusTrust(layer, model, center, size);
                GohanSfx.Play(presenter, "power_card", -8f);
                GohanSfx.Play(presenter, "ki_wave", -12f, 0.5f);
                return true;

            case GohanGurusAwakening:
                presenter.HoldPose("charge", 1.9f);
                GohanStoryFx.GuruAwakening(layer, model, center, size);
                GohanSfx.Play(presenter, "orb_charge", -8f);
                GohanSfx.Play(presenter, "ki_wave", -6f, 1.2f);
                Later(presenter, 1.2f, () => presenter.Aura(GohanAuraPlayback.Charge));
                return true;

            case GohanUnyielding:
                presenter.HoldPose("transform", 1.3f);
                presenter.Aura(GohanAuraPlayback.Charge);
                GohanStoryFx.Unyielding(layer, model, foot, center, size);
                GohanSfx.Play(presenter, "hit_heavy", -10f);
                GohanSfx.Play(presenter, "rage_quake", -6f, 0.2f);
                return true;
        }

        return false;
    }

    private static void Later(GohanPresenter presenter, float seconds, System.Action action)
    {
        presenter.GetTree().CreateTimer(seconds).Timeout += () =>
        {
            if (GodotObject.IsInstanceValid(presenter) && presenter.IsInsideTree())
            {
                action();
            }
        };
    }
}
