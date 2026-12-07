using System.Globalization;
using System.Windows.Data;
using PostIt.Wpf.Services;

namespace PostIt.Wpf.Converters;

public sealed class ColorIndexToBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var index = value is int i ? i : 0;
        return NoteColors.BrushFor(index);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
