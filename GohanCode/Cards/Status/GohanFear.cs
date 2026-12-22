using BaseLib.Abstracts;
using BaseLib.Utils;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace GohanMod.GohanCode.Cards.Status;

/// <summary>
/// 害怕（状态牌）：不能打出，保留，战斗结束消失。
/// 挂在 <see cref="StatusCardPool"/> 以使用原版无色状态牌框，同时禁用通用随机生成。
/// </summary>
[Pool(typeof(StatusCardPool))]
public sealed class GohanFear() : CustomCardModel(-1, CardType.Status, CardRarity.Status, TargetType.None)
{
    private const string ArtFileName = "gohan_fear";

    public override int MaxUpgradeLevel => 0;

    public override IEnumerable<CardKeyword> CanonicalKeywords =>
    [
        CardKeyword.Unplayable,
        CardKeyword.Retain,
    ];

    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;

    public override string PortraitPath
    {
        get
        {
            var path = GohanAssets.CardPortrait(ArtFileName);
            return ResourceLoader.Exists(path)
                ? path
                : ImageHelper.GetImagePath("packed/card_portraits/status/wound.png");
        }
    }

    public override string CustomPortraitPath => PortraitPath;
    public override string BetaPortraitPath => PortraitPath;
}
