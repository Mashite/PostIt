using System.Windows.Media;

namespace PostIt.Wpf.Services;

public static class NoteColors
{
    public static IReadOnlyList<string> Names { get; } =
        ["Yellow", "Orange", "Pink", "Green", "Blue", "Purple", "Peach"];

    public static readonly Color[] Palette =
    [
        Color.FromRgb(255, 245, 157),
        Color.FromRgb(255, 204, 128),
        Color.FromRgb(248, 187, 208),
        Color.FromRgb(197, 225, 165),
        Color.FromRgb(129, 212, 250),
        Color.FromRgb(225, 190, 231),
        Color.FromRgb(255, 171, 145)
    ];

    public static Brush BrushFor(int colorIndex)
    {
        var color = Palette[NormalizeIndex(colorIndex)];
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    public static int NormalizeIndex(int colorIndex) => Math.Abs(colorIndex % Palette.Length);
}
