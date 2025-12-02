using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace OutboundFileTransferTool.Sockets
{
    public class SocketClient
    {
        private Socket _clientSocket;
        private volatile bool _isConnected;
        private string _saveDirectory;
        private CancellationTokenSource _cts;

        private readonly FileReceiveService _fileReceiveService;

        public event Action<string> OnLog;
        public event Action<string, int> OnFileReceiveProgress;
        public event Action<string> OnFileReceived;

        // 연결 상태 이벤트
        public event Action OnConnected;
        public event Action OnDisconnected;

        public SocketClient()
        {
            // FileReceiveService에 이벤트/로그 전달
            _fileReceiveService = new FileReceiveService(
                msg => OnLog?.Invoke(msg),
                (fileName, progress) => OnFileReceiveProgress?.Invoke(fileName, progress),
                path => OnFileReceived?.Invoke(path)
            );
        }

        public async Task ConnectAsync(string serverIp, int port, string clientId, string saveDirectory)
        {
            try
            {
                _saveDirectory = saveDirectory;
                if (!Directory.Exists(_saveDirectory))
                    Directory.CreateDirectory(_saveDirectory);

                _clientSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                _clientSocket.ReceiveTimeout = 0;     // 블로킹 모드
                _clientSocket.SendTimeout = 5000;

                await Task.Run(() => _clientSocket.Connect(serverIp, port));

                // 클라이언트 ID 전송
                byte[] clientIdBytes = Encoding.UTF8.GetBytes(clientId);
                await Task.Run(() => _clientSocket.Send(clientIdBytes));

                _isConnected = true;
                _cts = new CancellationTokenSource();

                OnLog?.Invoke($"서버에 연결되었습니다: {serverIp}:{port}");
                OnConnected?.Invoke();

                // 파일 수신 루프 시작
                _ = Task.Run(() =>
                    _fileReceiveService.ReceiveFiles(
                        _clientSocket,
                        _saveDirectory,
                        () => _isConnected,
                        _cts.Token,
                        OnReceiveLoopCompleted
                    )
                );
            }
            catch (Exception ex)
            {
                OnLog?.Invoke($"연결 실패: {ex.Message}");
                _isConnected = false;
                throw;
            }
        }

        /// <summary>
        /// 수신 루프가 끝났을 때 호출되는 콜백
        /// </summary>
        private void OnReceiveLoopCompleted()
        {
            if (_isConnected)
            {
                _isConnected = false;
                OnLog?.Invoke("수신 루프 종료");
                OnDisconnected?.Invoke();
            }
        }

        public void Disconnect()
        {
            _isConnected = false;
            _cts?.Cancel();

            try { _clientSocket?.Shutdown(SocketShutdown.Both); } catch { }
            try { _clientSocket?.Close(); } catch { }

            OnLog?.Invoke("서버와의 연결이 끊어졌습니다.");
            OnDisconnected?.Invoke();
        }
    }
}
