using System.Linq;
using System.Net;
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
    public static class UseIpValidation
    {
        public static readonly DependencyProperty IsValidProperty =
            DependencyProperty.RegisterAttached(
                "IsValid",
                typeof(bool?),
                typeof(UseIpValidation),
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
                typeof(UseIpValidation),
                new PropertyMetadata(false, OnIsEnabledChanged));

        public static bool GetIsEnabled(DependencyObject obj)
        {
            return (bool)obj.GetValue(IsEnabledProperty);
        }

        public static void SetIsEnabled(DependencyObject obj, bool value)
        {
            obj.SetValue(IsEnabledProperty, value);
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
                // 숫자와 점(.)만 허용
                if (!Regex.IsMatch(e.Text, @"^[0-9.]$"))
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
                    newText = currentText.Remove(selectionStart, selectionLength);
                    newText = newText.Insert(selectionStart, e.Text);
                }
                else
                {
                    newText = currentText.Insert(selectionStart, e.Text);
                }

                // 최대 길이 체크 (255.255.255.255 = 15자)
                if (newText.Length > 15)
                {
                    e.Handled = true;
                    return;
                }

                // 점(.)이 연속으로 나오는 것 방지
                if (e.Text == ".")
                {
                    // 선택이 있으면 선택 전 문자 확인
                    if (selectionLength > 0)
                    {
                        if (selectionStart > 0 && currentText[selectionStart - 1] == '.')
                        {
                            e.Handled = true;
                            return;
                        }
                    }
                    else
                    {
                        // 선택이 없으면 커서 앞 문자 확인
                        if (selectionStart == 0 || currentText[selectionStart - 1] == '.')
                        {
                            e.Handled = true;
                            return;
                        }
                    }
                }

                // 점(.)이 4개 이상 나오는 것 방지
                int dotCount = newText.Count(c => c == '.');
                if (dotCount > 3)
                {
                    e.Handled = true;
                    return;
                }

                // 각 옥텟이 255를 초과하지 않도록 체크
                string[] parts = newText.Split('.');
                foreach (string part in parts)
                {
                    if (!string.IsNullOrEmpty(part))
                    {
                        if (int.TryParse(part, out int num))
                        {
                            if (num > 255)
                            {
                                e.Handled = true;
                                return;
                            }
                        }
                    }
                }
            }
        }

        private static void OnPaste(object sender, DataObjectPastingEventArgs e)
        {
            if (e.DataObject.GetDataPresent(typeof(string)))
            {
                string text = (string)e.DataObject.GetData(typeof(string));

                // 숫자와 점만 허용
                if (!Regex.IsMatch(text, @"^[0-9.]+$"))
                {
                    e.CancelCommand();
                    return;
                }

                // 최대 길이 체크
                if (text.Length > 15)
                {
                    e.CancelCommand();
                    return;
                }

                // IP 주소 형식 체크
                if (!IPAddress.TryParse(text, out _))
                {
                    // 불완전한 IP도 허용하되, 각 옥텟이 255 이하인지 체크
                    string[] parts = text.Split('.');
                    if (parts.Length > 4)
                    {
                        e.CancelCommand();
                        return;
                    }

                    foreach (string part in parts)
                    {
                        if (!string.IsNullOrEmpty(part))
                        {
                            if (!int.TryParse(part, out int num) || num > 255)
                            {
                                e.CancelCommand();
                                return;
                            }
                        }
                    }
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
                ValidateIpAddress(textBox);
            }
        }

        private static void OnLostFocus(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox textBox)
            {
                ValidateIpAddress(textBox);
            }
        }

        private static void ValidateIpAddress(TextBox textBox)
        {
            string text = textBox.Text.Trim();

            if (string.IsNullOrEmpty(text))
            {
                SetValidationState(textBox, null);
                return;
            }

            // IP 주소 형식 검증
            if (IPAddress.TryParse(text, out IPAddress ipAddress))
            {
                // 유효한 IP 주소
                SetValidationState(textBox, true);
            }
            else
            {
                // 입력 중일 수 있으므로 경고만 표시
                // 예: "192.168." 같은 불완전한 입력
                string[] parts = text.Split('.');

                if (parts.Length <= 4)
                {
                    bool allPartsValid = true;
                    foreach (string part in parts)
                    {
                        if (!string.IsNullOrEmpty(part))
                        {
                            if (!int.TryParse(part, out int num) || num < 0 || num > 255)
                            {
                                allPartsValid = false;
                                break;
                            }
                        }
                    }

                    if (allPartsValid && parts.Length < 4)
                    {
                        // 아직 입력 중 (예: "192.168.1")
                        SetValidationState(textBox, null);
                    }
                    else if (!allPartsValid)
                    {
                        // 잘못된 값
                        SetValidationState(textBox, false);
                    }
                }
                else
                {
                    // 점이 너무 많음
                    SetValidationState(textBox, false);
                }
            }
        }

        private static void SetValidationState(TextBox textBox, bool? isValid)
        {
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

            string message;

            // 새 아이콘 추가
            if (parent != null && isValid.HasValue)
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
                    // 유효한 상태
                    icon.Text = "✓";
                    icon.Foreground = new SolidColorBrush(Color.FromRgb(16, 185, 129));
                    message = "유효한 IP 주소입니다";
                }
                else
                {
                    // 무효한 상태
                    icon.Text = "✕";
                    icon.Foreground = new SolidColorBrush(Color.FromRgb(239, 68, 68));
                    message = "유효하지 않은 IP 주소입니다 (예: 192.168.1.1)";
                }

                icon.ToolTip = message;
                textBox.ToolTip = message;
                parent.Children.Add(icon);
            }
            else
            {
                // 기본 상태 (입력 중)
                textBox.ToolTip = "IP 주소를 입력하세요 (예: 192.168.1.1)";
            }
        }
    }
}