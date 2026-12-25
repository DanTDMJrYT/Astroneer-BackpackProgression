#!/usr/bin/env bash
set -euo pipefail

MOD_DIR="$HOME/astroneer_backpack_progression_mod"
PAKS_DIR="$HOME/.steam/debian-installation/steamapps/compatdata/361420/pfx/drive_c/users/steamuser/AppData/Local/Astro/Saved/Paks"

"$MOD_DIR/build.sh"

LATEST_PAK="$(ls -t "$MOD_DIR"/staging/000-BackpackProgression-*_P.pak | head -n 1)"
rm -f "$PAKS_DIR"/000-BackpackProgression-*.pak
cp "$LATEST_PAK" "$PAKS_DIR/"

"$MOD_DIR/install_ue4ss.sh"

echo "Installed pak:"
ls -la "$PAKS_DIR"/000-BackpackProgression-*.pak
