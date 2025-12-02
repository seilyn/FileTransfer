using OutboundFileTransferTool.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace OutboundFileTransferTool.Sockets
{
    public class SocketServer
    {
        private Socket _serverSocket;
        private Task _acceptTask;

        private readonly ClientRegistry _clientRegistry = new ClientRegistry();
        private readonly object _stateLock = new object();
        private volatile bool _isRunning;

        private readonly FileBroadcastService _fileBroadcastService;

        public bool IsRunning => _isRunning;

        public event Action<string> OnLog;
        public event Action<ClientInfo> OnClientConnected;
        public event Action<ClientInfo> OnClientDisconnected;
        public event Action<ClientInfo, int> OnProgressUpdate;

        public SocketServer()
        {
            _fileBroadcastService = new FileBroadcastService(
                msg => OnLog?.Invoke(msg),
                (client, progress) => OnProgressUpdate?.Invoke(client, progress),
                client => RemoveClient(client)
            );
        }

        public List<ClientInfo> GetClients()
        {
            return _clientRegistry.GetSnapshot();
        }

        public Task StartAsync(int port)
        {
            lock (_stateLock)
            {
                if (_isRunning)
                {
                    OnLog?.Invoke("서버가 이미 실행 중입니다.");
                    return Task.CompletedTask;
                }
                _isRunning = true;
            }

            try
            {
                InitializeServerSocket(port);
                OnLog?.Invoke($"서버가 포트 {port}에서 시작되었습니다.");

                _acceptTask = Task.Run(AcceptLoop);

                return Task.CompletedTask;
            }
            catch (Exception ex)
            {
                lock (_stateLock) { _isRunning = false; }
                OnLog?.Invoke($"서버 시작 실패: {ex.Message}");
                throw;
            }
        }

        private void InitializeServerSocket(int port)
        {
            _serverSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            _serverSocket.Bind(new IPEndPoint(IPAddress.Any, port));
            _serverSocket.Listen(100);
            _serverSocket.ReceiveTimeout = 500;
            _serverSocket.SendTimeout = 500;
        }

        private void AcceptLoop()
        {
            while (_isRunning)
            {
                try
                {
                    if (_serverSocket == null) break;

                    // 새 연결이 들어왔는지 확인
                    if (_serverSocket.Poll(100_000, SelectMode.SelectRead))
                    {
                        var clientSocket = TryAcceptClientSocket();
                        if (clientSocket == null)
                        {
                            // 에러 처리 후 루프 계속 or 종료
                            continue;
                        }

                        if (!_isRunning)
                        {
                            clientSocket.Close();
                            break;
                        }

                        HandleNewClient(clientSocket);
                    }
                    else
                    {
                        Thread.Sleep(100);
                    }
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (SocketException se)
                {
                    if (se.ErrorCode == 10004 || se.ErrorCode == 10038)
                        break;

                    if (_isRunning)
                        OnLog?.Invoke($"클라이언트 수락 오류: {se.Message} (코드: {se.ErrorCode})");
                    break;
                }
                catch (Exception ex)
                {
                    if (_isRunning)
                        OnLog?.Invoke($"클라이언트 수락 오류: {ex.Message}");
                    break;
                }
            }
        }

        private Socket TryAcceptClientSocket()
        {
            try
            {
                return _serverSocket.Accept();
            }
            catch (SocketException se) when (se.ErrorCode == 10004 || se.ErrorCode == 10038)
            {
                // 인터럽트/이미 닫힘 → 정상 종료
                return null;
            }
        }

        private void HandleNewClient(Socket clientSocket)
        {
            clientSocket.ReceiveTimeout = 5000;
            clientSocket.SendTimeout = 5000;

            string clientId = ReceiveClientId(clientSocket);
            if (string.IsNullOrEmpty(clientId))
            {
                try { clientSocket.Close(); } catch { }
                return;
            }

            var client = new ClientInfo
            {
                ClientId = clientId,
                IpAddress = ((IPEndPoint)clientSocket.RemoteEndPoint).Address.ToString(),
                Socket = clientSocket,
                Status = "연결됨"
            };

            _clientRegistry.Add(client);

            OnLog?.Invoke($"클라이언트 연결: {client.ClientId} ({client.IpAddress})");
            OnClientConnected?.Invoke(client);

            // 클라이언트 연결 상태 감시 시작
            StartClientMonitor(client);
        }

        private void StartClientMonitor(ClientInfo client)
        {
            Task.Run(() => ClientMonitorLoop(client));
        }

        private void ClientMonitorLoop(ClientInfo client)
        {
            var socket = client.Socket;
            try
            {
                var buffer = new byte[1];

                while (_isRunning)
                {
                    if (socket == null)
                        break;

                    // 1초마다 상태 체크
                    if (socket.Poll(1_000_000, SelectMode.SelectRead))
                    {
                        // Available == 0 이면 보통 원격에서 FIN 보낸 상태
                        if (socket.Available == 0)
                        {
                            OnLog?.Invoke($"클라이언트 연결 종료 감지: {client.ClientId} ({client.IpAddress})");
                            break;
                        }

                        // 혹시 데이터가 온 경우 1바이트만 살짝 Peek (프로토콜상 쓸 일 없음, 그냥 버림)
                        int n = socket.Receive(buffer, 0, buffer.Length, SocketFlags.Peek);
                        if (n == 0)
                        {
                            OnLog?.Invoke($"클라이언트 연결 종료 감지(Receive 0): {client.ClientId} ({client.IpAddress})");
                            break;
                        }
                    }

                    Thread.Sleep(1000);
                }
            }
            catch (ObjectDisposedException)
            {
                // 서버 Stop 중에 소켓 닫히는 경우
            }
            catch (SocketException se)
            {
                OnLog?.Invoke($"클라이언트 모니터링 소켓 오류: {se.Message} (코드: {se.ErrorCode})");
            }
            catch (Exception ex)
            {
                OnLog?.Invoke($"클라이언트 모니터링 오류: {ex.Message}");
            }
            finally
            {
                // 여기서 OnClientDisconnected 이벤트도 같이 올라감
                RemoveClient(client);
            }
        }



        private string ReceiveClientId(Socket clientSocket)
        {
            try
            {
                byte[] buf = new byte[1024];
                int n = clientSocket.Receive(buf);
                if (n <= 0) return null;

                return Encoding.UTF8.GetString(buf, 0, n);
            }
            catch
            {
                // 로그 찍으려면 여기서 찍어도 됨
                return null;
            }
        }

        public async Task BroadcastFileAsync(string filePath)
        {
            if (!File.Exists(filePath))
            {
                OnLog?.Invoke("파일을 찾을 수 없습니다.");
                return;
            }

            var targets = _clientRegistry.GetSnapshot();
            if (targets.Count == 0)
            {
                OnLog?.Invoke("연결된 클라이언트가 없습니다.");
                return;
            }

            await _fileBroadcastService.BroadcastFileAsync(targets, filePath);
        }

        private void RemoveClient(ClientInfo client)
        {
            // 이미 제거된 클라이언트면 아무것도 안 함
            var removed = _clientRegistry.Remove(client);
            if (!removed) return;
            try
            {
                client.Socket?.Shutdown(SocketShutdown.Both);
                client.Socket?.Close();
            }
            catch
            {
                // 무시
            }

            OnClientDisconnected?.Invoke(client);
        }

        public void Stop()
        {
            lock (_stateLock)
            {
                if (!_isRunning) return;
                _isRunning = false;
            }

            try
            {
                try
                {
                    _serverSocket?.Close();
                    _serverSocket?.Dispose();
                }
                catch
                {
                    // 무시
                }

                _serverSocket = null;

                _clientRegistry.ClearAndCloseAll();

                OnLog?.Invoke("서버가 중지되었습니다.");
            }
            catch (Exception ex)
            {
                OnLog?.Invoke($"서버 중지 오류: {ex.Message}");
            }
        }
    }
}
