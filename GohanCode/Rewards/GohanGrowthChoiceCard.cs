using Godot;

namespace GohanMod.GohanCode.Rewards;

/// <summary>
/// 学习 / 锻炼卡片的外观，只依赖 Godot（离线预览 _tools/ui-preview 直接编这份）。
/// 上半是立绘、标题和永久收益，下半深色内框是这次抽到的临时收益：图标 + 金色名字 + 说明。
/// </summary>
public static class GohanGrowthChoiceCard
{
    public static readonly Vector2 Size = new(300f, 560f);
    public static readonly Color Teal = new(0.17f, 0.42f, 0.46f);
    public static readonly Color Ink = new(0.07f, 0.13f, 0.16f);
    public static readonly Color Cream = new(1f, 0.96f, 0.86f);
    public static readonly Color Gold = new(1f, 0.82f, 0.36f);
    private const string GoldHex = "#ffd15c";
    private const string BlueHex = "#8fd8ff";
    private const float BonusTop = 268f;
    private const float ArtHeight = 140f;

    public static Button Create(Font font, string artPath, float cropX, string title, string body, string now, bool nowHighlighted,
        string bonusIconPath, string bonusName, string bonusDesc)
    {
        var card = new Button
        {
            Size = Size,
            CustomMinimumSize = Size,
            PivotOffset = Size / 2f,
            FocusMode = Control.FocusModeEnum.All,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
        };
        card.AddThemeStyleboxOverride("normal", Panel(Teal, Ink));
        card.AddThemeStyleboxOverride("hover", Panel(Teal.Lightened(0.12f), Gold));
        card.AddThemeStyleboxOverride("pressed", Panel(Teal.Darkened(0.1f), Gold));
        card.AddThemeStyleboxOverride("disabled", Panel(Teal.Darkened(0.3f), Ink));
        card.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());

        card.AddChild(new TextureRect
        {
            Texture = Crop(artPath, cropX),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            Position = new Vector2(14f, 14f),
            Size = new Vector2(Size.X - 28f, ArtHeight),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });

        var titleLabel = MakeLabel(font, title, 38, Gold);
        titleLabel.HorizontalAlignment = HorizontalAlignment.Center;
        titleLabel.Position = new Vector2(0f, 156f);
        titleLabel.Size = new Vector2(Size.X, 48f);
        card.AddChild(titleLabel);

        var bodyLabel = MakeLabel(font, body, 22, Cream);
        bodyLabel.HorizontalAlignment = HorizontalAlignment.Center;
        bodyLabel.VerticalAlignment = VerticalAlignment.Center;
        bodyLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        bodyLabel.Position = new Vector2(16f, 204f);
        bodyLabel.Size = new Vector2(Size.X - 32f, 60f);
        card.AddChild(bodyLabel);

        var bonusBox = MakeBonusBox(font, bonusIconPath, bonusName, bonusDesc);
        bonusBox.Position = new Vector2(14f, BonusTop);
        bonusBox.Size = new Vector2(Size.X - 28f, Size.Y - BonusTop - 48f);
        card.AddChild(bonusBox);

        var nowLabel = MakeLabel(font, now, FitSize(font, now, 20, Size.X - 24f), nowHighlighted ? Gold : Cream.Darkened(0.2f));
        nowLabel.HorizontalAlignment = HorizontalAlignment.Center;
        nowLabel.Position = new Vector2(0f, Size.Y - 44f);
        nowLabel.Size = new Vector2(Size.X, 30f);
        card.AddChild(nowLabel);

        card.MouseEntered += () => card.CreateTween().TweenProperty(card, "scale", new Vector2(1.04f, 1.04f), 0.12f);
        card.MouseExited += () => card.CreateTween().TweenProperty(card, "scale", Vector2.One, 0.12f);
        return card;
    }

    // 比卡面更深的底色和细金边，和上面的永久收益分开；说明沿用游戏文案的 [gold] 关键词、[blue] 数字。
    private static Control MakeBonusBox(Font font, string iconPath, string name, string desc)
    {
        var box = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.04f, 0.08f, 0.10f, 0.82f),
            BorderColor = Gold with { A = 0.55f },
            BorderWidthLeft = 2,
            BorderWidthRight = 2,
            BorderWidthTop = 2,
            BorderWidthBottom = 2,
            CornerRadiusTopLeft = 10,
            CornerRadiusTopRight = 10,
            CornerRadiusBottomLeft = 10,
            CornerRadiusBottomRight = 10,
            ContentMarginLeft = 12,
            ContentMarginRight = 12,
            ContentMarginTop = 10,
            ContentMarginBottom = 10,
        });

        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        column.AddThemeConstantOverride("separation", 8);
        box.AddChild(column);

        var head = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        head.AddThemeConstantOverride("separation", 8);
        column.AddChild(head);
        if (ResourceLoader.Exists(iconPath))
        {
            head.AddChild(new TextureRect
            {
                Texture = ResourceLoader.Load<Texture2D>(iconPath),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                CustomMinimumSize = new Vector2(44f, 44f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
        }

        // 名字长的语言（俄语）缩字号，和图标同排放得下。
        var nameLabel = MakeLabel(font, name, FitSize(font, name, 30, Size.X - 28f - 24f - 52f), Gold);
        nameLabel.VerticalAlignment = VerticalAlignment.Center;
        nameLabel.AddThemeConstantOverride("outline_size", 6);
        head.AddChild(nameLabel);

        var descLabel = new RichTextLabel
        {
            BbcodeEnabled = true,
            FitContent = true,
            ScrollActive = false,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Text = "[center]" + desc
                .Replace("[gold]", $"[color={GoldHex}]").Replace("[/gold]", "[/color]")
                .Replace("[blue]", $"[color={BlueHex}]").Replace("[/blue]", "[/color]") + "[/center]",
        };
        if (font != null)
        {
            descLabel.AddThemeFontOverride("normal_font", font);
        }

        descLabel.AddThemeFontSizeOverride("normal_font_size", 20);
        descLabel.AddThemeColorOverride("default_color", Cream);
        descLabel.AddThemeColorOverride("font_outline_color", Ink);
        descLabel.AddThemeConstantOverride("outline_size", 4);
        descLabel.AddThemeConstantOverride("line_separation", 4);
        column.AddChild(descLabel);
        return box;
    }

    private static int FitSize(Font font, string text, int size, float width)
    {
        var measure = font ?? ThemeDB.FallbackFont;
        while (size > 20 && measure.GetStringSize(text, HorizontalAlignment.Left, -1f, size).X > width)
        {
            size -= 2;
        }

        return size;
    }

    private static StyleBoxFlat Panel(Color fill, Color border) => new()
    {
        BgColor = fill,
        BorderColor = border,
        BorderWidthLeft = 4,
        BorderWidthRight = 4,
        BorderWidthTop = 4,
        BorderWidthBottom = 4,
        CornerRadiusTopLeft = 14,
        CornerRadiusTopRight = 14,
        CornerRadiusBottomLeft = 14,
        CornerRadiusBottomRight = 14,
        ShadowColor = new Color(0, 0, 0, 0.45f),
        ShadowSize = 10,
    };

    private static Texture2D Crop(string path, float cropX)
    {
        var tex = ResourceLoader.Load<Texture2D>(path);
        var size = tex.GetSize();
        var w = Mathf.Min(size.X, size.Y * ((Size.X - 28f) / ArtHeight));
        var x = Mathf.Clamp((size.X - w) * cropX * 2f, 0f, size.X - w);
        return new AtlasTexture { Atlas = tex, Region = new Rect2(x, 0f, w, size.Y) };
    }

    public static Label MakeLabel(Font font, string text, int size, Color color)
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        if (font != null)
        {
            label.AddThemeFontOverride("font", font);
        }

        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeColorOverride("font_outline_color", Ink);
        label.AddThemeConstantOverride("outline_size", 8);
        return label;
    }
}
