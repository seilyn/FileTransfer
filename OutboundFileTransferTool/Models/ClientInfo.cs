using System;
using System.Net.Sockets;

namespace OutboundFileTransferTool.Models
{
    public class ClientInfo
    {
        public string ClientId { get; set; }
        public string IpAddress { get; set; }
        public Socket Socket { get; set; }
        public DateTime ConnectedTime { get; set; }
        public string Status { get; set; }
        public long BytesReceived { get; set; }
        public int Progress { get; set; }

        public ClientInfo()
        {
            ConnectedTime = DateTime.Now;
            Status = "연결됨";
            Progress = 0;
        }

        public string DisplayText => $"{ClientId} ({IpAddress}) - {Status}";
    }
}