using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using BudgetTracker.Models;

namespace BudgetTracker.Converters;

public class CategoryToGroupBrushConverter : IValueConverter
{
    private static readonly Brush NeedsBrush = MakeBrush("#718BA8");
    private static readonly Brush WantsBrush = MakeBrush("#AD829F");
    private static readonly Brush SavingsBrush = MakeBrush("#87996F");
    private static readonly Brush UnknownBrush = MakeBrush("#D5D1CB");

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string category) return UnknownBrush;
        
        if (Categories.Needs.Contains(category)) return NeedsBrush;
        if (Categories.Wants.Contains(category)) return WantsBrush;
        if (Categories.Savings.Contains(category)) return SavingsBrush;
        
        return UnknownBrush;
    }
    
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    => throw new NotSupportedException();

    private static Brush MakeBrush(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }
}