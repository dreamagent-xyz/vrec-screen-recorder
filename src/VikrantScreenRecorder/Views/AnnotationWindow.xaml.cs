using System;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Media;
using VikrantScreenRecorder.Native;

namespace VikrantScreenRecorder.Views;

public partial class AnnotationWindow : Window
{
    public AnnotationWindow()
    {
        InitializeComponent();
        Loaded += AnnotationWindow_Loaded;
        AnnotationCanvas.DefaultDrawingAttributes.Color = System.Windows.Media.Color.FromRgb(255, 59, 59);
        AnnotationCanvas.DefaultDrawingAttributes.Width = 4;
        AnnotationCanvas.DefaultDrawingAttributes.Height = 4;
    }

    private void AnnotationWindow_Loaded(object sender, RoutedEventArgs e)
    {
        var bounds = NativeMethods.GetVirtualScreenBounds();
        Left = bounds.X;
        Top = bounds.Y;
        Width = bounds.Width;
        Height = bounds.Height;
    }

    private void ColorRed_Click(object sender, RoutedEventArgs e) =>
        AnnotationCanvas.DefaultDrawingAttributes.Color = System.Windows.Media.Color.FromRgb(255, 59, 59);

    private void ColorYellow_Click(object sender, RoutedEventArgs e) =>
        AnnotationCanvas.DefaultDrawingAttributes.Color = System.Windows.Media.Color.FromRgb(255, 193, 7);

    private void ColorGreen_Click(object sender, RoutedEventArgs e) =>
        AnnotationCanvas.DefaultDrawingAttributes.Color = System.Windows.Media.Color.FromRgb(52, 199, 89);

    private void ColorBlue_Click(object sender, RoutedEventArgs e) =>
        AnnotationCanvas.DefaultDrawingAttributes.Color = System.Windows.Media.Color.FromRgb(59, 130, 246);

    private void ColorWhite_Click(object sender, RoutedEventArgs e) =>
        AnnotationCanvas.DefaultDrawingAttributes.Color = Colors.White;

    private void Clear_Click(object sender, RoutedEventArgs e) => AnnotationCanvas.Strokes.Clear();

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
