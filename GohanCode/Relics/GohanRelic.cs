using BaseLib.Abstracts;
using BaseLib.Utils;
using Godot;
using GohanMod.GohanCode.Character;
using MegaCrit.Sts2.Core.Helpers;

namespace GohanMod.GohanCode.Relics;

[Pool(typeof(GohanRelicPool))]
public abstract class GohanRelic : CustomRelicModel
{
    private static readonly string Fallback = ImageHelper.GetImagePath("relics/burning_blood.png");

    protected virtual string ArtName => null;

    public override string PackedIconPath
    {
        get
        {
            if (ArtName == null)
            {
                return Fallback;
            }

            var path = GohanAssets.RelicIcon(ArtName);
            return ResourceLoader.Exists(path) ? path : Fallback;
        }
    }

    protected override string PackedIconOutlinePath
    {
        get
        {
            if (ArtName == null)
            {
                return PackedIconPath;
            }

            var path = GohanAssets.RelicOutlineIcon(ArtName);
            return ResourceLoader.Exists(path) ? path : PackedIconPath;
        }
    }

    protected override string BigIconPath
    {
        get
        {
            if (ArtName == null)
            {
                return Fallback;
            }

            var path = GohanAssets.RelicBigIcon(ArtName);
            return ResourceLoader.Exists(path) ? path : Fallback;
        }
    }
}
