using Godot;

namespace GohanMod.GohanCode.Fx;

// 赛亚超人装被撑爆 / 打爆：绿衣、红披风、白手套的碎布四散，打着转往下掉。
public static partial class GohanStoryFx
{
    private static readonly Color[] SaiyamanColors =
    [
        new(0.5f, 0.75f, 0.13f), new(0.5f, 0.75f, 0.13f), new(0.13f, 0.38f, 0f),
        new(0.88f, 0.13f, 0.13f), new(0.88f, 0.13f, 0.13f), new(0.63f, 0f, 0f),
        new(0.88f, 0.88f, 0.88f), new(0.12f, 0.12f, 0.12f),
    ];

    public static void SuitBurst(Node2D layer, Sprite2D model, Vector2 center, Vector2 size)
    {
        var holder = Holder(layer, center, model.ZIndex + 2, 1.6f);
        const float gravity = 1400f;
        for (var i = 0; i < 26; i++)
        {
            var start = new Vector2(Rand(-0.22f, 0.22f) * size.X, Rand(-0.3f, 0.3f) * size.Y);
            var cape = i < 4;
            var w = cape ? Rand(40f, 60f) : Rand(12f, 26f);
            var h = cape ? Rand(10f, 14f) : Rand(8f, 18f);
            var piece = new Polygon2D
            {
                Polygon =
                [
                    new(-w * 0.5f, -h * Rand(0.3f, 0.6f)), new(w * Rand(0.1f, 0.5f), -h * 0.5f),
                    new(w * 0.5f, h * Rand(0.1f, 0.5f)), new(-w * Rand(0f, 0.3f), h * 0.5f),
                ],
                Color = cape ? new Color(0.88f, 0.13f, 0.13f) : SaiyamanColors[i % SaiyamanColors.Length],
                Position = start,
                Rotation = Rand(0f, Mathf.Tau),
            };
            holder.AddChild(piece);

            var dir = (start + new Vector2(0f, size.Y * 0.1f)).Normalized();
            var velocity = dir * Rand(380f, 720f) + new Vector2(0f, Rand(-420f, -220f));
            var spin = Rand(-9f, 9f);
            var life = Rand(0.8f, 1.2f);
            var rot = piece.Rotation;
            var tw = piece.CreateTween().SetParallel();
            tw.TweenMethod(Callable.From<float>(t =>
            {
                piece.Position = start + velocity * t + new Vector2(0f, 0.5f * gravity * t * t);
                piece.Rotation = rot + spin * t;
                // 翻面：横向压扁再展开，看起来像布片在空中翻。
                piece.Scale = new Vector2(Mathf.Cos(t * Mathf.Abs(spin) * 0.8f), 1f);
            }), 0f, life, life);
            tw.TweenProperty(piece, "modulate:a", 0f, 0.3f).SetDelay(life - 0.3f);
        }

        var flash = Glow(holder, new Color(1f, 1f, 1f, 0.9f), Vector2.Zero, Vector2.One * 0.8f);
        var ft = flash.CreateTween().SetParallel();
        ft.TweenProperty(flash, "scale", Vector2.One * 2.6f, 0.25f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
        ft.TweenProperty(flash, "modulate:a", 0f, 0.3f);
    }
}
