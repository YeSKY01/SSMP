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

## V0.6 expansion checks

The R1 harness reported **1,853 PASS assertions** (R2 now reports **1,882**, including the 29 boat checks below). It retains the earlier coverage and adds all 13 crest values, all 32 slash bytes (salt appended at bit 4), three death bytes, and all 51 appended animation IDs through real packet encoding and scene-local server forwarding. Six element variants with four modifiers verify collection/decoding. Death callbacks use fake originals to check event compatibility, exact variant collection, actual sender serialization, nesting, exception cleanup and original results. Heavy Tear callbacks check the successful/unsuccessful pip branch. These checks execute SSMP shims, not native gameplay or actual Detour installation.

## R2 boat preload checks

The additional 29 assertions check the 12 inspected source scene names plus the shop owner, exclusion of unrelated FSMs, states, empty/menu targets, Additive requests and the submarine's legitimate Single cinematic load. A fake original receives the actual temporary PlayMaker parameter and checks Additive mode, isolation from the configured variable, one invocation and restoration after success or exception. Pass the matching BepInEx core directory as the third argument for this coverage. No original OnEnter/Finish, scene load, native object or Detour is executed; use [C610–C613](../../TEST/V06_R2_TESTING.md) for runtime evidence.

`InspectBoatPreloads.py` uses the same isolated UnityPy 1.25.4 tooling to read 71 Bay bundles, asserting 13 Single boat preloads whose FSM later uses BeginSceneTransition, and excluding the Single submarine cinematic. It exports metadata only:

```powershell
python Tests/Compatibility/InspectBoatPreloads.py 'path/to/Hollow Knight Silksong_Data' 'bin/SSMP-compat/v06-r2-boat-preloads.json'
```

For the new callback checks, pass a third argument pointing to a matching BepInEx `core` directory for MonoMod/Mono.Cecil type resolution. No hooks are installed and nothing is copied to the game:

```powershell
dotnet run --project Tests/Compatibility/Compatibility.csproj -c Release -- 'bin/Release/netstandard2.1' 'path/to/Hollow Knight Silksong_Data/Managed' 'path/to/BepInEx/core'
```

The previous R1 binary fails the new assertion that the target's actual Seafarer crest must no longer map to Hunter. The original 851 figure above describes that historical candidate, not the current assertion count.

`InspectExpansion.py` separately reads installed serialized assets using **UnityPy 1.25.4**. Install that development tool in an isolated/ignored location and make it importable; it is not a plugin dependency. The script writes JSON metadata only to the supplied output, and asserts the target's crest IDs and selected prefab hierarchy before reporting:

```powershell
python Tests/Compatibility/InspectExpansion.py 'path/to/Hollow Knight Silksong_Data' 'bin/SSMP-compat/v06-asset-inventory.json'
```

The bundle version strings are stripped, so the parser explicitly records a `6000.0.50f1` fallback. The inventory includes 13 crests, five non-null element configs, 71 tool configs, the six existing skill types, Bay bundle names, Seafarer attack components and salt-death visual children. Availability in serialized data does not establish gameplay access or rendered correctness. Local-only Linecaster fishing interactions, simplified remote salt-death timing, normal input, actual resources, damage and pooling remain bounded by the current [V0.6 report](../../TEST/V06_REVIEW.md) and [C600–C606 manual tests](../../TEST/V06_TESTING.md).
