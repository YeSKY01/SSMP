using System.Collections;
using System.Reflection;
using System.Runtime.Loader;
using System.Runtime.CompilerServices;

if (args.Length != 2) {
    Console.Error.WriteLine("Usage: Compatibility <built SSMP directory> <unmodified game Managed directory>");
    return 2;
}
var pluginDir = Path.GetFullPath(args[0]);
var managedDir = Path.GetFullPath(args[1]);
AssemblyLoadContext.Default.Resolving += (_, name) => {
    foreach (var dir in new[] { pluginDir, managedDir }) {
        var path = Path.Combine(dir, name.Name + ".dll");
        if (File.Exists(path)) return AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
    }
    return null;
};
var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(pluginDir, "SSMP.dll"));
Type T(string name) => assembly.GetType("SSMP." + name, true)!;
object New(string name, params object?[] args) => Activator.CreateInstance(T(name), args)!;
object? Call(object obj, string name, params object?[] args) => obj.GetType().GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(obj, args);
object? Field(object obj, string name) {
    for (var type = obj.GetType(); type != null; type = type.BaseType) {
        var field = type.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (field != null) return field.GetValue(obj);
    }
    throw new Exception("Missing field " + name);
}
void SetField(object obj, string name, object? value) {
    for (var type = obj.GetType(); type != null; type = type.BaseType) {
        var field = type.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (field != null) { field.SetValue(obj, value); return; }
    }
    throw new Exception("Missing field " + name);
}
void Check(bool condition, string description) {
    if (!condition) throw new Exception("FAIL " + description + "\n" + string.Join("\n", CapturedLog.Messages));
    Console.WriteLine("PASS " + description);
}
void Drain() {
    var type = T("Util.ThreadUtil");
    var actions = (List<Action>)type.GetField("ActionsToRun", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
    var sync = type.GetField("Lock", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
    Action[] copy;
    lock (sync) { copy = actions.ToArray(); actions.Clear(); }
    foreach (var action in copy) action();
}
object PacketOf(object update) => update.GetType().BaseType!.GetProperty("CurrentUpdatePacket", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(update)!;
bool Has(object packet, string name) => ((IDictionary)Call(packet, "GetPacketData")!).Contains(Enum.Parse(T("Networking.Packet.Update.ServerUpdatePacketId"), name));
object Fake(out FakeTransport fake) {
    var transport = DispatchProxy.Create(T("Networking.Transport.Common.IEncryptedTransport"), typeof(FakeTransport));
    fake = (FakeTransport)transport;
    return transport;
}
object Client() => New("Networking.Client.NetClient", New("Networking.Packet.PacketManager"));
void Connect(object client, object transport) => Call(client, "Connect", "test", 26960, "Test", "key", Activator.CreateInstance(typeof(List<>).MakeGenericType(T("Networking.Packet.Data.AddonData"))), transport);
string Status(object client) => client.GetType().GetProperty("ConnectionStatus")!.GetValue(client)!.ToString()!;
void Set(object obj, string name, object? value) => obj.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(obj, value);
object Id(string group, string name) => Enum.Parse(T("Networking.Packet." + group), name);
byte[] Serialize(object obj) {
    var raw = New("Networking.Packet.Packet");
    Call(obj, "CreatePacket", raw);
    return (byte[])Call(raw, "ToArray")!;
}
object TestData(byte value) {
    var data = DispatchProxy.Create(T("Networking.Packet.IPacketData"), typeof(TestPacketData));
    ((TestPacketData)data).Value = value;
    return data;
}
object ServerInfo() {
    var info = New("Networking.Packet.Data.ServerInfo");
    Set(info, "AddonOrder", new byte[] { 0 });
    var settings = New("Networking.Packet.Data.ServerSettingsUpdate");
    Set(settings, "ServerSettings", New("Game.Settings.ServerSettings"));
    Set(info, "ServerSettingsUpdate", settings);
    Set(info, "PlayerInfos", Activator.CreateInstance(info.GetType().GetProperty("PlayerInfos")!.PropertyType));
    return info;
}
object Snapshot(byte value, ushort sequence) {
    var update = New("Networking.Packet.Update.ClientUpdatePacket");
    Set(update, "Sequence", sequence);
    var addon = New("Networking.Packet.AddonPacketData", (byte)1);
    ((IDictionary)addon.GetType().GetProperty("PacketData")!.GetValue(addon)!).Add((byte)0, TestData(value));
    Call(update, "SetSendingAddonPacketData", (byte)0, addon);
    return update;
}
void AddControl(object update, object envelope, byte chunkId) {
    var slice = New("Networking.Packet.Data.SliceData");
    Set(slice, "ChunkId", chunkId);
    Set(slice, "NumSlices", (ushort)1);
    Set(slice, "Data", Serialize(envelope));
    Call(update, "SetSendingPacketData", Id("Update.ClientUpdatePacketId", "Slice"), slice);
}
void Receive(object client, object update) {
    var bytes = Serialize(update);
    Call(client, "OnReceiveData", bytes, bytes.Length, (int)Field(client, "_connectionGeneration")!);
}
ushort ReceiveEnvelope(object client, object envelope, byte chunkId, ushort sequence) {
    var bytes = Serialize(envelope);
    var sliceSize = (int)T("Networking.ConnectionManager").GetField("MaxSliceSize", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)!.GetRawConstantValue()!;
    var count = (ushort)((bytes.Length + sliceSize - 1) / sliceSize);
    for (ushort index = 0; index < count; index++) {
        var slice = New("Networking.Packet.Data.SliceData");
        Set(slice, "ChunkId", chunkId);
        Set(slice, "SliceId", index);
        Set(slice, "NumSlices", count);
        Set(slice, "Data", bytes.Skip(index * sliceSize).Take(sliceSize).ToArray());
        var update = New("Networking.Packet.Update.ClientUpdatePacket");
        Set(update, "Sequence", sequence++);
        Call(update, "SetSendingPacketData", Id("Update.ClientUpdatePacketId", "Slice"), slice);
        Receive(client, update);
    }
    return sequence;
}
void InstallAddonReceiver(object client, Action onAddon, Action onChat) {
    var dictionary = (IDictionary)T("Networking.Packet.Update.ClientUpdatePacket").GetProperty("AddonPacketInfoDict", BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy)!.GetValue(null)!;
    var factoryType = T("Networking.Packet.AddonPacketInfo").GetConstructors()[0].GetParameters()[0].ParameterType;
    var argument = System.Linq.Expressions.Expression.Parameter(typeof(byte));
    Func<byte, object> factory = _ => TestData(0);
    var factoryBody = System.Linq.Expressions.Expression.Convert(
        System.Linq.Expressions.Expression.Invoke(System.Linq.Expressions.Expression.Constant(factory), argument),
        factoryType.GenericTypeArguments[1]);
    var typedFactory = System.Linq.Expressions.Expression.Lambda(factoryType, factoryBody, argument).Compile();
    var metadata = New("Networking.Packet.AddonPacketInfo", typedFactory, (byte)1);
    dictionary[(byte)0] = metadata;
    ((IDictionary)T("Networking.Packet.Connection.ClientConnectionPacket").GetProperty("AddonPacketInfoDict", BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy)!.GetValue(null)!)[(byte)0] = metadata;
    var manager = Field(client, "_packetManager")!;
    var addonMethod = manager.GetType().GetMethod("RegisterClientAddonUpdatePacketHandler")!;
    addonMethod.Invoke(manager, new[] { (object)(byte)0, (byte)0, MakeHandler(addonMethod.GetParameters()[2].ParameterType, onAddon) });
    var chatMethod = manager.GetType().GetMethods().Single(method => method.Name == "RegisterClientUpdatePacketHandler" && !method.IsGenericMethod && method.GetParameters()[1].ParameterType == typeof(Action));
    chatMethod.Invoke(manager, new[] { Id("Update.ClientUpdatePacketId", "ChatMessage"), onChat });
}

var sceneUtil = T("Util.SceneUtil");
foreach (var scene in new string?[] { null, "", "Quit_To_Menu", "End_Credits_Scroll", "Opening_Sequence_Act3", "Cinematic_Submarine_travel" }) {
    Check((bool)sceneUtil.GetMethod("IsNonGameplayScene")!.Invoke(null, new object?[] { scene })!, "Non-gameplay scene: " + (scene ?? "<null>"));
}
Check(!(bool)sceneUtil.GetMethod("IsNonGameplayScene")!.Invoke(null, new object[] { "Bellway_City" })!, "Gameplay scene remains gameplay");
var updates = New("Networking.Client.ClientUpdateManager");
Call(updates, "SetLeftScene", new object?[] { null });
Call(updates, "SetLeftScene", "");
Call(updates, "SetEnterSceneData", null, New("Math.Vector2", 0f, 0f), false, (ushort)0);
Check(!Has(PacketOf(updates), "PlayerLeaveScene") && !Has(PacketOf(updates), "PlayerEnterScene"), "Invalid scene names never enter pending packet");
Call(updates, "SetLeftScene", "Bellway_City");
Call(updates, "SetChatMessage", "/list");
var packet = New("Networking.Packet.Packet");
Call(PacketOf(updates), "CreatePacket", packet);
Check((int)packet.GetType().GetProperty("Length")!.GetValue(packet)! > 0, "Valid leave plus chat still serializes after rejected nulls");
var crestType = T("Internals.CrestTypeExt");
Check(crestType.GetMethod("ForNetworking", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, new object[] { "future-crest" })!.ToString() == "Hunter", "Unknown crest has a wire-compatible fallback");
Check(crestType.GetMethod("FromInternal")!.Invoke(null, new object[] { "Warrior" })!.ToString() == "Beast", "Existing crest mapping preserved");

// Queued handlers must be invalidated by deregistration and replacement.
var registryType = T("Networking.Packet.PacketHandlerRegistry`2").MakeGenericType(typeof(DayOfWeek), typeof(Action));
var dispatcher = T("Networking.Packet.ClientPacketHandlerRegistryDispatcher").GetField("Instance")!.GetValue(null)!;
var registry = Activator.CreateInstance(registryType, "test", dispatcher)!;
var oldCalls = 0;
var newCalls = 0;
Call(registry, "Register", DayOfWeek.Monday, (Action)(() => oldCalls++));
Call(registry, "Execute", DayOfWeek.Monday, (Action<Action>)(handler => handler()));
Call(registry, "Deregister", DayOfWeek.Monday);
Call(registry, "Register", DayOfWeek.Monday, (Action)(() => newCalls++));
Drain();
Check(oldCalls == 0 && newCalls == 0, "Old queued update cannot run after handler replacement");
Call(registry, "Execute", DayOfWeek.Monday, (Action<Action>)(handler => handler()));
Drain();
Check(newCalls == 1, "New session handler still receives updates");

// Disconnect cleanup must retain the player until scene-host transfer has completed.
var packetManager = New("Networking.Packet.PacketManager");
var netServer = New("Networking.Server.NetServer", packetManager);
var server = RuntimeHelpers.GetUninitializedObject(T("Game.Server.ModServerManager"));
SetField(server, "_netServer", netServer);
SetField(server, "FullSynchronisation", true);
var serverBase = T("Game.Server.ServerManager");
foreach (var fieldName in new[] { "_playerData", "_entityData" }) {
    var field = serverBase.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)!;
    field.SetValue(server, Activator.CreateInstance(field.FieldType));
}
var departing = New("Game.Server.ServerPlayerData", (ushort)10, "host", "Host", "key1", null);
var remaining = New("Game.Server.ServerPlayerData", (ushort)11, "guest", "Guest", "key2", null);
departing.GetType().GetProperty("CurrentScene")!.SetValue(departing, "Bellway_City");
remaining.GetType().GetProperty("CurrentScene")!.SetValue(remaining, "Bellway_City");
departing.GetType().GetProperty("IsSceneHost")!.SetValue(departing, true);
var players = (IDictionary)Field(server, "_playerData")!;
players.Add((ushort)10, departing);
players.Add((ushort)11, remaining);
var remoteTransport = DispatchProxy.Create(T("Networking.Transport.Common.IEncryptedTransportClient"), typeof(FakeTransport));
var remote = New("Networking.Server.NetServerClient", remoteTransport, packetManager);
((IDictionary)Field(netServer, "_clientsById")!).Add((ushort)11, remote);
serverBase.GetMethod("ProcessPlayerDisconnect", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(server, new object[] { (ushort)10, true });
Check(!players.Contains((ushort)10) && players.Count == 1, "Timed-out player removed after cleanup");
Check((bool)remaining.GetType().GetProperty("IsSceneHost")!.GetValue(remaining)!, "Remaining player inherits scene host");
var remoteUpdates = remote.GetType().GetProperty("UpdateManager")!.GetValue(remote)!;
var remotePacket = (IDictionary)Call(PacketOf(remoteUpdates), "GetPacketData")!;
var disconnects = remotePacket[Enum.Parse(T("Networking.Packet.Update.ClientUpdatePacketId"), "PlayerDisconnect")]!;
Check(((IList)disconnects.GetType().GetProperty("DataInstances")!.GetValue(disconnects)!).Count == 1, "Disconnect broadcast is not duplicated for same-scene peer");
Call(remote, "Dispose");

// Hold the first handshake open, cancel it, start a second, then release the old worker.
foreach (var failOld in new[] { false, true }) {
    var client = Client();
    var first = Fake(out var oldTransport);
    oldTransport.Release.Reset();
    Connect(client, first);
    Check(oldTransport.Started.Wait(2000), "First handshake started");
    Call(client, "Disconnect");
    Check(Status(client) == "NotConnected" && oldTransport.Disconnects == 1, "Pending handshake can be cancelled");
    var second = Fake(out var newTransport);
    newTransport.Release.Reset();
    Connect(client, second);
    Check(newTransport.Started.Wait(2000), "Replacement handshake started");
    oldTransport.Error = failOld ? new IOException("Old cancelled handshake failed") : null;
    oldTransport.Release.Set();
    Check(oldTransport.Worker!.Join(2000), "Cancelled worker finished");
    Drain();
    Check(Status(client) == "Connecting" && newTransport.Disconnects == 0, "Old success/failure cannot disconnect replacement attempt");
    newTransport.Release.Set();
    Check(newTransport.Worker!.Join(2000), "Replacement setup finished");
    Check((bool)Field(client.GetType().GetProperty("UpdateManager")!.GetValue(client)!, "_isUpdating")!, "Replacement send loop started");
    var handshake = New("Networking.Packet.Connection.ClientConnectionPacket");
    Call(handshake, "SetSendingPacketData", Enum.Parse(T("Networking.Packet.Connection.ClientConnectionPacketId"), "ServerInfo"), New("Networking.Packet.Data.ServerInfo"));
    var responseIsCurrent = true;
    Call(Field(client, "_packetManager")!, "HandleClientConnectionPacket", handshake, (Func<bool>)(() => responseIsCurrent));
    responseIsCurrent = false;
    Drain();
    Check(Status(client) == "Connecting", "Queued server response is rejected when its attempt expires");
    var connects = 0;
    client.GetType().GetEvent("ConnectEvent")!.AddEventHandler(client,
        MakeHandler(client.GetType().GetEvent("ConnectEvent")!.EventHandlerType!, () => connects++));
    Call(client, "OnServerInfoReceived", New("Networking.Packet.Data.ServerInfo"));
    Check(Status(client) == "Connected", "Server acceptance connects replacement session");
    Call(client, "Disconnect");
    Check(Status(client) == "NotConnected", "Replacement teardown completes");
    Call(client, "Dispose");
    Drain();
    Check(connects == 0, "Queued connection notification is suppressed after disconnect");
}
// Early snapshots must not need addon types to process the handshake in the same datagram.
var logProxy = DispatchProxy.Create(T("Logging.ILogger"), typeof(CapturedLog));
T("Logging.Logger").GetMethod("AddLogger")!.Invoke(null, new[] { logProxy });
var readyClient = Client();
var readyTransport = Fake(out var readyFake);
Connect(readyClient, readyTransport);
Check(readyFake.Started.Wait(2000) && readyFake.Worker!.Join(2000), "Ready-queue test transport started");
var addonCalls = 0;
var chatCalls = 0;
readyClient.GetType().GetEvent("ConnectEvent")!.AddEventHandler(readyClient,
    MakeHandler(readyClient.GetType().GetEvent("ConnectEvent")!.EventHandlerType!,
        () => InstallAddonReceiver(readyClient, () => addonCalls++, () => chatCalls++)));
TestPacketData.ReadValues.Clear();
var response = New("Networking.Packet.Connection.ClientConnectionPacket");
Call(response, "SetSendingPacketData", Id("Connection.ClientConnectionPacketId", "ServerInfo"), ServerInfo());
var early = Snapshot(42, 1);
var chat = New("Networking.Packet.Data.ChatMessage");
Set(chat, "Message", "ready-test");
var chatCollection = Activator.CreateInstance(T("Networking.Packet.Data.PacketDataCollection`1").MakeGenericType(chat.GetType()))!;
((IList)chatCollection.GetType().GetProperty("DataInstances")!.GetValue(chatCollection)!).Add(chat);
Call(early, "SetSendingPacketData", Id("Update.ClientUpdatePacketId", "ChatMessage"), chatCollection);
AddControl(early, response, 0);
Receive(readyClient, early);
Check(TestPacketData.ReadValues.Count == 0 && ((ICollection)Field(readyClient, "_pendingServerData")!).Count == 1,
    "Unknown addon bytes and normal gameplay retained before server response is handled");
Drain();
Check(Status(readyClient) == "Connected" && !(bool)Field(readyClient, "_applicationReady")!,
    "Transport accepted while application setup is still pending");
Receive(readyClient, Snapshot(43, 2));
var chunkEnvelope = New("Networking.Packet.Connection.ClientConnectionPacket");
var chunk = New("Networking.Packet.Data.ChunkAddonData");
Set(chunk, "AddonId", (byte)0);
Set(chunk, "PacketId", (byte)0);
var largePayload = new byte[20 * 1024];
largePayload[0] = 77;
Set(chunk, "Payload", largePayload);
Call(chunkEnvelope, "SetSendingPacketData", Id("Connection.ClientConnectionPacketId", "ChunkAddonData"), chunk);
var nextSequence = ReceiveEnvelope(readyClient, chunkEnvelope, 1, 3);
Check(((ICollection)Field(readyClient, "_pendingServerData")!).Count == 3,
    "Authenticated large addon chunks buffer before main-thread preparation completes");
var duplicate = New("Networking.Packet.Update.ClientUpdatePacket");
Set(duplicate, "Sequence", nextSequence++);
Call(duplicate, "SetLostReliableData", early);
Receive(readyClient, duplicate);
Check(addonCalls == 0 && chatCalls == 0 && TestPacketData.ReadValues.Count == 0,
    "Early normal, chunked and resent payloads do not decode or dispatch before handlers exist");
Drain();
Check((bool)Field(readyClient, "_applicationReady")! && ((ICollection)Field(readyClient, "_pendingServerData")!).Count == 0,
    "Application-ready transition drains the bounded queue");
Drain();
Check(addonCalls == 3 && chatCalls == 1 && TestPacketData.ReadValues.SequenceEqual(new byte[] { 42, 43, 77 }),
    "Regular and chunked snapshots replay once in receive order; duplicate reliable data stays suppressed");
Check(!CapturedLog.Messages.Any(message => message.Contains("no defined addon") || message.Contains("no client addon")),
    "First connection has no missing addon metadata/handler warning");

Receive(readyClient, Snapshot(88, nextSequence));
Call(readyClient, "Disconnect");
Drain();
Check(addonCalls == 3, "Already queued addon callbacks cannot cross a disconnect");
Check(((IDictionary)T("Networking.Packet.Update.ClientUpdatePacket").GetProperty("AddonPacketInfoDict", BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy)!.GetValue(null)!).Count == 0,
    "Disconnect clears negotiated client addon types");
var reconnectTransport = Fake(out var reconnectFake);
Connect(readyClient, reconnectTransport);
Check(reconnectFake.Started.Wait(2000) && reconnectFake.Worker!.Join(2000), "Same client reconnects for ready-queue regression");
Receive(readyClient, Snapshot(99, 1));
Call(readyClient, "OnServerInfoReceived", ServerInfo());
Drain();
Drain();
Check(addonCalls == 4 && TestPacketData.ReadValues.Last() == 99, "Reconnect reinstalls codecs before replaying its early snapshot");
Call(readyClient, "Dispose");
Drain();

var cancelled = Client();
var cancelledTransport = Fake(out var cancelledFake);
Connect(cancelled, cancelledTransport);
Check(cancelledFake.Started.Wait(2000) && cancelledFake.Worker!.Join(2000), "Cancellation queue test started");
Receive(cancelled, Snapshot(100, 1));
Call(cancelled, "Disconnect");
Check(((ICollection)Field(cancelled, "_pendingServerData")!).Count == 0, "Cancellation discards the old attempt's pending payloads");
Call(cancelled, "Dispose");
Drain();

var overflow = Client();
var overflowTransport = Fake(out var overflowFake);
Connect(overflow, overflowTransport);
Check(overflowFake.Started.Wait(2000) && overflowFake.Worker!.Join(2000), "Queue-limit test started");
Call(overflow, "DispatchWhenReady", (Action)(() => throw new Exception("Must not dispatch")), 4 * 1024 * 1024 + 1);
Drain();
Check(Status(overflow) == "NotConnected" && ((ICollection)Field(overflow, "_pendingServerData")!).Count == 0,
    "Oversized setup queue fails the connection explicitly and releases pending data");
Call(overflow, "Dispose");
Drain();

var countOverflow = Client();
var countTransport = Fake(out var countFake);
Connect(countOverflow, countTransport);
Check(countFake.Started.Wait(2000) && countFake.Worker!.Join(2000), "Queue-count limit test started");
for (var index = 0; index < 257; index++) {
    Call(countOverflow, "DispatchWhenReady", (Action)(() => throw new Exception("Must not dispatch")), 1);
}
Drain();
Check(Status(countOverflow) == "NotConnected", "Setup queue packet-count limit also aborts explicitly");
Call(countOverflow, "Dispose");
Drain();

var failedSetup = Client();
var failedTransport = Fake(out var failedFake);
Connect(failedSetup, failedTransport);
Check(failedFake.Started.Wait(2000) && failedFake.Worker!.Join(2000), "Partial-setup failure test started");
failedSetup.GetType().GetEvent("ConnectEvent")!.AddEventHandler(failedSetup,
    MakeHandler(failedSetup.GetType().GetEvent("ConnectEvent")!.EventHandlerType!, () => throw new InvalidOperationException("Synthetic setup failure")));
Receive(failedSetup, Snapshot(101, 1));
Call(failedSetup, "OnServerInfoReceived", ServerInfo());
Drain();
Drain();
Check(Status(failedSetup) == "NotConnected" && !(bool)Field(failedSetup, "_applicationReady")!,
    "Failed main-thread setup cannot leave a nominally ready connection");
Call(failedSetup, "Dispose");
Drain();

// Initial appearance must travel with entry and be applied before the first visual update.
// Use real serializers, packet dispatchers, server scene logic and client crest application.
foreach (var swappedRoles in new[] { false, true }) {
    foreach (var fullSync in new[] { false, true }) {
        foreach (var crestValue in Enum.GetValues(T("Internals.CrestType"))) {
            var label = $"rolesSwapped={swappedRoles}, fullSync={fullSync}, crest={crestValue}";
            var manager = New("Networking.Packet.PacketManager");
            var network = New("Networking.Server.NetServer", manager);
            var gameServer = RuntimeHelpers.GetUninitializedObject(T("Game.Server.ModServerManager"));
            SetField(gameServer, "_netServer", network);
            SetField(gameServer, "FullSynchronisation", fullSync);
            foreach (var fieldName in new[] { "_playerData", "_entityData" }) {
                var field = serverBase.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)!;
                field.SetValue(gameServer, Activator.CreateInstance(field.FieldType));
            }
            var hostName = swappedRoles ? "B" : "A";
            var guestName = swappedRoles ? "A" : "B";
            var host = New("Game.Server.ServerPlayerData", (ushort)0, "host", hostName, "host-key", null);
            var guest = New("Game.Server.ServerPlayerData", (ushort)1, "guest", guestName, "guest-key", null);
            Set(host, "CurrentScene", "Cog_Bench");
            Set(host, "CrestType", Enum.Parse(T("Internals.CrestType"), "Reaper"));
            ((IDictionary)Field(gameServer, "_playerData")!).Add((ushort)0, host);
            ((IDictionary)Field(gameServer, "_playerData")!).Add((ushort)1, guest);
            var hostTransport = DispatchProxy.Create(T("Networking.Transport.Common.IEncryptedTransportClient"), typeof(FakeTransport));
            var guestTransport = DispatchProxy.Create(T("Networking.Transport.Common.IEncryptedTransportClient"), typeof(FakeTransport));
            var hostConnection = New("Networking.Server.NetServerClient", hostTransport, manager);
            var guestConnection = New("Networking.Server.NetServerClient", guestTransport, manager);
            var connections = (IDictionary)Field(network, "_clientsById")!;
            connections.Add((ushort)0, hostConnection);
            connections.Add((ushort)1, guestConnection);

            var input = New("Networking.Client.ClientUpdateManager");
            Call(input, "AddPlayerSettingUpdate", null, (byte)7, null);
            Call(input, "SetEnterSceneDataWithCrest", "Cog_Bench", New("Math.Vector2", 1f, 2f), true, (ushort)0, crestValue);
            Call(PacketOf(input), "SetSendingPacketData", Id("Update.ServerUpdatePacketId", "PlayerUpdate"), New("Networking.Packet.Data.PlayerUpdate"));
            var serverTrace = new List<string>();
            object? crestAtFirstUpdate = null;
            void RegisterServer(string id, Action<object?[]> handler) => RegisterPayloadHandler(
                Field(manager, "_serverUpdateRegistry")!, Id("Update.ServerUpdatePacketId", id), handler);
            RegisterServer("PlayerSetting", args => {
                var flags = (IEnumerable)args[1]!.GetType().GetProperty("UpdateTypes")!.GetValue(args[1])!;
                if (flags.Cast<object>().Any(flag => flag.ToString() == "Crest")) {
                    serverTrace.Add("crest");
                    serverBase.GetMethod("OnPlayerSettingUpdate", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(gameServer, args);
                } else {
                    serverTrace.Add("skin");
                }
            });
            RegisterServer("PlayerUpdate", _ => {
                serverTrace.Add("attack");
                crestAtFirstUpdate = guest.GetType().GetProperty("CrestType")!.GetValue(guest);
            });
            RegisterServer("PlayerEnterScene", args => {
                serverTrace.Add("enter");
                serverBase.GetMethod("OnClientEnterScene", BindingFlags.Instance | BindingFlags.NonPublic, null,
                    new[] { typeof(ushort), T("Networking.Packet.Data.ServerPlayerEnterScene") }, null)!.Invoke(gameServer, args);
            });
            Call(manager, "HandleServerUpdatePacket", (ushort)1, ParseUpdate(PacketOf(input)));
            Check(Equals(crestAtFirstUpdate, crestValue) && serverTrace.SequenceEqual(new[] { "crest", "attack", "enter", "skin" }),
                "Server applies loaded-save crest before first update/entry, preserving other setting timing: " + label);

            var hostUpdates = hostConnection.GetType().GetProperty("UpdateManager")!.GetValue(hostConnection)!;
            var guestUpdates = guestConnection.GetType().GetProperty("UpdateManager")!.GetValue(guestConnection)!;
            Call(hostUpdates, "AddPlayerConnectData", (ushort)1, guestName);
            Call(hostUpdates, "AddOtherPlayerSettingUpdateData", (ushort)1, null, (byte)7, null);
            var visual = New("Networking.Packet.Data.PlayerUpdate");
            Set(visual, "Id", (ushort)1);
            Call(PacketOf(hostUpdates), "SetSendingPacketData", Id("Update.ClientUpdatePacketId", "PlayerUpdate"), CollectionOf(visual));
            var observer = RuntimeHelpers.GetUninitializedObject(T("Game.Client.ClientManager"));
            var storeField = observer.GetType().GetField("_playerData", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var store = (IDictionary)Activator.CreateInstance(storeField.FieldType)!;
            storeField.SetValue(observer, store);
            var clientTrace = new List<string>();
            var seenCrests = new List<object>();
            var observerManager = New("Networking.Packet.PacketManager");
            void RegisterClient(string id, Action<object?[]> handler) => RegisterPayloadHandler(
                Field(observerManager, "_clientUpdateRegistry")!, Id("Update.ClientUpdatePacketId", id), handler);
            RegisterClient("PlayerConnect", _ => {
                clientTrace.Add("connect");
                var data = New("Game.Client.ClientPlayerData");
                Set(data, "Id", (ushort)1);
                Set(data, "Username", guestName);
                store[(ushort)1] = data;
            });
            RegisterClient("PlayerSetting", args => {
                var flags = (IEnumerable)args[0]!.GetType().GetProperty("UpdateTypes")!.GetValue(args[0])!;
                if (flags.Cast<object>().Any(flag => flag.ToString() == "Crest")) {
                    clientTrace.Add("crest");
                    Call(observer, "OnPlayerSettingUpdate", args[0]);
                } else {
                    clientTrace.Add("skin");
                }
            });
            foreach (var id in new[] { "PlayerEnterScene", "PlayerUpdate" }) {
                RegisterClient(id, _ => {
                    clientTrace.Add(id == "PlayerEnterScene" ? "enter" : "attack");
                    seenCrests.Add(store[(ushort)1]!.GetType().GetProperty("CrestType")!.GetValue(store[(ushort)1])!);
                });
            }
            Call(observerManager, "HandleClientUpdatePacket", ParseUpdate(PacketOf(hostUpdates)), null);
            Drain();
            Check(clientTrace.SequenceEqual(new[] { "connect", "crest", "enter", "attack", "skin" }) && seenCrests.Count == 2 && seenCrests.All(value => Equals(value, crestValue)),
                "Observer sees correct crest before entry and first attack without changing equipment: " + label);
            var catchup = (IDictionary)Call(ParseUpdate(PacketOf(guestUpdates)), "GetPacketData")!;
            var settingsCollection = catchup[Id("Update.ClientUpdatePacketId", "PlayerSetting")]!;
            var settingsData = (IList)settingsCollection.GetType().GetProperty("DataInstances")!.GetValue(settingsCollection)!;
            Check(settingsData.Cast<object>().Any(value => (ushort)value.GetType().GetProperty("Id")!.GetValue(value)! == 0 &&
                value.GetType().GetProperty("CrestType")!.GetValue(value)!.ToString() == "Reaper"),
                "Joining peer receives the existing host's crest snapshot: " + label);
            Call(hostConnection, "Dispose");
            Call(guestConnection, "Dispose");
        }
    }
}
RunCombinedSyncRegression();
Console.WriteLine("Offline regression completed; no game process or gameplay methods executed.");
return 0;

// Exercise the shared V0.3/V0.4/V0.5 route using real serializers and server handlers.
// Rendering, map objects and normal game input remain user acceptance requirements.
void RunCombinedSyncRegression() {
    var gameAssembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(managedDir, "Assembly-CSharp.dll"));
    var gameMap = gameAssembly.GetType("GameMap", true)!;
    var hero = gameAssembly.GetType("HeroController", true)!;
    var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    foreach (var name in new[] { "PositionCompassAndCorpse", "CloseQuickMap" }) {
        var method = gameMap.GetMethod(name, flags, null, Type.EmptyTypes, null);
        Check(method is { IsPublic: true } && method.ReturnType == typeof(void), "Target map hook signature: " + name);
    }
    var sceneInfo = gameMap.GetMethods(flags).Single(method => method.Name == "GetSceneInfo");
    Check(sceneInfo.IsPrivate && sceneInfo.GetParameters().Length == 5 && sceneInfo.GetParameters().Skip(2).All(parameter => parameter.IsOut),
        "Target map scene lookup retains private five-parameter signature with three outputs");
    var deathType = hero.GetNestedType("DeathTypes", BindingFlags.Public | BindingFlags.NonPublic)!;
    Check(hero.GetMethod("Die", flags, null, new[] { typeof(bool), deathType }, null)!.ReturnType == typeof(IEnumerator) &&
          Enum.GetNames(deathType).SequenceEqual(new[] { "Normal", "Frost", "Salt" }), "Target death hook signature and variants remain compatible");
    Check(new[] { "Position", "Scale", "MapPosition", "Animation" }.Select((name, bit) =>
            Convert.ToInt32(Enum.Parse(T("Networking.Packet.Data.PlayerUpdateType"), name)) == bit).All(value => value) &&
          new[] { "BeastRageMode", "Longclaw", "Flintslate", "FlintslatePollip" }.Select((name, bit) =>
            Convert.ToInt32(Enum.Parse(T("Animation.Effects.SlashBase+SlashEffect"), name)) == bit).All(value => value),
        "Movement/map/animation and slash-effect bit numbers remain unchanged");
    foreach (var fullSync in new[] { false, true }) {
        foreach (var sourceId in new ushort[] { 0, 1 }) {
            var label = $"fullSync={fullSync}, source={sourceId}";
            var manager = New("Networking.Packet.PacketManager");
            var network = New("Networking.Server.NetServer", manager);
            var gameServer = RuntimeHelpers.GetUninitializedObject(T("Game.Server.ModServerManager"));
            SetField(gameServer, "_netServer", network);
            SetField(gameServer, "FullSynchronisation", fullSync);
            var settings = New("Game.Settings.ServerSettings");
            Set(settings, "AlwaysShowMapIcons", true);
            SetField(gameServer, "InternalServerSettings", settings);
            foreach (var name in new[] { "_playerData", "_entityData" }) {
                var field = serverBase.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!;
                field.SetValue(gameServer, Activator.CreateInstance(field.FieldType));
            }
            var peers = new object[3];
            var connections = new object[3];
            var outgoing = new object[3];
            for (ushort id = 0; id < peers.Length; id++) {
                peers[id] = New("Game.Server.ServerPlayerData", id, "peer" + id, "Peer" + id, "key" + id, null);
                Set(peers[id], "CurrentScene", id == 2 ? "OtherScene" : "Cog_Bench");
                ((IDictionary)Field(gameServer, "_playerData")!).Add(id, peers[id]);
                var transport = DispatchProxy.Create(T("Networking.Transport.Common.IEncryptedTransportClient"), typeof(FakeTransport));
                connections[id] = New("Networking.Server.NetServerClient", transport, manager);
                ((IDictionary)Field(network, "_clientsById")!).Add(id, connections[id]);
                outgoing[id] = connections[id].GetType().GetProperty("UpdateManager")!.GetValue(connections[id])!;
            }
            var observerId = (ushort)(1 - sourceId);
            object? Value(object obj, string name) => obj.GetType().GetProperty(name)!.GetValue(obj);
            void ResetOutgoing() {
                foreach (var update in outgoing) {
                    SetField(update, "<CurrentUpdatePacket>k__BackingField", New("Networking.Packet.Update.ClientUpdatePacket"));
                }
            }
            IList Payloads(ushort id, string packetId) {
                var data = (IDictionary)Call(ParseUpdate(PacketOf(outgoing[id])), "GetPacketData")!;
                return data.Contains(Id("Update.ClientUpdatePacketId", packetId))
                    ? (IList)Value(data[Id("Update.ClientUpdatePacketId", packetId)]!, "DataInstances")!
                    : Array.Empty<object>();
            }
            void ServerHandler(string id, string method) => RegisterPayloadHandler(
                Field(manager, "_serverUpdateRegistry")!, Id("Update.ServerUpdatePacketId", id),
                args => serverBase.GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic, null,
                    new[] { typeof(ushort), args[1]!.GetType() }, null)!.Invoke(gameServer, args));
            ServerHandler("PlayerUpdate", "OnPlayerUpdate");
            ServerHandler("PlayerMapUpdate", "OnPlayerMapUpdate");
            ServerHandler("PlayerEnterScene", "OnClientEnterScene");
            ServerHandler("PlayerLeaveScene", "OnClientLeaveScene");
            void Send(object input) => Call(manager, "HandleServerUpdatePacket", sourceId, ParseUpdate(PacketOf(input)));
            object Clip(string name) => Enum.Parse(T("Animation.AnimationClip"), name);

            // Reproduce the former early-return bug: icon is initially false, but a map
            // position, movement and combat effects share the first datagram with its toggle.
            var input = New("Networking.Client.ClientUpdateManager");
            var position = New("Math.Vector2", 12f, 34f);
            var mapPosition = New("Math.Vector2", 0f, 0f);
            Call(input, "UpdatePlayerPosition", position);
            Call(input, "UpdatePlayerScale", true);
            Call(input, "UpdatePlayerMapPosition", mapPosition);
            foreach (var name in new[] { "Slash", "SlashCharged", "Death" }) {
                Call(input, "UpdatePlayerAnimation", Clip(name), 0, new byte[] { name == "Death" ? (byte)1 : (byte)3 });
            }
            Call(input, "UpdatePlayerMapIcon", true);
            Send(input);
            var received = Payloads(observerId, "PlayerUpdate").Cast<object>().Single();
            var animations = (IList)Value(received, "AnimationInfos")!;
            Check(animations.Count == 3 && ((byte[])Value(animations[2]!, "EffectInfo")!).SequenceEqual(new byte[] { 1 }),
                "Map activation preserves co-packed attack and frost-death effects: " + label);
            Check(Equals(Value(received, "Position"), position) && (bool)Value(received, "Scale")!,
                "Same-scene movement and facing survive combined update: " + label);
            Check(Equals(Value(received, "MapPosition"), mapPosition) && Payloads(2, "PlayerUpdate").Count == 1 &&
                  ((IList)Value(Payloads(2, "PlayerUpdate")[0]!, "AnimationInfos")!).Count == 0,
                "Map origin catches up globally while combat remains scene-local: " + label);

            // All existing slash flag combinations, plus normal/frost/salt-fallback death bytes.
            foreach (var effect in Enumerable.Range(0, 16)) {
                ResetOutgoing();
                Set(peers[sourceId], "HasMapIcon", false);
                input = New("Networking.Client.ClientUpdateManager");
                Call(input, "UpdatePlayerMapPosition", New("Math.Vector2", (float)effect, 2f));
                Call(input, "UpdatePlayerAnimation", Clip("Slash"), 2, new byte[] { (byte)effect });
                Call(input, "UpdatePlayerAnimation", Clip("Death"), 0, new byte[] { (byte)(effect % 2) });
                Send(input);
                received = Payloads(observerId, "PlayerUpdate").Cast<object>().Single();
                animations = (IList)Value(received, "AnimationInfos")!;
                Check(animations.Count == 2 && (byte)Value(animations[0]!, "Frame")! == 2 &&
                      ((byte[])Value(animations[0]!, "EffectInfo")!).SequenceEqual(new byte[] { (byte)effect }) &&
                      ((byte[])Value(animations[1]!, "EffectInfo")!).SequenceEqual(new byte[] { (byte)(effect % 2) }) &&
                      Payloads(2, "PlayerUpdate").Count == 0,
                    $"Hidden map cannot suppress combat, flags={effect}: {label}");
            }

            // Five leave/return cycles check scene membership, single peer snapshots and host transfer.
            Set(peers[sourceId], "IsSceneHost", fullSync);
            for (var cycle = 0; cycle < 5; cycle++) {
                ResetOutgoing();
                input = New("Networking.Client.ClientUpdateManager");
                Call(input, "SetLeftScene", "Cog_Bench");
                Send(input);
                Check((string)Value(peers[sourceId], "CurrentScene")! == "" &&
                      Payloads(observerId, "PlayerLeaveScene").Count == 1 &&
                      (!fullSync || (bool)Value(peers[observerId], "IsSceneHost")!),
                    $"Leave removes membership and transfers scene host, cycle={cycle}: {label}");
                ResetOutgoing();
                input = New("Networking.Client.ClientUpdateManager");
                Call(input, "SetEnterSceneData", "OtherScene", position, false, (ushort)0);
                Send(input);
                Check(Payloads(observerId, "PlayerEnterScene").Count == 0 && Payloads(2, "PlayerEnterScene").Count == 1,
                    $"Cross-scene spawn reaches only the matching scene, cycle={cycle}: {label}");
                ResetOutgoing();
                input = New("Networking.Client.ClientUpdateManager");
                Call(input, "SetLeftScene", "OtherScene");
                Send(input);
                ResetOutgoing();
                input = New("Networking.Client.ClientUpdateManager");
                Call(input, "SetEnterSceneData", "Cog_Bench", position, true, (ushort)0);
                Send(input);
                var entries = Payloads(observerId, "PlayerEnterScene");
                var sourceData = (IDictionary)Call(ParseUpdate(PacketOf(outgoing[sourceId])), "GetPacketData")!;
                var already = sourceData[Id("Update.ClientUpdatePacketId", "PlayerAlreadyInScene")]!;
                Check(entries.Count == 1 && (ushort)Value(entries[0]!, "Id")! == sourceId &&
                      ((IList)Value(already, "PlayerEnterSceneList")!).Count == 1 &&
                      (string)Value(peers[sourceId], "CurrentScene")! == "Cog_Bench",
                    $"Return produces one spawn and one existing-peer snapshot, cycle={cycle}: {label}");
            }
            foreach (var connection in connections) {
                Call(connection, "Dispose");
            }
        }
    }
}

object CollectionOf(object value) {
    var collection = Activator.CreateInstance(T("Networking.Packet.Data.PacketDataCollection`1").MakeGenericType(value.GetType()))!;
    ((IList)collection.GetType().GetProperty("DataInstances")!.GetValue(collection)!).Add(value);
    return collection;
}

object ParseUpdate(object update) {
    var parsed = Activator.CreateInstance(update.GetType())!;
    var bytes = Serialize(update).Skip(2).ToArray();
    Check((bool)Call(parsed, "ReadPacket", New("Networking.Packet.Packet", bytes))!, "Wire-format round trip: " + update.GetType().Name);
    return parsed;
}

void RegisterPayloadHandler(object registry, object id, Action<object?[]> callback) {
    var type = registry.GetType().GenericTypeArguments[1];
    var parameters = type.GetMethod("Invoke")!.GetParameters().Select(parameter => System.Linq.Expressions.Expression.Parameter(parameter.ParameterType)).ToArray();
    var arguments = System.Linq.Expressions.Expression.NewArrayInit(typeof(object), parameters.Select(parameter => System.Linq.Expressions.Expression.Convert(parameter, typeof(object))));
    var body = System.Linq.Expressions.Expression.Invoke(System.Linq.Expressions.Expression.Constant(callback), arguments);
    Call(registry, "Register", id, System.Linq.Expressions.Expression.Lambda(type, body, parameters).Compile());
}

Delegate MakeHandler(Type type, Action callback) {
    var parameters = type.GetMethod("Invoke")!.GetParameters().Select(parameter => System.Linq.Expressions.Expression.Parameter(parameter.ParameterType));
    return System.Linq.Expressions.Expression.Lambda(type, System.Linq.Expressions.Expression.Invoke(System.Linq.Expressions.Expression.Constant(callback)), parameters).Compile();
}

public class TestPacketData : DispatchProxy {
    public byte Value;
    public static readonly List<byte> ReadValues = new();
    protected override object? Invoke(MethodInfo? method, object?[]? args) {
        switch (method!.Name) {
            case "get_IsReliable": return true;
            case "get_DropReliableDataIfNewerExists": return false;
            case "WriteData": args![0]!.GetType().GetMethod("Write", new[] { typeof(byte) })!.Invoke(args[0], new object[] { Value }); return null;
            case "ReadData":
                Value = (byte)args![0]!.GetType().GetMethod("ReadByte")!.Invoke(args[0], null)!;
                ReadValues.Add(Value);
                return null;
            default: throw new NotSupportedException(method.Name);
        }
    }
}

public class CapturedLog : DispatchProxy {
    public static readonly System.Collections.Concurrent.ConcurrentQueue<string> Messages = new();
    protected override object? Invoke(MethodInfo? method, object?[]? args) {
        Messages.Enqueue(method!.Name + ": " + args![0]);
        return null;
    }
}

public class FakeTransport : DispatchProxy {
    public readonly ManualResetEventSlim Started = new();
    public readonly ManualResetEventSlim Release = new(true);
    public readonly ManualResetEventSlim Finished = new();
    public Exception? Error;
    public int Disconnects;
    public Thread? Worker;
    private Delegate? _receiver;
    protected override object? Invoke(MethodInfo? method, object?[]? args) {
        switch (method!.Name) {
            case "add_DataReceivedEvent": _receiver = Delegate.Combine(_receiver, (Delegate)args![0]!); return null;
            case "remove_DataReceivedEvent": _receiver = Delegate.Remove(_receiver, (Delegate)args![0]!); return null;
            case "Connect":
                Worker = Thread.CurrentThread;
                Started.Set();
                Release.Wait(3000);
                Finished.Set();
                if (Error != null) throw Error;
                return null;
            case "Disconnect": Interlocked.Increment(ref Disconnects); return null;
            case "Send": return null;
            case "get_RequiresReliability": return true;
            case "get_RequiresSequencing": return true;
            case "get_MaxPacketSize": return 1200;
            default: throw new NotSupportedException(method.Name);
        }
    }
}
