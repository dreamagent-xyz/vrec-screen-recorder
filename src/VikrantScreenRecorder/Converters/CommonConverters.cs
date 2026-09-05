using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using Color = System.Windows.Media.Color;
using VikrantScreenRecorder.Models;

namespace VikrantScreenRecorder.Converters;

public class BoolToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool b && b)
            return new SolidColorBrush(Color.FromRgb(255, 59, 59)); // Red #FF3B3B
        return new SolidColorBrush(Color.FromRgb(52, 199, 89)); // Green #34C759
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
}

public class ModeToBgConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is RecordingMode currentMode && parameter is string paramStr && int.TryParse(paramStr, out int targetVal))
        {
            if ((int)currentMode == targetVal)
                return new SolidColorBrush(Color.FromRgb(255, 59, 59)); // Active Red #FF3B3B
        }
        return new SolidColorBrush(Color.FromRgb(30, 34, 42)); // Normal #1E222A
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
}

public class ModeToBorderConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is RecordingMode currentMode && parameter is string paramStr && int.TryParse(paramStr, out int targetVal))
        {
            if ((int)currentMode == targetVal)
                return new SolidColorBrush(Color.FromRgb(255, 82, 82)); // Active Red border #FF5252
        }
        return new SolidColorBrush(Color.FromRgb(42, 46, 56)); // Normal #2A2E38
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
}

public class AreaToBgConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string current && parameter is string target && string.Equals(current, target, StringComparison.OrdinalIgnoreCase))
        {
            return new SolidColorBrush(Color.FromRgb(255, 59, 59)); // Active Red #FF3B3B
        }
        return new SolidColorBrush(Color.FromRgb(30, 34, 42)); // Normal #1E222A
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
}

public class AreaToBorderConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string current && parameter is string target && string.Equals(current, target, StringComparison.OrdinalIgnoreCase))
        {
            return new SolidColorBrush(Color.FromRgb(255, 82, 82)); // Active Red border
        }
        return new SolidColorBrush(Color.FromRgb(42, 46, 56)); // Normal #2A2E38
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
}

public class InvertBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool b) return !b;
        return true;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
}

public class BoolToOnOffConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool b && b) return "ON";
        return "OFF";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
}

public class BoolToStatusColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool b && b)
            return new SolidColorBrush(Color.FromRgb(167, 243, 208)); // Active Green #A7F3D0
        return new SolidColorBrush(Color.FromRgb(161, 164, 172)); // Inactive Muted #A1A4AC
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
}

public class NavTabUnderlineConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string current && parameter is string target && string.Equals(current, target, StringComparison.OrdinalIgnoreCase))
        {
            return new Thickness(0, 0, 0, 3); // Bottom red underline 3px
        }
        return new Thickness(0);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
}

public class NavTabForegroundConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string current && parameter is string target && string.Equals(current, target, StringComparison.OrdinalIgnoreCase))
        {
            return new SolidColorBrush(Colors.White);
        }
        return new SolidColorBrush(Color.FromRgb(161, 164, 172)); // #A1A4AC
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
}

public class ViewToVisConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string current && parameter is string target && string.Equals(current, target, StringComparison.OrdinalIgnoreCase))
        {
            return Visibility.Visible;
        }
        return Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
}

public class ZeroToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is int count && count == 0) return Visibility.Visible;
        return Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
}
