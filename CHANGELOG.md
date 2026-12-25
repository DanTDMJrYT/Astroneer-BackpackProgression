# Changelog — Backpack Progression

## v6.0.0 — Powered by AstroCore v1.1.0 & AstroSlotExt v2.0.0 (Current Release)
### Architecture
- **Clean Recode on `AstroCore` + `AstroSlotExt v2.0.0`:** Replaced 2,600+ lines of duplicated low-level slot/math/serialization code and the bundled DLL with a clean dependency on **`AstroCore v1.1.0+`** (`require("AstroCore")`) + **`AstroSlotExt v2.0.0`** (Win64 C++ Script Extender). Eliminates multi-mod DLL version conflicts.

### Added
- **Unlimited-Length CRC32 Atomic Snapshot Storage (`AstroSlotExt v2.0.0`):** Every save now stores its pocket-base platform in its own checksummed `snapshots/<save>.asex` file via Win32 `FlushFileBuffers` + `MoveFileExW` atomic swaps, with rolling `.bak` auto-recovery and `.last_deployed.bak` safety backups. Supports arbitrarily large 6-layer-deep trees with zero Lua string/buffer limits and zero risk of 0-byte save truncation.
- **Automatic Save Migration:** Automatically migrates any existing v5.x `platform_snapshots.txt` entries into `snapshots/<save>.asex` on first boot — 100% save-compatible!
- **Atomic Persistence for All State Files:** `progression_saves.txt`, `discovered_backpacks.txt`, and `platform_state.txt` now use crash-safe atomic writes with `.bak` fallback.

### Fixed
- **Lost Medium Solar Panels & Missed Items Between Saves:**
  - Upgraded capture to merge **all 3 engine sources** on every slot (direct `FSlot.SlottedItems` + `GetSlotItems`/`GetSlotPrimaryItem` + `GetAttachedActors`/`AActor.Children` + `EmplacementData.Slot`).
  - Upgraded emplacement to verify physical attachment after slotting (auto-retrying `weld=true` + disabling free physics when needed) so Medium Solar Panels and multi-slot items survive Astroneer's own save/reload 100%.
- **6-Layer-Deep Container Deployment:** Replaced the synchronous 0ms nested `while` loop with **depth-batched chunked deployment** (`120 ms` container-init settle between Depth 1–6 + `12`-item frame chunks) so massive 6-layer silo/canister trees never freeze, time out, or attach to uninitialized containers.
- **`OnPlacedInSlot` Delegate Error:** Stopped calling `actor:OnPlacedInSlot()` (which is a `MulticastDelegateProperty`, not a UFunction) during Wind/Solar generator activation — zero errors in `UE4SS.log`.
- **Worklight / Floodlight Filter Bug:** Fixed `isExcludedVisualClass` so real placeable lights (`Worklight`, `Floodlight`) are never skipped during capture.

## v5.6.1 — Bugfixes & UseCase Update v2
### Fixed
- **Large / XL Wind Turbine Unfold & Power Generation:** Inspected `Wind_Large_BP.uasset` directly and added `activatePowerGeneratorActor()`, setting `CurrentSlot`, firing `OnPlacedInSlot()` (with `OnSpawnedInSlot()` fallback), activating `ActorWindPowerGenerator` / `ActorSolarPowerGenerator`, and enabling `PowerComponent` both on deploy and after the final settle pass so Large/XL Wind Turbines unfold, spin, and generate power immediately.

## v5.6.0 — Bugfixes & UseCase Update v2
### Added
- **Full 3D Relative Rotation Preservation (`AstroSlotExt`):** Added `AstroSlotExt_world_rot_to_rel` and `AstroSlotExt_rel_rot_to_world` (exact UE4 left-handed Z-up 3×3 matrix math) so rotated items — Auto Arms, Solar Panels, Repeaters, Sensors, and horizontal Large Storage Silo B slots — keep their exact local orientation on curved planets.
- **Seated-Player Safety Guard & Cable Disconnect:** `F9` now refuses to store a platform if you're seated in a Rover Seat / Crane / Chair attached to it (preventing camera/control soft-locks) and cleanly breaks power/building cable connections before destroying the platform.
- **Instant Nested Silo/Rack Item Restore:** Top-level platform items still deploy sequentially with smooth pop-in animations, while items inside Storage Silos and Storage Racks appear **instantly with no animation or per-item delay**.
- **Nested Container Refresh:** Applies `[PlatformRefresh]` (`FSlot.SlottedItems` residue wipe) to freshly spawned nested Storage Silos & Racks, not just the root platform.
- **Expanded `bp_selftest`:** Added 4 planetary 3D rotation round-trip tests, save-name `|` delimiter safety check, and empty-battery/canister (`0.0000`) metadata round-trip tests.

### Fixed
- **Long-Uptime Animation Freeze (`AstroSlotExt_now_ms`):** Switched QPC clock from 32-bit `float` to 64-bit `double` relative to DLL load time so pop-in animations never lose precision after 4.6+ hours of system uptime.
- **Southern Hemisphere & Equator Spawn Clipping:** `deployStoredPlatform()` now offsets along `pawn:GetActorUpVector()` and aligns to the player's full planetary `{ Pitch, Yaw, Roll }` instead of hardcoded `Z + 60` and flat `Pitch=0/Roll=0`.
- **Mid-Deploy Quit / Save-Switch Lockup & Snapshot Loss:** Added `deployGeneration` tracking and reset `deployInProgress`, `deployedSlotEntries`, `slotCleanTimerActive`, and `activePopActors` on `ClientRestart` so quitting mid-deploy cancels cleanly without losing your stored platform or leaving `F9` stuck.
- **Fallback Capture Positioning (`Capture[fallback]`):** Fallback-captured items (like Large/XL Wind Turbines) now record full `lx/ly/lz` + `lp/lyw/lr` transforms via shared `recordChildRelativeTransform()`.
- **Unlisted / Modded Platform Shadowing:** `findNearestPlatform()` now always includes the `PhysicalItem` scan so a closer unlisted or modded platform under your feet is never shadowed by a farther vanilla platform.
- **Empty Battery / Thruster / Filter Infinite-Refill Exploit:** `captureActorMetadata()` now records `amt == 0` and `chg == 0` (previously skipped `<= 0`), preventing depleted batteries, thrusters, filters, and power cells from respawning full.
- **Multi-Mod `AstroSlotExt` Load Order Bug:** Removed the global `g_Registered` flag in `AstroSlotExt.cpp` so `BackpackProgression` always receives native bindings even if other UE4SS Lua mods load first; added argument-count guards (`PopNumbers`) to 3D math functions.
- **Parent Pop-In Scale Inheritance Race:** Added `finishDeployPop(parentActor)` before attaching children and clamped target scale `>= 0.9` so frame hitches can never shrink child items permanently.
- **Save Names with `|`:** `sanitizeSaveKey()` now strips `|` alongside `\r\n=` so snapshot files cannot corrupt.
- **Co-Op Local Controller Selection:** `getPlayerController()` now checks `IsLocalController()` before falling back to `FindFirstOf`.
- **Log & Code Cleanup:** Removed automatic 2s boot-time `dumpSlotFunctionSignatures()` log spam (still runs on `bp_selftest`), gated verbose `[SlotDiff REAL]` / `[ED]` / `FinalPos` logs behind `DEBUG_SLOT_VERBOSE`, synced `AstroSlotExt` version to `5.6.0`, and removed unused dead code.

## v5.5.0 — Engine Extension & True Slot Occupancy
### Added
- **Native Win64 C++ UE4SS Extension (`AstroSlotExt`, `dlls/main.dll`):**
  - Bundled directly inside `UE4SS/BackpackProgression/dlls/main.dll` (loaded automatically by UE4SS, zero extra steps for players; pure-Lua fallback if removed).
  - Double-precision UE4 `FRotator(Pitch, Yaw, Roll)` `world_to_local` / `local_to_world` transform math.
  - High-resolution QPC clock + smooth cubic overshoot ease-out pop-in deploy animation (~60 Hz).
  - SEH-guarded (`__try`/`__except`) memory inspection & diagnostic primitives.
- **True Binary-Tree Subslot Occupancy:**
  - Directly populates parent `FSlot.SlottedItems[subIdx]` using real captured indices from `Default__SlotStatics:FindSubslotOfItem` (with `FindFirstAvailableSubslot(SlotRef, Tier, false)` fallback).
  - Syncs `EmplacementData`, `PreviousEmplacementData`, and `bIsSlotted`, then triggers `OnRep_EmplacementData()`.
  - Deduplicates stale references so items occupy the exact right slot (blocking invalid Large/XL placements on top of Medium items).
- **Auto-Free on Pickup (`scheduleSlotCleanSweep`):** Automatically clears `FSlot.SlottedItems[subIdx]` as soon as a deployed item is picked up or destroyed, unlocking both the subslot and parent Large/XL slot. Stops automatically when no deployed items remain.
- **Clean Platform Refresh:** Wipes any stale/template residue from every `FSlot.SlottedItems` array on newly spawned platforms before restoring items.
- **Sequential Animated Platform Deploy:** Deploys the root platform (`450 ms`) and each item one by one (`550 ms` cadence) in topological BFS order (parent before child) with smooth pop-in scaling.
- **Canister Overflow Deferral:** Temporarily holds `StorageCanister:AuthoritySetIsDispensing` off during deploy and restores the exact saved Input/Output state after all items settle.
- **Built-In `bp_selftest` Console Command:** Runs live checks for `AstroSlotExt`, 3D math round-trips, animation curve bounds, SEH null safety, visual exclusion filtering, metadata serialization, and tier/state integrity.

### Fixed
- **Visual vs. Logical Desync:** Combined native `FSlot.SlottedItems` occupancy with `AstroSlotExt_local_to_world` placement so visual meshes, clickable hitboxes, and occupied slots match 1:1.
- **`LuaMadeSimple::get_float` Stack-Pop Bug:** Fixed all multi-argument C++ bindings to pop index `1` sequentially with double precision (`get_number`/`set_number`), eliminating planet-core teleportation.
- **`Default__SlotStatics` vs. `Default__SlotsComponent`:** Routed `FindFirstAvailableSubslot`, `FindSubslotOfItem`, and `GetSubslotTransform` to the correct CDO with the exact 3-arg signature `(SlotRef, Tier, AsIndicator)`.
- **Large/XL Wind Turbine Capture & Attachment:** Added `GetAttachedActors` fallback (requiring valid `ItemComponent`), `weld = true` retry, and automatic `PowerComponent` re-enable.
- **Internal Visual Widget Crash:** Excluded `PowerBar_Ringed_*`, tooltips, decals, cables, and FX actors from fallback capture.
- **Minor Fixes:** Fixed `bp_tier <0-5>` header doc typo and extracted shared `parseNodeMeta()` / `isExcludedVisualClass()` helpers.

## v3.9.7 — The UseCase Update (Previous Major)
- Recursive platform snapshot storage up to 6 nested containers deep (`platform_snapshots.txt`).
- Preserves canister contents & Input/Output state, battery charge, generator enabled state, and partial consumable stacks.
- Tiered `F9` platform storage: Tier 3 (S/M), Tier 4 (Large), Tier 5 (XL).
