using BaseLib.Abstracts;
using GohanMod.GohanCode.Cards.Uncommon;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace GohanMod.GohanCode.Powers;

/// <summary>
/// 悟饭统一临时力量：本回合获得等量力量，回合结束自动回退。
/// 继承 <see cref="TemporaryStrengthPower"/> 以兼容原版 <see cref="ITemporaryPower"/> 钩子，
/// 并让多张给临时力量的牌叠成同一个状态图标。
/// </summary>
public sealed class GohanTemporaryStrengthPower : TemporaryStrengthPower, ICustomPower
{
    public override AbstractModel OriginModel => ModelDb.Card<GohanPowerUp>();
    public override LocString Title => new("powers", $"{Id.Entry}.title");

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StrengthPower>(),
    ];

    string ICustomPower.CustomPackedIconPath => ModelDb.Power<StrengthPower>().PackedIconPath;
    string ICustomPower.CustomBigIconPath => ModelDb.Power<StrengthPower>().ResolvedBigIconPath;
}
