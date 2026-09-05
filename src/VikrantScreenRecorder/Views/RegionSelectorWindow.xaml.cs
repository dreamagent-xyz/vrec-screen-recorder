using System;
using System.Drawing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using VikrantScreenRecorder.Native;

namespace VikrantScreenRecorder.Views;

public partial class RegionSelectorWindow : Window
{
    private System.Windows.Point _startPoint;
    private bool _isDragging;
    public Rectangle SelectedRegion { get; private set; } = Rectangle.Empty;

    public RegionSelectorWindow()
    {
        InitializeComponent();
        Loaded += RegionSelectorWindow_Loaded;
    }

    private void RegionSelectorWindow_Loaded(object sender, RoutedEventArgs e)
    {
        var bounds = NativeMethods.GetVirtualScreenBounds();
        Left = bounds.X;
        Top = bounds.Y;
        Width = bounds.Width;
        Height = bounds.Height;
    }

    private void Window_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            _startPoint = e.GetPosition(OverlayCanvas);
            _isDragging = true;
            SelectionBox.Visibility = Visibility.Visible;
            DimensionBadge.Visibility = Visibility.Collapsed;
            HintBorder.Visibility = Visibility.Collapsed;
        }
    }

    private void Window_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_isDragging) return;

        var currentPoint = e.GetPosition(OverlayCanvas);

        double x = Math.Min(_startPoint.X, currentPoint.X);
        double y = Math.Min(_startPoint.Y, currentPoint.Y);
        double w = Math.Abs(_startPoint.X - currentPoint.X);
        double h = Math.Abs(_startPoint.Y - currentPoint.Y);

        Canvas.SetLeft(SelectionBox, x);
        Canvas.SetTop(SelectionBox, y);
        SelectionBox.Width = w;
        SelectionBox.Height = h;

        DimensionText.Text = $"{(int)w} x {(int)h}";
        DimensionBadge.Visibility = Visibility.Visible;
        Canvas.SetLeft(DimensionBadge, x);
        Canvas.SetTop(DimensionBadge, Math.Max(10, y - 36));
    }

    private void Window_MouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_isDragging)
        {
            _isDragging = false;
            var currentPoint = e.GetPosition(OverlayCanvas);

            int x = (int)Math.Min(_startPoint.X, currentPoint.X);
            int y = (int)Math.Min(_startPoint.Y, currentPoint.Y);
            int w = (int)Math.Abs(_startPoint.X - currentPoint.X);
            int h = (int)Math.Abs(_startPoint.Y - currentPoint.Y);

            if (w > 30 && h > 30)
            {
                var bounds = NativeMethods.GetVirtualScreenBounds();
                SelectedRegion = new Rectangle(bounds.X + x, bounds.Y + y, w, h);
            }
        }
    }

    private void ConfirmBtn_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedRegion.Width > 30 && SelectedRegion.Height > 30)
        {
            DialogResult = true;
            Close();
        }
    }

    private void CancelBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            DialogResult = false;
            Close();
        }
        else if (e.Key == Key.Enter && SelectedRegion.Width > 30)
        {
            DialogResult = true;
            Close();
        }
    }
}

