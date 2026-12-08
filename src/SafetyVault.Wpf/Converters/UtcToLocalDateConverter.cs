using System.Globalization;
using System.Windows.Data;

namespace SafetyVault.Wpf.Converters
{
    public class UtcToLocalDateConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is DateTimeOffset dateTimeOffset)
            {
                return dateTimeOffset.ToLocalTime()
                    .ToString("dd.MM.yyyy HH:mm", culture);
            }
            return string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
