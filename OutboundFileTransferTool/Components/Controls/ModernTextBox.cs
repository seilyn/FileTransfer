using System;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace OutboundFileTransferTool.Components
{
    public class ModernTextBox : TextBox
    {
        static ModernTextBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(
                typeof(ModernTextBox),
                new FrameworkPropertyMetadata(typeof(ModernTextBox)));
        }

        public ModernTextBox()
        {
            // 이벤트 핸들러 등록
            PreviewTextInput += OnPreviewTextInput;
            TextChanged += OnTextChanged;
            LostFocus += OnLostFocus;
            DataObject.AddPastingHandler(this, OnPaste);
        }

        #region Placeholder 속성
        public static readonly DependencyProperty PlaceholderProperty =
            DependencyProperty.Register(
                nameof(Placeholder),
                typeof(string),
                typeof(ModernTextBox),
                new PropertyMetadata(string.Empty));

        public string Placeholder
        {
            get => (string)GetValue(PlaceholderProperty);
            set => SetValue(PlaceholderProperty, value);
        }
        #endregion

        #region Icon 속성
        public static readonly DependencyProperty IconProperty =
            DependencyProperty.Register(
                nameof(Icon),
                typeof(string),
                typeof(ModernTextBox),
                new PropertyMetadata(string.Empty));

        public string Icon
        {
            get => (string)GetValue(IconProperty);
            set => SetValue(IconProperty, value);
        }
        #endregion

        #region Validation 타입
        public static readonly DependencyProperty ValidationTypeProperty =
            DependencyProperty.Register(
                nameof(ValidationType),
                typeof(TextBoxValidationType),
                typeof(ModernTextBox),
                new PropertyMetadata(TextBoxValidationType.None));

        public TextBoxValidationType ValidationType
        {
            get => (TextBoxValidationType)GetValue(ValidationTypeProperty);
            set => SetValue(ValidationTypeProperty, value);
        }
        #endregion

        #region CheckPortConflict 속성
        public static readonly DependencyProperty CheckPortConflictProperty =
            DependencyProperty.Register(
                nameof(CheckPortConflict),
                typeof(bool),
                typeof(ModernTextBox),
                new PropertyMetadata(true));

        public bool CheckPortConflict
        {
            get => (bool)GetValue(CheckPortConflictProperty);
            set => SetValue(CheckPortConflictProperty, value);
        }
        #endregion

        #region IsValid 속성
        public static readonly DependencyProperty IsValidProperty =
            DependencyProperty.Register(
                nameof(IsValid),
                typeof(bool?),
                typeof(ModernTextBox),
                new PropertyMetadata(null));

        public bool? IsValid
        {
            get => (bool?)GetValue(IsValidProperty);
            set => SetValue(IsValidProperty, value);
        }
        #endregion

        #region ValidationMessage 속성
        public static readonly DependencyProperty ValidationMessageProperty =
            DependencyProperty.Register(
                nameof(ValidationMessage),
                typeof(string),
                typeof(ModernTextBox),
                new PropertyMetadata(string.Empty));

        public string ValidationMessage
        {
            get => (string)GetValue(ValidationMessageProperty);
            set => SetValue(ValidationMessageProperty, value);
        }
        #endregion

        #region 입력 이벤트 처리
        private void OnPreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            if (ValidationType == TextBoxValidationType.None)
                return;

            switch (ValidationType)
            {
                case TextBoxValidationType.IpAddress:
                    e.Handled = !ValidateIpInput(e.Text);
                    break;
                case TextBoxValidationType.Port:
                    e.Handled = !ValidatePortInput(e.Text);
                    break;
            }
        }

        private void OnPaste(object sender, DataObjectPastingEventArgs e)
        {
            if (ValidationType == TextBoxValidationType.None)
                return;

            if (e.DataObject.GetDataPresent(typeof(string)))
            {
                string text = (string)e.DataObject.GetData(typeof(string));
                bool isValid = false;

                switch (ValidationType)
                {
                    case TextBoxValidationType.IpAddress:
                        isValid = ValidateIpPaste(text);
                        break;
                    case TextBoxValidationType.Port:
                        isValid = ValidatePortPaste(text);
                        break;
                }

                if (!isValid)
                    e.CancelCommand();
            }
            else
            {
                e.CancelCommand();
            }
        }

        private void OnTextChanged(object sender, TextChangedEventArgs e)
        {
            if (ValidationType == TextBoxValidationType.None)
                return;

            ValidateText();
        }

        private void OnLostFocus(object sender, RoutedEventArgs e)
        {
            if (ValidationType == TextBoxValidationType.None)
                return;

            ValidateText();
        }
        #endregion

        #region IP Validation
        private bool ValidateIpInput(string input)
        {
            // 숫자와 점만 허용
            if (!Regex.IsMatch(input, @"^[0-9.]$"))
                return false;

            string currentText = Text;
            int selectionStart = SelectionStart;
            int selectionLength = SelectionLength;

            string newText;
            if (selectionLength > 0)
            {
                newText = currentText.Remove(selectionStart, selectionLength);
                newText = newText.Insert(selectionStart, input);
            }
            else
            {
                newText = currentText.Insert(selectionStart, input);
            }

            // 최대 길이 체크
            if (newText.Length > 15)
                return false;

            // 점 연속 방지
            if (input == ".")
            {
                if (selectionLength > 0)
                {
                    if (selectionStart > 0 && currentText[selectionStart - 1] == '.')
                        return false;
                }
                else
                {
                    if (selectionStart == 0 || currentText[selectionStart - 1] == '.')
                        return false;
                }
            }

            // 점 개수 제한
            if (newText.Count(c => c == '.') > 3)
                return false;

            // 각 옥텟 255 이하
            string[] parts = newText.Split('.');
            foreach (string part in parts)
            {
                if (!string.IsNullOrEmpty(part) && int.TryParse(part, out int num))
                {
                    if (num > 255)
                        return false;
                }
            }

            return true;
        }

        private bool ValidateIpPaste(string text)
        {
            if (!Regex.IsMatch(text, @"^[0-9.]+$"))
                return false;

            if (text.Length > 15)
                return false;

            string[] parts = text.Split('.');
            if (parts.Length > 4)
                return false;

            foreach (string part in parts)
            {
                if (!string.IsNullOrEmpty(part))
                {
                    if (!int.TryParse(part, out int num) || num > 255)
                        return false;
                }
            }

            return true;
        }

        private void ValidateIpAddress()
        {
            string text = Text.Trim();

            if (string.IsNullOrEmpty(text))
            {
                SetValidationState(null, "IP 주소를 입력하세요 (예: 192.168.1.1)");
                return;
            }

            if (IPAddress.TryParse(text, out _))
            {
                SetValidationState(true, "유효한 IP 주소입니다");
            }
            else
            {
                string[] parts = text.Split('.');
                if (parts.Length <= 4)
                {
                    bool allPartsValid = parts.All(part =>
                        string.IsNullOrEmpty(part) ||
                        (int.TryParse(part, out int num) && num >= 0 && num <= 255));

                    if (allPartsValid && parts.Length < 4)
                    {
                        SetValidationState(null, "IP 주소를 입력하세요 (예: 192.168.1.1)");
                    }
                    else if (!allPartsValid)
                    {
                        SetValidationState(false, "유효하지 않은 IP 주소입니다");
                    }
                }
                else
                {
                    SetValidationState(false, "유효하지 않은 IP 주소입니다");
                }
            }
        }
        #endregion

        #region Port Validation
        private bool ValidatePortInput(string input)
        {
            // Spacebar 차단
            if (input.Contains(" "))
                return false;

            // 숫자만 허용
            if (!Regex.IsMatch(input, @"^[0-9]$"))
                return false;

            string currentText = Text;
            int selectionStart = SelectionStart;
            int selectionLength = SelectionLength;

            string newText;
            if (selectionLength > 0)
            {
                newText = currentText.Remove(selectionStart, selectionLength);
                newText = newText.Insert(selectionStart, input);
            }
            else
            {
                newText = currentText.Insert(selectionStart, input);
            }

            // 최대 5자리
            if (newText.Length > 5)
                return false;

            // 범위 체크
            if (int.TryParse(newText, out int port))
            {
                if (port > 65535)
                    return false;
            }

            return true;
        }

        private bool ValidatePortPaste(string text)
        {
            if (text.Contains(" "))
                return false;

            if (!Regex.IsMatch(text, @"^[0-9]+$"))
                return false;

            if (int.TryParse(text, out int port))
            {
                return port >= 0 && port <= 65535;
            }

            return false;
        }

        private void ValidatePort()
        {
            string text = Text.Trim();

            if (string.IsNullOrEmpty(text))
            {
                SetValidationState(null, "포트 번호를 입력하세요 (0-65535)");
                return;
            }

            if (int.TryParse(text, out int port))
            {
                if (port < 0 || port > 65535)
                {
                    SetValidationState(false, "포트 번호는 0-65535 범위여야 합니다");
                    return;
                }

                if (port < 1024 && port != 0)
                {
                    SetValidationState(null, $"경고: {port}번 포트는 시스템 예약 포트입니다");
                    return;
                }

                if (CheckPortConflict && IsPortInUse(port))
                {
                    SetValidationState(false, $"포트 {port}번은 이미 사용 중입니다");
                    return;
                }

                SetValidationState(true, $"사용 가능한 포트입니다 ({port})");
            }
            else
            {
                SetValidationState(false, "올바른 숫자를 입력하세요");
            }
        }

        private bool IsPortInUse(int port)
        {
            try
            {
                var ipGlobalProperties = IPGlobalProperties.GetIPGlobalProperties();
                var tcpListeners = ipGlobalProperties.GetActiveTcpListeners();
                var tcpConnections = ipGlobalProperties.GetActiveTcpConnections();
                var udpListeners = ipGlobalProperties.GetActiveUdpListeners();

                return tcpListeners.Any(l => l.Port == port) ||
                       tcpConnections.Any(c => c.LocalEndPoint.Port == port) ||
                       udpListeners.Any(l => l.Port == port);
            }
            catch
            {
                return false;
            }
        }
        #endregion

        #region Validation 실행
        private void ValidateText()
        {
            switch (ValidationType)
            {
                case TextBoxValidationType.IpAddress:
                    ValidateIpAddress();
                    break;
                case TextBoxValidationType.Port:
                    ValidatePort();
                    break;
            }
        }
        #endregion

        #region Validation 상태 설정
        private void SetValidationState(bool? isValid, string message)
        {
            IsValid = isValid;
            ValidationMessage = message;
            ToolTip = message;

            // 아이콘 업데이트
            //UpdateValidationIcon(isValid, message);
        }

        private void UpdateValidationIcon(bool? isValid, string message)
        {
            var parent = Parent as Grid;
            if (parent == null)
                return;

            // 기존 아이콘 제거
            var existingIcon = parent.Children.OfType<TextBlock>()
                .FirstOrDefault(tb => tb.Tag?.ToString() == "ValidationIcon");
            if (existingIcon != null)
            {
                parent.Children.Remove(existingIcon);
            }

            // 새 아이콘 추가
            if (isValid.HasValue)
            {
                var icon = new TextBlock
                {
                    Tag = "ValidationIcon",
                    FontSize = 18,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 0, 8, 0),
                    IsHitTestVisible = false,
                    ToolTip = message
                };

                Grid.SetColumn(icon, Grid.GetColumn(this));
                Grid.SetRow(icon, Grid.GetRow(this));

                if (isValid == true)
                {
                    icon.Text = "✓";
                    icon.Foreground = new SolidColorBrush(Color.FromRgb(16, 185, 129));
                }
                else if (isValid == false)
                {
                    icon.Text = "✕";
                    icon.Foreground = new SolidColorBrush(Color.FromRgb(239, 68, 68));
                }
                else
                {
                    icon.Text = "⚠";
                    icon.Foreground = new SolidColorBrush(Color.FromRgb(245, 158, 11));
                }

                parent.Children.Add(icon);
            }
        }
        #endregion
    }

    /// <summary>
    /// TextBox Validation 타입
    /// </summary>
    public enum TextBoxValidationType
    {
        /// <summary>Validation 없음</summary>
        None,
        /// <summary>IP 주소 Validation</summary>
        IpAddress,
        /// <summary>포트 번호 Validation</summary>
        Port
    }
}