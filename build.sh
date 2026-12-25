#!/usr/bin/env bash
# Build the BackpackProgression .pak (cooked V8B assets + UE4SS Lua progression script).
set -euo pipefail

cd "$(dirname "$0")"

REPAK="${REPAK:-$(command -v repak || true)}"
if [ -z "$REPAK" ] && [ -x /home/slimeking29/astroneer_rtg_mod/raw/tools/repak_cli-x86_64-unknown-linux-gnu/repak ]; then
    REPAK="/home/slimeking29/astroneer_rtg_mod/raw/tools/repak_cli-x86_64-unknown-linux-gnu/repak"
fi
if [ -z "$REPAK" ]; then
    echo "repak not found. Install repak or set REPAK=/path/to/repak." >&2
    exit 1
fi
REPAK="$(cd "$(dirname "$REPAK")" && pwd)/$(basename "$REPAK")"

GAME_PAK="${GAME_PAK:-/home/slimeking29/.steam/debian-installation/steamapps/common/ASTRONEER/Astro/Content/Paks/pakchunk0-WindowsNoEditor.pak}"
if [ ! -f "$GAME_PAK" ]; then
    echo "Astroneer base pak not found at: $GAME_PAK" >&2
    echo "Set GAME_PAK=/path/to/pakchunk0-WindowsNoEditor.pak and retry." >&2
    exit 1
fi

MOD_ID="BackpackProgression"
VERSION="6.0.0"
PAK_NAME="000-${MOD_ID}-${VERSION}_P.pak"

VANILLA_DIR="$PWD/raw/vanilla"
mkdir -p "$VANILLA_DIR"

if [ ! -f "$VANILLA_DIR/Astro/Content/Items/BackpackRail.uasset" ] || [ ! -f "$VANILLA_DIR/Astro/Content/Character/AstroCorpse.uasset" ] || [ ! -f "$VANILLA_DIR/Astro/Content/Character/AstroCorpse_Discovery.uasset" ]; then
    echo "Unpacking vanilla BackpackRail, AstroCorpse, and AstroCorpse_Discovery..."
    "$REPAK" unpack \
        -i "Astro/Content/Items/BackpackRail.*" \
        -i "Astro/Content/Character/AstroCorpse.*" \
        -i "Astro/Content/Character/AstroCorpse_Discovery.*" \
        -o "$VANILLA_DIR" \
        "$GAME_PAK"
fi

BUILDER_DIR="$PWD/tools/BackpackProgressionBuilder"
BUILDER_BIN="$BUILDER_DIR/bin/Debug/net8.0/BackpackProgressionBuilder"
if [ ! -x "$BUILDER_BIN" ] || [ "$BUILDER_DIR/Program.cs" -nt "$BUILDER_BIN" ]; then
    echo "Building BackpackProgressionBuilder..."
    (cd "$BUILDER_DIR" && dotnet build --configfile NuGet.Config)
fi

"$BUILDER_BIN" \
    "$VANILLA_DIR/Astro/Content/Items/BackpackRail.uasset" \
    "$PWD/staging/$MOD_ID/Astro/Content/Items/BackpackRail.uasset" \
    "$VANILLA_DIR/Astro/Content/Character/AstroCorpse.uasset" \
    "$PWD/staging/$MOD_ID/Astro/Content/Character/AstroCorpse.uasset" \
    "$VANILLA_DIR/Astro/Content/Character/AstroCorpse_Discovery.uasset" \
    "$PWD/staging/$MOD_ID/Astro/Content/Character/AstroCorpse_Discovery.uasset"

(cd staging && "$REPAK" pack --version V8B "$MOD_ID" "$PAK_NAME")
echo "Built staging/$PAK_NAME"

# Package clean release zip (depends on AstroCore v1.1.0+ — no duplicate C++ DLL bundled!)
mkdir -p release
ZIP_PATH="$PWD/release/${MOD_ID}-v${VERSION}.zip"
rm -f "$ZIP_PATH"
STAGE_TMP="$(mktemp -d)"
trap 'rm -rf "$STAGE_TMP"' EXIT
mkdir -p "$STAGE_TMP/Paks" "$STAGE_TMP/ue4ss/Mods/BackpackProgression/Scripts"
cp "staging/$PAK_NAME" "$STAGE_TMP/Paks/"
cp "staging/$MOD_ID/UE4SS/Scripts/main.lua" "$STAGE_TMP/ue4ss/Mods/BackpackProgression/Scripts/main.lua"
touch "$STAGE_TMP/ue4ss/Mods/BackpackProgression/enabled.txt"
cp README.md CHANGELOG.md "$STAGE_TMP/"
(cd "$STAGE_TMP" && zip -r -9 "$ZIP_PATH" Paks ue4ss README.md CHANGELOG.md >/dev/null)
unzip -t "$ZIP_PATH"
ls -lh "$ZIP_PATH"
