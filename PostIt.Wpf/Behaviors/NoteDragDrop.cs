using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PostIt.Wpf.ViewModels;

namespace PostIt.Wpf.Behaviors;

public static class NoteDragDrop
{
    public static readonly DependencyProperty EnableDragProperty =
        DependencyProperty.RegisterAttached(
            "EnableDrag",
            typeof(bool),
            typeof(NoteDragDrop),
            new PropertyMetadata(false, OnEnableDragChanged));

    public static readonly DependencyProperty EnableDropProperty =
        DependencyProperty.RegisterAttached(
            "EnableDrop",
            typeof(bool),
            typeof(NoteDragDrop),
            new PropertyMetadata(false, OnEnableDropChanged));

    private static readonly DependencyProperty DragStartPointProperty =
        DependencyProperty.RegisterAttached(
            "DragStartPoint",
            typeof(Point?),
            typeof(NoteDragDrop));

    public static void SetEnableDrag(DependencyObject element, bool value) =>
        element.SetValue(EnableDragProperty, value);

    public static bool GetEnableDrag(DependencyObject element) =>
        (bool)element.GetValue(EnableDragProperty);

    public static void SetEnableDrop(DependencyObject element, bool value) =>
        element.SetValue(EnableDropProperty, value);

    public static bool GetEnableDrop(DependencyObject element) =>
        (bool)element.GetValue(EnableDropProperty);

    private static void OnEnableDragChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement element)
        {
            return;
        }

        element.PreviewMouseLeftButtonDown -= DragSource_PreviewMouseLeftButtonDown;
        element.PreviewMouseMove -= DragSource_PreviewMouseMove;
        element.PreviewMouseLeftButtonUp -= DragSource_PreviewMouseLeftButtonUp;

        if (e.NewValue is true)
        {
            element.PreviewMouseLeftButtonDown += DragSource_PreviewMouseLeftButtonDown;
            element.PreviewMouseMove += DragSource_PreviewMouseMove;
            element.PreviewMouseLeftButtonUp += DragSource_PreviewMouseLeftButtonUp;
        }
    }

    private static void OnEnableDropChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement element)
        {
            return;
        }

        element.AllowDrop = e.NewValue is true;
        element.DragEnter -= DropTarget_DragEnter;
        element.DragOver -= DropTarget_DragOver;
        element.DragLeave -= DropTarget_DragLeave;
        element.Drop -= DropTarget_Drop;

        if (e.NewValue is true)
        {
            element.DragEnter += DropTarget_DragEnter;
            element.DragOver += DropTarget_DragOver;
            element.DragLeave += DropTarget_DragLeave;
            element.Drop += DropTarget_Drop;
        }
    }

    private static void DragSource_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement element)
        {
            return;
        }

        if (FindParent<Button>(e.OriginalSource as DependencyObject) is not null)
        {
            element.ClearValue(DragStartPointProperty);
            return;
        }

        if (element.DataContext is not TopicCardViewModel)
        {
            return;
        }

        element.SetValue(DragStartPointProperty, e.GetPosition(element));
    }

    private static void DragSource_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement element)
        {
            return;
        }

        var pressedCard = element.GetValue(DragStartPointProperty) is Point;
        element.ClearValue(DragStartPointProperty);
        if (pressedCard && element.IsMouseOver &&
            FindParent<Button>(e.OriginalSource as DependencyObject) is null &&
            element.DataContext is TopicCardViewModel card && card.EditCommand.CanExecute(card))
        {
            e.Handled = true;
            card.EditCommand.Execute(card);
        }
    }

    private static void DragSource_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || sender is not FrameworkElement element)
        {
            return;
        }

        if (element.GetValue(DragStartPointProperty) is not Point start)
        {
            return;
        }

        var current = e.GetPosition(element);
        if (Math.Abs(current.X - start.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(current.Y - start.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        if (element.DataContext is not TopicCardViewModel card)
        {
            return;
        }

        element.ClearValue(DragStartPointProperty);
        DragDrop.DoDragDrop(element, card, DragDropEffects.Move);
    }

    private static void DropTarget_DragEnter(object sender, DragEventArgs e) => UpdateDropTarget(sender, e, true);

    private static void DropTarget_DragOver(object sender, DragEventArgs e) => UpdateDropTarget(sender, e, true);

    private static void DropTarget_DragLeave(object sender, DragEventArgs e)
    {
        if (sender is FrameworkElement element && element.DataContext is DayBoardViewModel day)
        {
            day.IsDropTarget = false;
        }

        e.Handled = true;
    }

    private static void DropTarget_Drop(object sender, DragEventArgs e)
    {
        if (sender is not FrameworkElement element ||
            element.DataContext is not DayBoardViewModel day)
        {
            return;
        }

        day.IsDropTarget = false;

        if (!TryGetCard(e, out var card) || card.DayNumber == day.DayNumber)
        {
            return;
        }

        if (Window.GetWindow(element)?.DataContext is MainViewModel main)
        {
            main.MoveTopic(card, day.DayNumber);
        }

        e.Handled = true;
    }

    private static void UpdateDropTarget(object sender, DragEventArgs e, bool highlight)
    {
        if (sender is not FrameworkElement element ||
            element.DataContext is not DayBoardViewModel day ||
            !TryGetCard(e, out var card))
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            return;
        }

        var canMove = card.DayNumber != day.DayNumber;
        e.Effects = canMove ? DragDropEffects.Move : DragDropEffects.None;
        day.IsDropTarget = highlight && canMove;
        e.Handled = true;
    }

    private static bool TryGetCard(DragEventArgs e, out TopicCardViewModel card)
    {
        card = null!;
        if (!e.Data.GetDataPresent(typeof(TopicCardViewModel)))
        {
            return false;
        }

        if (e.Data.GetData(typeof(TopicCardViewModel)) is not TopicCardViewModel dragged)
        {
            return false;
        }

        card = dragged;
        return true;
    }

    private static T? FindParent<T>(DependencyObject? current) where T : DependencyObject
    {
        while (current is not null)
        {
            if (current is T match)
            {
                return match;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }
}
