using OutboundFileTransferTool.Components;
using System.Text.RegularExpressions;
using System.Windows.Controls;
using System.Windows;
using System.Windows.Input;
using static System.Net.Mime.MediaTypeNames;

namespace OutboundFileTransferTool.Components
{
    public class NumericTextBox : ModernTextBox
    {
        static NumericTextBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(
                typeof(NumericTextBox),
                new FrameworkPropertyMetadata(typeof(NumericTextBox)));
        }

        public static readonly DependencyProperty MinValueProperty =
            DependencyProperty.Register(
                nameof(MinValue),
                typeof(int?),
                typeof(NumericTextBox),
                new PropertyMetadata(null));

        public int? MinValue
        {
            get => (int?)GetValue(MinValueProperty);
            set => SetValue(MinValueProperty, value);
        }

        public static readonly DependencyProperty MaxValueProperty =
            DependencyProperty.Register(
                nameof(MaxValue),
                typeof(int?),
                typeof(NumericTextBox),
                new PropertyMetadata(null));

        public int? MaxValue
        {
            get => (int?)GetValue(MaxValueProperty);
            set => SetValue(MaxValueProperty, value);
        }

        public NumericTextBox()
        {
            PreviewTextInput += OnPreviewTextInput;
            TextChanged += OnTextChanged;
            DataObject.AddPastingHandler(this, OnPaste);
        }

        private void OnPreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            if (!Regex.IsMatch(e.Text, @"^[0-9]$"))
            {
                e.Handled = true;
            }
        }

        private void OnPaste(object sender, DataObjectPastingEventArgs e)
        {
            if (e.DataObject.GetDataPresent(typeof(string)))
            {
                string text = (string)e.DataObject.GetData(typeof(string));
                if (!Regex.IsMatch(text, @"^[0-9]+$"))
                {
                    e.CancelCommand();
                }
            }
            else
            {
                e.CancelCommand();
            }
        }

        private void OnTextChanged(object sender, TextChangedEventArgs e)
        {
            if (string.IsNullOrEmpty(Text))
            {
                IsValid = null;
                return;
            }

            if (int.TryParse(Text, out int value))
            {
                bool isValid = true;

                if (MinValue.HasValue && value < MinValue.Value)
                {
                    isValid = false;
                    ValidationMessage = $"최소값은 {MinValue.Value}입니다";
                }
                else if (MaxValue.HasValue && value > MaxValue.Value)
                {
                    isValid = false;
                    ValidationMessage = $"최대값은 {MaxValue.Value}입니다";
                }
                else
                {
                    ValidationMessage = "유효한 값입니다";
                }

                IsValid = isValid;
            }
        }
    }
}