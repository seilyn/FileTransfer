using OutboundFileTransferTool.Components;
using OutboundFileTransferTool.Utils;
using System;
using System.IO;
using System.Windows;
using System.Windows.Input;

namespace OutboundFileTransferTool.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        private readonly IniManager _iniManager;
        private bool _isServerMode;
        private object _currentViewModel;
        private bool _showModeSelector = true;

        public bool IsServerMode
        {
            get => _isServerMode;
            set
            {
                SetProperty(ref _isServerMode, value);
                UpdateCurrentViewModel();
            }
        }

        public object CurrentViewModel
        {
            get => _currentViewModel;
            set => SetProperty(ref _currentViewModel, value);
        }

        public bool ShowModeSelector
        {
            get => _showModeSelector;
            set => SetProperty(ref _showModeSelector, value);
        }

        public ICommand SwitchToServerCommand { get; }
        public ICommand SwitchToClientCommand { get; }
        public ICommand ResetModeCommand { get; }

        public ServerViewModel ServerViewModel { get; }
        public ClientViewModel ClientViewModel { get; }

        public MainViewModel()
        {
            string iniPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.ini");
            _iniManager = new IniManager(iniPath);

            ServerViewModel = new ServerViewModel(_iniManager);
            ClientViewModel = new ClientViewModel(_iniManager);

            SwitchToServerCommand = new RelayCommand(_ => IsServerMode = true);
            SwitchToClientCommand = new RelayCommand(_ => IsServerMode = false);
            ResetModeCommand = new RelayCommand(_ => ResetMode());

            // 초기 ViewModel 설정
            UpdateCurrentViewModel();
        }

        private void UpdateCurrentViewModel()
        {
            CurrentViewModel = IsServerMode ? (object)ServerViewModel : ClientViewModel;
        }

        /// <summary>
        /// 저장된 모드를 초기화하고 프로그램을 재시작합니다
        /// </summary>
        private void ResetMode()
        {
            //var result = MessageBox.Show(
            //    "저장된 모드를 초기화하고 프로그램을 재시작하시겠습니까?",
            //    "모드 초기화",
            //    MessageBoxButton.YesNo,
            //    MessageBoxImage.Question
            //);

            // 25.12.01 cyyu 
            // 메시지박스 만든걸로사ㅓ용

            var result = ModernMessageBox.Show(
                "저장된 모드를 초기화하고 프로그램을 재시작하시겠습니까?",
                "모드 초기화",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question
            );

            if (result == MessageBoxResult.Yes)
            {
                // INI 파일에서 SavedMode 제거
                _iniManager.Write("General", "SavedMode", "");

                // 프로그램 재시작
                System.Diagnostics.Process.Start(
                    System.Reflection.Assembly.GetExecutingAssembly().Location
                );
                Application.Current.Shutdown();
            }
        }
    }
}