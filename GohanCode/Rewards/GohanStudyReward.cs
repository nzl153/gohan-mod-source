using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using GohanMod.GohanCode.Growth;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace GohanMod.GohanCode.Rewards;

/// <summary>
/// 战后成长选项「学习」：+1 学识，外加本次抽到的学习侧临时收益（见 GohanGrowth.RollGrowthOffers）。
/// </summary>
public sealed class GohanStudyReward : GohanGrowthChoiceReward
{
    [CustomEnum]
    public static RewardType Study;

    private bool _claimed;

    // BaseLib GenEnumValues 通过无参构造注册反序列化器。
    private GohanStudyReward() : base(null) { }

    public GohanStudyReward(Player player) : base(player) { }

    protected override RewardType RewardType => Study;
    protected override string IconPath => GohanAssets.RewardStudyIcon;
    protected override float HorizontalCropRatio => 0.25f;
    public override LocString Description
    {
        get
        {
            var text = new LocString("gameplay_ui", "GOHANMOD-GOHAN_STUDY_REWARD");
            text.Add("Bonus", new LocString("gameplay_ui", GohanGrowth.GetStudyOffer(Player).LocKey() + "_TITLE"));
            return text;
        }
    }
    public override CreateRewardFromSave<CustomReward> DeserializeMethod => CreateFromSerializable;

    protected override async Task<bool> OnSelect()
    {
        if (!_claimed && Player != null)
        {
            _claimed = true;
            await GohanGrowth.ApplyStudyChoiceAsync(Player);
        }

        return true;
    }

    public override SerializableReward ToSerializable() => new()
    {
        RewardType = Study,
        WasGoldStolenBack = _claimed,
    };

    public static CustomReward CreateFromSerializable(SerializableReward save, Player player) =>
        new GohanStudyReward(player) { _claimed = save.WasGoldStolenBack };
}
