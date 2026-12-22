using Godot;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace GohanMod.GohanCode.Presentation;

internal static class GohanControllerUi
{
    internal static void AddFocusGlyph(Control control, StringName action, Control.LayoutPreset anchor,
        Vector2 offset, float size)
    {
        var glyph = new TextureRect
        {
            Visible = false,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        };
        control.AddChild(glyph);
        glyph.SetAnchorsAndOffsetsPreset(anchor);
        glyph.OffsetLeft = offset.X;
        glyph.OffsetTop = offset.Y;
        glyph.OffsetRight = offset.X + size;
        glyph.OffsetBottom = offset.Y + size;

        var input = NInputManager.Instance;
        void Refresh()
        {
            glyph.Texture = control.HasFocus() && input.ControllerManager.InputType == InputType.Controller
                ? input.GetHotkeyIcon(action)
                : null;
            glyph.Visible = glyph.Texture != null;
        }

        control.FocusEntered += Refresh;
        control.FocusExited += glyph.Hide;
        input.InputRebound += Refresh;
        control.TreeExiting += () => input.InputRebound -= Refresh;
        if (control.IsInsideTree())
        {
            Refresh();
        }
    }

    internal static void BindSelect(Button button)
    {
        var pressed = false;
        button.FocusExited += () => pressed = false;
        button.GuiInput += input =>
        {
            if (!button.HasFocus() || !NControllerManager.Instance.IsUsingDirectionalNavigation)
            {
                return;
            }

            // Godot 的 ui_accept 会先到 Button，把实体键交还给游戏处理重绑。
            if (input is InputEventJoypadButton && input.IsAction("ui_accept"))
            {
                NInputManager.Instance._UnhandledInput(input);
                button.AcceptEvent();
            }
            else if (input.IsActionPressed(MegaInput.select))
            {
                button.AcceptEvent();
                pressed = !button.Disabled;
            }
            else if (input.IsActionReleased(MegaInput.select))
            {
                button.AcceptEvent();
                var activate = pressed && !button.Disabled;
                pressed = false;
                if (activate)
                {
                    button.EmitSignal(BaseButton.SignalName.Pressed);
                }
            }
        };
    }
}
