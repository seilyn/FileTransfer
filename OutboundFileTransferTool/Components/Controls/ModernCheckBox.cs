using System.Windows;
using System.Windows.Controls;

namespace OutboundFileTransferTool.Components
{
    public class ModernCheckBox : CheckBox
    {
        static ModernCheckBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(
                typeof(ModernCheckBox),
                new FrameworkPropertyMetadata(typeof(ModernCheckBox)));
        }

        // 체크박스 크기 조절
        public static readonly DependencyProperty CheckBoxSizeProperty =
            DependencyProperty.Register(
                nameof(CheckBoxSize),
                typeof(double),
                typeof(ModernCheckBox),
                new PropertyMetadata(18.0));

        public double CheckBoxSize
        {
            get => (double)GetValue(CheckBoxSizeProperty);
            set => SetValue(CheckBoxSizeProperty, value);
        }
    }
}
