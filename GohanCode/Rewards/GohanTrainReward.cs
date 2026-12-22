using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using GohanMod.GohanCode.Growth;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace GohanMod.GohanCode.Rewards;

/// <summary>
/// 战后成长选项「锻炼」：+1 锻炼、生命上限 +1，外加本次抽到的锻炼侧临时收益。
/// </summary>
public sealed class GohanTrainReward : GohanGrowthChoiceReward
{
    [CustomEnum]
    public static RewardType Train;

    private bool _claimed;

    // BaseLib GenEnumValues 通过无参构造注册反序列化器。
    private GohanTrainReward() : base(null) { }

    public GohanTrainReward(Player player) : base(player) { }

    protected override RewardType RewardType => Train;
    protected override string IconPath => GohanAssets.RewardTrainIcon;
    protected override float HorizontalCropRatio => 0.20f;
    public override LocString Description
    {
        get
        {
            var text = new LocString("gameplay_ui", "GOHANMOD-GOHAN_TRAIN_REWARD");
            text.Add("Bonus", new LocString("gameplay_ui", GohanGrowth.GetTrainOffer(Player).LocKey() + "_TITLE"));
            return text;
        }
    }
    public override CreateRewardFromSave<CustomReward> DeserializeMethod => CreateFromSerializable;

    protected override async Task<bool> OnSelect()
    {
        if (!_claimed && Player != null)
        {
            _claimed = true;
            await GohanGrowth.ApplyTrainChoiceAsync(Player);
        }

        return true;
    }

    public override SerializableReward ToSerializable() => new()
    {
        RewardType = Train,
        WasGoldStolenBack = _claimed,
    };

    public static CustomReward CreateFromSerializable(SerializableReward save, Player player) =>
        new GohanTrainReward(player) { _claimed = save.WasGoldStolenBack };
}
