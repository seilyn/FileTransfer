using System;
using System.Globalization;
using System.Windows.Data;

namespace OutboundFileTransferTool.Utils
{
    /// <summary>
    /// Port Validation 상태를 Boolean으로 변환
    /// true일 때만 true를 반환 (null이나 false는 false 반환)
    /// </summary>
    public class PortValidationToBoolConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isValid)
            {
                return isValid;
            }
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}