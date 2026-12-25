using Godot;
using MegaCrit.Sts2.Core.Localization.Fonts;

namespace UndoAndRestartCode;

/// <summary>Font and box styling shared by the mod's overlays and its settings panel.</summary>
internal static class UiStyle
{
    public static void ApplyGameFont(Control control, FontType fontType)
    {
        try
        {
            control.RemoveThemeFontOverride("font");
            control.ApplyLocaleFontSubstitution(fontType, "font");
        }
        catch (Exception ex)
        {
            // The UI still works with the default font.
            MainFile.Logger.Debug($"Failed to apply game font: {ex.Message}");
        }
    }

    public static StyleBoxFlat CreateFlatStyle(Color background, Color border, int borderWidth, int cornerRadius)
    {
        StyleBoxFlat style = new()
        {
            BgColor = background,
            BorderColor = border,
        };
        style.SetBorderWidthAll(borderWidth);
        style.SetCornerRadiusAll(cornerRadius);
        return style;
    }
}
