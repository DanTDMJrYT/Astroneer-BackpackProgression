# Backpack Progression (v6.0.0 — Powered by AstroCore + AstroSlotExt v2.0)

A 5-tier planet-progression backpack upgrade mod for **Astroneer** that starts with the vanilla 8-slot backpack and lets you expand it step-by-step using real smelted and crafted resources all the way up to **26 Small + 6 Medium + 2 Large + 1 XL** plus **Store/Deploy ANY Platform (`F9`, unlocked at Tier 3, up to 6 layers deep with CRC32 atomic persistence)** — powered by **`AstroCore v1.1.0`** + **`AstroSlotExt v2.0.0`**!

| Tier | Planet Stage | Backpack Capacity | Upgrade Cost (`F8`) |
| :--- | :--- | :--- | :--- |
| **Tier 0** | Start | **8 Small** *(vanilla)* | — |
| **Tier 1** | Sylva / Desolo / Calidor | **8 Small + 3 Medium** *(Left Inner Wing)* | 1× Aluminum, 1× Copper, 1× Tungsten |
| **Tier 2** | Vesania / Novus | **8 Small + 6 Medium** *(Right Inner Wing)* | 1× Titanium Alloy, 1× Plastic, 1× Silicone |
| **Tier 3** | Glacio | **8 Small + 6 Medium + 1 Large** *(Left Outer Wing)* + **`F9` S/M Platforms** | 1× Steel, 1× Diamond, 1× EXO Chip |
| **Tier 4** | Atrox | **8 Small + 6 Medium + 2 Large** *(Right Outer Wing)* + **`F9` Large Platforms** | 1× Graphene, 1× Diamond, 1× EXO Chip |
| **Tier 5** | Endgame Mastery | **26 Small + 6 Medium + 2 Large + 1 XL** *(Raised Top Deck + curved 3×3 side pods)* + **`F9` XL Platforms** | 1× Nanocarbon Alloy, 1× EXO Chip |

## Features
- **Modular EXO Wings & Top XL Deck:** Each tier unlocks its own clean white-framed black bay with zero overlap and 100% vanilla slot scale (`XL Slot` sits symmetrically above all other slots).
- **In-Game HUD Prompts:** Shows your current tier, next recipe, and live resource progress on load and whenever you press `F7`.
- **Store/Deploy ANY Platform WITH Full Contents, Exact Slots & State (`F9`):** Press **`F9`** near any platform (Small, Medium, Large, Extra Large — even modded!) to snapshot and store the platform **and every attached item, silo, rack, canister, battery, solar panel, wind turbine, printer, or smelter recursively** (up to 6 levels deep!) in `platform_snapshots.txt`. Preserves:
  - **True Binary-Tree Subslot Occupancy:** Restores exact `FSlot.SlottedItems` occupancy + `EmplacementData` so items block their real slots properly (no dropping Large items on top of Medium items) and auto-free when picked up!
  - **1:1 Visual, Rotation & Clickable Placement:** Double-precision native `AstroSlotExt` 3D position + rotation basis math keeps every item (including Auto Arms, Solar Panels, and horizontal Silo slots) aligned in its exact saved spot anywhere on curved planets — north pole, equator, or southern hemisphere.
  - **Sequential Animated Deploy:** Fresh platform spawns clean (`[PlatformRefresh]`) and items deploy one by one (`550 ms` cadence) with smooth ~60 Hz overshoot pop-in animations.
  - **Resource / Gas / Fluid & Soil Canisters:** exact stored item type, amount, and Input/Output dispensing toggle (deferred during deploy to prevent mid-deploy slot overflow!)
  - **Batteries:** exact charge level (`CurrentCharge`)
  - **Generators (Solar / Wind / etc.):** enabled state + Large/XL Wind Turbine capture & attachment fix
  - **Consumables & Partial Stacks:** exact `Amount` (Power Cells, Filters, Tethers, Extenders, Thrusters, Oxygen Tanks)
  Press **`F9`** again anywhere to redeploy the entire assembly right in front of you! Persists across deaths, restarts, and planet trips. Tiered by size: **T3 (S/M)**, **T4 (Large)**, **T5 (XL)**.
- **Bundled Native C++ Extension (`AstroSlotExt`):** Automatically loaded from `UE4SS/BackpackProgression/dlls/main.dll` with zero extra installs or `mods.txt` edits (includes graceful pure-Lua fallback if the DLL is removed).
- **Creative Mode Auto-Unlock:** In Creative Mode, the full backpack (`26S + 6M + 2L + 1XL`) is unlocked automatically from the start.
- **Per-Save Progression:** Your unlocked tier is saved automatically in `progression_saves.txt`.
- **Deployable Medium / Large Solar & Wind on Backpack:** Unlocked Medium, Large, and XL slots use `ESlotConfiguration::Vertical` and auto-enable mounted `Solar_Medium`, `Solar_Large_BP`, `Wind_Medium`, and `Wind_Large_BP` generators so they unfold, spin, and charge your backpack directly.
- **Seamless Mining & Storage Routing:** Mining resources with the Terrain Tool (and Shift-Clicking items) seamlessly overflows from the 8 Small slots into attached **Resource Canisters**, **Storage Silos / Storage Racks** (including nested storages on Large/XL slots), and empty/partially-filled unlocked **Medium (2×S), Large (4×S), and XL (8×S)** slots — no more nuggets falling out while space remains!
- **Upgraded World-Scattered Explorer Backpacks (`AstroCorpse_Discovery`):** Fallen explorer backpacks scattered across every planet now spawn at random upgrade tiers (**Tier 0 to Tier 5**, persisted per save & location in `discovered_backpacks.txt`) with matching **Small, Medium, Large, and Extra Large** loot pools (tools, augments, power, printers, canisters, smelters, shredders, storage racks, and resources).
- **Death Corpse Support:** `AstroCorpse` mirrors every unlocked slot (including the top XL slot) 1:1.

## Controls
- **`F7`** — Display your current backpack tier, next upgrade recipe, and how many required nuggets are currently in your backpack.
- **`F8`** — Consume the required nuggets from your backpack and unlock the next tier immediately.
- **`F9`** — Deploy / Store any **Platform (S–XL)** (`"stored"` ↔ `"empty"`, unlocked at Tier 3).
- **`Shift + F8` / `Shift + F7`** — Cheat / freely set backpack tier `+1` / `-1` (no resources consumed).
- **Console (`~` or `F10`):** `bp_tier <0-5>` to jump directly to any tier, `bp_platform <stored|empty>`, or **`bp_selftest`** to run the built-in diagnostic suite.

## Requirements
- **UE4SS** (v3.x / v4.x Experimental) installed in `ASTRONEER/Astro/Binaries/Win64/ue4ss/`
- **AstroCore + AstroSlotExt (`v1.1.0` / `v2.0.0`+)** installed in `ASTRONEER/Astro/Binaries/Win64/ue4ss/Mods/`
- **AstroModLoader Classic** (recommended) or manual `.pak` installation

## How to Install

### Step 1 — Install `AstroCore + AstroSlotExt` (Required Dependency)
Extract `AstroCore-v1.1.0.zip` into `ASTRONEER/Astro/Binaries/Win64/ue4ss/Mods/`.

### Step 2 — Install the `.pak` file
- **With AstroModLoader Classic (Recommended):**
  1. Open **AstroModLoader Classic**.
  2. Drag and drop `000-BackpackProgression-6.0.0_P.pak` into AstroModLoader and enable it.
  3. Click **Play** (or Apply Mods).
- **Manual Install:**
  - **Windows:** Copy `000-BackpackProgression-6.0.0_P.pak` to:
    `%LocalAppData%\Astro\Saved\Paks\`
  - **Linux / Steam Deck (Proton):** Copy `000-BackpackProgression-6.0.0_P.pak` to:
    `~/.steam/debian-installation/steamapps/compatdata/361420/pfx/drive_c/users/steamuser/AppData/Local/Astro/Saved/Paks/`

### Step 3 — Install the UE4SS Lua script
1. Copy `ue4ss/Mods/BackpackProgression/` (containing `enabled.txt` and `Scripts/main.lua`) into your Astroneer UE4SS Mods directory.
2. *(Upgrading from v5.x?)* Delete the old `ue4ss/Mods/BackpackProgression/dlls/` folder — `AstroCore` now supplies the upgraded `AstroSlotExt v2.0.0` DLL! Your existing saves and snapshots migrate automatically.

### Step 4 — Launch & Play
1. Launch Astroneer and load your save.
2. Press **`F7`** anytime to check your progress, and press **`F8`** while holding the required nuggets in your backpack to unlock the next tier!
3. *(Optional)* To reset progression back to Tier 0, delete `ue4ss/Mods/BackpackProgression/progression_saves.txt`.

## Credits & Tooling
All mod code (`BackpackProgressionBuilder` and `main.lua`) is original and patches only vanilla Astroneer assets — no code, meshes, or scripts were copied from other mods. Built with:
- **System Era Softworks** — Astroneer and vanilla in-game assets
- **RE-UE4SS** (`UE4SS-RE/RE-UE4SS`) — Unreal Engine scripting runtime
- **UAssetAPI** (`atenfyr/UAssetAPI`) — `.uasset` cooking & Blueprint patching library
- **repak** (`trumank/repak`) — Unreal `.pak` archive tool
- **AstroModLoader Classic** & the Astroneer Modding Community
