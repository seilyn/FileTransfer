using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace OutboundFileTransferTool.Sockets
{
    public class FileReceiveService
    {
        private readonly Action<string> _log;
        private readonly Action<string, int> _onProgress;
        private readonly Action<string> _onFileReceived;

        public FileReceiveService(
            Action<string> log,
            Action<string, int> onProgress,
            Action<string> onFileReceived)
        {
            _log = log;
            _onProgress = onProgress;
            _onFileReceived = onFileReceived;
        }

        /// <summary>
        /// 서버로부터 파일을 계속 수신하는 루프.
        /// </summary>
        public void ReceiveFiles(
            Socket socket,
            string saveDirectory,
            Func<bool> isConnected,
            CancellationToken token,
            Action onCompleted)
        {
            try
            {
                while (isConnected() && !token.IsCancellationRequested)
                {
                    // 1) 헤더 길이(4바이트)
                    byte[] headerLengthBytes = new byte[4];
                    int received = ReceiveExactly(socket, headerLengthBytes, 4);
                    if (received == 0)
                    {
                        _log?.Invoke("서버 연결 종료");
                        break;
                    }

                    int headerLength = BitConverter.ToInt32(headerLengthBytes, 0);

                    // 2) 헤더 본문
                    byte[] headerBytes = new byte[headerLength];
                    received = ReceiveExactly(socket, headerBytes, headerLength);
                    if (received == 0)
                    {
                        _log?.Invoke("헤더 수신 중 연결 종료");
                        break;
                    }

                    string header = Encoding.UTF8.GetString(headerBytes, 0, received);
                    string[] parts = header.Split('|');
                    if (parts.Length != 3 || parts[0] != "FILE")
                    {
                        _log?.Invoke("잘못된 헤더 형식입니다.");
                        continue;
                    }

                    string fileName = parts[1];
                    long fileSize = long.Parse(parts[2]);

                    _log?.Invoke($"파일 수신 시작: {fileName} ({fileSize:N0} bytes)");

                    string savePath = Path.Combine(saveDirectory, fileName);
                    ReceiveSingleFile(socket, savePath, fileName, fileSize, token, isConnected);
                }
            }
            catch (SocketException ex)
            {
                if (isConnected())
                    _log?.Invoke($"소켓 오류: {ex.Message}");
            }
            catch (Exception ex)
            {
                if (isConnected())
                    _log?.Invoke($"파일 수신 오류: {ex.Message}");
            }
            finally
            {
                onCompleted?.Invoke();
            }
        }

        private void ReceiveSingleFile(
            Socket socket,
            string savePath,
            string fileName,
            long fileSize,
            CancellationToken token,
            Func<bool> isConnected)
        {
            byte[] buffer = new byte[8192];
            long totalReceived = 0;

            using (var fs = new FileStream(savePath, FileMode.Create, FileAccess.Write))
            {
                while (totalReceived < fileSize && !token.IsCancellationRequested)
                {
                    int bytesToReceive = (int)Math.Min(buffer.Length, fileSize - totalReceived);
                    int r = socket.Receive(buffer, 0, bytesToReceive, SocketFlags.None);
                    if (r == 0)
                    {
                        _log?.Invoke("연결이 끊어졌습니다.");
                        break;
                    }

                    fs.Write(buffer, 0, r);
                    totalReceived += r;

                    int progress = (int)((totalReceived * 100) / fileSize);
                    _onProgress?.Invoke(fileName, progress);
                }
            }

            if (totalReceived == fileSize)
            {
                _log?.Invoke($"파일 수신 완료: {fileName}");
                _onFileReceived?.Invoke(savePath);
            }
            else
            {
                _log?.Invoke($"파일 수신 불완전: {fileName} ({totalReceived}/{fileSize})");
            }
        }

        private int ReceiveExactly(Socket socket, byte[] buffer, int size)
        {
            int total = 0;
            while (total < size)
            {
                int r = socket.Receive(buffer, total, size - total, SocketFlags.None);
                if (r == 0) return 0;
                total += r;
            }
            return total;
        }
    }
}
