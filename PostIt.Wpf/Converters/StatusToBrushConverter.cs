using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using PostIt.Wpf.Models;

namespace PostIt.Wpf.Converters;

public sealed class StatusToBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            TopicStatus.Completed => new SolidColorBrush(Color.FromRgb(46, 125, 50)),
            TopicStatus.InProgress => new SolidColorBrush(Color.FromRgb(169, 59, 0)),
            TopicStatus.NeedReview => new SolidColorBrush(Color.FromRgb(106, 27, 154)),
            _ => new SolidColorBrush(Color.FromRgb(69, 90, 100))
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
