using System.Globalization;
using System.Windows.Data;
using BudgetTracker.ViewModels;

namespace BudgetTracker.Converters;

public class ViewModeToBoolConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value?.ToString() == parameter?.ToString();
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is true && parameter is string modeName)
            return Enum.Parse(targetType, modeName);
        
        return Binding.DoNothing;
    }
}