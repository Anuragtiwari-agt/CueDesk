using System.Windows;
using System.Windows.Controls;
using CueDesk.App.ViewModels;

namespace CueDesk.App.Views;

public partial class ThemeStudioView : System.Windows.Controls.UserControl
{
    public ThemeStudioView()
    {
        InitializeComponent();
    }

    private MainViewModel? Vm => DataContext as MainViewModel;

    private void TokenPicker_Changed(string _)
    {
        if (!IsLoaded) return;
        Vm?.MarkThemeDraftDirty();
    }

    private void ThemeNameBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!IsLoaded || Vm is null) return;
        if (ThemeNameBox.IsKeyboardFocusWithin)
            Vm.HasUnsavedThemeChanges = true;
    }

    private void DeleteTheme_Click(object sender, RoutedEventArgs e)
    {
        if (Vm?.SelectedTheme is null || Vm.SelectedTheme.IsBuiltIn) return;
        var res = System.Windows.MessageBox.Show(
            Window.GetWindow(this),
            $"Delete custom theme \"{Vm.SelectedTheme.Name}\"?",
            "Delete Theme",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (res == MessageBoxResult.Yes)
            Vm.DeleteSelectedTheme();
    }

    private void ResetThemes_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is null) return;
        var res = System.Windows.MessageBox.Show(
            Window.GetWindow(this),
            "Reset to the 10 built-in default themes? Custom themes will be removed.",
            "Reset Themes",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (res == MessageBoxResult.Yes)
            Vm.ResetAllThemes();
    }

    private void ExportTheme_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is null) return;
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "CueDesk Theme (*.json)|*.json",
            FileName = $"{Vm.DraftTheme.Name.Replace(' ', '-')}.cuedesk-theme.json"
        };
        if (dlg.ShowDialog(Window.GetWindow(this)) == true)
        {
            Vm.Storage.ExportTheme(dlg.FileName, Vm.DraftTheme);
            Vm.ThemeStatusText = $"Exported theme to {System.IO.Path.GetFileName(dlg.FileName)}";
        }
    }

    private void ImportTheme_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is null) return;
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "CueDesk Theme (*.json)|*.json"
        };
        if (dlg.ShowDialog(Window.GetWindow(this)) == true)
        {
            try
            {
                Vm.ImportThemeFromFile(dlg.FileName);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show(Window.GetWindow(this), $"Theme import failed: {ex.Message}", "Import Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
