using System.Globalization;
using System.Windows.Data;
using PostIt.Wpf.Models;

namespace PostIt.Wpf.Converters;

public sealed class StatusToLabelConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            TopicStatus.Completed => "Completed",
            TopicStatus.InProgress => "In Progress",
            TopicStatus.NotStarted => "Not Started",
            TopicStatus.NeedReview => "Need Review",
            _ => value?.ToString() ?? string.Empty
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
