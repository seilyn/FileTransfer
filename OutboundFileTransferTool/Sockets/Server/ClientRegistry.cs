using OutboundFileTransferTool.Models;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;

public class ClientRegistry
{
    private readonly List<ClientInfo> _clients = new List<ClientInfo>();
    private readonly object _lock = new object();

    public List<ClientInfo> GetSnapshot()
    {
        lock (_lock)
        {
            return _clients.ToList();
        }
    }

    public void Add(ClientInfo client)
    {
        lock (_lock)
        {
            _clients.Add(client);
        }
    }

    //  bool 반환하도록 수정
    public bool Remove(ClientInfo client)
    {
        lock (_lock)
        {
            return _clients.Remove(client);
        }
    }

    public void ClearAndCloseAll()
    {
        lock (_lock)
        {
            foreach (var c in _clients)
            {
                try
                {
                    c.Socket?.Shutdown(SocketShutdown.Both);
                    c.Socket?.Close();
                }
                catch
                {
                    // 무시
                }
            }

            _clients.Clear();
        }
    }
}
