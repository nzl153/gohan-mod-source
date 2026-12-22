using Godot;
using GohanMod.GohanCode.Cards;
using GohanMod.GohanCode.Cards.Ancient;
using GohanMod.GohanCode.Cards.Basic;
using GohanMod.GohanCode.Cards.Common;
using GohanMod.GohanCode.Cards.Rare;
using GohanMod.GohanCode.Cards.Token;
using GohanMod.GohanCode.Cards.Uncommon;
using GohanMod.GohanCode.Fx;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using Cue = GohanMod.GohanCode.Fx.GohanSkillFx.Cue;

namespace GohanMod.GohanCode.Presentation;

public static partial class GohanCombatPresentation
{
    private static Cue? SkillCueOf(CardModel card, Player player) => card switch
    {
        GohanDefend => Cue.Defend,
        GohanDeepBreath => Cue.Breath,
        GohanDoHomework => ShowsAwakenedSkill(player) ? Cue.HomeworkAwakened : Cue.Homework,
        GohanPiccolosTeaching => Cue.Teaching,
        GohanScholarsGlasses => Cue.Glasses,
        GohanCourage => Cue.Courage,
        GohanBukujutsu => ShowsAwakenedSkill(player) ? Cue.FlightAwakened : Cue.Flight,
        GohanHoldGround => Cue.HoldGround,
        GohanAnger => Cue.Anger,
        GohanBattered => Cue.Battered,
        GohanChiChisNagging => Cue.Nagging,
        GohanEndure => ShowsAwakenedSkill(player) ? Cue.EndureAwakened : Cue.Endure,
        GohanHesitation => Cue.Hesitation,
        GohanLetGo => Cue.LetGo,
        GohanSaveMePiccolo => Cue.SavePiccolo,
        GohanShakingWithFear => Cue.Shaking,
        GohanAllyOfJustice => Cue.AllyOfJustice,
        GohanApplyKnowledge => Cue.ApplyKnowledge,
        GohanDoubleLife => Cue.DoubleLife,
        GohanEnragedPotential => Cue.EnragedPotential,
        GohanExtremeTraining => Cue.ExtremeTraining,
        GohanFaceWithin => Cue.FaceWithin,
        GohanFutureReversal => Cue.FutureReversal,
        GohanNotebook => Cue.Notebook,
        GohanPerfectScore => Cue.PerfectScore,
        GohanZFightersAssemble => Cue.ZFighters,
        GohanKnowledgeIsPower => Cue.KnowledgeIsPower,
        GohanRisingTears => Cue.RisingTears,
        GohanCalmDown => Cue.CalmDown,
        GohanChangeOfHeart => Cue.ChangeOfHeart,
        GohanClassNotes => Cue.ClassNotes,
        GohanDoctoralThesis => ShowsAwakenedSkill(player) ? Cue.ThesisAwakened : Cue.Thesis,
        GohanFearToFury => Cue.FearToFury,
        GohanFlashBy => Cue.FlashBy,
        GohanFocus => Cue.Focus,
        GohanFullConcentration => ShowsAwakenedSkill(player) ? Cue.ConcentrateAwakened : Cue.Concentrate,
        GohanGreatApeBlood => Cue.GreatApe,
        GohanGreatSaiyaman => Cue.GreatSaiyaman,
        GohanHoldOn => Cue.HoldOn,
        GohanLibrary => Cue.Library,
        GohanMakeUpMind => Cue.MakeUpMind,
        GohanProtectMyFriends => Cue.ProtectFriends,
        GohanRestAndRecover => Cue.Rest,
        GohanSenseKi => Cue.SenseKi,
        GohanSidestep => Cue.Sidestep,
        GohanStrongerInBattle => Cue.StrongerInBattle,
        GohanTimidPersistence => Cue.TimidPersistence,
        GohanTogetherNow => Cue.TogetherNow,
        GohanTrainingJourney => Cue.TrainingJourney,
        GohanWildernessSurvival => Cue.Wilderness,
        GohanInOneBreath => Cue.InOneBreath,
        GohanSonOfGoku => Cue.SonOfGoku,
        _ => null,
    };

    private static Cue? AttackCueOf(CardModel card, Player player) => card switch
    {
        GohanKiBlast => Cue.KiFeint,
        GohanCalculateTrajectory when !ShowsAwakenedSkill(player) => Cue.Trajectory,
        GohanTremblingFist when !ShowsAwakenedSkill(player) => Cue.TremblingFist,
        _ => null,
    };

    private static void PlaySkillCue(GohanPresenter presenter, Cue cue)
    {
        var (pose, seconds, charge) = GohanSkillFx.Timing(cue);
        presenter.HoldPose(pose, seconds);
        if (charge)
        {
            presenter.Aura(GohanAuraPlayback.Charge);
        }

        GohanSkillFx.Play(presenter.Model, cue, presenter.ShownKey);
        foreach (var (name, volume, delay) in GohanSkillFx.Sounds(cue))
        {
            GohanSfx.Play(presenter, name, volume, delay);
        }
    }

    private static Vector2 Palm(Sprite2D model) =>
        BodyCenter(model) + new Vector2(Facing(model) * BodySize(model).X * 0.42f, -BodySize(model).Y * 0.14f);

    private static void PlayRockThrow(GohanPresenter presenter, Vector2 target)
    {
        if (presenter.GetParent() is not Node2D layer)
        {
            return;
        }

        var model = presenter.Model;
        presenter.HoldPose("attack", 0.45f);
        GohanSfx.Play(presenter, "toss", -6f);
        GohanSkillFx.ThrowRock(layer, Palm(model), target, Mathf.Abs(model.GlobalScale.Y) * 3f, () =>
        {
            GohanSfx.Play(presenter, "rock_break", -5f);
            PlayImpactFeedback(ShakeStrength.Weak, ShakeDuration.Short, hitStop: false);
        });
    }

    // 闭着眼往外扔：一轮轮打在场上每个敌人附近，准头很差。
    private static void PlayPanicBlast(GohanPresenter presenter)
    {
        var targets = presenter.Creature.CombatState?.HittableEnemies.Where(static e => e.IsAlive)
            .Select(EnemyCenter).Where(static p => p != null).Select(static p => p.Value).ToArray() ?? [];
        if (targets.Length == 0 || presenter.GetParent() is not Node2D layer)
        {
            return;
        }

        PlaySkillCue(presenter, Cue.PanicBlast);
        for (var i = 0; i < Math.Max(5, targets.Length); i++)
        {
            var to = targets[i % targets.Length] + new Vector2((float)GD.RandRange(-55.0, 55.0), (float)GD.RandRange(-60.0, 60.0));
            Later(presenter, i * 0.08f, () =>
            {
                GohanSfx.Play(presenter, "ki_blast", -10f);
                GohanMoveFx.KiBlast(layer, Palm(presenter.Model), to, false, null);
            });
        }
    }
}
