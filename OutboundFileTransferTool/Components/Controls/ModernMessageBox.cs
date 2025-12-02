using System.Windows;
using OutboundFileTransferTool.Views;

namespace OutboundFileTransferTool.Components
{
    public static class ModernMessageBox
    {
        public static MessageBoxResult Show(string message)
        {
            return Show(message, "메시지", MessageBoxButton.OK, MessageBoxImage.None);
        }

        public static MessageBoxResult Show(string message, string title)
        {
            return Show(message, title, MessageBoxButton.OK, MessageBoxImage.None);
        }

        public static MessageBoxResult Show(string message, string title, MessageBoxButton buttons)
        {
            return Show(message, title, buttons, MessageBoxImage.None);
        }

        public static MessageBoxResult Show(string message, string title, MessageBoxButton buttons, MessageBoxImage icon)
        {
            var messageBox = new MessageBoxView(message, title, buttons, icon)
            {
                Owner = Application.Current.MainWindow
            };

            messageBox.ShowDialog();
            return messageBox.Result;
        }
    }
}