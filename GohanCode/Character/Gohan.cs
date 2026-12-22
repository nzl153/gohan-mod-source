using BaseLib.Abstracts;
using Godot;
using GohanMod.GohanCode.Cards.Basic;
using GohanMod.GohanCode.Relics;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;

namespace GohanMod.GohanCode.Character;

public class Gohan : PlaceholderCharacterModel
{
    public const string CharacterId = "Gohan";

    public static readonly Color ThemeColor = new("8A5CC8");

    public override string PlaceholderID => "ironclad";

    public override Color NameColor => ThemeColor;
    public override CharacterGender Gender => CharacterGender.Masculine;
    public override int StartingHp => GohanBalance.StartingHp;
    public override Color EnergyLabelOutlineColor => new("2E1650");

    public override IEnumerable<CardModel> StartingDeck =>
    [
        ModelDb.Card<GohanStrike>(),
        ModelDb.Card<GohanStrike>(),
        ModelDb.Card<GohanStrike>(),
        ModelDb.Card<GohanStrike>(),
        ModelDb.Card<GohanDefend>(),
        ModelDb.Card<GohanDefend>(),
        ModelDb.Card<GohanDefend>(),
        ModelDb.Card<GohanDefend>(),
        ModelDb.Card<GohanAnger>(),
        ModelDb.Card<GohanSonOfGoku>(),
    ];

    public override IReadOnlyList<RelicModel> StartingRelics => [ModelDb.Relic<FourStarHat>()];

    public override CardPoolModel CardPool => ModelDb.CardPool<GohanCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<GohanRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<GohanPotionPool>();

    public override string CustomVisualPath => GohanAssets.CombatVisualScene;
    public override string CustomCharacterSelectBg => GohanAssets.CharSelectBgScene;
    public override string CustomCharacterSelectIconPath => GohanAssets.CharSelectIcon;
    public override string CustomCharacterSelectLockedIconPath => GohanAssets.CharSelectLockedIcon;
    public override string CustomIconTexturePath => GohanAssets.CharacterIcon;
    public override string CustomIconOutlineTexturePath => GohanAssets.CharacterIconOutline;
    public override string CustomMapMarkerPath => GohanAssets.MapMarker;
    public override string CustomEnergyCounterPath => GohanAssets.EnergyCounterScene;
    public override string CustomTrailPath => GohanAssets.CardTrailScene;
    public override string CustomCharacterSelectTransitionPath => GohanAssets.CharSelectTransition;

    // 不存在的 FMOD 事件，故意的：GohanSelectVoicePatch 认这个字符串补播 Gohan/Audio/ui/transition.ogg。
    public override string CharacterTransitionSfx => "event:/sfx/ui/wipe_gohan";

    // 直接返回带角色头像贴图的 TextureRect，绕开原生 res://scenes/ui/character_icons/ 场景覆盖。
    public override Control CustomIcon
    {
        get
        {
            var icon = new TextureRect
            {
                Texture = PreloadManager.Cache.GetTexture2D(CustomIconTexturePath),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            icon.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            return icon;
        }
    }

    public override string CustomArmPointingTexturePath => GohanAssets.HandPoint;
    public override string CustomArmRockTexturePath => GohanAssets.HandRock;
    public override string CustomArmPaperTexturePath => GohanAssets.HandPaper;
    public override string CustomArmScissorsTexturePath => GohanAssets.HandScissors;

    protected override IEnumerable<string> ExtraAssetPaths =>
    [
        GohanAssets.CharacterIconOutline,
        GohanAssets.EnergyIcon,
        GohanAssets.EnergyIconBig,
        GohanAssets.PowerBigIcon("potential"),
        GohanAssets.NamekStand,
        GohanAssets.HandPoint,
        GohanAssets.HandRock,
        GohanAssets.HandPaper,
        GohanAssets.HandScissors,
    ];
}
