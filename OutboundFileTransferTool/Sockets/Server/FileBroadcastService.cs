using OutboundFileTransferTool.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace OutboundFileTransferTool.Sockets
{
    public class FileBroadcastService
    {
        private readonly Action<string> _log;
        private readonly Action<ClientInfo, int> _onProgress;
        private readonly Action<ClientInfo> _onClientError;

        public FileBroadcastService(
            Action<string> log,
            Action<ClientInfo, int> onProgress,
            Action<ClientInfo> onClientError)
        {
            _log = log;
            _onProgress = onProgress;
            _onClientError = onClientError;
        }

        public async Task BroadcastFileAsync(IEnumerable<ClientInfo> targets, string filePath)
        {
            var targetList = new List<ClientInfo>(targets);

            _log?.Invoke($"파일 브로드캐스팅 시작: {Path.GetFileName(filePath)}");

            var tasks = new List<Task>();
            foreach (var client in targetList)
            {
                tasks.Add(SendFileToClientAsync(client, filePath));
            }

            await Task.WhenAll(tasks);

            _log?.Invoke("모든 클라이언트에게 파일 전송 완료");
        }

        private async Task SendFileToClientAsync(ClientInfo client, string filePath)
        {
            try
            {
                client.Status = "전송 중";

                var fi = new FileInfo(filePath);
                string fileName = fi.Name;
                long fileSize = fi.Length;

                await SendHeaderAsync(client.Socket, fileName, fileSize);
                await SendBodyAsync(client, filePath, fileSize);

                client.Status = "전송 완료";
                client.Progress = 100;
                _onProgress?.Invoke(client, 100);
                _log?.Invoke($"{client.ClientId}에게 파일 전송 완료");
            }
            catch (Exception ex)
            {
                client.Status = "전송 실패";
                _log?.Invoke($"{client.ClientId} 전송 실패: {ex.Message}");
                _onClientError?.Invoke(client);
            }
        }

        private Task SendHeaderAsync(Socket socket, string fileName, long fileSize)
        {
            return Task.Run(() =>
            {
                // 헤더: FILE|파일명|파일크기
                string header = $"FILE|{fileName}|{fileSize}";
                byte[] headerBytes = Encoding.UTF8.GetBytes(header);
                byte[] headerLen = BitConverter.GetBytes(headerBytes.Length);

                socket.Send(headerLen);
                socket.Send(headerBytes);
            });
        }

        private async Task SendBodyAsync(ClientInfo client, string filePath, long fileSize)
        {
            byte[] buffer = new byte[8192];
            long totalSent = 0;

            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                int read;
                while ((read = await fs.ReadAsync(buffer, 0, buffer.Length)) > 0)
                {
                    // 순수 Send는 블로킹이므로 Task.Run으로 래핑
                    await Task.Run(() =>
                        client.Socket.Send(buffer, 0, read, SocketFlags.None)
                    );

                    totalSent += read;
                    int prog = (int)(totalSent * 100 / fileSize);
                    client.Progress = prog;
                    _onProgress?.Invoke(client, prog);
                }
            }
        }
    }
}
