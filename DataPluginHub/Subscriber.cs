using System.Collections.Generic;
using TcpServerPlugin;

namespace DataPluginHub
{
    public class Subscriber
    {
        private string _pluginName;
        private List<TcpClientData> _clients;

        public Subscriber(string pluginname)
        {
            _pluginName = pluginname;
            _clients=new List<TcpClientData>();
        }

        public void AddClient(TcpClientData client)
        {
            foreach (TcpClientData clientId in _clients)
            {
                if(clientId.ID==client.ID)
                    return;
            }

            _clients.Add(client);
        }

        public bool RemoveClient(TcpClientData client)
        {
            return _clients.RemoveAll(c => c.ID == client.ID) > 0;
        }

        public string PluginName
        {
            get { return _pluginName; }
        }

        public List<TcpClientData> Client
        {
            get { return _clients; }
        }
    }
}
