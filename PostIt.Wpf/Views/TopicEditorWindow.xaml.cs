using System.Windows;
using PostIt.Wpf.ViewModels;

namespace PostIt.Wpf.Views;

public partial class TopicEditorWindow : Window
{
    public TopicEditorWindow(TopicEditorViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private TopicEditorViewModel Vm => (TopicEditorViewModel)DataContext;

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!Vm.TryValidate())
        {
            return;
        }

        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
