using System;
using System.Globalization;
using System.Windows.Data;

namespace OutboundFileTransferTool.Utils
{
    public class BoolToModeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isServerMode)
            {
                return isServerMode ? "서버 모드" : "클라이언트 모드";
            }
            return "알 수 없음";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}