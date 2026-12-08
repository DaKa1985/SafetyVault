using System.Globalization;
using System.Windows.Data;

namespace SafetyVault.Wpf.Converters
{
    public class FileSizeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is long fileSize)
            {
                if (fileSize < 1024)
                {
                    return $"{fileSize.ToString("0", culture)} B";
                }
                else if (fileSize < 1024 * 1024)
                {
                    return $"{(fileSize / 1024.0).ToString("0", culture)} KB";
                }
                else
                {
                    return $"{(fileSize / (1024.0 * 1024.0)).ToString("0.0", culture)} MB";
                }
            }
            return string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
