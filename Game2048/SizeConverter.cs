using System;
using System.Globalization;
using System.Windows.Data;

namespace Game2048
{
    public class SizeConverter : IValueConverter
    {
        public static SizeConverter Instance = new SizeConverter();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int gridSize)
            {
                return gridSize * 110;
            }
            return 440;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}