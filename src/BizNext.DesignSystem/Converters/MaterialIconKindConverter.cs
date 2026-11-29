using System.Globalization;
using System.Windows.Data;
using BizNext.DesignSystem.Utils;
using Material.Icons;

namespace BizNext.DesignSystem.Converters;

public sealed class MaterialIconKindConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        MaterialIconKindMapper.ToKind(value?.ToString());

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}