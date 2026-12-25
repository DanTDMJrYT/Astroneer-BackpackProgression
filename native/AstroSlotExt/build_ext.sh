#!/usr/bin/env bash
# Cross-compile AstroSlotExt (Win64 MSVC-ABI UE4SS C++ extension DLL) on Linux.
# Outputs: ../../staging/BackpackProgression/UE4SS/dlls/main.dll
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
cd "$SCRIPT_DIR"

RE_UE4SS="${RE_UE4SS:-$HOME/RE-UE4SS}"
XWIN="${XWIN:-$HOME/xwin}"
UE4SS_DLL="${UE4SS_DLL:-$HOME/.steam/debian-installation/steamapps/common/ASTRONEER/Astro/Binaries/Win64/ue4ss/UE4SS.dll}"
OUT_DIR="$SCRIPT_DIR/../../staging/BackpackProgression/UE4SS/dlls"
BUILD_DIR="$SCRIPT_DIR/build"

mkdir -p "$BUILD_DIR" "$OUT_DIR"

if [ ! -d "$XWIN/crt" ] || [ ! -d "$XWIN/sdk" ]; then
    echo "ERROR: xwin sysroot not found at $XWIN" >&2
    exit 1
fi
if [ ! -f "$UE4SS_DLL" ]; then
    echo "ERROR: UE4SS.dll not found at $UE4SS_DLL" >&2
    exit 1
fi

echo "[1/3] Generating UE4SS.def & UE4SS.lib from PE exports..."
python3 - "$UE4SS_DLL" "$BUILD_DIR/UE4SS.def" <<'PY'
import struct, sys, pathlib
dll_path, def_path = sys.argv[1], sys.argv[2]
data = pathlib.Path(dll_path).read_bytes()
pe_off = struct.unpack_from("<I", data, 0x3C)[0]
num_sec = struct.unpack_from("<H", data, pe_off + 6)[0]
opt_sz = struct.unpack_from("<H", data, pe_off + 20)[0]
opt_off = pe_off + 24
magic = struct.unpack_from("<H", data, opt_off)[0]
dd_off = opt_off + (112 if magic == 0x20B else 96)
exp_rva, _ = struct.unpack_from("<II", data, dd_off)
secs = []
for i in range(num_sec):
    o = opt_off + opt_sz + i * 40
    vsz, va, rsz, rptr = struct.unpack_from("<IIII", data, o + 8)
    secs.append((va, max(vsz, rsz), rptr))
def rva_to_off(rva):
    for va, sz, rptr in secs:
        if va <= rva < va + sz:
            return rptr + (rva - va)
    return None
eo = rva_to_off(exp_rva)
num_names = struct.unpack_from("<I", data, eo + 24)[0]
names_rva = struct.unpack_from("<I", data, eo + 32)[0]
no = rva_to_off(names_rva)
lines = ["LIBRARY UE4SS", "EXPORTS"]
for i in range(num_names):
    nrva = struct.unpack_from("<I", data, no + i * 4)[0]
    off = rva_to_off(nrva)
    end = data.index(b"\0", off)
    name = data[off:end].decode("ascii", "ignore")
    if name:
        lines.append(f"    {name}")
pathlib.Path(def_path).write_text("\n".join(lines) + "\n")
print(f"  Wrote {num_names} exports to {def_path}")
PY

lld-link /lib /def:"$BUILD_DIR/UE4SS.def" /machine:x64 /out:"$BUILD_DIR/UE4SS.lib"

echo "[2/3] Compiling AstroSlotExt.cpp (x86_64-pc-windows-msvc)..."
clang++ --target=x86_64-pc-windows-msvc \
    -std=c++23 -O2 -DNDEBUG \
    -D_WINDLL -DUNICODE -D_UNICODE -DNOMINMAX -DWIN32_LEAN_AND_MEAN \
    -D_ALLOW_COMPILER_AND_STL_VERSION_MISMATCH \
    -DRC_UE4SS_API="__declspec(dllimport)" \
    -DRC_LMS_API="__declspec(dllimport)" \
    -DRC_FILE_API="__declspec(dllimport)" \
    -DRC_INPUT_API="__declspec(dllimport)" \
    -DRC_DYNAMIC_OUTPUT_API="__declspec(dllimport)" \
    -fms-extensions -fms-compatibility -fms-compatibility-version=19.38 \
    -fuse-ld=lld \
    -isystem "$XWIN/crt/include" \
    -isystem "$XWIN/sdk/include/ucrt" \
    -isystem "$XWIN/sdk/include/um" \
    -isystem "$XWIN/sdk/include/shared" \
    -I"$SCRIPT_DIR/stubs" \
    -I"$RE_UE4SS/UE4SS/include" \
    -I"$RE_UE4SS/deps/third/fmt/include" \
    -I"$RE_UE4SS/deps/first/LuaMadeSimple/include" \
    -I"$RE_UE4SS/deps/first/LuaRaw/include" \
    -I"$RE_UE4SS/deps/first/File/include" \
    -I"$RE_UE4SS/deps/first/String/include" \
    -I"$RE_UE4SS/deps/first/Input/include" \
    -I"$RE_UE4SS/deps/first/DynamicOutput/include" \
    -I"$RE_UE4SS/deps/first/Helpers/include" \
    -I"$RE_UE4SS/deps/first/Constructs/include" \
    -I"$RE_UE4SS/deps/first/Function/include" \
    -c "$SCRIPT_DIR/AstroSlotExt.cpp" \
    -o "$BUILD_DIR/AstroSlotExt.obj"

echo "[3/3] Linking main.dll..."
lld-link /dll /machine:x64 \
    /libpath:"$XWIN/crt/lib/x86_64" \
    /libpath:"$XWIN/sdk/lib/ucrt/x86_64" \
    /libpath:"$XWIN/sdk/lib/um/x86_64" \
    "$BUILD_DIR/AstroSlotExt.obj" \
    "$BUILD_DIR/UE4SS.lib" \
    msvcrt.lib msvcprt.lib vcruntime.lib ucrt.lib kernel32.lib \
    /out:"$OUT_DIR/main.dll"

ls -lh "$OUT_DIR/main.dll"
echo "Done! Built $OUT_DIR/main.dll"
