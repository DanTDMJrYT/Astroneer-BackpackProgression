# Devlog: How v5.5.0 Happened (and Why Astroneer Slots Almost Broke Me)

So when I first added platform storage with `F9`, the idea sounded simple enough: press a button, save what's on the platform, delete it, respawn it later. Easy, right?

Yeah, not really. Astroneer's slot system is *way* weirder under the hood than it looks.

For a while everything looked "mostly" fine until you actually tried to store a real platform — silos, batteries, canisters, wind turbines, the whole mess. Items would all get shoved onto one spot, wind turbines would fall off into the dirt, packaged items would turn into empty packages, and if you tried putting a Large item on top of Medium items that were already there, the game just let you do it like the slots were empty.

Here's what actually happened and how we ended up fixing it in v5.5.0.

## 1. Writing a C++ DLL on Linux without Unreal's source code
Pure Lua hits a wall pretty fast in Astroneer, so I wanted a small native C++ extension (`AstroSlotExt`, which ships right inside `dlls/main.dll` so players don't have to install anything extra).

The catch? `RE-UE4SS`'s `UEPseudo` dependency is private behind Epic's GitHub access. Instead of giving up on it, I compiled a tiny 32 KB Win64 DLL directly against `UE4SS.dll`'s exports using `clang`, `xwin`, and `lld-link`. Same CRT imports as UE4SS itself, no extra setup for users, and Lua still falls back gracefully if the DLL isn't there.

The funniest bug of the whole project came right after that: I called `LuaMadeSimple::get_float(1)`, `get_float(2)`, etc., assuming it just peeked at each argument. Turns out it *pops* the argument off the Lua stack every single time you read it. So every math call was reading garbage, and the first time I tested v4.2.0, my entire platform's contents got teleported straight to the core of the planet at `(0, -23700, -67373)`. Switching to `get_number(1)` sequentially fixed it immediately.

## 2. The Large Wind Turbine & PowerBar crash
When we added a fallback scan using `GetAttachedActors` to stop wind turbines from getting left behind, it worked a little too well — it also grabbed the tiny internal `PowerBar_Ringed` visual widgets attached to solar panels and turbines. Trying to respawn one of those into a `'Body Slot'` crashed the game on the spot. Filtering for real items with an `ItemComponent` (and skipping visual widgets) fixed the crash, and giving Large/XL turbines a `weld = true` retry kept them firmly attached.

## 3. Calling the wrong class for an hour
At one point I dumped the live UE4 function signatures straight out of the running game and immediately felt silly. `FindFirstAvailableSubslot`, `FindSubslotOfItem`, and `GetSubslotTransform` don't even live on `Default__SlotsComponent` — they live on `Default__SlotStatics`. On top of that, `FindFirstAvailableSubslot` takes `(SlotRef, Tier, AsIndicator)`, not `(SlotRef, Item)`. Every single call had been silently failing inside `pcall` the entire time.

## 4. Finding out how Astroneer *actually* tracks slots
Even after calling the right functions, items still weren't really occupying their slots. Dumping `/Script/Astro.SlotReference`, `/Script/Astro.EmplacementData`, and `/Script/Astro.Slot` finally showed the whole picture:
- `SlotReference` doesn't even have a `SubslotIndex` field — just `{ Component, SlotName }`.
- `SubslotIndex` lives on the item itself, inside `EmplacementData`.
- The platform stores occupancy in `FSlot.SlottedItems`, which isn't a normal list — it's a fixed-size binary tree array (`15` slots for a Tier-4 XL slot, `7` for a Tier-3 Large slot).

Once we started writing the item directly into `FSlot.SlottedItems[subIdx]` and syncing `EmplacementData` + `PreviousEmplacementData` + `bIsSlotted`, Astroneer finally recognized every item in its real slot.

## 5. Cleaning up the last two quirks
With real occupancy working, two small headaches showed up:
- **Slots stayed blocked after picking items up.** Astroneer's detach logic wasn't clearing the `SlottedItems` entry we wrote, so I added a lightweight cleanup sweep that only runs while deployed items are still attached and clears the slot the moment you pick an item up (or destroy it).
- **Visual position didn't always match the slot.** Pairing the native `SlottedItems` occupancy with `AstroSlotExt`'s 3D local-to-world positioning finally lined up the mesh, the hitbox, and the slot occupancy 1:1.

On top of that, every freshly deployed platform now wipes any leftover slot residue before restoring items, canisters keep dispensing turned off until everything finishes deploying (so they don't spit nuggets into empty slots mid-deploy), and items pop in one by one with a smooth little scale animation instead of all slamming down in one frame.

You can even open the console (`~` or `F10`) and run `bp_selftest` to verify the math, animation curve, null-pointer safety, and serializer right inside the game.

It took a lot of crashes, log dumps, and head-scratching, but v5.5.0 finally nailed true slot occupancy.

## 6. The v5.6.0 Deep Audit ("Bugfixes & UseCase Update v2")
Before calling it done, I did a full line-by-line audit of both `main.lua` and `AstroSlotExt.cpp` to hunt down every weird Astroneer edge case I could find—and it paid off big time:
- **The 4.6-hour uptime bomb:** `AstroSlotExt_now_ms()` returned a 32-bit `float` straight from Windows boot time. If you suspend your PC instead of rebooting, `float` precision drops to 16+ ms after a day or two and breaks the pop-in animations. Switched to a 64-bit `double` starting at `0` on DLL load.
- **Southern hemisphere spawns:** Adding `Z + 60` only means "up" at the north pole. On the bottom half of a planet, `Z + 60` spawns your platform 60 units *underground*. Using `pawn:GetActorUpVector()` and full planetary rotation fixed spawning everywhere on the globe.
- **Rotation on curved surfaces & silos:** Added native 3D rotation matrix math (`world_rot_to_rel` / `rel_rot_to_world`) so Auto Arms, Solar Panels, and horizontal Large Storage Silo B slots keep their exact orientation.
- **Free-battery exploit & seated soft-locks:** Empty batteries (`0%`) and empty thrusters/filters (`amt == 0`) were skipping metadata and respawning full—fixed. Also added a guard so pressing `F9` while sitting in a Rover Seat on the platform won't delete the chair out from under you, plus clean cable disconnects before storing.
- **Mid-deploy quit protection & modded platform priority:** Quitting/reloading mid-deploy now cancels cleanly without wiping your stored snapshot or locking `F9`, and `findNearestPlatform()` always checks `PhysicalItem` so a closer modded/unlisted platform under your feet never loses to a vanilla platform across your base.
- **Instant silo items:** Top-level platform items still pop in one by one with the smooth animation, while items inside Storage Silos and Racks now appear instantly with no animation or per-item wait (no more sitting through 24 nugget pop-ins!).
- **Clean logs & multi-mod load order:** Fixed `AstroSlotExt` so other UE4SS mods loading first can't steal its registration, stopped boot-time reflection dump spam, and stripped `|` from save names so snapshot parsing can't break.

Enjoy v5.6.0!
