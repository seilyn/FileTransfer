using System;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace OutboundFileTransferTool.Hooks
{
    /**
     * 사용안함
     * 컴포넌트에 훅 내장
     */
    public static class UsePortValidation
    {
        public static readonly DependencyProperty IsValidProperty =
            DependencyProperty.RegisterAttached(
                "IsValid",
                typeof(bool?),
                typeof(UsePortValidation),
                new PropertyMetadata(null));

        public static bool? GetIsValid(DependencyObject obj)
        {
            return (bool?)obj.GetValue(IsValidProperty);
        }

        public static void SetIsValid(DependencyObject obj, bool? value)
        {
            obj.SetValue(IsValidProperty, value);
        }

        public static readonly DependencyProperty IsEnabledProperty =
            DependencyProperty.RegisterAttached(
                "IsEnabled",
                typeof(bool),
                typeof(UsePortValidation),
                new PropertyMetadata(false, OnIsEnabledChanged));

        public static readonly DependencyProperty CheckPortConflictProperty =
            DependencyProperty.RegisterAttached(
                "CheckPortConflict",
                typeof(bool),
                typeof(UsePortValidation),
                new PropertyMetadata(true));

        public static bool GetIsEnabled(DependencyObject obj)
        {
            return (bool)obj.GetValue(IsEnabledProperty);
        }

        public static void SetIsEnabled(DependencyObject obj, bool value)
        {
            obj.SetValue(IsEnabledProperty, value);
        }

        public static bool GetCheckPortConflict(DependencyObject obj)
        {
            return (bool)obj.GetValue(CheckPortConflictProperty);
        }

        public static void SetCheckPortConflict(DependencyObject obj, bool value)
        {
            obj.SetValue(CheckPortConflictProperty, value);
        }

        private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TextBox textBox)
            {
                if ((bool)e.NewValue)
                {
                    textBox.PreviewTextInput += OnPreviewTextInput;
                    textBox.TextChanged += OnTextChanged;
                    textBox.LostFocus += OnLostFocus;
                    DataObject.AddPastingHandler(textBox, OnPaste);
                }
                else
                {
                    textBox.PreviewTextInput -= OnPreviewTextInput;
                    textBox.TextChanged -= OnTextChanged;
                    textBox.LostFocus -= OnLostFocus;
                    DataObject.RemovePastingHandler(textBox, OnPaste);
                }
            }
        }

        private static void OnPreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            if (sender is TextBox textBox)
            {
                // Spacebar 차단
                if (e.Text.Contains(" "))
                {
                    e.Handled = true;
                    return;
                }

                // 숫자만 허용
                if (!Regex.IsMatch(e.Text, @"^[0-9]$"))
                {
                    e.Handled = true;
                    return;
                }

                // 입력 후 결과값 미리 계산 (선택된 텍스트 고려)
                string currentText = textBox.Text;
                int selectionStart = textBox.SelectionStart;
                int selectionLength = textBox.SelectionLength;

                // 선택된 부분을 제거하고 새 텍스트 삽입
                string newText;
                if (selectionLength > 0)
                {
                    // 선택된 텍스트를 제거하고 새 문자 삽입
                    newText = currentText.Remove(selectionStart, selectionLength);
                    newText = newText.Insert(selectionStart, e.Text);
                }
                else
                {
                    // 단순 삽입
                    newText = currentText.Insert(selectionStart, e.Text);
                }

                // 최대 5자리까지만 허용 (65535)
                if (newText.Length > 5)
                {
                    e.Handled = true;
                    return;
                }

                // 범위 체크 (0-65535)
                if (int.TryParse(newText, out int port))
                {
                    if (port > 65535)
                    {
                        e.Handled = true;
                        return;
                    }
                }
            }
        }

        private static void OnPaste(object sender, DataObjectPastingEventArgs e)
        {
            if (e.DataObject.GetDataPresent(typeof(string)))
            {
                string text = (string)e.DataObject.GetData(typeof(string));

                // Spacebar 차단
                if (text.Contains(" "))
                {
                    e.CancelCommand();
                    return;
                }

                // 숫자가 아니면 차단
                if (!Regex.IsMatch(text, @"^[0-9]+$"))
                {
                    e.CancelCommand();
                    return;
                }

                // 범위 체크
                if (int.TryParse(text, out int port))
                {
                    if (port < 0 || port > 65535)
                    {
                        e.CancelCommand();
                        return;
                    }
                }
                else
                {
                    // 파싱 실패 (너무 큰 숫자)
                    e.CancelCommand();
                }
            }
            else
            {
                e.CancelCommand();
            }
        }

        private static void OnTextChanged(object sender, TextChangedEventArgs e)
        {
            if (sender is TextBox textBox)
            {
                ValidatePort(textBox);
            }
        }

        private static void OnLostFocus(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox textBox)
            {
                ValidatePort(textBox);
            }
        }

        private static void ValidatePort(TextBox textBox)
        {
            string text = textBox.Text.Trim();

            if (string.IsNullOrEmpty(text))
            {
                SetValidationState(textBox, null, "포트 번호를 입력하세요 (0-65535)");
                return;
            }

            if (int.TryParse(text, out int port))
            {
                // 포트 범위 검증 (0-65535)
                if (port < 0 || port > 65535)
                {
                    SetValidationState(textBox, false, "포트 번호는 0-65535 범위여야 합니다");
                    return;
                }

                // 잘 알려진 포트 경고 (0-1023)
                if (port < 1024 && port != 0)
                {
                    SetValidationState(textBox, null,
                        $"경고: {port}번 포트는 시스템 예약 포트입니다 (0-1023)");
                    return;
                }

                // 포트 충돌 검사
                bool checkConflict = GetCheckPortConflict(textBox);
                if (checkConflict)
                {
                    bool isInUse = IsPortInUse(port);
                    if (isInUse)
                    {
                        SetValidationState(textBox, false,
                            $"포트 {port}번은 이미 사용 중입니다. 다른 포트를 선택하세요");
                        return;
                    }
                }

                // 유효한 포트
                SetValidationState(textBox, true, $"사용 가능한 포트입니다 ({port})");
            }
            else
            {
                SetValidationState(textBox, false, "올바른 숫자를 입력하세요");
            }
        }

        /// <summary>
        /// 포트가 현재 사용 중인지 확인
        /// </summary>
        private static bool IsPortInUse(int port)
        {
            try
            {
                IPGlobalProperties ipGlobalProperties = IPGlobalProperties.GetIPGlobalProperties();

                // TCP 리스너 확인
                var tcpListeners = ipGlobalProperties.GetActiveTcpListeners();
                if (tcpListeners.Any(l => l.Port == port))
                {
                    return true;
                }

                // TCP 연결 확인
                var tcpConnections = ipGlobalProperties.GetActiveTcpConnections();
                if (tcpConnections.Any(c => c.LocalEndPoint.Port == port))
                {
                    return true;
                }

                // UDP 리스너 확인
                var udpListeners = ipGlobalProperties.GetActiveUdpListeners();
                if (udpListeners.Any(l => l.Port == port))
                {
                    return true;
                }

                return false;
            }
            catch (Exception)
            {
                // 권한 문제 등으로 확인 실패 시 false 반환
                return false;
            }
        }

        private static void SetValidationState(TextBox textBox, bool? isValid, string message)
        {
            // IsValid 속성 업데이트
            SetIsValid(textBox, isValid);

            // 기존 아이콘 제거
            var parent = textBox.Parent as Grid;
            if (parent != null)
            {
                var existingIcon = parent.Children.OfType<TextBlock>()
                    .FirstOrDefault(tb => tb.Tag?.ToString() == "ValidationIcon");
                if (existingIcon != null)
                {
                    parent.Children.Remove(existingIcon);
                }
            }

            // 새 아이콘 추가
            if (parent != null)
            {
                var icon = new TextBlock
                {
                    Tag = "ValidationIcon",
                    FontSize = 18,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 0, 8, 0),
                    IsHitTestVisible = false
                };

                Grid.SetColumn(icon, Grid.GetColumn(textBox));
                Grid.SetRow(icon, Grid.GetRow(textBox));

                if (isValid == true)
                {
                    // 유효한 상태 (녹색 체크)
                    icon.Text = "✓";
                    icon.Foreground = new SolidColorBrush(Color.FromRgb(16, 185, 129));
                }
                else if (isValid == false)
                {
                    // 무효한 상태 (빨간색 X)
                    icon.Text = "✕";
                    icon.Foreground = new SolidColorBrush(Color.FromRgb(239, 68, 68));
                }
                else
                {
                    // 경고 상태 (노란색 경고)
                    icon.Text = "⚠";
                    icon.Foreground = new SolidColorBrush(Color.FromRgb(245, 158, 11));
                }

                icon.ToolTip = message;
                parent.Children.Add(icon);
            }

            textBox.ToolTip = message;
        }
    }
}