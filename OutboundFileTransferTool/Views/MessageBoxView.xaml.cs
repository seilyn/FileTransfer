using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace OutboundFileTransferTool.Views
{
    public partial class MessageBoxView : Window
    {
        public MessageBoxResult Result { get; private set; } = MessageBoxResult.None;

        public MessageBoxView(string message, string title, MessageBoxButton buttons, MessageBoxImage icon)
        {
            InitializeComponent();

            MessageText.Text = message;
            TitleText.Text = title;

            SetupIcon(icon);
            SetupButtons(buttons);
        }

        private void SetupIcon(MessageBoxImage icon)
        {
            switch (icon)
            {
                case MessageBoxImage.Information:
                    IconBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#3B82F6"));
                    IconPath.Data = Geometry.Parse("M12 2C6.48 2 2 6.48 2 12s4.48 10 10 10 10-4.48 10-10S17.52 2 12 2zm1 15h-2v-2h2v2zm0-4h-2V7h2v6z");
                    break;

                case MessageBoxImage.Warning:
                    IconBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F59E0B"));
                    IconPath.Data = Geometry.Parse("M1 21h22L12 2 1 21zm12-3h-2v-2h2v2zm0-4h-2v-4h2v4z");
                    break;

                case MessageBoxImage.Error:
                    IconBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF4444"));
                    IconPath.Data = Geometry.Parse("M12 2C6.48 2 2 6.48 2 12s4.48 10 10 10 10-4.48 10-10S17.52 2 12 2zm1 15h-2v-2h2v2zm0-4h-2V7h2v6z");
                    break;

                case MessageBoxImage.Question:
                    IconBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#8B5CF6"));
                    IconPath.Data = Geometry.Parse("M12 2C6.48 2 2 6.48 2 12s4.48 10 10 10 10-4.48 10-10S17.52 2 12 2zm1 17h-2v-2h2v2zm2.07-7.75l-.9.92C13.45 12.9 13 13.5 13 15h-2v-.5c0-1.1.45-2.1 1.17-2.83l1.24-1.26c.37-.36.59-.86.59-1.41 0-1.1-.9-2-2-2s-2 .9-2 2H8c0-2.21 1.79-4 4-4s4 1.79 4 4c0 .88-.36 1.68-.93 2.25z");
                    break;

                default:
                    IconBorder.Visibility = Visibility.Collapsed;
                    break;
            }
        }

        private void SetupButtons(MessageBoxButton buttons)
        {
            ButtonPanel.Children.Clear();

            switch (buttons)
            {
                case MessageBoxButton.OK:
                    AddButton("확인", MessageBoxResult.OK, true);
                    break;

                case MessageBoxButton.OKCancel:
                    AddButton("취소", MessageBoxResult.Cancel, false, true);
                    AddButton("확인", MessageBoxResult.OK, true);
                    break;

                case MessageBoxButton.YesNo:
                    AddButton("아니오", MessageBoxResult.No, false, true);
                    AddButton("예", MessageBoxResult.Yes, true);
                    break;

                case MessageBoxButton.YesNoCancel:
                    AddButton("취소", MessageBoxResult.Cancel, false, true);
                    AddButton("아니오", MessageBoxResult.No, false, true);
                    AddButton("예", MessageBoxResult.Yes, true);
                    break;
            }
        }

        private void AddButton(string content, MessageBoxResult result, bool isPrimary, bool isSecondary = false)
        {
            var button = new Button
            {
                Content = content,
                Width = 100,
                Margin = new Thickness(8, 0, 0, 0),
                Style = isPrimary
                    ? (Style)FindResource("ModernButton")
                    : (Style)FindResource("SecondaryButton")
            };

            button.Click += (s, e) =>
            {
                Result = result;
                DialogResult = true;
                Close();
            };

            ButtonPanel.Children.Add(button);
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Result = MessageBoxResult.Cancel;
            DialogResult = false;
            Close();
        }

        protected override void OnMouseLeftButtonDown(System.Windows.Input.MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            DragMove();
        }
    }
}