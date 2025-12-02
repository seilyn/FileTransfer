using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace OutboundFileTransferTool.Components
{
    public enum ButtonVariant
    {
        Primary,
        Secondary,
        Success,
        Danger
    }

    public class ModernButton : Button
    {
        static ModernButton()
        {
            DefaultStyleKeyProperty.OverrideMetadata(
                typeof(ModernButton),
                new FrameworkPropertyMetadata(typeof(ModernButton)));
        }

        public static readonly DependencyProperty VariantProperty =
            DependencyProperty.Register(
                nameof(Variant),
                typeof(ButtonVariant),
                typeof(ModernButton),
                new PropertyMetadata(ButtonVariant.Primary, OnVariantChanged));

        public ButtonVariant Variant
        {
            get => (ButtonVariant)GetValue(VariantProperty);
            set => SetValue(VariantProperty, value);
        }

        private static void OnVariantChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ModernButton button)
            {
                button.UpdateStyle();
            }
        }

        private void UpdateStyle()
        {
            switch (Variant)
            {
                case ButtonVariant.Primary:
                    Background = (SolidColorBrush)Application.Current.FindResource("PrimaryBrush");
                    Foreground = Brushes.White;
                    break;
                case ButtonVariant.Secondary:
                    Background = (SolidColorBrush)Application.Current.FindResource("SurfaceBrush");
                    Foreground = (SolidColorBrush)Application.Current.FindResource("TextBrush");
                    BorderBrush = (SolidColorBrush)Application.Current.FindResource("BorderBrush");
                    BorderThickness = new Thickness(1);
                    break;
                case ButtonVariant.Success:
                    Background = (SolidColorBrush)Application.Current.FindResource("SuccessBrush");
                    Foreground = Brushes.White;
                    break;
                case ButtonVariant.Danger:
                    Background = (SolidColorBrush)Application.Current.FindResource("ErrorBrush");
                    Foreground = Brushes.White;
                    break;
            }
        }

        public ModernButton()
        {
            Loaded += (s, e) => UpdateStyle();
        }
    }
}