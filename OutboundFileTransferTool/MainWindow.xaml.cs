using System;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Forms;
using Application = System.Windows.Application;

namespace OutboundFileTransferTool
{
    public partial class MainWindow : Window
    {
        private NotifyIcon notifyIcon;
        private bool isExiting = false;

        public string AppVersion { get; }

        public MainWindow()
        {
            // 어셈블리 버전 가져오기
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            AppVersion = $"v{version.Major}.{version.Minor}.{version.Build}";

            InitializeComponent();

            Title = $"파일 전송 시스템 {AppVersion}";

            DataContext = this;
            InitializeTrayIcon();
        }
        private void InitializeTrayIcon()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var iconPath = System.IO.Path.Combine(baseDir, "Images", "program-icon.ico");

            if (!System.IO.File.Exists(iconPath))
            {
                // 디버깅용: 경로 틀렸는지 바로 확인
                System.Windows.MessageBox.Show($"Icon 파일을 찾을 수 없습니다.\n{iconPath}");
            }

            notifyIcon = new NotifyIcon
            {
                Icon = new System.Drawing.Icon(iconPath),
                Visible = true,
                Text = "파일 전송 시스템"
            };

            var contextMenu = new ContextMenuStrip();
            contextMenu.Items.Add("열기", null, OnTrayOpen);
            contextMenu.Items.Add(new ToolStripSeparator());
            contextMenu.Items.Add("종료", null, OnTrayExit);

            notifyIcon.ContextMenuStrip = contextMenu;
            notifyIcon.DoubleClick += (s, e) => RestoreWindow();
        }


        // 창 상태 변경 이벤트
        protected override void OnStateChanged(System.EventArgs e)
        {
            base.OnStateChanged(e);

            if (WindowState == WindowState.Minimized)
            {
                Hide();
                notifyIcon.Visible = true;

                notifyIcon.ShowBalloonTip(
                    2000,
                    "파일 전송 시스템",
                    "트레이로 최소화되었습니다. 더블클릭하면 복원됩니다.",
                    ToolTipIcon.Info
                );
            }
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!isExiting)
            {
                // X 버튼 클릭 시 트레이로 최소화
                e.Cancel = true;
                WindowState = WindowState.Minimized;
            }
            base.OnClosing(e);
        }

        private void RestoreWindow()
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
            notifyIcon.Visible = false;
        }

        private void OnTrayOpen(object sender, System.EventArgs e)
        {
            RestoreWindow();
        }

        private void OnTrayExit(object sender, System.EventArgs e)
        {
            isExiting = true;
            notifyIcon.Visible = false;
            Application.Current.Shutdown();
        }

        protected override void OnClosed(System.EventArgs e)
        {
            notifyIcon?.Dispose();
            base.OnClosed(e);
            Application.Current.Shutdown();
        }
    }
}