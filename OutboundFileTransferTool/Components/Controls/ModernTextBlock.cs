using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace OutboundFileTransferTool.Components
{
    public enum TextVariant
    {
        Header,      
        SubHeader,   
        Body,        
        Caption,     
        Label        
    }

    public class ModernTextBlock : TextBlock
    {
        static ModernTextBlock()
        {
            DefaultStyleKeyProperty.OverrideMetadata(
                typeof(ModernTextBlock),
                new FrameworkPropertyMetadata(typeof(ModernTextBlock)));
        }

        public static readonly DependencyProperty VariantProperty =
            DependencyProperty.Register(
                nameof(Variant),
                typeof(TextVariant),
                typeof(ModernTextBlock),
                new PropertyMetadata(TextVariant.Body, OnVariantChanged));

        public TextVariant Variant
        {
            get => (TextVariant)GetValue(VariantProperty);
            set => SetValue(VariantProperty, value);
        }

        // 볼드 여부
        public static readonly DependencyProperty IsBoldProperty =
            DependencyProperty.Register(
                nameof(IsBold),
                typeof(bool),
                typeof(ModernTextBlock),
                new PropertyMetadata(false, OnIsBoldChanged));

        public bool IsBold
        {
            get => (bool)GetValue(IsBoldProperty);
            set => SetValue(IsBoldProperty, value);
        }

        // Secondary 색상 사용 여부
        public static readonly DependencyProperty IsSecondaryProperty =
            DependencyProperty.Register(
                nameof(IsSecondary),
                typeof(bool),
                typeof(ModernTextBlock),
                new PropertyMetadata(false, OnIsSecondaryChanged));

        public bool IsSecondary
        {
            get => (bool)GetValue(IsSecondaryProperty);
            set => SetValue(IsSecondaryProperty, value);
        }

        private static void OnVariantChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ModernTextBlock textBlock)
            {
                textBlock.UpdateStyle();
            }
        }

        private static void OnIsBoldChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ModernTextBlock textBlock)
            {
                textBlock.FontWeight = (bool)e.NewValue ? FontWeights.Bold : FontWeights.Normal;
            }
        }

        private static void OnIsSecondaryChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ModernTextBlock textBlock)
            {
                textBlock.UpdateForeground();
            }
        }

        private void UpdateStyle()
        {
            switch (Variant)
            {
                case TextVariant.Header:
                    FontSize = 20;
                    FontWeight = FontWeights.Bold;
                    break;
                case TextVariant.SubHeader:
                    FontSize = 16;
                    FontWeight = FontWeights.SemiBold;
                    break;
                case TextVariant.Body:
                    FontSize = 14;
                    FontWeight = FontWeights.Normal;
                    break;
                case TextVariant.Caption:
                    FontSize = 12;
                    FontWeight = FontWeights.Normal;
                    break;
                case TextVariant.Label:
                    FontSize = 13;
                    FontWeight = FontWeights.Medium;
                    break;
            }
            UpdateForeground();
        }

        private void UpdateForeground()
        {
            if (IsSecondary)
            {
                Foreground = (SolidColorBrush)Application.Current.FindResource("TextSecondaryBrush");
            }
            else
            {
                Foreground = (SolidColorBrush)Application.Current.FindResource("TextBrush");
            }
        }

        public ModernTextBlock()
        {
            Loaded += (s, e) => UpdateStyle();
        }
    }
}