using Godot;

namespace GohanMod.GohanCode.Presentation;

internal enum GohanAuraForm
{
    Base,
    SuperSaiyan1,
    SuperSaiyan2,
    Ultimate,
    Beast,
}

internal enum GohanAuraPlayback
{
    Charge,
    Transform,
}

internal readonly record struct GohanAuraPalette(
    Color Primary,
    Color Secondary,
    Color Lightning,
    bool HasLightning);

internal static class GohanAuraConfig
{
    internal const string ShaderPath = "res://Gohan/Shaders/gohan_charge_aura.gdshader";
    internal const string TexturePath = "res://Gohan/Images/Vfx/gohan_aura_neutral_mask.png";
    internal const string NodeName = "GohanChargeAuraVfx";
    internal const string FrontNodeName = "GohanChargeAuraFront";

    // 卡卡罗特立绘 2048 画布 ×0.176，悟饭 627 画布：按同样的屏幕尺寸换算，再略缩一点贴小悟饭体型。
    internal const float ReferenceModelScale = 0.176f * 2048f / 627f * 1.1f;
    internal const float BackOpacity = 0.58f;
    internal const float FrontOpacity = 0.38f;
    internal const float BackFlowSpeed = 1.0f;
    internal const float FrontFlowSpeed = 1.0f;
    internal const float FrontPhaseOffset = 5.37f;
    internal const float PersistentIntensity = 0.24f;
    internal const float PersistentFlowSpeedScale = 0.65f;

    internal const float ChargeDuration = 1.16f;
    // 盖住变身演出（蓄力、闪发色、爆开、定住）整段。
    internal const float TransformDuration = 1.9f;
    internal const float SuccessfulFormWaitDuration = 2.40f;
    internal const float FadeInDuration = 0.14f;
    internal const float FadeOutDuration = 0.30f;
    internal const float ColorTransitionDuration = 0.46f;

    internal const float LightningCoreWidth = 2.4f;
    internal const float LightningGlowWidth = 10f;
    internal const float LightningBranchWidthScale = 0.72f;
    internal const float LightningCoreOpacity = 0.98f;
    internal const float LightningGlowOpacity = 0.46f;
    internal const float LightningCoreTintMix = 0.24f;
    internal const float LightningVisibilityThreshold = 0.02f;
    internal const float PersistentLightningStrength = 0.52f;
    internal const float LightningFlashMinDuration = 0.085f;
    internal const float LightningFlashMaxDuration = 0.15f;
    internal const float PersistentLightningMinInterval = 0.38f;
    internal const float PersistentLightningMaxInterval = 0.82f;
    internal const float BurstLightningMinInterval = 0.12f;
    internal const float BurstLightningMaxInterval = 0.28f;
    internal const int LightningBoltCount = 3;
    internal const int LightningMainPointCount = 5;
    internal const int LightningBranchPointCount = 3;
    internal const float LightningStartY = -175f;
    internal const float LightningStartYVariance = 280f;
    internal const float LightningMinLength = 46f;
    internal const float LightningLengthVariance = 48f;
    internal const float LightningBaseX = 74f;
    internal const float LightningBaseXVariance = 55f;
    internal const float LightningHorizontalDrift = 32f;
    internal const float LightningZigzag = 28f;
    internal const float LightningBranchMinLength = 28f;
    internal const float LightningBranchLengthVariance = 24f;
    internal const float LightningBranchVerticalSpread = 34f;
    internal const float PersistentSecondBoltChance = 0.22f;
    internal const float BurstThirdBoltChance = 0.44f;
    internal const float LightningReverseDirectionChance = 0.24f;
    internal const float LightningLateBranchChance = 0.38f;

    internal static readonly Vector2 Offset = new(6f, 4f);
    internal static readonly Vector2 SpriteScale = new(370f / 338f, 500f / 582f);
    internal static readonly Color LightningCoreColor = Colors.White;

    internal static bool IsPersistent(GohanAuraForm form) => form != GohanAuraForm.Base;

    internal static GohanAuraPalette GetPalette(GohanAuraForm form) => form switch
    {
        GohanAuraForm.SuperSaiyan1 => GoldenAura(false),
        GohanAuraForm.SuperSaiyan2 => GoldenAura(true),
        // 神饭：白气，克制；野兽饭：紫色气焰，配紫色闪电。
        GohanAuraForm.Ultimate => new(new Color("f4f8ff"), new Color("b9c6e8"), Colors.White, false),
        GohanAuraForm.Beast => new(new Color("c9a0ff"), new Color("6a2ee8"), new Color("e08bff"), true),
        _ => new(new Color("ffffff"), new Color("c7d1dc"), Colors.White, false),
    };

    private static GohanAuraPalette GoldenAura(bool hasLightning) =>
        new(new Color("fff176"), new Color("ffb21c"), new Color("5edcff"), hasLightning);
}
