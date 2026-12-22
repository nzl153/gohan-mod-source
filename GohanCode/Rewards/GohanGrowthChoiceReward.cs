using Godot;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.TestSupport;

namespace GohanMod.GohanCode.Rewards;

/// <summary>
/// 战后「学习 / 锻炼」二选一奖励基类：统一排序置顶与方形裁剪图标构建。
/// </summary>
public abstract class GohanGrowthChoiceReward(Player player) : CustomReward(player)
{
    public override int RewardsSetIndex => 0;
    public override bool IsPopulated => true;

    /// <summary>横向截屏裁剪成正方形时的左偏比例（0 靠左，0.5 居中）。</summary>
    protected virtual float HorizontalCropRatio => 0.5f;

    public override void Populate() { }
    public override void MarkContentAsSeen() { }

    public override Control CreateIcon()
    {
        if (TestMode.IsOn)
        {
            return null;
        }

        var path = IconPath;
        if (string.IsNullOrEmpty(path) || !ResourceLoader.Exists(path))
        {
            path = GohanAssets.RelicIcon("four_star_hat");
            if (!ResourceLoader.Exists(path))
            {
                return null;
            }
        }

        var rawTexture = ResourceLoader.Load<Texture2D>(path);
        if (rawTexture == null)
        {
            return null;
        }

        Texture2D displayTexture = rawTexture;
        var size = rawTexture.GetSize();
        if (size.X > size.Y && size.Y > 0f)
        {
            var side = size.Y;
            var cropX = Mathf.Clamp((size.X - side) * HorizontalCropRatio, 0f, size.X - side);
            displayTexture = new AtlasTexture
            {
                Atlas = rawTexture,
                Region = new Rect2(cropX, 0f, side, side),
            };
        }

        var rect = new TextureRect
        {
            Texture = displayTexture,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        return rect;
    }
}
