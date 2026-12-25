# Nexus Mods Update — Backpack Progression v6.0.0

## Mod Title
**Backpack Progression**

## Update Version & File Name
- **Version:** `6.0.0`
- **Update Title:** `v6.0.0 — The AstroCore Overhaul (Powered by AstroCore + AstroSlotExt v2.0)`
- **Main File to Upload:** `release/BackpackProgression-v6.0.0.zip`
- **File Description:** `Requires AstroCore + AstroSlotExt v1.1.0+. Includes 000-BackpackProgression-6.0.0_P.pak + recoded UE4SS Lua script (no duplicate DLL). Automatic save & snapshot migration from v5.x.`
- **Nexus Requirements (Required):** `AstroCore + AstroSlotExt (Script Extender & Modding Library)` (`v1.1.0+`)
- **Off-Site Requirements:** `UE4SS (v3.x / v4.x Experimental)`, `AstroModLoader Classic` (recommended)

## Short Summary (Nexus Tagline)
> Live out of your backpack! Expand from 8 vanilla slots up to 26 Small + 6 Medium + 2 Large + 1 XL through real planet progression, and store/deploy ANY platform (S–XL) with all items up to 6 layers deep — now powered by AstroCore & AstroSlotExt v2.0!

---

## Full Nexus Description (Copy & Paste)

> **Upgrading from v5.x to v6.0.0?**
> 1. Install **AstroCore + AstroSlotExt v1.1.0+** into `ue4ss/Mods/` (now a required dependency).
> 2. Delete your old `ue4ss/Mods/BackpackProgression/dlls/` folder (`AstroCore` now supplies the upgraded v2.0.0 C++ Script Extender so mods never clash!).
> 3. Replace your `.pak` and `ue4ss/Mods/BackpackProgression/Scripts/main.lua` with `v6.0.0`.
> 4. **Your saves, tiers, and stored platforms migrate automatically** into the new CRC32-verified `snapshots/<save>.asex` format!

### Live Out of Your Backpack!
Ever wish your Astroneer backpack could actually grow with you from your first resin tether on Sylva all the way to cracking Atrox's core — without feeling like a cheat mod?

**Backpack Progression** starts you with the exact vanilla 8-slot backpack and turns your pack into a genuine mid- and endgame crafting journey. Unlock modular EXO wings and a raised top XL deck step-by-step using real smelted alloys from across the solar system, mine seamlessly into mounted canisters and silos, discover upgraded explorer backpacks scattered across every planet, and — starting at Tier 3 — fold an **entire working platform (with up to 6 layers of silos, canisters, batteries, solar panels, wind turbines, and machines!)** straight into your pocket with **`F9`** and redeploy it anywhere in the galaxy.

### Progression Tiers

| Tier | Planet Stage | Backpack Capacity | Upgrade Cost (`F8`) |
| :--- | :--- | :--- | :--- |
| **Tier 0** | Start | **8 Small** *(vanilla)* | — |
| **Tier 1** | Sylva / Desolo / Calidor | **8 Small + 3 Medium** *(Left Inner Wing)* | 1× Aluminum, 1× Copper, 1× Tungsten |
| **Tier 2** | Vesania / Novus | **8 Small + 6 Medium** *(Right Inner Wing)* | 1× Titanium Alloy, 1× Plastic, 1× Silicone |
| **Tier 3** | Glacio | **8 Small + 6 Medium + 1 Large** *(Left Outer Wing)* + **`F9` S/M Platforms** | 1× Steel, 1× Diamond, 1× EXO Chip |
| **Tier 4** | Atrox | **8 Small + 6 Medium + 2 Large** *(Right Outer Wing)* + **`F9` Large Platforms** | 1× Graphene, 1× Diamond, 1× EXO Chip |
| **Tier 5** | Endgame Mastery | **26 Small + 6 Medium + 2 Large + 1 XL** *(Raised Top Deck + curved 3×3 side pods)* + **`F9` XL Platforms** | 1× Nanocarbon Alloy, 1× EXO Chip |

### Core Features
- **Modular EXO Wings & Top XL Deck:** Clean white-framed black bays with zero overlap and 100% vanilla slot scale (`XL Slot` sits symmetrically above all other slots).
- **Pocket-Base Platform Storage (`F9` — Up to 6 Layers Deep!):** Press **`F9`** near any platform (Small, Medium, Large, XL — even modded!) to capture and store the platform **and everything mounted on it** across deaths, restarts, and planet trips:
  - **Unlimited-Length CRC32 Atomic Snapshots (`AstroSlotExt v2.0`):** Every save gets its own checksummed `snapshots/<save>.asex` file with Win32 atomic disk flushes and automatic `.bak` recovery — no more lost items or corrupted flat files between saves.
  - **True Binary-Tree Subslot Occupancy:** Restores exact `FSlot.SlottedItems` occupancy + `EmplacementData` so items block their real slots cleanly (no Large-over-Medium overlap) and auto-free when picked up.
  - **3-Source Zero-Loss Capture + Depth-Batched Deploy:** Captures direct `SlottedItems`, slot API items, and attached children; animates top-level items sequentially and deploys nested layers 2–6 in fast frame-safe chunks with a `+1.5s` watchdog that automatically recovers Solar Panels that try to teleport on deploy.
  - **Full State Preservation:** Exact 3D position & rotation on curved planets, Battery charge (including 0%!), Resource/Gas/Fluid/Soil canister contents & Input/Output toggle, Packaged Item contents, Consumable amounts, Large/XL Wind Turbine & Solar activation, seated-player guard, and clean power-cable disconnect.
  - **Tiered by Size:** **Tier 3** (Small/Medium), **Tier 4** (Large), **Tier 5** (XL).
- **Seamless Mining & Quick-Click Routing:** Terrain Tool mining and Shift-Clicking automatically overflow into attached Resource Canisters, Storage Silos/Racks, and unlocked M/L/XL slots.
- **Deployable Backpack Power:** Medium/Large Solar & Wind generators mounted on unlocked backpack wings automatically unfold, spin, and charge your pack.
- **Upgraded World Explorer Backpacks (`AstroCorpse_Discovery`):** Fallen explorer backpacks across all planets roll random Tiers 0–5 with matching S/M/L/XL loot pools.
- **Creative Mode Auto-Unlock & Death Corpse Sync:** Creative Mode starts maxed (`26S + 6M + 2L + 1XL` + `F9`), and player death corpses mirror every unlocked slot 1:1.

### Controls
- **`F7`** — Show current tier, next upgrade recipe, live ingredient progress, and platform state
- **`F8`** — Consume required resources from your backpack and unlock the next tier
- **`F9`** — Store / Deploy any Platform (S–XL) with all contents up to 6 layers deep
- **`Shift + F8` / `Shift + F7`** — Free cheat tier `+1` / `-1` (great for testing or save recovery)
- **Console (`~` or `F10`):** `bp_tier <0-5>` | `bp_platform <stored|empty>` | `bp_selftest`

### Installation
1. **Install Requirements:** Install **UE4SS** (`v3.x`/`v4.x` Experimental) and extract **AstroCore + AstroSlotExt v1.1.0+** into `ASTRONEER/Astro/Binaries/Win64/ue4ss/Mods/`.
2. **Install the `.pak`:** Drag `Paks/000-BackpackProgression-6.0.0_P.pak` into **AstroModLoader Classic** (or copy it to `%LocalAppData%\Astro\Saved\Paks\`).
3. **Install the UE4SS Script:** Copy `ue4ss/Mods/BackpackProgression/` into `ASTRONEER/Astro/Binaries/Win64/ue4ss/Mods/`. *(If upgrading from v5.x, delete the old `BackpackProgression/dlls/` folder!)*
4. **Launch & Verify:** Open the UE4SS console (`~` or `F10`) and run `bp_selftest` — you should see `AstroCore=11/11` and `NativeStore=true`.

---

## Changelog (v6.0.0 — Paste into Nexus Changelog Tab)

### v6.0.0 — The AstroCore Overhaul
- **Recoded on `AstroCore v1.1.0` + `AstroSlotExt v2.0.0`:** Extracted the entire native C++ engine extension and shared slot/capture/deploy framework into our standalone open-source library (`AstroCore`). Cut `BackpackProgression` down from 3,400+ lines to ~1,400 clean gameplay lines with zero duplicate DLLs.
- **Unlimited-Length CRC32 Atomic Save Storage:** Moved from a single flat `platform_snapshots.txt` to per-save checksummed `snapshots/<save>.asex` files written atomically in C++ (`FlushFileBuffers` + `MoveFileExW` + rolling `.bak` recovery + `.last_deployed.bak` safety backup). Existing v5.x snapshots migrate automatically on first boot!
- **Fixed Lost Medium Solar Panels Between Saves:**
  - Upgraded slot capture to merge all 3 engine sources (`FSlot.SlottedItems` direct + `GetSlotItems`/`Primary` + `GetAttachedActors`/`AActor.Children` + `EmplacementData`).
  - Removed the unsafe `OnRep_EmplacementData()` call from generator activation (and fixed the `OnPlacedInSlot` delegate error in `UE4SS.log`).
  - Added a `+1.5s` post-deploy watchdog that catches and immediately recovers Astroneer's quirky `Solar_Medium_C` world-origin `(0,0,0)` teleport bug.
- **True 6-Layer-Deep Depth-Batched Deployment:** Nested layers 2–6 now deploy layer-by-layer with container-init settle delays and frame-safe chunks, so massive silo/canister builds restore cleanly without freezes or dropped items.
- **Fixed Worklight / Floodlight Capture:** Real placeable lights are no longer filtered out by the visual-widget exclusion list.
- **Atomic State Files:** `progression_saves.txt`, `discovered_backpacks.txt`, and `platform_state.txt` now use crash-safe atomic writes with `.bak` fallback.

---

## Short Human Devlog (Optional for Nexus Sticky Post / Articles)

Hey everyone! **v6.0.0** is a big milestone — instead of keeping all the C++ engine work locked inside Backpack Progression, we pulled the entire native extension and slot/persistence engine out into a standalone open-source library (**AstroCore + AstroSlotExt v2.0**) that any Astroneer modder can build on, and recoded Backpack Progression cleanly on top of it.

While testing massive 6-layer platform setups, we also tracked down a wild Astroneer engine quirk where Medium Solar Panels could silently teleport to the center of the planet (`0, 0, 0`) right after deploying — even while still attached to the platform! Between the new C++ unlimited-length CRC32 atomic storage, 3-source slot capture, depth-batched 6-layer deployment, and the post-deploy watchdog, your platforms and every solar panel, wind turbine, battery, and nested silo on them should survive store/deploy cycles and game restarts rock-solid.

Just make sure to grab **AstroCore + AstroSlotExt v1.1.0+** and remove the old `BackpackProgression/dlls/` folder when upgrading — all your existing saves and stored platforms will migrate over automatically!
