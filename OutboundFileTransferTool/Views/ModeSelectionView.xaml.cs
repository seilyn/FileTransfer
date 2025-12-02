using System.Windows;

namespace OutboundFileTransferTool
{
    public partial class ModeSelectionView : Window
    {
        public bool IsServerMode { get; private set; }

        public ModeSelectionView()
        {
            InitializeComponent();
        }

        private void BtnServerMode_Click(object sender, RoutedEventArgs e)
        {
            IsServerMode = true;
            DialogResult = true;
        }

        private void BtnClientMode_Click(object sender, RoutedEventArgs e)
        {
            IsServerMode = false;
            DialogResult = true;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}