using OutboundFileTransferTool.Models;
using OutboundFileTransferTool.Utils;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Net.Sockets;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Input;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;
using OutboundFileTransferTool.Components;
using OutboundFileTransferTool.Sockets;

namespace OutboundFileTransferTool.ViewModels
{
    public class ServerViewModel : ViewModelBase
    {
        private readonly IniManager _iniManager;
        private readonly SocketServer _server;
        private FileSystemWatcher _fileWatcher;
        private readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1); // 순차 전송용
        private readonly HashSet<string> _sentFiles = new HashSet<string>(); // 전송된 파일 추적
        private bool _isRunning;
        private int _port;
        private string _selectedFilePath;
        private string _monitorFolder;
        private string _statusMessage;
        private bool _isMonitoring;
        private string _backupFolder;
        private bool _enableBackupAndDelete;
        private string _localIP;
        private bool _autoRestartOnDisconnect;
        private bool _includeSubdirectories;

        #region Properties

        public string LocalIP
        {
            get => _localIP;
            set { _localIP = value; OnPropertyChanged(); }
        }

        public string BackupFolder
        {
            get => _backupFolder;
            set
            {
                if (SetProperty(ref _backupFolder, value))
                {
                    _iniManager.Write("Server", "BackupFolder", value ?? "");
                }
            }
        }

        public bool EnableBackupAndDelete
        {
            get => _enableBackupAndDelete;
            set => SetProperty(ref _enableBackupAndDelete, value);
        }

        public bool IsRunning
        {
            get => _isRunning;
            set
            {
                if (SetProperty(ref _isRunning, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public int Port
        {
            get => _port;
            set
            {
                if (SetProperty(ref _port, value))
                {
                    _iniManager.Write("Server", "Port", value.ToString());
                }
            }
        }

        public string SelectedFilePath
        {
            get => _selectedFilePath;
            set => SetProperty(ref _selectedFilePath, value);
        }

        public string MonitorFolder
        {
            get => _monitorFolder;
            set
            {
                if (SetProperty(ref _monitorFolder, value))
                {
                    _iniManager.Write("Server", "MonitorFolder", value ?? "");

                    // 폴더 경로가 변경되었고, 이미 모니터링 중이면 자동 재시작
                    if (IsMonitoring && !string.IsNullOrWhiteSpace(MonitorFolder))
                    {
                        RestartMonitoring();
                    }
                }
            }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public bool IsMonitoring
        {
            get => _isMonitoring;
            set
            {
                if (SetProperty(ref _isMonitoring, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public bool AutoRestartOnDisconnect
        {
            get => _autoRestartOnDisconnect;
            set
            {
                if (SetProperty(ref _autoRestartOnDisconnect, value))
                {
                    _iniManager.Write("Server", "AutoRestartOnDisconnect", value ? "1" : "0");
                }
            }
        }

        public bool IncludeSubdirectories
        {
            get => _includeSubdirectories;
            set
            {
                if (SetProperty(ref _includeSubdirectories, value))
                {
                    _iniManager.Write("Server", "IncludeSubdirectories", value ? "1" : "0");

                    // 모니터링 중이면 재시작
                    if (IsMonitoring)
                    {
                        RestartMonitoring();
                    }
                }
            }
        }

        public ObservableCollection<ClientInfo> Clients { get; }
        public ObservableCollection<string> Logs { get; }

        #endregion

        #region Commands

        public ICommand StartServerCommand { get; }
        public ICommand StopServerCommand { get; }
        public ICommand SelectFileCommand { get; }
        public ICommand SelectFolderCommand { get; }
        public ICommand StartMonitoringCommand { get; }
        public ICommand StopMonitoringCommand { get; }
        public ICommand BroadcastFileCommand { get; }
        public ICommand ClearLogsCommand { get; }
        public ICommand SelectBackupFolderCommand { get; }

        #endregion

        public ServerViewModel(IniManager iniManager)
        {
            _iniManager = iniManager;
            _server = new SocketServer();

            Clients = new ObservableCollection<ClientInfo>();
            Logs = new ObservableCollection<string>();

            // Commands 초기화
            StartServerCommand = new RelayCommand(_ => StartServer(), _ => !IsRunning);
            StopServerCommand = new RelayCommand(_ => StopServer(), _ => IsRunning);
            SelectFileCommand = new RelayCommand(_ => SelectFile());
            SelectFolderCommand = new RelayCommand(_ => SelectFolder());
            StartMonitoringCommand = new RelayCommand(_ => StartMonitoring(),
                _ => IsRunning && !string.IsNullOrEmpty(MonitorFolder) && !IsMonitoring);
            StopMonitoringCommand = new RelayCommand(_ => StopMonitoring(), _ => IsMonitoring);
            BroadcastFileCommand = new RelayCommand(_ => BroadcastFile(),
                _ => IsRunning && !string.IsNullOrEmpty(SelectedFilePath));
            ClearLogsCommand = new RelayCommand(_ => Logs.Clear());
            SelectBackupFolderCommand = new RelayCommand(_ => SelectBackupFolder());

            // 로컬 IP 가져오기
            LocalIP = GetLocalIPAddress();

            // 이벤트 구독
            _server.OnLog -= AddLog;
            _server.OnLog += AddLog;
            _server.OnClientConnected -= OnClientConnected;
            _server.OnClientConnected += OnClientConnected;
            _server.OnClientDisconnected -= OnClientDisconnected;
            _server.OnClientDisconnected += OnClientDisconnected;
            _server.OnProgressUpdate -= OnProgressUpdate;
            _server.OnProgressUpdate += OnProgressUpdate;

            // 설정 로드
            LoadSettings();
        }

        #region Initialization

        private void LoadSettings()
        {
            Port = _iniManager.ReadInt("Server", "Port", 9999);

            // 모니터 폴더
            MonitorFolder = _iniManager.Read("Server", "MonitorFolder", "").Trim();
            if (string.IsNullOrEmpty(MonitorFolder))
            {
                MonitorFolder = @"C:\PAM-Pro\OCSData";
            }

            if (!Directory.Exists(MonitorFolder))
            {
                Directory.CreateDirectory(MonitorFolder);
            }

            StatusMessage = "서버 대기 중";

            // 백업 폴더
            BackupFolder = _iniManager.Read("Server", "BackupFolder", "").Trim();
            if (string.IsNullOrEmpty(BackupFolder))
            {
                BackupFolder = @"C:\PAM-Pro\OCSDataBackup";
            }

            if (!Directory.Exists(BackupFolder))
            {
                Directory.CreateDirectory(BackupFolder);
            }

            EnableBackupAndDelete = _iniManager.ReadBool("Server", "EnableBackupAndDelete", true);
            AutoRestartOnDisconnect = _iniManager.ReadBool("Server", "AutoRestartOnDisconnect", false);
            IncludeSubdirectories = _iniManager.ReadBool("Server", "IncludeSubdirectories", false);
        }

        private string GetLocalIPAddress()
        {
            try
            {
                foreach (var ni in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
                {
                    if (ni.AddressFamily == AddressFamily.InterNetwork)
                        return ni.ToString();
                }
            }
            catch
            {
                // 예외 무시
            }
            return "IP 조회 실패";
        }

        #endregion

        #region Server Control

        private async void StartServer()
        {
            if (IsRunning) return;

            try
            {
                IsRunning = true;
                StatusMessage = "서버 시작 중...";

                await _server.StartAsync(Port);

                StatusMessage = $"서버 실행 중 (포트: {Port})";
            }
            catch (Exception ex)
            {
                IsRunning = false;
                StatusMessage = "서버 시작 실패";
                AddLog($"서버 시작 실패: {ex.Message}");

                ModernMessageBox.Show(
                    $"서버 시작 실패: {ex.Message}",
                    "오류",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        private void StopServer()
        {
            if (!IsRunning) return;

            try
            {
                // 모니터링 중이면 먼저 중지
                if (IsMonitoring)
                {
                    StopMonitoring();
                }

                IsRunning = false;
                StatusMessage = "서버 중지 중...";

                _server.Stop();

                Clients.Clear();
                StatusMessage = "서버 중지됨";
            }
            catch (Exception ex)
            {
                AddLog($"서버 중지 오류: {ex.Message}");
                IsRunning = false;
                StatusMessage = "서버 중지됨";
            }
        }

        private void RestartServerIfNeeded(string reason = null)
        {
            if (!AutoRestartOnDisconnect)
                return;

            if (IsRunning)
                return;

            if (!string.IsNullOrEmpty(reason))
                AddLog($"자동 재시작 조건 충족: {reason}");

            AddLog("서버 자동 재시작 시도...");
            StartServer();
        }

        #endregion

        #region File Selection

        private void SelectFile()
        {
            Microsoft.Win32.OpenFileDialog dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "전송할 파일 선택",
                Filter = "모든 파일 (*.*)|*.*"
            };

            if (dialog.ShowDialog() == true)
            {
                SelectedFilePath = dialog.FileName;
                AddLog($"파일 선택됨: {Path.GetFileName(SelectedFilePath)}");
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void SelectFolder()
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "모니터링할 폴더 선택";
                dialog.ShowNewFolderButton = true;

                if (!string.IsNullOrEmpty(MonitorFolder) && Directory.Exists(MonitorFolder))
                {
                    dialog.SelectedPath = MonitorFolder;
                }

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    MonitorFolder = dialog.SelectedPath;
                    AddLog($"모니터링 폴더 설정: {MonitorFolder}");
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        private void SelectBackupFolder()
        {
            FolderBrowserDialog dialog = null;
            try
            {
                dialog = new FolderBrowserDialog();
                dialog.Description = "백업 폴더 선택";
                dialog.ShowNewFolderButton = true;

                if (!string.IsNullOrEmpty(BackupFolder) && Directory.Exists(BackupFolder))
                    dialog.SelectedPath = BackupFolder;

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    BackupFolder = dialog.SelectedPath;
                    AddLog("백업 폴더 설정: " + BackupFolder);
                    CommandManager.InvalidateRequerySuggested();
                }
            }
            finally
            {
                dialog?.Dispose();
            }
        }

        #endregion

        #region Folder Monitoring

        private void StartMonitoring()
        {
            if (IsMonitoring || string.IsNullOrEmpty(MonitorFolder) || !Directory.Exists(MonitorFolder))
            {
                ModernMessageBox.Show("유효한 폴더를 선택해주세요.", "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // ✅ 전송 기록 초기화 (폴더 변경 시 재전송 가능하도록)
                lock (_sentFiles)
                {
                    _sentFiles.Clear();
                }

                _fileWatcher = new FileSystemWatcher
                {
                    Path = MonitorFolder,
                    Filter = "*.txt",
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime,
                    EnableRaisingEvents = true,
                    IncludeSubdirectories = IncludeSubdirectories
                };

                _fileWatcher.Created += OnFileCreated;
                _fileWatcher.Changed += OnFileChanged;

                IsMonitoring = true;
                AddLog($"폴더 모니터링 시작: {MonitorFolder}");
                AddLog($"하위 폴더 포함: {(IncludeSubdirectories ? "예" : "아니오")}");
                AddLog("*.txt 파일이 추가되면 자동으로 전송됩니다.");

                // 기존 파일들 즉시 전송
                _ = SendExistingFilesAsync();
            }
            catch (Exception ex)
            {
                AddLog($"모니터링 시작 실패: {ex.Message}");
                ModernMessageBox.Show($"모니터링 시작 실패: {ex.Message}", "오류", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void StopMonitoring(bool clearSentFiles = true)
        {
            if (!IsMonitoring) return;

            try
            {
                if (_fileWatcher != null)
                {
                    _fileWatcher.EnableRaisingEvents = false;
                    _fileWatcher.Created -= OnFileCreated;
                    _fileWatcher.Changed -= OnFileChanged;
                    _fileWatcher.Dispose();
                    _fileWatcher = null;
                }

                // 전송 기록 초기화 옵션
                if (clearSentFiles)
                {
                    lock (_sentFiles)
                    {
                        _sentFiles.Clear();
                    }
                }

                IsMonitoring = false;
                AddLog("폴더 모니터링 중지");
            }
            catch (Exception ex)
            {
                AddLog($"모니터링 중지 오류: {ex.Message}");
            }
        }

        private void RestartMonitoring()
        {
            try
            {
                if (!IsMonitoring)
                    return;

                AddLog($"모니터링 재시작: {MonitorFolder}");

                // 기존 모니터링 중지 (전송 기록 초기화)
                StopMonitoring(clearSentFiles: true);

                // 짧은 대기 후 재시작
                Task.Delay(500).ContinueWith(_ =>
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        if (!string.IsNullOrEmpty(MonitorFolder) && Directory.Exists(MonitorFolder))
                        {
                            StartMonitoring();
                        }
                    });
                });
            }
            catch (Exception ex)
            {
                AddLog($"모니터링 재시작 오류: {ex.Message}");
            }
        }

        #endregion

        #region File Watching

        private void OnFileCreated(object sender, FileSystemEventArgs e)
        {
            _ = HandleNewFileAsync(e.FullPath);
        }

        private void OnFileChanged(object sender, FileSystemEventArgs e)
        {
            // Changed 이벤트는 무시 (Created만 처리)
        }

        private async Task HandleNewFileAsync(string fullPath)
        {
            // 확장자 체크: .txt만
            if (!fullPath.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (!IsMonitoring || !IsRunning) return;

            await SendFileSequentiallyAsync(fullPath, isExisting: false);
        }

        #endregion

        #region File Sending

        private async Task SendExistingFilesAsync()
        {
            try
            {
                if (string.IsNullOrEmpty(MonitorFolder) || !Directory.Exists(MonitorFolder))
                    return;

                // 클라이언트가 연결될 때까지 대기 (최대 5초)
                var waitCount = 0;
                while (Clients.Count == 0 && waitCount < 10)
                {
                    await Task.Delay(500);
                    waitCount++;
                }

                if (Clients.Count == 0)
                {
                    AddLog("연결된 클라이언트가 없어 기존 파일 전송을 건너뜁니다.");
                    return;
                }

                var searchOption = IncludeSubdirectories ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                var txtFiles = Directory.GetFiles(MonitorFolder, "*.txt", searchOption);

                if (txtFiles.Length == 0)
                {
                    AddLog("폴더에 txt 파일이 없습니다.");
                    return;
                }

                AddLog($"기존 파일 {txtFiles.Length}개 발견, 순차 전송 시작...");

                foreach (var filePath in txtFiles)
                {
                    if (!IsMonitoring || !IsRunning) break;

                    await SendFileSequentiallyAsync(filePath, isExisting: true);
                }

                AddLog("기존 파일 전송 완료");
            }
            catch (Exception ex)
            {
                AddLog($"기존 파일 전송 오류: {ex.Message}");
            }
        }

        private async Task SendFileSequentiallyAsync(string fullPath, bool isExisting)
        {
            var fileName = Path.GetFileName(fullPath);

            // 이미 전송한 파일인지 확인
            lock (_sentFiles)
            {
                if (_sentFiles.Contains(fullPath))
                {
                    return; // 이미 전송됨
                }
                _sentFiles.Add(fullPath);
            }

            try
            {
                // 순차 전송을 위한 락 획득
                await _sendLock.WaitAsync();

                try
                {
                    if (!IsMonitoring || !IsRunning) return;

                    // 기존 파일이 아닌 경우 파일 완성 대기
                    if (!isExisting)
                    {
                        await Task.Delay(500);

                        // 파일 잠금 해제 대기 (최대 5초)
                        var maxRetries = 10;
                        var retry = 0;
                        while (retry < maxRetries)
                        {
                            if (IsFileLocked(fullPath))
                            {
                                AddLog($"파일 접근 대기 중: {fileName} ({retry + 1}/{maxRetries})");
                                await Task.Delay(500);
                                retry++;
                            }
                            else
                            {
                                break;
                            }
                        }

                        if (retry >= maxRetries)
                        {
                            AddLog($"파일 접근 실패 (타임아웃): {fileName}");
                            return;
                        }
                    }

                    // 파일이 비어있지 않은지 확인
                    var fileInfo = new FileInfo(fullPath);
                    if (!fileInfo.Exists)
                    {
                        AddLog($"파일이 존재하지 않음: {fileName}");
                        return;
                    }

                    if (fileInfo.Length == 0)
                    {
                        AddLog($"빈 파일 스킵: {fileName}");
                        return;
                    }

                    if (isExisting)
                    {
                        AddLog($"기존 파일 전송: {fileName}");
                    }
                    else
                    {
                        AddLog($"새 파일 감지: {fileName}");
                    }

                    await _server.BroadcastFileAsync(fullPath);
                    AddLog($"전송 완료: {fileName}");

                    if (EnableBackupAndDelete)
                    {
                        BackupAndDelete(fullPath);
                    }
                }
                finally
                {
                    _sendLock.Release();
                }
            }
            catch (Exception ex)
            {
                AddLog($"전송 실패 ({fileName}): {ex.Message}");

                // 실패한 파일은 재시도 가능하도록 기록에서 제거
                lock (_sentFiles)
                {
                    _sentFiles.Remove(fullPath);
                }

                // 연결 관련 에러라면 자동 재시작 시도
                if (ex is SocketException || ex.InnerException is SocketException)
                {
                    RestartServerIfNeeded("파일 전송 중 연결 끊김");
                }
            }
        }

        private async void BroadcastFile()
        {
            try
            {
                AddLog($"파일 전송 시작: {Path.GetFileName(SelectedFilePath)}");
                await _server.BroadcastFileAsync(SelectedFilePath);
                AddLog("파일 전송 완료");
            }
            catch (Exception ex)
            {
                AddLog($"파일 전송 오류: {ex.Message}");
                ModernMessageBox.Show($"파일 전송 오류: {ex.Message}", "오류", MessageBoxButton.OK, MessageBoxImage.Error);

                if (ex is SocketException || ex.InnerException is SocketException)
                {
                    RestartServerIfNeeded("수동 전송 중 연결 끊김");
                }
            }
        }

        #endregion

        #region Backup & Delete

        private void BackupAndDelete(string source)
        {
            try
            {
                if (!EnableBackupAndDelete) return;
                if (string.IsNullOrEmpty(BackupFolder))
                {
                    AddLog("백업 폴더가 설정되지 않음: " + Path.GetFileName(source));
                    return;
                }

                if (!Directory.Exists(BackupFolder))
                    Directory.CreateDirectory(BackupFolder);

                string dest = Path.Combine(BackupFolder, Path.GetFileName(source));
                if (File.Exists(dest))
                {
                    string name = Path.GetFileNameWithoutExtension(source);
                    string ext = Path.GetExtension(source);
                    dest = Path.Combine(BackupFolder, name + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ext);
                }

                File.Copy(source, dest, true);
                File.Delete(source);
                AddLog("백업 및 삭제 완료: " + Path.GetFileName(source));
            }
            catch (Exception ex)
            {
                AddLog("백업 실패: " + ex.Message);
            }
        }

        private bool IsFileLocked(string filePath)
        {
            try
            {
                using (FileStream stream = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    stream.Close();
                }
                return false;
            }
            catch (IOException)
            {
                return true;
            }
        }

        #endregion

        #region Client Events

        private void OnClientConnected(ClientInfo client)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                Clients.Add(client);
            });
        }

        private void OnClientDisconnected(ClientInfo client)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                Clients.Remove(client);

                // 모든 클라이언트가 끊겼을 때 자동 재시작
                if (AutoRestartOnDisconnect && Clients.Count == 0)
                {
                    AddLog("모든 클라이언트 연결 끊김 감지");

                    if (IsRunning)
                    {
                        AddLog("서버 재시작 중...");
                        StopServer();
                    }

                    RestartServerIfNeeded("모든 클라이언트 연결 끊김");
                }
            });
        }

        private void OnProgressUpdate(ClientInfo client, int progress)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                var index = Clients.IndexOf(client);
                if (index >= 0)
                {
                    var existingClient = Clients[index];
                    existingClient.Progress = progress;
                    existingClient.Status = progress == 100 ? "전송 완료" : $"전송 중 ({progress}%)";
                }
            });
        }

        #endregion

        #region Logging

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

        #endregion

        #region Cleanup

        public void Cleanup()
        {
            StopMonitoring();
            if (IsRunning)
            {
                StopServer();
            }
            _sendLock?.Dispose();
        }

        #endregion
    }
}