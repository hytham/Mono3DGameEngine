using Mono3DGameEngine.Plugins;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Mono3DGameEngine.Plugins.Common
{
    /// <summary>
    /// Network plugin for TCP/IP multiplayer communication.
    /// </summary>
    [Plugin("network", "Network System")]
    public class NetworkPlugin : Plugin
    {
        private TcpListener server;
        private TcpClient client;
        private Dictionary<string, NetworkClient> connectedClients;
        private NetworkStream currentStream;
        private Thread serverThread;
        private Thread clientThread;
        private bool isRunning;
        private bool isServer;
        private bool isConnected;
        private string playerName;
        private string playerId;
        private Queue<NetworkMessage> incomingMessages;
        private Queue<NetworkMessage> outgoingMessages;
        private Dictionary<string, Action<NetworkMessage>> messageHandlers;
        private Dictionary<string, object> syncedData;
        private int port = 7777;
        private object lockObject = new object();
        private PluginContext pluginContext;

        protected override PluginMetadata CreateMetadata()
        {
            return new PluginMetadata
            {
                Id = "network",
                Name = "Network System",
                Version = new Version(1, 0, 0),
                Author = "Engine Developer",
                Description = "TCP/IP networking for multiplayer games",
                MinEngineVersion = new Version(1, 0, 0),
                Tags = { "Network", "Multiplayer", "TCP", "Online" }
            };
        }

        public override void OnLoad(PluginContext context)
        {
            context.LogInfo("Network plugin loading...");
            
            pluginContext = context;
            connectedClients = new Dictionary<string, NetworkClient>();
            incomingMessages = new Queue<NetworkMessage>();
            outgoingMessages = new Queue<NetworkMessage>();
            messageHandlers = new Dictionary<string, Action<NetworkMessage>>();
            syncedData = new Dictionary<string, object>();
            playerId = Guid.NewGuid().ToString();
            
            context.RegisterService("Network", this);
        }

        public override void OnInitialize(PluginContext context)
        {
            context.LogInfo("Network initialized");
            
            // Subscribe to events
            context.Subscribe(OnNetworkEvent);
            
            // Register default message handlers
            RegisterDefaultHandlers();
        }

        private void RegisterDefaultHandlers()
        {
            RegisterMessageHandler("PlayerJoined", OnPlayerJoined);
            RegisterMessageHandler("PlayerLeft", OnPlayerLeft);
            RegisterMessageHandler("Chat", OnChatMessage);
            RegisterMessageHandler("Sync", OnSyncMessage);
        }

        private void OnNetworkEvent(PluginEvent evt)
        {
            switch (evt.EventType)
            {
                case "StartServer":
                    var serverPort = evt.GetData<int?>("Port") ?? port;
                    StartServer(serverPort);
                    break;
                    
                case "Connect":
                    var host = evt.GetData<string>("Host");
                    var clientPort = evt.GetData<int?>("Port") ?? port;
                    Connect(host, clientPort);
                    break;
                    
                case "Disconnect":
                    Disconnect();
                    break;
                    
                case "SendMessage":
                    var msgType = evt.GetData<string>("MessageType");
                    var msgData = evt.GetData<string>("Data");
                    SendMessage(msgType, msgData);
                    break;
            }
        }

        public override void OnUpdate(PluginContext context, float deltaTime)
        {
            // Process incoming messages on main thread
            ProcessIncomingMessages();
        }

        // Server Methods
        public void StartServer(int serverPort = 7777)
        {
            if (isRunning) return;
            
            port = serverPort;
            isServer = true;
            isRunning = true;
            
            serverThread = new Thread(ServerLoop);
            serverThread.IsBackground = true;
            serverThread.Start();
            
            pluginContext.LogInfo($"Server started on port {port}");
            BroadcastEvent("ServerStarted", new { Port = port });
        }

        private void ServerLoop()
        {
            try
            {
                server = new TcpListener(IPAddress.Any, port);
                server.Start();
                
                while (isRunning)
                {
                    if (server.Pending())
                    {
                        TcpClient newClient = server.AcceptTcpClient();
                        Thread clientThread = new Thread(() => HandleClient(newClient));
                        clientThread.IsBackground = true;
                        clientThread.Start();
                    }
                    
                    Thread.Sleep(10);
                }
            }
            catch (Exception ex)
            {
                pluginContext.LogError($"Server error: {ex.Message}");
            }
            finally
            {
                server?.Stop();
            }
        }

        private void HandleClient(TcpClient tcpClient)
        {
            string clientId = Guid.NewGuid().ToString();
            NetworkStream stream = tcpClient.GetStream();
            
            var networkClient = new NetworkClient
            {
                Id = clientId,
                TcpClient = tcpClient,
                Stream = stream,
                IsConnected = true
            };
            
            lock (lockObject)
            {
                connectedClients[clientId] = networkClient;
            }
            
            pluginContext.LogInfo($"Client connected: {clientId}");
            
            // Send welcome message
            SendToClient(networkClient, new NetworkMessage
            {
                Type = "Welcome",
                SenderId = playerId,
                Data = clientId
            });
            
            try
            {
                byte[] buffer = new byte[4096];
                while (isRunning && networkClient.IsConnected)
                {
                    if (stream.DataAvailable)
                    {
                        int bytesRead = stream.Read(buffer, 0, buffer.Length);
                        if (bytesRead > 0)
                        {
                            string data = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                            ProcessReceivedData(data, networkClient);
                        }
                    }
                    
                    Thread.Sleep(10);
                }
            }
            catch (Exception ex)
            {
                pluginContext.LogError($"Client handler error: {ex.Message}");
            }
            finally
            {
                lock (lockObject)
                {
                    connectedClients.Remove(clientId);
                }
                
                networkClient.IsConnected = false;
                tcpClient.Close();
                
                QueueMessage(new NetworkMessage
                {
                    Type = "PlayerLeft",
                    SenderId = clientId,
                    Data = networkClient.PlayerName ?? clientId
                });
            }
        }

        // Client Methods
        public void Connect(string host, int clientPort = 7777)
        {
            if (isConnected) return;
            
            port = clientPort;
            isServer = false;
            isRunning = true;
            
            clientThread = new Thread(() => ClientLoop(host));
            clientThread.IsBackground = true;
            clientThread.Start();
        }

        private void ClientLoop(string host)
        {
            try
            {
                client = new TcpClient();
                client.Connect(host, port);
                currentStream = client.GetStream();
                isConnected = true;
                
                pluginContext.LogInfo($"Connected to server: {host}:{port}");
                BroadcastEvent("Connected", new { Host = host, Port = port });
                
                byte[] buffer = new byte[4096];
                while (isRunning && isConnected)
                {
                    // Send outgoing messages
                    SendQueuedMessages();
                    
                    // Receive incoming messages
                    if (currentStream.DataAvailable)
                    {
                        int bytesRead = currentStream.Read(buffer, 0, buffer.Length);
                        if (bytesRead > 0)
                        {
                            string data = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                            ProcessReceivedData(data, null);
                        }
                    }
                    
                    Thread.Sleep(10);
                }
            }
            catch (Exception ex)
            {
                pluginContext.LogError($"Client error: {ex.Message}");
                BroadcastEvent("ConnectionFailed", new { Error = ex.Message });
            }
            finally
            {
                isConnected = false;
                client?.Close();
                BroadcastEvent("Disconnected", null);
            }
        }

        public void Disconnect()
        {
            isRunning = false;
            isConnected = false;
            
            if (isServer)
            {
                foreach (var client in connectedClients.Values)
                {
                    client.TcpClient?.Close();
                }
                connectedClients.Clear();
                server?.Stop();
            }
            else
            {
                client?.Close();
            }
            
            pluginContext.LogInfo("Disconnected");
        }

        // Message Handling
        private void ProcessReceivedData(string data, NetworkClient sender)
        {
            try
            {
                var messages = data.Split('\n');
                foreach (var msgData in messages)
                {
                    if (string.IsNullOrWhiteSpace(msgData)) continue;
                    
                    var message = DeserializeMessage(msgData);
                    if (message != null)
                    {
                        if (sender != null)
                        {
                            message.SenderId = sender.Id;
                        }
                        
                        QueueMessage(message);
                        
                        // If server, relay to other clients
                        if (isServer && message.Type != "Welcome")
                        {
                            RelayMessage(message, sender?.Id);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                pluginContext.LogError($"Error processing data: {ex.Message}");
            }
        }

        private void ProcessIncomingMessages()
        {
            lock (lockObject)
            {
                while (incomingMessages.Count > 0)
                {
                    var message = incomingMessages.Dequeue();
                    HandleMessage(message);
                }
            }
        }

        private void HandleMessage(NetworkMessage message)
        {
            // Call registered handler
            if (messageHandlers.TryGetValue(message.Type, out var handler))
            {
                handler(message);
            }
            
            // Broadcast as event
            BroadcastEvent("NetworkMessage", new 
            { 
                Type = message.Type,
                SenderId = message.SenderId,
                Data = message.Data,
                Timestamp = message.Timestamp
            });
        }

        private void QueueMessage(NetworkMessage message)
        {
            lock (lockObject)
            {
                incomingMessages.Enqueue(message);
            }
        }

        // Sending Messages
        public void SendMessage(string type, string data)
        {
            var message = new NetworkMessage
            {
                Type = type,
                SenderId = playerId,
                Data = data,
                Timestamp = DateTime.UtcNow
            };
            
            if (isServer)
            {
                // Server broadcasts to all clients
                BroadcastToClients(message);
            }
            else if (isConnected)
            {
                // Client sends to server
                lock (lockObject)
                {
                    outgoingMessages.Enqueue(message);
                }
            }
        }

        public void SendMessageToPlayer(string playerId, string type, string data)
        {
            if (!isServer) return;
            
            var message = new NetworkMessage
            {
                Type = type,
                SenderId = this.playerId,
                Data = data,
                Timestamp = DateTime.UtcNow
            };
            
            lock (lockObject)
            {
                if (connectedClients.TryGetValue(playerId, out var client))
                {
                    SendToClient(client, message);
                }
            }
        }

        private void SendQueuedMessages()
        {
            lock (lockObject)
            {
                while (outgoingMessages.Count > 0)
                {
                    var message = outgoingMessages.Dequeue();
                    SendToServer(message);
                }
            }
        }

        private void SendToServer(NetworkMessage message)
        {
            try
            {
                string serialized = SerializeMessage(message);
                byte[] data = Encoding.UTF8.GetBytes(serialized + "\n");
                currentStream.Write(data, 0, data.Length);
                currentStream.Flush();
            }
            catch (Exception ex)
            {
                pluginContext.LogError($"Error sending to server: {ex.Message}");
            }
        }

        private void SendToClient(NetworkClient client, NetworkMessage message)
        {
            try
            {
                string serialized = SerializeMessage(message);
                byte[] data = Encoding.UTF8.GetBytes(serialized + "\n");
                client.Stream.Write(data, 0, data.Length);
                client.Stream.Flush();
            }
            catch (Exception ex)
            {
                pluginContext.LogError($"Error sending to client: {ex.Message}");
            }
        }

        private void BroadcastToClients(NetworkMessage message)
        {
            lock (lockObject)
            {
                foreach (var client in connectedClients.Values)
                {
                    SendToClient(client, message);
                }
            }
        }

        private void RelayMessage(NetworkMessage message, string excludeClientId)
        {
            lock (lockObject)
            {
                foreach (var client in connectedClients.Values)
                {
                    if (client.Id != excludeClientId)
                    {
                        SendToClient(client, message);
                    }
                }
            }
        }

        // Message Handlers
        public void RegisterMessageHandler(string messageType, Action<NetworkMessage> handler)
        {
            messageHandlers[messageType] = handler;
        }

        private void OnPlayerJoined(NetworkMessage message)
        {
            pluginContext.LogInfo($"Player joined: {message.Data}");
        }

        private void OnPlayerLeft(NetworkMessage message)
        {
            pluginContext.LogInfo($"Player left: {message.Data}");
        }

        private void OnChatMessage(NetworkMessage message)
        {
            pluginContext.LogInfo($"Chat: {message.Data}");
        }

        private void OnSyncMessage(NetworkMessage message)
        {
            // Update synced data
            var parts = message.Data.Split('|');
            if (parts.Length == 2)
            {
                syncedData[parts[0]] = parts[1];
            }
        }

        // Serialization
        private string SerializeMessage(NetworkMessage message)
        {
            return $"{message.Type}|{message.SenderId}|{message.Data}|{message.Timestamp:O}";
        }

        private NetworkMessage DeserializeMessage(string data)
        {
            var parts = data.Split('|');
            if (parts.Length >= 4)
            {
                return new NetworkMessage
                {
                    Type = parts[0],
                    SenderId = parts[1],
                    Data = parts[2],
                    Timestamp = DateTime.Parse(parts[3])
                };
            }
            return null;
        }

        // Data Synchronization
        public void SyncData(string key, object value)
        {
            syncedData[key] = value;
            SendMessage("Sync", $"{key}|{value}");
        }

        public T GetSyncedData<T>(string key)
        {
            if (syncedData.TryGetValue(key, out var value))
            {
                if (value is T typed)
                    return typed;
                return (T)Convert.ChangeType(value, typeof(T));
            }
            return default;
        }

        // Player Management
        public void SetPlayerName(string name)
        {
            playerName = name;
            SendMessage("PlayerJoined", name);
        }

        public List<string> GetConnectedPlayers()
        {
            var players = new List<string>();
            lock (lockObject)
            {
                foreach (var client in connectedClients.Values)
                {
                    players.Add(client.PlayerName ?? client.Id);
                }
            }
            return players;
        }

        // Chat
        public void SendChat(string message)
        {
            SendMessage("Chat", $"{playerName}: {message}");
        }

        // Properties
        public bool IsServer => isServer;
        public bool IsClient => !isServer && isConnected;
        public bool IsConnected => isConnected || (isServer && isRunning);
        public string PlayerId => playerId;
        public string PlayerName => playerName;
        public int Port => port;
        public int ConnectedClientCount => connectedClients.Count;

        // Events
        private void BroadcastEvent(string eventType, object data)
        {
            var evt = new PluginEvent(eventType, Metadata.Id);
            if (data != null)
            {
                foreach (var prop in data.GetType().GetProperties())
                {
                    evt.SetData(prop.Name, prop.GetValue(data));
                }
            }
            pluginContext.BroadcastEvent(evt);
        }

        public override void OnUnload(PluginContext context)
        {
            Disconnect();
            
            serverThread?.Join(1000);
            clientThread?.Join(1000);
            
            connectedClients.Clear();
            incomingMessages.Clear();
            outgoingMessages.Clear();
            messageHandlers.Clear();
            syncedData.Clear();
            
            context.UnregisterService("Network");
            context.LogInfo("Network plugin unloaded");
        }
    }

    public class NetworkClient
    {
        public string Id { get; set; }
        public TcpClient TcpClient { get; set; }
        public NetworkStream Stream { get; set; }
        public bool IsConnected { get; set; }
        public string PlayerName { get; set; }
        public DateTime ConnectedAt { get; set; } = DateTime.UtcNow;
    }

    public class NetworkMessage
    {
        public string Type { get; set; }
        public string SenderId { get; set; }
        public string Data { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
