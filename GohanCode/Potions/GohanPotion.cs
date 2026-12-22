using BaseLib.Abstracts;
using BaseLib.Utils;
using Godot;
using GohanMod.GohanCode.Character;
using MegaCrit.Sts2.Core.Helpers;

namespace GohanMod.GohanCode.Potions;

[Pool(typeof(GohanPotionPool))]
public abstract class GohanPotion : CustomPotionModel
{
    private static readonly string FallbackImage = ImageHelper.GetImagePath("atlases/potion_atlas.sprites/blood_potion.tres");
    private static readonly string FallbackOutline = ImageHelper.GetImagePath("atlases/potion_outline_atlas.sprites/blood_potion.tres");

    protected abstract string ArtName { get; }

    public override string CustomPackedImagePath =>
        ResourceLoader.Exists(GohanAssets.PotionIcon(ArtName)) ? GohanAssets.PotionIcon(ArtName) : FallbackImage;

    public override string CustomPackedOutlinePath =>
        ResourceLoader.Exists(GohanAssets.PotionIcon(ArtName + "_outline")) ? GohanAssets.PotionIcon(ArtName + "_outline") : FallbackOutline;
}
