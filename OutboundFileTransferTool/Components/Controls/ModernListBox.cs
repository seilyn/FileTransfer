using System.Windows;
using System.Windows.Controls;

namespace OutboundFileTransferTool.Components
{
    public class ModernListBox : ListBox
    {
        static ModernListBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(
                typeof(ModernListBox),
                new FrameworkPropertyMetadata(typeof(ModernListBox)));
        }

        protected override DependencyObject GetContainerForItemOverride()
        {
            return new ModernListBoxItem();
        }

        protected override bool IsItemItsOwnContainerOverride(object item)
        {
            return item is ModernListBoxItem;
        }
    }

    public class ModernListBoxItem : ListBoxItem
    {
        static ModernListBoxItem()
        {
            DefaultStyleKeyProperty.OverrideMetadata(
                typeof(ModernListBoxItem),
                new FrameworkPropertyMetadata(typeof(ModernListBoxItem)));
        }
    }
}