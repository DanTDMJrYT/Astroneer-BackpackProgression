#!/usr/bin/env bash
set -euo pipefail

SRC="$HOME/astroneer_backpack_progression_mod/staging/BackpackProgression/UE4SS/Scripts/main.lua"
DST="$HOME/.steam/debian-installation/steamapps/common/ASTRONEER/Astro/Binaries/Win64/ue4ss/Mods/BackpackProgression"

mkdir -p "$DST/Scripts"
cp "$SRC" "$DST/Scripts/main.lua"
touch "$DST/enabled.txt"

# Remove legacy bundled DLL (v6.0.0 depends on AstroCore + AstroSlotExt v2.0.0 in ue4ss/Mods/AstroCore/)
rm -rf "$DST/dlls"

echo "Installed BackpackProgression v6.0.0 UE4SS script to:"
echo "  $DST/Scripts/main.lua"
echo "NOTE: Requires AstroCore v1.1.0+ (with AstroSlotExt v2.0.0) in ue4ss/Mods/AstroCore/ and ue4ss/Mods/shared/AstroCore/."
ls -la "$DST" "$DST/Scripts"
