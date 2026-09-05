using System.Windows.Controls;
using VikrantScreenRecorder.Services;
using VikrantScreenRecorder.ViewModels;

namespace VikrantScreenRecorder.Views;

public partial class RecordView : System.Windows.Controls.UserControl
{
    public RecordView()
    {
        InitializeComponent();
    }

    private void MonitorComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DataContext is RecordViewModel vm && sender is System.Windows.Controls.ComboBox cb && cb.SelectedItem is MonitorInfo m)
        {
            vm.SelectedMonitor = m;
        }
    }
}


