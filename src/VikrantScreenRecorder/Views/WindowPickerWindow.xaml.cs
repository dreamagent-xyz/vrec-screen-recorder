using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using VikrantScreenRecorder.Services;

namespace VikrantScreenRecorder.Views;

public partial class WindowPickerWindow : Window
{
    public WindowInfo? SelectedWindow { get; private set; }

    public WindowPickerWindow(IReadOnlyList<WindowInfo> windows)
    {
        InitializeComponent();
        WindowsList.ItemsSource = windows;
    }

    private void SelectBtn_Click(object sender, RoutedEventArgs e)
    {
        if (WindowsList.SelectedItem is WindowInfo win)
        {
            SelectedWindow = win;
            DialogResult = true;
            Close();
        }
    }

    private void WindowsList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (WindowsList.SelectedItem is WindowInfo win)
        {
            SelectedWindow = win;
            DialogResult = true;
            Close();
        }
    }

    private void CancelBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
