using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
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

    private void CopyStudyPrompt_Click(object sender, RoutedEventArgs e)
    {
        if (!Vm.TryValidate())
        {
            return;
        }

        try
        {
            Clipboard.SetText(Vm.BuildStudyPrompt());
            ((Button)sender).Content = "Prompt copied";
        }
        catch (ExternalException)
        {
            MessageBox.Show(this, "The clipboard is busy. Try copying the study prompt again.", "Study prompt");
        }
    }
}
