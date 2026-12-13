# Offline compatibility regression

Build the plugin with .NET SDK 9, then run from the repository root:

```powershell
dotnet run --project Tests/Compatibility/Compatibility.csproj -c Release -- 'bin/Release/netstandard2.1' 'path/to/Hollow Knight Silksong_Data/Managed'
```

The second argument points to the unmodified target game's Managed directory. Assemblies are loaded read-only for type resolution; no game process, gameplay methods, native Unity objects, sockets or saves are used. The harness exercises the built plugin through reflection so its internal implementation can be checked without widening the public API. Its own project requires no NuGet packages.

Checks cover invalid scene names, valid leave/chat serialization, unchanged crest mappings and unsupported-crest fallback, stale queued handlers, disconnect cleanup and scene-host transfer, cancellation and replacement of a pending handshake, and late success/failure notifications. Fake transports control worker ordering; this does not validate UDP/DTLS, Steam or MMS connectivity.

The SSMP-005 regression sends an ordinary snapshot and the server-info control slice in the same framed packet before addon metadata exists. It also covers snapshots arriving between transport acceptance and main-thread preparation, a large chunked addon envelope, reliable resend deduplication, same-instance reconnect, cancelled queued data, both queue limits, and failed preparation. It asserts ordered delivery after receiver registration and absence of missing-addon metadata/handler diagnostics. SSMP-004's Unity lifecycle and actual serialized FSM state/action installation require the manual R2 tests; this harness does not instantiate Unity objects or claim native FSM coverage.

The SSMP-006 regression covers all 11 existing crest values, both FullSynchronisation modes and both assignments of host/guest names (44 combinations). It exercises serialized scene/crest input, the actual server setting and scene handlers, outbound crest catch-up, and client crest application before first scene/visual callbacks. Mixed crest/skin settings check that only crest timing moves and the remaining flags are delivered once at their previous stage. These checks validate metadata and dispatch, not native animation resources, slash prefabs or damage.

The V0.3–V0.5 combined regression checks target map/death signatures and existing bit numbering, then sends combined movement, facing, map and combat updates through the actual serializers, dispatchers and server handlers. Four combinations (both FullSynchronisation modes and both sending identities) cover all 16 existing slash-effect bytes, normal/frost death bytes, map activation at the origin, scene-local combat versus global map positions, and five leave/other-scene/return cycles per combination with host transfer and single peer snapshots. The R3 binary reproduces the map branch's early-return failure; the combined candidate passes 851 assertions including the original 322. Byte preservation does not prove native effect playback or normal-input effect collection. Map object recreation, compass settings, long-needle/Beast resources and actual death/respawn remain manual checks.

These checks do not replace the user's normal-input game and two-player acceptance in the current [combined test sheet](../../TEST/V035_TESTING.md) and shared [TESTING.md](../../TEST/TESTING.md) process.
