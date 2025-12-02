using OutboundFileTransferTool.Utils;
using OutboundFileTransferTool.ViewModels;
using System;
using System.IO;
using System.Threading;
using System.Windows;
using Application = System.Windows.Application;

namespace OutboundFileTransferTool
{
    public partial class App : Application
    {
        private Mutex _mutex;
        private IniManager _iniManager;

        protected override void OnStartup(StartupEventArgs e)
        {
            bool createdNew;
            _mutex = new Mutex(true, "OutboundFileTransferTool", out createdNew);

            if (!createdNew)
            {
                System.Windows.Forms.MessageBox.Show(
                    "프로그램이 이미 실행 중입니다.",
                    "경고",
                    System.Windows.Forms.MessageBoxButtons.OK,
                    System.Windows.Forms.MessageBoxIcon.Warning
                );
                Shutdown();
                return;
            }

            try
            {
                System.Windows.Forms.Application.EnableVisualStyles();

                // IniManager 초기화
                string iniPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.ini");
                _iniManager = new IniManager(iniPath);

                // 저장된 모드 확인
                string savedMode = _iniManager.Read("General", "SavedMode", "");
                bool isServerMode;
                bool showModeSelector = true;

                if (string.IsNullOrEmpty(savedMode))
                {
                    // 저장된 모드가 없으면 모드 선택 다이얼로그 표시
                    var modeSelectionWindow = new ModeSelectionView();
                    if (modeSelectionWindow.ShowDialog() == true)
                    {
                        isServerMode = modeSelectionWindow.IsServerMode;

                        // 선택한 모드를 INI 파일에 저장
                        _iniManager.Write("General", "SavedMode", isServerMode ? "Server" : "Client");
                        showModeSelector = false;
                    }
                    else
                    {
                        Shutdown();
                        return;
                    }
                }
                else
                {
                    // 저장된 모드로 자동 실행
                    isServerMode = savedMode.Equals("Server", StringComparison.OrdinalIgnoreCase);
                    showModeSelector = false;
                }

                // 메인 윈도우 생성
                var mainWindow = new MainWindow();
                var mainViewModel = new MainViewModel
                {
                    IsServerMode = isServerMode,
                    ShowModeSelector = showModeSelector
                };
                mainWindow.DataContext = mainViewModel;
                mainWindow.Show();
            }
            catch (Exception ex)
            {
                Log.Error(ex);
                Shutdown();
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            base.OnExit(e);
            if (_mutex != null)
            {
                _mutex.ReleaseMutex();
                _mutex.Dispose();
                _mutex = null;
            }
        }
    }
}