using System;
using System.Collections.Generic;
using SSMP.Game;
using SSMP.Logging;
using SSMP.Networking.Packet.Connection;
using SSMP.Networking.Packet.Data;
using SSMP.Networking.Packet.Update;

namespace SSMP.Networking.Packet;

/// <summary>
/// Delegate for client packet handlers.
/// </summary>
internal delegate void ClientPacketHandler(IPacketData packet);

/// <summary>
/// Generic client packet handler delegate that has a IPacketData implementation as parameter.
/// </summary>
/// <typeparam name="TPacketData">The type of the packet data that is passed as parameter.</typeparam>
public delegate void GenericClientPacketHandler<in TPacketData>(TPacketData packet) where TPacketData : IPacketData;

/// <summary>
/// Packet handler that only has the client ID as parameter and does not use the packet data.
/// </summary>
internal delegate void EmptyServerPacketHandler(ushort id);

/// <summary>
/// Packet handler for the server that has the client ID and packet data as parameters.
/// </summary>
internal delegate void ServerPacketHandler(ushort id, IPacketData packet);

/// <summary>
/// Generic server packet handler delegate that has a IPacketData implementation and client ID as parameter.
/// </summary>
/// <typeparam name="TPacketData">The type of the packet data that is passed as parameter.</typeparam>
public delegate void GenericServerPacketHandler<in TPacketData>(ushort id, TPacketData packet)
    where TPacketData : IPacketData;

/// <summary>
/// Manages packets that are received by the given NetClient.
/// </summary>
internal class PacketManager {
    #region Standard Packet Registries

    private readonly PacketHandlerRegistry<ClientUpdatePacketId, ClientPacketHandler> _clientUpdateRegistry = new(
        "client update", ClientPacketHandlerRegistryDispatcher.Instance
    );

    private readonly PacketHandlerRegistry<ClientConnectionPacketId, ClientPacketHandler> _clientConnectionRegistry =
        new(
            "client connection", ClientPacketHandlerRegistryDispatcher.Instance
        );

    private readonly PacketHandlerRegistry<ServerUpdatePacketId, ServerPacketHandler> _serverUpdateRegistry = new(
        "server update", ServerPacketHandlerRegistryDispatcher.Instance
    );

    private readonly PacketHandlerRegistry<ServerConnectionPacketId, ServerPacketHandler> _serverConnectionRegistry =
        new(
            "server connection", ServerPacketHandlerRegistryDispatcher.Instance
        );

    #endregion

    #region Addon Packet Registries (Nested Dictionaries)

    // Addon packet handlers are organized as a two-level structure:
    //  - The outer Dictionary is keyed by addonId (byte).
    //  - For each addonId, a PacketHandlerRegistry<byte, ...> is used as the inner registry,
    //    keyed by the addon-specific packetId (byte).
    // This preserves the (addonId, packetId) addressing model while reusing PacketHandlerRegistry
    // for handler management within each addon.

    private readonly Dictionary<byte, PacketHandlerRegistry<byte, ClientPacketHandler>> _clientAddonUpdateRegistries =
        new();

    private readonly Dictionary<byte, PacketHandlerRegistry<byte, ClientPacketHandler>>
        _clientAddonConnectionRegistries = new();

    private readonly Dictionary<byte, PacketHandlerRegistry<byte, ServerPacketHandler>> _serverAddonUpdateRegistries =
        new();

    private readonly Dictionary<byte, PacketHandlerRegistry<byte, ServerPacketHandler>>
        _serverAddonConnectionRegistries = new();

    #endregion


    #region Packet Unpacking Helper

    /// <summary>
    /// Unpacks a dictionary of packet data and executes the given action for each.
    /// </summary>
    /// <param name="packetDataDict">The dictionary of packet data.</param>
    /// <param name="handlerAction">The action to execute for each packet data.</param>
    /// <typeparam name="TPacketId">The enum type of the packet ID.</typeparam>
    private static void UnpackPacketDataDict<TPacketId>(
        Dictionary<TPacketId, IPacketData> packetDataDict,
        Action<TPacketId, IPacketData> handlerAction
    ) where TPacketId : notnull {
        foreach (var packetDataPair in packetDataDict) {
            UnpackPacketData(packetDataPair.Key, packetDataPair.Value, handlerAction);
        }
    }

    private static void UnpackPacketData<TPacketId>(TPacketId packetId, IPacketData packetData, Action<TPacketId, IPacketData> handlerAction) {
        if (packetData is RawPacketDataCollection collection) {
            foreach (var instance in collection.DataInstances) {
                handlerAction(packetId, instance);
            }
        } else {
            handlerAction(packetId, packetData);
        }
    }

    /// <summary>
    /// Apply crest identity before visual data while retaining the existing timing of team/skin
    /// callbacks. Combined setting payloads must not be delivered twice with the same flags.
    /// </summary>
    private static IPacketData? GetSettingPart(IPacketData data, bool crestOnly) {
        var types = data switch {
            ClientPlayerSettingUpdate client => client.UpdateTypes,
            ServerPlayerSettingUpdate server => server.UpdateTypes,
            _ => throw new InvalidOperationException("Unexpected player setting payload")
        };
        var selected = new HashSet<PlayerSettingUpdateType>();
        foreach (var type in types) {
            if ((type == PlayerSettingUpdateType.Crest) == crestOnly) {
                selected.Add(type);
            }
        }
        if (selected.Count == 0) {
            return null;
        }
        if (selected.Count == types.Count) {
            return data;
        }
        return data switch {
            ClientPlayerSettingUpdate client => new ClientPlayerSettingUpdate {
                Id = client.Id, Self = client.Self, UpdateTypes = selected,
                Team = client.Team, SkinId = client.SkinId, CrestType = client.CrestType
            },
            ServerPlayerSettingUpdate server => new ServerPlayerSettingUpdate {
                UpdateTypes = selected, Team = server.Team, SkinId = server.SkinId, CrestType = server.CrestType
            },
            _ => throw new InvalidOperationException("Unexpected player setting payload")
        };
    }

    #endregion

    #region Client-related update packet handling

    public void HandleClientUpdatePacket(ClientUpdatePacket packet, Func<bool>? isCurrentConnection = null) {
        var data = packet.GetPacketData();
        void Dispatch(ClientUpdatePacketId id, IPacketData value) =>
            _clientUpdateRegistry.Execute(id, handler => {
                if (isCurrentConnection == null || isCurrentConnection()) {
                    handler(value);
                }
            });

        // Create the peer record, then apply appearance metadata before scene/animation callbacks.
        // Wire enum ordering puts PlayerSetting after PlayerUpdate and must remain unchanged.
        if (data.TryGetValue(ClientUpdatePacketId.PlayerConnect, out var connected)) {
            UnpackPacketData(ClientUpdatePacketId.PlayerConnect, connected, Dispatch);
        }
        if (data.TryGetValue(ClientUpdatePacketId.PlayerSetting, out var settings)) {
            UnpackPacketData(ClientUpdatePacketId.PlayerSetting, settings, (id, value) => {
                var crest = GetSettingPart(value, true);
                if (crest != null) {
                    Dispatch(id, crest);
                }
            });
        }
        UnpackPacketDataDict(data, (id, value) => {
            if (id == ClientUpdatePacketId.PlayerSetting) {
                var otherSettings = GetSettingPart(value, false);
                if (otherSettings != null) {
                    Dispatch(id, otherSettings);
                }
            } else if (id != ClientUpdatePacketId.PlayerConnect) {
                Dispatch(id, value);
            }
        });

        foreach (var pair in packet.GetAddonPacketData()) {
            HandleClientAddonPacket(
                pair.Key, pair.Value.PacketData, _clientAddonUpdateRegistries, "client addon update", isCurrentConnection
            );
        }
    }

    private void RegisterClientUpdatePacketHandler(ClientUpdatePacketId packetId, ClientPacketHandler handler) =>
        _clientUpdateRegistry.Register(packetId, handler);

    public void RegisterClientUpdatePacketHandler(ClientUpdatePacketId packetId, Action handler) =>
        RegisterClientUpdatePacketHandler(packetId, _ => handler());

    public void RegisterClientUpdatePacketHandler<T>(
        ClientUpdatePacketId packetId,
        GenericClientPacketHandler<T> handler
    )
        where T : IPacketData => RegisterClientUpdatePacketHandler(packetId, iPacket => handler((T) iPacket));

    public void DeregisterClientUpdatePacketHandler(ClientUpdatePacketId packetId) =>
        _clientUpdateRegistry.Deregister(packetId);

    #endregion

    #region Client-related connection packet handling

    public void HandleClientConnectionPacket(ClientConnectionPacket packet, Func<bool>? isCurrentConnection = null) {
        UnpackPacketDataDict(
            packet.GetPacketData(), (id, data) =>
                _clientConnectionRegistry.Execute(id, handler => {
                    if (isCurrentConnection == null || isCurrentConnection()) {
                        handler(data);
                    }
                })
        );

        foreach (var pair in packet.GetAddonPacketData()) {
            HandleClientAddonPacket(
                pair.Key, pair.Value.PacketData, _clientAddonConnectionRegistries, "client addon connection", isCurrentConnection
            );
        }
    }

    private void RegisterClientConnectionPacketHandler(
        ClientConnectionPacketId packetId,
        ClientPacketHandler handler
    ) =>
        _clientConnectionRegistry.Register(packetId, handler);

    public void RegisterClientConnectionPacketHandler(ClientConnectionPacketId packetId, Action handler) =>
        RegisterClientConnectionPacketHandler(packetId, _ => handler());

    public void RegisterClientConnectionPacketHandler<T>(
        ClientConnectionPacketId packetId,
        GenericClientPacketHandler<T> handler
    )
        where T : IPacketData => RegisterClientConnectionPacketHandler(packetId, iPacket => handler((T) iPacket));

    public void DeregisterClientConnectionPacketHandler(ClientConnectionPacketId packetId) =>
        _clientConnectionRegistry.Deregister(packetId);

    #endregion

    #region Server-related update packet handling

    public void HandleServerUpdatePacket(ushort id, ServerUpdatePacket packet) {
        var data = packet.GetPacketData();
        // Apply the sender's loaded-save appearance before processing its entry/first animation.
        if (data.TryGetValue(ServerUpdatePacketId.PlayerSetting, out var settings)) {
            UnpackPacketData(ServerUpdatePacketId.PlayerSetting, settings,
                (packetId, value) => {
                    var crest = GetSettingPart(value, true);
                    if (crest != null) {
                        _serverUpdateRegistry.Execute(packetId, handler => handler(id, crest));
                    }
                });
        }
        UnpackPacketDataDict(
            data, (packetId, value) => {
                if (packetId == ServerUpdatePacketId.PlayerSetting) {
                    var otherSettings = GetSettingPart(value, false);
                    if (otherSettings != null) {
                        _serverUpdateRegistry.Execute(packetId, handler => handler(id, otherSettings));
                    }
                } else {
                    _serverUpdateRegistry.Execute(packetId, handler => handler(id, value));
                }
            }
        );

        foreach (var pair in packet.GetAddonPacketData()) {
            HandleServerAddonPacket(
                id, pair.Key, pair.Value.PacketData, _serverAddonUpdateRegistries, "server addon update"
            );
        }
    }

    private void RegisterServerUpdatePacketHandler(ServerUpdatePacketId packetId, ServerPacketHandler handler) =>
        _serverUpdateRegistry.Register(packetId, handler);

    public void RegisterServerUpdatePacketHandler(ServerUpdatePacketId packetId, EmptyServerPacketHandler handler) =>
        RegisterServerUpdatePacketHandler(packetId, (id, _) => handler(id));

    public void RegisterServerUpdatePacketHandler<T>(
        ServerUpdatePacketId packetId,
        GenericServerPacketHandler<T> handler
    )
        where T : IPacketData => RegisterServerUpdatePacketHandler(packetId, (id, iPacket) => handler(id, (T) iPacket));

    public void DeregisterServerUpdatePacketHandler(ServerUpdatePacketId packetId) =>
        _serverUpdateRegistry.Deregister(packetId);

    #endregion

    #region Server-related connection packet handling

    public void HandleServerConnectionPacket(ushort id, ServerConnectionPacket packet) {
        UnpackPacketDataDict(
            packet.GetPacketData(), (packetId, data) =>
                _serverConnectionRegistry.Execute(packetId, handler => handler(id, data))
        );

        foreach (var pair in packet.GetAddonPacketData()) {
            HandleServerAddonPacket(
                id, pair.Key, pair.Value.PacketData, _serverAddonConnectionRegistries, "server addon connection"
            );
        }
    }

    private void RegisterServerConnectionPacketHandler(
        ServerConnectionPacketId packetId,
        ServerPacketHandler handler
    ) =>
        _serverConnectionRegistry.Register(packetId, handler);

    public void RegisterServerConnectionPacketHandler(
        ServerConnectionPacketId packetId,
        EmptyServerPacketHandler handler
    ) =>
        RegisterServerConnectionPacketHandler(packetId, (id, _) => handler(id));

    public void RegisterServerConnectionPacketHandler<T>(
        ServerConnectionPacketId packetId,
        GenericServerPacketHandler<T> handler
    )
        where T : IPacketData =>
        RegisterServerConnectionPacketHandler(packetId, (id, iPacket) => handler(id, (T) iPacket));

    public void DeregisterServerConnectionPacketHandler(ServerConnectionPacketId packetId) =>
        _serverConnectionRegistry.Deregister(packetId);

    #endregion

    #region Client Addon Helpers

    private static void HandleClientAddonPacket(
        byte addonId,
        Dictionary<byte, IPacketData> packetDataDict,
        Dictionary<byte, PacketHandlerRegistry<byte, ClientPacketHandler>> registryDict,
        string registryName,
        Func<bool>? isCurrentConnection = null
    ) {
        if (!registryDict.TryGetValue(addonId, out var registry)) {
            Logger.Warn($"There is no {registryName} handler registry for addon ID {addonId}");
            return;
        }

        UnpackPacketDataDict(
            packetDataDict, (packetId, data) =>
                registry.Execute(packetId, handler => {
                    if (isCurrentConnection == null || isCurrentConnection()) {
                        handler(data);
                    }
                })
        );
    }

    private static void HandleClientAddonPacketSingle(
        byte addonId,
        byte packetId,
        IPacketData packetData,
        Dictionary<byte, PacketHandlerRegistry<byte, ClientPacketHandler>> registryDict,
        string registryName,
        Func<bool>? isCurrentConnection = null
    ) {
        if (!registryDict.TryGetValue(addonId, out var registry)) {
            Logger.Warn($"There is no {registryName} handler registry for addon ID {addonId}");
            return;
        }

        registry.Execute(packetId, handler => {
            if (isCurrentConnection == null || isCurrentConnection()) {
                handler(packetData);
            }
        });
    }

    private static void RegisterClientAddonHandler(
        byte addonId,
        byte packetId,
        ClientPacketHandler handler,
        Dictionary<byte, PacketHandlerRegistry<byte, ClientPacketHandler>> registryDict,
        string nameType
    ) {
        if (!registryDict.TryGetValue(addonId, out var registry)) {
            registry = new PacketHandlerRegistry<byte, ClientPacketHandler>(
                $"client addon {nameType} (Addon {addonId})", ClientPacketHandlerRegistryDispatcher.Instance
            );
            registryDict[addonId] = registry;
        }

        registry.Register(packetId, handler);
    }

    private static void DeregisterClientAddonHandler(
        byte addonId,
        byte packetId,
        Dictionary<byte, PacketHandlerRegistry<byte, ClientPacketHandler>> registryDict
    ) {
        if (registryDict.TryGetValue(addonId, out var registry)) {
            if (!registry.Deregister(packetId)) {
                throw new InvalidOperationException("Could not remove nonexistent addon packet handler");
            }
        } else {
            throw new InvalidOperationException(
                "Could not remove nonexistent addon packet handler (Registry not found)"
            );
        }
    }

    #endregion

    #region Server Addon Helpers

    private static void HandleServerAddonPacket(
        ushort clientId,
        byte addonId,
        Dictionary<byte, IPacketData> packetDataDict,
        Dictionary<byte, PacketHandlerRegistry<byte, ServerPacketHandler>> registryDict,
        string registryName
    ) {
        if (!registryDict.TryGetValue(addonId, out var registry)) {
            Logger.Warn($"There is no {registryName} handler registry for addon ID {addonId}");
            return;
        }

        UnpackPacketDataDict(
            packetDataDict, (packetId, data) =>
                registry.Execute(packetId, handler => handler(clientId, data))
        );
    }

    private static void HandleServerAddonPacketSingle(
        ushort clientId,
        byte addonId,
        byte packetId,
        IPacketData packetData,
        Dictionary<byte, PacketHandlerRegistry<byte, ServerPacketHandler>> registryDict,
        string registryName
    ) {
        if (!registryDict.TryGetValue(addonId, out var registry)) {
            Logger.Warn($"There is no {registryName} handler registry for addon ID {addonId}");
            return;
        }

        registry.Execute(packetId, handler => handler(clientId, packetData));
    }

    private static void RegisterServerAddonHandler(
        byte addonId,
        byte packetId,
        ServerPacketHandler handler,
        Dictionary<byte, PacketHandlerRegistry<byte, ServerPacketHandler>> registryDict,
        string nameType
    ) {
        if (!registryDict.TryGetValue(addonId, out var registry)) {
            registry = new PacketHandlerRegistry<byte, ServerPacketHandler>(
                $"server addon {nameType} (Addon {addonId})", ServerPacketHandlerRegistryDispatcher.Instance
            );
            registryDict[addonId] = registry;
        }

        registry.Register(packetId, handler);
    }

    private static void DeregisterServerAddonHandler(
        byte addonId,
        byte packetId,
        Dictionary<byte, PacketHandlerRegistry<byte, ServerPacketHandler>> registryDict
    ) {
        if (registryDict.TryGetValue(addonId, out var registry)) {
            if (!registry.Deregister(packetId)) {
                throw new InvalidOperationException("Could not remove nonexistent addon packet handler");
            }
        } else {
            throw new InvalidOperationException(
                "Could not remove nonexistent addon packet handler (Registry not found)"
            );
        }
    }

    #endregion

    #region Client Addon Public Methods

    public void RegisterClientAddonUpdatePacketHandler(byte addonId, byte packetId, ClientPacketHandler handler) =>
        RegisterClientAddonHandler(addonId, packetId, handler, _clientAddonUpdateRegistries, "update");

    public void DeregisterClientAddonUpdatePacketHandler(byte addonId, byte packetId) =>
        DeregisterClientAddonHandler(addonId, packetId, _clientAddonUpdateRegistries);

    public void ClearClientAddonUpdatePacketHandlers() => _clientAddonUpdateRegistries.Clear();

    public void HandleClientAddonPacketSingle(byte addonId, byte packetId, IPacketData packetData, Func<bool>? isCurrentConnection = null) =>
        HandleClientAddonPacketSingle(
            addonId, packetId, packetData, _clientAddonUpdateRegistries, "client addon update", isCurrentConnection
        );

    public void RegisterClientAddonConnectionPacketHandler(byte addonId, byte packetId, ClientPacketHandler handler) =>
        RegisterClientAddonHandler(addonId, packetId, handler, _clientAddonConnectionRegistries, "connection");

    public void DeregisterClientAddonConnectionPacketHandler(byte addonId, byte packetId) =>
        DeregisterClientAddonHandler(addonId, packetId, _clientAddonConnectionRegistries);

    public void ClearClientAddonConnectionPacketHandlers() => _clientAddonConnectionRegistries.Clear();

    #endregion

    #region Server Addon Public Methods

    public void RegisterServerAddonUpdatePacketHandler(byte addonId, byte packetId, ServerPacketHandler handler) =>
        RegisterServerAddonHandler(addonId, packetId, handler, _serverAddonUpdateRegistries, "update");

    public void DeregisterServerAddonUpdatePacketHandler(byte addonId, byte packetId) =>
        DeregisterServerAddonHandler(addonId, packetId, _serverAddonUpdateRegistries);

    public void HandleServerAddonPacketSingle(ushort clientId, byte addonId, byte packetId, IPacketData packetData) =>
        HandleServerAddonPacketSingle(
            clientId, addonId, packetId, packetData, _serverAddonUpdateRegistries, "server addon update"
        );

    public void RegisterServerAddonConnectionPacketHandler(byte addonId, byte packetId, ServerPacketHandler handler) =>
        RegisterServerAddonHandler(addonId, packetId, handler, _serverAddonConnectionRegistries, "connection");

    public void DeregisterServerAddonConnectionPacketHandler(byte addonId, byte packetId) =>
        DeregisterServerAddonHandler(addonId, packetId, _serverAddonConnectionRegistries);

    #endregion

    /// <summary>
    /// Parses the raw bytes into a list of packets.
    /// </summary>
    /// <param name="data">The raw data buffer.</param>
    /// <param name="length">The valid length of the data.</param>
    /// <param name="leftoverData">Reference to leftover data buffer.</param>
    /// <returns>List of parsed packets.</returns>
    public static List<Packet> HandleReceivedData(byte[] data, int length, ref byte[]? leftoverData) {
        return ByteArrayToPackets(data, length, ref leftoverData);
    }

    /// <summary>
    /// Converts a byte array into a list of Packets, handling fragmentation/leftovers.
    /// </summary>
    private static List<Packet> ByteArrayToPackets(byte[] data, int length, ref byte[]? leftoverData) {
        var packets = new List<Packet>();
        var readPosition = 0;

        // Prepend leftover data if any
        if (leftoverData != null) {
            // Create a new buffer combining leftover + new data
            // This is unavoidable allocation for stream reassembly
            var combined = new byte[leftoverData.Length + length];
            Array.Copy(leftoverData, 0, combined, 0, leftoverData.Length);
            Array.Copy(data, 0, combined, leftoverData.Length, length);

            data = combined;
            length = combined.Length;
            leftoverData = null;
        }

        while (readPosition < length) {
            // We need at least 2 bytes for the length
            if (length - readPosition < 2) {
                leftoverData = new byte[length - readPosition];
                Array.Copy(data, readPosition, leftoverData, 0, leftoverData.Length);
                break;
            }

            // Read packet length (ushort) from little-endian encoded stream
            // Use explicit little-endian conversion to avoid dependence on system endianness.
            var packetLengthValue = BitConverter.IsLittleEndian
                ? BitConverter.ToUInt16(data, readPosition)
                // Manual little-endian decode: low byte first, then high byte
                : (ushort) (data[readPosition] | (data[readPosition + 1] << 8));
            var packetLength = (int) packetLengthValue;

            // Sanity check against allocation attacks or corruption.
            // If the length reads as invalid, we imply that protocol framing is lost (e.g. we are reading garbage as
            // length).
            // In this case, we cannot safely find the next packet in the stream, so we must discard the rest of the
            // buffer.
            if (packetLength == 0) {
                Logger.Warn(
                    $"Invalid packet length read: {packetLength}. Discarding buffer to prevent processing garbage."
                );
                break;
            }

            if (length - readPosition < 2 + packetLength) {
                // Incomplete packet
                leftoverData = new byte[length - readPosition];
                Array.Copy(data, readPosition, leftoverData, 0, leftoverData.Length);
                break;
            }

            // We have a full packet. 
            // Copy data to ensure packet owns its buffer and is safe from reuse
            var packetData = new byte[packetLength];
            Array.Copy(data, readPosition + 2, packetData, 0, packetLength);
            packets.Add(new Packet(packetData, 0, packetLength));

            readPosition += 2 + packetLength;
        }

        return packets;
    }
}
