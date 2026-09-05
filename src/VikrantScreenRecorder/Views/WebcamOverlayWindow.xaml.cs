using System;
using System.Windows;
using System.Windows.Input;
using VikrantScreenRecorder.Services;

namespace VikrantScreenRecorder.Views;

public partial class WebcamOverlayWindow : Window
{
    private readonly ISettingsService _settingsService;

    public WebcamOverlayWindow(ISettingsService settingsService)
    {
        InitializeComponent();
        _settingsService = settingsService;
        Loaded += WebcamOverlayWindow_Loaded;
        LocationChanged += (s, e) => SavePosition();
        SizeChanged += (s, e) => SavePosition();
    }

    private void WebcamOverlayWindow_Loaded(object sender, RoutedEventArgs e)
    {
        var s = _settingsService.Current;
        Left = s.WebcamX;
        Top = s.WebcamY;
        Width = s.WebcamWidth > 80 ? s.WebcamWidth : 220;
        Height = s.WebcamHeight > 80 ? s.WebcamHeight : 220;
        ApplyShape(s.WebcamShape);
    }

    public void ApplyShape(string shape)
    {
        switch (shape)
        {
            case "Circle":
                OverlayContainer.CornerRadius = new CornerRadius(Width / 2);
                break;
            case "RoundedRectangle":
                OverlayContainer.CornerRadius = new CornerRadius(18);
                break;
            case "Rectangle":
            default:
                OverlayContainer.CornerRadius = new CornerRadius(0);
                break;
        }
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void SavePosition()
    {
        var s = _settingsService.Current;
        s.WebcamX = Left;
        s.WebcamY = Top;
        s.WebcamWidth = Width;
        s.WebcamHeight = Height;
        if (s.WebcamShape == "Circle")
        {
            OverlayContainer.CornerRadius = new CornerRadius(Width / 2);
        }
        _settingsService.Save();
    }
}
