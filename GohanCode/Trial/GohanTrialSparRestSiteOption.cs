using BaseLib.Abstracts;
using GohanMod.GohanCode.Growth;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Trial;

/// <summary>试炼三档的篝火选项「和比克对练」：回复生命，学识或锻炼 +2，两个选项二选一。</summary>
public sealed class GohanTrialSparRestSiteOption(Player owner, bool study) : CustomRestSiteOption(owner)
{
    private const int Gain = 2;
    private decimal HealAmount => Owner.Creature.MaxHp * 0.15m;

    public override string OptionId => study ? "GOHANMOD_TRIAL_SPAR_STUDY" : "GOHANMOD_TRIAL_SPAR_TRAIN";
    public override string CustomIconPath => GohanAssets.RelicBigIcon("weighted_cape");
    public override IEnumerable<string> AssetPaths => [CustomIconPath];

    public override LocString Description
    {
        get
        {
            var description = base.Description;
            description.Add(new HealVar(HealAmount));
            return description;
        }
    }

    public override async Task<bool> OnSelect()
    {
        if (Owner.GetRelic<GohanWeightedCape>() is not { IsActive: true, Level: >= 3 })
        {
            return false;
        }

        if (study)
        {
            GohanGrowth.AddStudy(Owner, Gain);
        }
        else
        {
            GohanGrowth.AddTrain(Owner, Gain);
        }

        await CreatureCmd.Heal(Owner.Creature, HealAmount);
        return true;
    }
}
