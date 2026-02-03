# Network Plugin Guide

## Overview

The Network Plugin provides TCP/IP networking capabilities for multiplayer games. It supports both server and client modes, message-based communication, data synchronization, and player management.

## Features

- **TCP/IP Server/Client**: Host games or connect to existing servers
- **Message System**: Type-based message routing with custom handlers
- **Data Synchronization**: Automatic data replication across clients
- **Player Management**: Track connected players and their states
- **Chat System**: Built-in chat functionality
- **Event-Based**: Integrate with the plugin event system
- **Thread-Safe**: Asynchronous networking with thread-safe message queuing

## Quick Start

### Starting a Server

```csharp
// Get the network plugin
var network = pluginManager.GetService<NetworkPlugin>("Network");

// Start server on default port (7777)
network.StartServer();

// Or specify a custom port
network.StartServer(8080);

// Set player name
network.SetPlayerName("ServerHost");
```

### Connecting as Client

```csharp
// Get the network plugin
var network = pluginManager.GetService<NetworkPlugin>("Network");

// Connect to server
network.Connect("192.168.1.100", 7777);

// Set player name
network.SetPlayerName("Player1");
```

### Sending Messages

```csharp
// Send a custom message to all players
network.SendMessage("GameAction", "PlayerJumped");

// Send to specific player (server only)
network.SendMessageToPlayer(playerId, "Damage", "10");

// Send chat message
network.SendChat("Hello everyone!");
```

### Receiving Messages

```csharp
// Register a custom message handler
network.RegisterMessageHandler("GameAction", (message) =>
{
    Console.WriteLine($"Player {message.SenderId} performed: {message.Data}");
});

// Or subscribe to network events
pluginContext.Subscribe(OnNetworkEvent);

void OnNetworkEvent(PluginEvent evt)
{
    if (evt.EventType == "NetworkMessage")
    {
        var type = evt.GetData<string>("Type");
        var data = evt.GetData<string>("Data");
        var senderId = evt.GetData<string>("SenderId");
        
        // Handle the message
    }
}
```

## Server Mode

### Creating a Game Server

```csharp
public class GameServer
{
    private NetworkPlugin network;
    private Dictionary<string, PlayerData> players = new Dictionary<string, PlayerData>();
    
    public void Start()
    {
        network = pluginManager.GetService<NetworkPlugin>("Network");
        network.StartServer(7777);
        
        // Register message handlers
        network.RegisterMessageHandler("PlayerAction", OnPlayerAction);
        network.RegisterMessageHandler("PlayerJoined", OnPlayerJoined);
        network.RegisterMessageHandler("PlayerLeft", OnPlayerLeft);
        
        Console.WriteLine("Server started on port 7777");
    }
    
    private void OnPlayerAction(NetworkMessage message)
    {
        // Process player action
        var action = message.Data;
        var playerId = message.SenderId;
        
        // Update game state
        UpdateGameState(playerId, action);
        
        // Broadcast to all clients (automatic relay)
    }
    
    private void OnPlayerJoined(NetworkMessage message)
    {
        var playerName = message.Data;
        var playerId = message.SenderId;
        
        players[playerId] = new PlayerData
        {
            Id = playerId,
            Name = playerName,
            JoinedAt = DateTime.UtcNow
        };
        
        Console.WriteLine($"{playerName} joined the game");
        
        // Send current game state to new player
        SendGameStateToPlayer(playerId);
    }
    
    private void OnPlayerLeft(NetworkMessage message)
    {
        var playerId = message.SenderId;
        
        if (players.TryGetValue(playerId, out var player))
        {
            Console.WriteLine($"{player.Name} left the game");
            players.Remove(playerId);
        }
    }
    
    private void SendGameStateToPlayer(string playerId)
    {
        // Serialize and send current game state
        var gameState = SerializeGameState();
        network.SendMessageToPlayer(playerId, "GameState", gameState);
    }
}
```

### Managing Connected Players

```csharp
// Get list of connected players
var players = network.GetConnectedPlayers();
Console.WriteLine($"Connected players: {string.Join(", ", players)}");

// Get connection count
int playerCount = network.ConnectedClientCount;

// Check if running as server
if (network.IsServer)
{
    Console.WriteLine("Running in server mode");
}
```

## Client Mode

### Connecting to a Game

```csharp
public class GameClient
{
    private NetworkPlugin network;
    private string playerName;
    
    public void Connect(string serverIp, int port, string name)
    {
        network = pluginManager.GetService<NetworkPlugin>("Network");
        playerName = name;
        
        // Subscribe to connection events
        pluginContext.Subscribe(OnConnectionEvent);
        
        // Register message handlers
        network.RegisterMessageHandler("GameState", OnGameState);
        network.RegisterMessageHandler("PlayerAction", OnPlayerAction);
        
        // Connect to server
        network.Connect(serverIp, port);
    }
    
    private void OnConnectionEvent(PluginEvent evt)
    {
        switch (evt.EventType)
        {
            case "Connected":
                Console.WriteLine("Connected to server!");
                network.SetPlayerName(playerName);
                break;
                
            case "Disconnected":
                Console.WriteLine("Disconnected from server");
                break;
                
            case "ConnectionFailed":
                var error = evt.GetData<string>("Error");
                Console.WriteLine($"Connection failed: {error}");
                break;
        }
    }
    
    private void OnGameState(NetworkMessage message)
    {
        // Receive and apply game state
        var gameState = DeserializeGameState(message.Data);
        ApplyGameState(gameState);
    }
    
    private void OnPlayerAction(NetworkMessage message)
    {
        // Another player performed an action
        var action = message.Data;
        var playerId = message.SenderId;
        
        // Update local game state
        ProcessPlayerAction(playerId, action);
    }
    
    public void SendAction(string action)
    {
        network.SendMessage("PlayerAction", action);
    }
}
```

## Data Synchronization

The Network Plugin provides automatic data synchronization across all connected clients:

```csharp
// On server or client: sync data
network.SyncData("GameTime", gameTime);
network.SyncData("Score", playerScore);
network.SyncData("Level", currentLevel);

// On any client: retrieve synced data
float gameTime = network.GetSyncedData<float>("GameTime");
int score = network.GetSyncedData<int>("Score");
string level = network.GetSyncedData<string>("Level");
```

### Syncing Game Objects

```csharp
public class NetworkedGameObject
{
    private NetworkPlugin network;
    private string objectId;
    
    public Vector3 Position { get; set; }
    public Quaternion Rotation { get; set; }
    
    public void SyncTransform()
    {
        // Serialize transform data
        string data = $"{Position.X},{Position.Y},{Position.Z}|" +
                     $"{Rotation.X},{Rotation.Y},{Rotation.Z},{Rotation.W}";
        
        network.SyncData($"Transform_{objectId}", data);
    }
    
    public void ApplyTransform()
    {
        // Get synced transform
        string data = network.GetSyncedData<string>($"Transform_{objectId}");
        
        if (!string.IsNullOrEmpty(data))
        {
            var parts = data.Split('|');
            var posData = parts[0].Split(',');
            var rotData = parts[1].Split(',');
            
            Position = new Vector3(
                float.Parse(posData[0]),
                float.Parse(posData[1]),
                float.Parse(posData[2])
            );
            
            Rotation = new Quaternion(
                float.Parse(rotData[0]),
                float.Parse(rotData[1]),
                float.Parse(rotData[2]),
                float.Parse(rotData[3])
            );
        }
    }
}
```

## Custom Message Types

Define your own message types for game-specific communication:

```csharp
// Define message types as constants
public static class MessageTypes
{
    public const string PlayerMove = "PlayerMove";
    public const string PlayerShoot = "PlayerShoot";
    public const string ItemPickup = "ItemPickup";
    public const string GameStart = "GameStart";
    public const string GameEnd = "GameEnd";
}

// Register handlers
network.RegisterMessageHandler(MessageTypes.PlayerMove, OnPlayerMove);
network.RegisterMessageHandler(MessageTypes.PlayerShoot, OnPlayerShoot);
network.RegisterMessageHandler(MessageTypes.ItemPickup, OnItemPickup);

private void OnPlayerMove(NetworkMessage message)
{
    // Parse movement data
    var parts = message.Data.Split(',');
    var x = float.Parse(parts[0]);
    var y = float.Parse(parts[1]);
    var z = float.Parse(parts[2]);
    
    // Update player position
    UpdatePlayerPosition(message.SenderId, new Vector3(x, y, z));
}

private void OnPlayerShoot(NetworkMessage message)
{
    // Parse shoot data
    var parts = message.Data.Split('|');
    var direction = parts[0];
    var weaponId = parts[1];
    
    // Spawn projectile
    SpawnProjectile(message.SenderId, direction, weaponId);
}

// Send custom messages
void MovePlayer(Vector3 position)
{
    string data = $"{position.X},{position.Y},{position.Z}";
    network.SendMessage(MessageTypes.PlayerMove, data);
}

void Shoot(Vector3 direction, string weaponId)
{
    string data = $"{direction.X},{direction.Y},{direction.Z}|{weaponId}";
    network.SendMessage(MessageTypes.PlayerShoot, data);
}
```

## Chat System

Built-in chat functionality:

```csharp
// Send chat message
network.SendChat("Hello everyone!");

// Handle chat messages
network.RegisterMessageHandler("Chat", (message) =>
{
    Console.WriteLine(message.Data); // "PlayerName: Hello everyone!"
    
    // Display in UI
    chatUI.AddMessage(message.Data);
});
```

## Complete Example: Multiplayer Game

```csharp
using Mono3DGameEngine.Plugins;
using Mono3DGameEngine.Plugins.Examples;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

public class MultiplayerGame : GameBase
{
    private NetworkPlugin network;
    private Dictionary<string, PlayerAvatar> players = new Dictionary<string, PlayerAvatar>();
    private PlayerAvatar localPlayer;
    private bool isHost;
    
    protected override void Initialize()
    {
        base.Initialize();
        
        // Get network plugin
        network = pluginManager.GetService<NetworkPlugin>("Network");
        
        // Register handlers
        network.RegisterMessageHandler("PlayerSpawn", OnPlayerSpawn);
        network.RegisterMessageHandler("PlayerMove", OnPlayerMove);
        network.RegisterMessageHandler("PlayerAction", OnPlayerAction);
        
        // Subscribe to events
        pluginContext.Subscribe(OnNetworkEvent);
    }
    
    public void HostGame(string playerName)
    {
        isHost = true;
        
        // Start server
        network.StartServer(7777);
        network.SetPlayerName(playerName);
        
        // Create local player
        CreateLocalPlayer(network.PlayerId, playerName);
        
        Console.WriteLine("Game hosted on port 7777");
    }
    
    public void JoinGame(string serverIp, string playerName)
    {
        isHost = false;
        
        // Connect to server
        network.Connect(serverIp, 7777);
        network.SetPlayerName(playerName);
    }
    
    private void OnNetworkEvent(PluginEvent evt)
    {
        switch (evt.EventType)
        {
            case "Connected":
                Console.WriteLine("Connected to server!");
                
                // Spawn local player
                CreateLocalPlayer(network.PlayerId, network.PlayerName);
                SpawnPlayer(network.PlayerId, network.PlayerName, Vector3.Zero);
                break;
                
            case "Disconnected":
                Console.WriteLine("Disconnected from server");
                Cleanup();
                break;
                
            case "ServerStarted":
                Console.WriteLine("Server started successfully");
                break;
        }
    }
    
    private void OnPlayerSpawn(NetworkMessage message)
    {
        var parts = message.Data.Split('|');
        var playerName = parts[0];
        var position = ParseVector3(parts[1]);
        
        if (message.SenderId != network.PlayerId)
        {
            CreateRemotePlayer(message.SenderId, playerName, position);
        }
    }
    
    private void OnPlayerMove(NetworkMessage message)
    {
        var parts = message.Data.Split('|');
        var position = ParseVector3(parts[0]);
        var rotation = ParseVector3(parts[1]);
        
        if (players.TryGetValue(message.SenderId, out var player))
        {
            player.Position = position;
            player.Rotation = rotation;
        }
    }
    
    private void OnPlayerAction(NetworkMessage message)
    {
        var action = message.Data;
        
        if (players.TryGetValue(message.SenderId, out var player))
        {
            player.PerformAction(action);
        }
    }
    
    private void CreateLocalPlayer(string playerId, string playerName)
    {
        localPlayer = new PlayerAvatar
        {
            Id = playerId,
            Name = playerName,
            Position = Vector3.Zero,
            IsLocal = true
        };
        
        players[playerId] = localPlayer;
    }
    
    private void CreateRemotePlayer(string playerId, string playerName, Vector3 position)
    {
        var player = new PlayerAvatar
        {
            Id = playerId,
            Name = playerName,
            Position = position,
            IsLocal = false
        };
        
        players[playerId] = player;
        Console.WriteLine($"{playerName} joined the game");
    }
    
    private void SpawnPlayer(string playerId, string playerName, Vector3 position)
    {
        string data = $"{playerName}|{position.X},{position.Y},{position.Z}";
        network.SendMessage("PlayerSpawn", data);
    }
    
    protected override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        
        if (localPlayer != null)
        {
            // Update local player
            UpdateLocalPlayer(gameTime);
            
            // Send position updates (e.g., every 50ms)
            if (gameTime.TotalGameTime.TotalMilliseconds % 50 < 16)
            {
                SendPlayerPosition();
            }
        }
    }
    
    private void UpdateLocalPlayer(GameTime gameTime)
    {
        // Handle input and update position
        var input = GetPlayerInput();
        localPlayer.Position += input.Movement;
        localPlayer.Rotation = input.Rotation;
        
        // Handle actions
        if (input.ActionPressed)
        {
            localPlayer.PerformAction(input.Action);
            network.SendMessage("PlayerAction", input.Action);
        }
    }
    
    private void SendPlayerPosition()
    {
        string posData = $"{localPlayer.Position.X},{localPlayer.Position.Y},{localPlayer.Position.Z}";
        string rotData = $"{localPlayer.Rotation.X},{localPlayer.Rotation.Y},{localPlayer.Rotation.Z}";
        network.SendMessage("PlayerMove", $"{posData}|{rotData}");
    }
    
    protected override void Draw(GameTime gameTime)
    {
        base.Draw(gameTime);
        
        // Render all players
        foreach (var player in players.Values)
        {
            RenderPlayer(player);
        }
    }
    
    private void Cleanup()
    {
        players.Clear();
        localPlayer = null;
    }
    
    private Vector3 ParseVector3(string data)
    {
        var parts = data.Split(',');
        return new Vector3(
            float.Parse(parts[0]),
            float.Parse(parts[1]),
            float.Parse(parts[2])
        );
    }
}

public class PlayerAvatar
{
    public string Id { get; set; }
    public string Name { get; set; }
    public Vector3 Position { get; set; }
    public Vector3 Rotation { get; set; }
    public bool IsLocal { get; set; }
    
    public void PerformAction(string action)
    {
        // Perform game action (jump, shoot, etc.)
    }
}
```

## Event-Based Integration

Use the plugin event system for loose coupling:

```csharp
// Trigger network events from game code
pluginContext.BroadcastEvent(new PluginEvent("StartServer", "game")
{
    ["Port"] = 7777
});

pluginContext.BroadcastEvent(new PluginEvent("Connect", "game")
{
    ["Host"] = "192.168.1.100",
    ["Port"] = 7777
});

pluginContext.BroadcastEvent(new PluginEvent("SendMessage", "game")
{
    ["MessageType"] = "GameAction",
    ["Data"] = "Jump"
});

// Subscribe to network events
pluginContext.Subscribe((PluginEvent evt) =>
{
    if (evt.EventType == "NetworkMessage")
    {
        var type = evt.GetData<string>("Type");
        var data = evt.GetData<string>("Data");
        // Handle message
    }
});
```

## Properties

```csharp
// Check connection state
bool isServer = network.IsServer;        // True if running as server
bool isClient = network.IsClient;        // True if connected as client
bool isConnected = network.IsConnected;  // True if connected (server or client)

// Get player info
string playerId = network.PlayerId;      // Unique player ID
string playerName = network.PlayerName;  // Player display name

// Server info
int port = network.Port;                 // Current port
int playerCount = network.ConnectedClientCount; // Number of connected clients (server only)

// Get connected players (server only)
List<string> players = network.GetConnectedPlayers();
```

## Best Practices

### 1. Message Serialization
Use consistent serialization for complex data:

```csharp
// Use delimiters for structured data
string data = $"{value1}|{value2}|{value3}";

// Or use JSON for complex objects
string json = JsonSerializer.Serialize(gameObject);
network.SendMessage("ObjectUpdate", json);
```

### 2. Bandwidth Optimization
Minimize network traffic:

```csharp
// Send updates at reduced rate
private float syncTimer = 0;
private const float SyncInterval = 0.05f; // 20 updates/sec

void Update(float deltaTime)
{
    syncTimer += deltaTime;
    if (syncTimer >= SyncInterval)
    {
        SendPlayerPosition();
        syncTimer = 0;
    }
}

// Only send changed data
if (player.Position != lastPosition)
{
    SendPlayerPosition();
    lastPosition = player.Position;
}
```

### 3. Client-Server Architecture
Use authoritative server model:

```csharp
// Server validates all actions
private void OnPlayerAction(NetworkMessage message)
{
    if (IsActionValid(message.SenderId, message.Data))
    {
        // Execute and broadcast
        ExecuteAction(message.SenderId, message.Data);
    }
}

// Clients predict and reconcile
void ClientMove(Vector3 movement)
{
    // Predict locally
    localPlayer.Position += movement;
    
    // Send to server
    network.SendMessage("PlayerMove", SerializeVector3(movement));
}
```

### 4. Error Handling
Handle disconnections gracefully:

```csharp
pluginContext.Subscribe((PluginEvent evt) =>
{
    if (evt.EventType == "Disconnected")
    {
        // Save game state
        SaveGameState();
        
        // Show reconnection UI
        ShowReconnectDialog();
        
        // Attempt reconnection
        AttemptReconnect();
    }
});
```

### 5. Security Considerations
Validate all incoming data:

```csharp
private void OnPlayerAction(NetworkMessage message)
{
    // Validate message format
    if (string.IsNullOrEmpty(message.Data))
        return;
    
    // Validate player exists
    if (!players.ContainsKey(message.SenderId))
        return;
    
    // Validate action is allowed
    if (!IsActionAllowed(message.SenderId, message.Data))
        return;
    
    // Process action
    ProcessAction(message.SenderId, message.Data);
}
```

## Limitations

- **TCP Only**: Currently supports TCP/IP only (no UDP)
- **Text-Based**: Messages are text-based (use JSON for complex data)
- **No Encryption**: Messages are sent unencrypted
- **No NAT Traversal**: Direct IP connection required (use port forwarding)
- **No Lobby System**: Basic player management (implement lobby separately)

## Troubleshooting

### Connection Issues
```csharp
// Check firewall settings
// Ensure port is open (default 7777)

// Test local connection first
network.Connect("127.0.0.1", 7777);

// Check connection state
if (!network.IsConnected)
{
    Console.WriteLine("Failed to connect");
}
```

### Message Not Received
```csharp
// Verify handler is registered
network.RegisterMessageHandler("CustomMessage", OnCustomMessage);

// Check message type matches exactly
network.SendMessage("CustomMessage", data); // Case-sensitive

// Subscribe to general network events
pluginContext.Subscribe((PluginEvent evt) =>
{
    if (evt.EventType == "NetworkMessage")
    {
        Console.WriteLine($"Received: {evt.GetData<string>("Type")}");
    }
});
```

### Performance Issues
```csharp
// Reduce update frequency
// Send less data per message
// Use delta compression for positions
// Implement lag compensation
```

## Future Enhancements

Potential additions for production use:
- UDP support for real-time data
- Message encryption (SSL/TLS)
- NAT punch-through
- Lobby/matchmaking system
- Lag compensation
- Client prediction/reconciliation
- Bandwidth monitoring
- Message compression
- Reliable UDP (custom protocol)
- Voice chat integration

## Summary

The Network Plugin provides a foundation for multiplayer games with:
- Easy server/client setup
- Flexible message system
- Data synchronization
- Player management
- Event integration

Perfect for prototyping multiplayer features and small-scale online games!
