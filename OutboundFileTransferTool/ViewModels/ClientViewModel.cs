using OutboundFileTransferTool.Components;
using OutboundFileTransferTool.Sockets;
using OutboundFileTransferTool.Utils;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Input;

namespace OutboundFileTransferTool.ViewModels
{
    public class ClientViewModel : ViewModelBase
    {
        private readonly IniManager _iniManager;
        private readonly SocketClient _client;
        private bool _isConnected;
        private string _serverIp;
        private int _serverPort;
        private string _clientId;
        private string _saveDirectory;
        private string _statusMessage;
        private string _currentFileName;
        private int _downloadProgress;

        public bool IsConnected
        {
            get => _isConnected;
            set => SetProperty(ref _isConnected, value);
        }

        public string ServerIp
        {
            get => _serverIp;
            set
            {
                if (SetProperty(ref _serverIp, value))
                {
                    _iniManager.Write("Client", "ServerIp", value);
                }
            }
        }

        public int ServerPort
        {
            get => _serverPort;
            set
            {
                if (SetProperty(ref _serverPort, value))
                {
                    _iniManager.Write("Client", "ServerPort", value.ToString());
                }
            }
        }

        public string ClientId
        {
            get => _clientId;
            set
            {
                if (SetProperty(ref _clientId, value))
                {
                    _iniManager.Write("Client", "ClientId", value);
                }
            }
        }

        public string SaveDirectory
        {
            get => _saveDirectory;
            set
            {
                if (SetProperty(ref _saveDirectory, value))
                {
                    _iniManager.Write("Client", "SaveDirectory", value);
                }
            }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public string CurrentFileName
        {
            get => _currentFileName;
            set => SetProperty(ref _currentFileName, value);
        }

        public int DownloadProgress
        {
            get => _downloadProgress;
            set => SetProperty(ref _downloadProgress, value);
        }

        public ObservableCollection<string> Logs { get; }
        public ObservableCollection<string> ReceivedFiles { get; }

        public ICommand ConnectCommand { get; }
        public ICommand DisconnectCommand { get; }
        public ICommand BrowseDirectoryCommand { get; }
        public ICommand ClearLogsCommand { get; }
        public ICommand OpenSaveFolderCommand { get; }

        public ClientViewModel(IniManager iniManager)
        {
            _iniManager = iniManager;
            _client = new SocketClient();

            Logs = new ObservableCollection<string>();
            ReceivedFiles = new ObservableCollection<string>();

            ConnectCommand = new RelayCommand(_ => Connect(), _ => !IsConnected);
            DisconnectCommand = new RelayCommand(_ => Disconnect(), _ => IsConnected);
            BrowseDirectoryCommand = new RelayCommand(_ => BrowseDirectory());
            ClearLogsCommand = new RelayCommand(_ => Logs.Clear());
            OpenSaveFolderCommand = new RelayCommand(_ => OpenSaveFolder());

            // 이벤트 구독
            _client.OnLog += AddLog;
            _client.OnFileReceiveProgress += OnFileReceiveProgress;
            _client.OnFileReceived += OnFileReceived;

            // 연결 상태 이벤트 구독
            _client.OnConnected += HandleConnected;
            _client.OnDisconnected += HandleDisconnected;

            // 설정 로드
            ServerIp = _iniManager.Read("Client", "ServerIp", "127.0.0.1");
            ServerPort = _iniManager.ReadInt("Client", "ServerPort", 9999);
            ClientId = _iniManager.Read("Client", "ClientId", Environment.MachineName);
            SaveDirectory = _iniManager.Read("Client", "SaveDirectory",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "ReceivedFiles"));

            StatusMessage = "연결 대기 중";
        }

        private async void Connect()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(ServerIp))
                {
                    ModernMessageBox.Show("서버 IP를 입력해주세요.", "경고", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(ClientId))
                {
                    ModernMessageBox.Show("클라이언트 ID를 입력해주세요.", "경고", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                await _client.ConnectAsync(ServerIp, ServerPort, ClientId, SaveDirectory);
                //IsConnected = true;
                //StatusMessage = $"서버 연결됨 ({ServerIp}:{ServerPort})";
            }
            catch (Exception ex)
            {
                AddLog($"연결 실패: {ex.Message}");
                ModernMessageBox.Show($"연결 실패: {ex.Message}", "오류", MessageBoxButton.OK, MessageBoxImage.Error);
                // 실패하면 버튼상태 갱신해줌.
                Application.Current.Dispatcher.Invoke(CommandManager.InvalidateRequerySuggested);

            }
        }


        private void HandleConnected()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                IsConnected = true;
                StatusMessage = $"서버 연결됨 ({ServerIp}:{ServerPort})";
                CommandManager.InvalidateRequerySuggested(); // 버튼 CanExecute 갱신
            });
        }

        private void HandleDisconnected()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                IsConnected = false;
                StatusMessage = "연결 끊김";
                CurrentFileName = string.Empty;
                DownloadProgress = 0;
                CommandManager.InvalidateRequerySuggested();
            });
        }


        private void Disconnect()
        {
            _client.Disconnect();
            //IsConnected = false;
            //StatusMessage = "연결 끊김";
            //CurrentFileName = string.Empty;
            //DownloadProgress = 0;
        }

        private void BrowseDirectory()
        {
            using (var dialog = new System.Windows.Forms.FolderBrowserDialog())
            {
                dialog.Description = "파일 저장 폴더 선택";
                dialog.SelectedPath = SaveDirectory;

                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    SaveDirectory = dialog.SelectedPath;
                }
            }
        }

        private void OpenSaveFolder()
        {
            try
            {
                if (Directory.Exists(SaveDirectory))
                {
                    System.Diagnostics.Process.Start("explorer.exe", SaveDirectory);
                }
                else
                {
                    ModernMessageBox.Show("저장 폴더가 존재하지 않습니다.", "오류", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                ModernMessageBox.Show($"폴더 열기 실패: {ex.Message}", "오류", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnFileReceiveProgress(string fileName, int progress)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                CurrentFileName = fileName;
                DownloadProgress = progress;
            });
        }

        private void OnFileReceived(string filePath)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                ReceivedFiles.Insert(0, $"{Path.GetFileName(filePath)} - {DateTime.Now:HH:mm:ss}");
                CurrentFileName = string.Empty;
                DownloadProgress = 0;
            });
        }

        private void AddLog(string message)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                Logs.Insert(0, $"[{DateTime.Now:HH:mm:ss}] {message}");
                if (Logs.Count > 100)
                {
                    Logs.RemoveAt(Logs.Count - 1);
                }
            });
        }
    }
}