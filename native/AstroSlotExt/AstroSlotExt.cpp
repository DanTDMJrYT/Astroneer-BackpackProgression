// AstroSlotExt v5.6.0 - Native Win64 UE4SS Engine Extension for BackpackProgression
// Built with clang++ (x86_64-pc-windows-msvc) + xwin + lld-link against UE4SS.dll exports.
// Zero dependency on private UEPseudo headers; all raw memory operations are SEH-guarded.

#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#ifndef NOMINMAX
#define NOMINMAX
#endif
#include <windows.h>

#include <algorithm>
#include <cmath>
#include <cstdint>
#include <cstdio>
#include <string>

#include <Mod/CppUserModBase.hpp>
#include <LuaMadeSimple/LuaMadeSimple.hpp>

namespace
{
    constexpr const char* EXT_VERSION = "5.6.0";
    constexpr double PI  = 3.14159265358979323846;
    constexpr double D2R = PI / 180.0;
    constexpr double R2D = 180.0 / PI;

    struct Vec3d { double x, y, z; };

    // Exact UE4 left-handed Z-up FRotator(Pitch, Yaw, Roll) basis vectors (degrees).
    // Columns of rotation matrix M = [fwd, right, up] satisfy v_world = M * v_local.
    static void BuildUE4Basis(double pitchDeg, double yawDeg, double rollDeg,
                              Vec3d& fwd, Vec3d& right, Vec3d& up) noexcept
    {
        const double p = pitchDeg * D2R;
        const double y = yawDeg * D2R;
        const double r = rollDeg * D2R;
        const double CP = std::cos(p), SP = std::sin(p);
        const double CY = std::cos(y), SY = std::sin(y);
        const double CR = std::cos(r), SR = std::sin(r);

        fwd   = { CP * CY,                   CP * SY,                  SP };
        right = { SR * SP * CY - CR * SY,    SR * SP * SY + CR * CY,  -SR * CP };
        up    = { -(CR * SP * CY + SR * SY), CY * SR - CR * SP * SY,   CR * CP };
    }

    // Extract UE4 FRotator(Pitch, Yaw, Roll) in degrees from orthonormal basis [fwd, right, up].
    static void ExtractUE4Rotator(const Vec3d& fwd, const Vec3d& right, const Vec3d& up,
                                  double& pitchDeg, double& yawDeg, double& rollDeg) noexcept
    {
        const double sinP = std::clamp(fwd.z, -1.0, 1.0);
        const double p = std::asin(sinP);
        const double cp = std::cos(p);
        double y = 0.0;
        double r = 0.0;
        if (std::fabs(cp) > 1e-6)
        {
            y = std::atan2(fwd.y, fwd.x);
            r = std::atan2(-right.z, up.z);
        }
        else
        {
            // Gimbal lock (Pitch near +/-90 deg): absorb heading into Yaw, set Roll = 0.
            y = std::atan2(-right.x, right.y);
            r = 0.0;
        }
        pitchDeg = p * R2D;
        yawDeg   = y * R2D;
        rollDeg  = r * R2D;
    }

    static double Dot(const Vec3d& a, const Vec3d& b) noexcept
    {
        return a.x * b.x + a.y * b.y + a.z * b.z;
    }

    // High-resolution monotonic clock in milliseconds since DLL init (64-bit double: no float quantization!).
    static double GetNowMs() noexcept
    {
        static LARGE_INTEGER freq = []() {
            LARGE_INTEGER f{};
            QueryPerformanceFrequency(&f);
            return f;
        }();
        static LARGE_INTEGER start = []() {
            LARGE_INTEGER s{};
            QueryPerformanceCounter(&s);
            return s;
        }();
        LARGE_INTEGER now{};
        QueryPerformanceCounter(&now);
        if (freq.QuadPart == 0) return 0.0;
        return (static_cast<double>(now.QuadPart - start.QuadPart) * 1000.0) / static_cast<double>(freq.QuadPart);
    }

    // SEH-guarded memory primitives: return false on access violation instead of crashing.
    template <typename T>
    static bool SafeRead(uint64_t addr, T& out) noexcept
    {
        if (addr < 0x10000ULL) return false;
        __try
        {
            out = *reinterpret_cast<const volatile T*>(static_cast<uintptr_t>(addr));
            return true;
        }
        __except (EXCEPTION_EXECUTE_HANDLER)
        {
            return false;
        }
    }

    template <typename T>
    static bool SafeWrite(uint64_t addr, T val) noexcept
    {
        if (addr < 0x10000ULL) return false;
        __try
        {
            *reinterpret_cast<volatile T*>(static_cast<uintptr_t>(addr)) = val;
            return true;
        }
        __except (EXCEPTION_EXECUTE_HANDLER)
        {
            return false;
        }
    }

    // Smooth cubic ease-out with gentle elastic overshoot (back ease-out).
    // t in [0, 1] -> scale multiplier starting at 0.12, overshooting ~1.09, settling at 1.0.
    static float EvalPopScale(float t) noexcept
    {
        if (t <= 0.0f) return 0.12f;
        if (t >= 1.0f) return 1.0f;
        constexpr float c1 = 1.70158f;
        constexpr float c3 = c1 + 1.0f;
        const float u = t - 1.0f;
        const float eased = 1.0f + c3 * u * u * u + c1 * u * u;
        const float s = 0.12f + (1.0f - 0.12f) * eased;
        return (s < 0.05f) ? 0.05f : s;
    }

    // Pop N numeric args safely from index 1 (LuaMadeSimple::get_number(1) calls lua_remove(L, 1)).
    static bool PopNumbers(const RC::LuaMadeSimple::Lua& l, double* out, int count)
    {
        for (int i = 0; i < count; ++i)
        {
            if (!l.is_number(1)) return false;
            out[i] = l.get_number(1);
        }
        return true;
    }

    static void RegisterLuaBindings(RC::LuaMadeSimple::Lua& lua)
    {
        // AstroSlotExt_version() -> "5.6.0"
        lua.register_function("AstroSlotExt_version", [](const RC::LuaMadeSimple::Lua& l) -> int {
            l.set_string(EXT_VERSION);
            return 1;
        });

        // AstroSlotExt_now_ms() -> double (monotonic ms since extension load; full 64-bit precision)
        lua.register_function("AstroSlotExt_now_ms", [](const RC::LuaMadeSimple::Lua& l) -> int {
            l.set_number(GetNowMs());
            return 1;
        });

        // AstroSlotExt_module_base() -> int64 (Astro-Win64-Shipping.exe base address)
        lua.register_function("AstroSlotExt_module_base", [](const RC::LuaMadeSimple::Lua& l) -> int {
            HMODULE mod = GetModuleHandleW(nullptr);
            l.set_integer(static_cast<int64_t>(reinterpret_cast<uintptr_t>(mod)));
            return 1;
        });

        // AstroSlotExt_anim_pop_scale(progress_0_to_1) -> float
        lua.register_function("AstroSlotExt_anim_pop_scale", [](const RC::LuaMadeSimple::Lua& l) -> int {
            const float t = l.is_number(1) ? l.get_float(1) : 1.0f;
            l.set_float(EvalPopScale(t));
            return 1;
        });

        // AstroSlotExt_read_u8(addr) -> int | nil
        lua.register_function("AstroSlotExt_read_u8", [](const RC::LuaMadeSimple::Lua& l) -> int {
            if (!l.is_integer(1)) return 0;
            uint8_t v = 0;
            if (!SafeRead<uint8_t>(static_cast<uint64_t>(l.get_integer(1)), v)) return 0;
            l.set_integer(static_cast<int64_t>(v));
            return 1;
        });

        // AstroSlotExt_read_i32(addr) -> int | nil
        lua.register_function("AstroSlotExt_read_i32", [](const RC::LuaMadeSimple::Lua& l) -> int {
            if (!l.is_integer(1)) return 0;
            int32_t v = 0;
            if (!SafeRead<int32_t>(static_cast<uint64_t>(l.get_integer(1)), v)) return 0;
            l.set_integer(static_cast<int64_t>(v));
            return 1;
        });

        // AstroSlotExt_read_f32(addr) -> float | nil
        lua.register_function("AstroSlotExt_read_f32", [](const RC::LuaMadeSimple::Lua& l) -> int {
            if (!l.is_integer(1)) return 0;
            float v = 0.0f;
            if (!SafeRead<float>(static_cast<uint64_t>(l.get_integer(1)), v)) return 0;
            l.set_float(v);
            return 1;
        });

        // AstroSlotExt_read_ptr(addr) -> int64 | nil
        lua.register_function("AstroSlotExt_read_ptr", [](const RC::LuaMadeSimple::Lua& l) -> int {
            if (!l.is_integer(1)) return 0;
            uint64_t v = 0;
            if (!SafeRead<uint64_t>(static_cast<uint64_t>(l.get_integer(1)), v)) return 0;
            l.set_integer(static_cast<int64_t>(v));
            return 1;
        });

        // AstroSlotExt_write_u8(addr, val) -> bool
        lua.register_function("AstroSlotExt_write_u8", [](const RC::LuaMadeSimple::Lua& l) -> int {
            if (!l.is_integer(1) || !l.is_integer(2)) { l.set_bool(false); return 1; }
            const uint64_t addr = static_cast<uint64_t>(l.get_integer(1));
            const uint8_t val = static_cast<uint8_t>(l.get_integer(1));
            l.set_bool(SafeWrite<uint8_t>(addr, val));
            return 1;
        });

        // AstroSlotExt_write_i32(addr, val) -> bool
        lua.register_function("AstroSlotExt_write_i32", [](const RC::LuaMadeSimple::Lua& l) -> int {
            if (!l.is_integer(1) || !l.is_integer(2)) { l.set_bool(false); return 1; }
            const uint64_t addr = static_cast<uint64_t>(l.get_integer(1));
            const int32_t val = static_cast<int32_t>(l.get_integer(1));
            l.set_bool(SafeWrite<int32_t>(addr, val));
            return 1;
        });

        // AstroSlotExt_write_f32(addr, val) -> bool
        lua.register_function("AstroSlotExt_write_f32", [](const RC::LuaMadeSimple::Lua& l) -> int {
            if (!l.is_integer(1) || !l.is_number(2)) { l.set_bool(false); return 1; }
            const uint64_t addr = static_cast<uint64_t>(l.get_integer(1));
            const float val = l.get_float(1);
            l.set_bool(SafeWrite<float>(addr, val));
            return 1;
        });

        // AstroSlotExt_write_ptr(addr, val) -> bool
        lua.register_function("AstroSlotExt_write_ptr", [](const RC::LuaMadeSimple::Lua& l) -> int {
            if (!l.is_integer(1) || !l.is_integer(2)) { l.set_bool(false); return 1; }
            const uint64_t addr = static_cast<uint64_t>(l.get_integer(1));
            const uint64_t val = static_cast<uint64_t>(l.get_integer(1));
            l.set_bool(SafeWrite<uint64_t>(addr, val));
            return 1;
        });

        // AstroSlotExt_read_tarray(addr) -> data_ptr, num, max (or nil on failure)
        lua.register_function("AstroSlotExt_read_tarray", [](const RC::LuaMadeSimple::Lua& l) -> int {
            if (!l.is_integer(1)) return 0;
            const uint64_t addr = static_cast<uint64_t>(l.get_integer(1));
            uint64_t data = 0;
            int32_t num = 0;
            int32_t max = 0;
            if (!SafeRead<uint64_t>(addr, data) ||
                !SafeRead<int32_t>(addr + 8, num) ||
                !SafeRead<int32_t>(addr + 12, max))
            {
                return 0;
            }
            l.set_integer(static_cast<int64_t>(data));
            l.set_integer(static_cast<int64_t>(num));
            l.set_integer(static_cast<int64_t>(max));
            return 3;
        });

        // AstroSlotExt_hexdump(addr, num_bytes) -> hex string (clamped to 256 bytes, SEH-guarded)
        lua.register_function("AstroSlotExt_hexdump", [](const RC::LuaMadeSimple::Lua& l) -> int {
            if (!l.is_integer(1) || !l.is_integer(2)) return 0;
            const uint64_t addr = static_cast<uint64_t>(l.get_integer(1));
            int64_t count = l.get_integer(1);
            if (count <= 0) count = 16;
            if (count > 256) count = 256;
            std::string out;
            out.reserve(static_cast<size_t>(count) * 3);
            char buf[4]{};
            for (int64_t i = 0; i < count; ++i)
            {
                uint8_t b = 0;
                if (!SafeRead<uint8_t>(addr + static_cast<uint64_t>(i), b))
                {
                    out += "?? ";
                }
                else
                {
                    std::snprintf(buf, sizeof(buf), "%02X ", b);
                    out += buf;
                }
            }
            l.set_string(out);
            return 1;
        });

        // AstroSlotExt_scan_tarrays(obj_addr, max_bytes) -> compact string of candidate "off:num/max@ptr"
        lua.register_function("AstroSlotExt_scan_tarrays", [](const RC::LuaMadeSimple::Lua& l) -> int {
            if (!l.is_integer(1)) return 0;
            const uint64_t base = static_cast<uint64_t>(l.get_integer(1));
            int64_t maxBytes = l.is_integer(1) ? l.get_integer(1) : 0x400;
            if (maxBytes > 0x1000) maxBytes = 0x1000;
            std::string out;
            char buf[64]{};
            for (int64_t off = 0; off + 16 <= maxBytes; off += 8)
            {
                uint64_t data = 0;
                int32_t num = 0;
                int32_t max = 0;
                if (!SafeRead<uint64_t>(base + static_cast<uint64_t>(off), data) ||
                    !SafeRead<int32_t>(base + static_cast<uint64_t>(off) + 8, num) ||
                    !SafeRead<int32_t>(base + static_cast<uint64_t>(off) + 12, max))
                {
                    continue;
                }
                if (data >= 0x100000ULL && data < 0x00007FFFFFFFFFFFULL &&
                    (data & 7ULL) == 0 &&
                    num > 0 && num <= 128 && max >= num && max <= 512)
                {
                    uint64_t probe = 0;
                    if (SafeRead<uint64_t>(data, probe))
                    {
                        std::snprintf(buf, sizeof(buf), "0x%llX:%d/%d@0x%llX ",
                                      static_cast<unsigned long long>(off),
                                      num, max,
                                      static_cast<unsigned long long>(data));
                        out += buf;
                        if (out.size() > 700) break;
                    }
                }
            }
            l.set_string(out);
            return 1;
        });

        // AstroSlotExt_write_subslot_at(struct_addr, offset, subslot_idx) -> bool
        lua.register_function("AstroSlotExt_write_subslot_at", [](const RC::LuaMadeSimple::Lua& l) -> int {
            if (!l.is_integer(1) || !l.is_integer(2) || !l.is_integer(3)) { l.set_bool(false); return 1; }
            const uint64_t base = static_cast<uint64_t>(l.get_integer(1));
            const uint64_t off  = static_cast<uint64_t>(l.get_integer(1));
            const int32_t sub   = static_cast<int32_t>(l.get_integer(1));
            l.set_bool(SafeWrite<int32_t>(base + off, sub));
            return 1;
        });

        // AstroSlotExt_world_to_local(px,py,pz, pitch,yaw,roll, wx,wy,wz) -> lx, ly, lz
        lua.register_function("AstroSlotExt_world_to_local", [](const RC::LuaMadeSimple::Lua& l) -> int {
            double a[9]{};
            if (!PopNumbers(l, a, 9)) return 0;
            Vec3d fwd{}, right{}, up{};
            BuildUE4Basis(a[3], a[4], a[5], fwd, right, up);
            const Vec3d d{ a[6] - a[0], a[7] - a[1], a[8] - a[2] };
            l.set_number(Dot(d, fwd));
            l.set_number(Dot(d, right));
            l.set_number(Dot(d, up));
            return 3;
        });

        // AstroSlotExt_local_to_world(px,py,pz, pitch,yaw,roll, lx,ly,lz) -> wx, wy, wz
        lua.register_function("AstroSlotExt_local_to_world", [](const RC::LuaMadeSimple::Lua& l) -> int {
            double a[9]{};
            if (!PopNumbers(l, a, 9)) return 0;
            Vec3d fwd{}, right{}, up{};
            BuildUE4Basis(a[3], a[4], a[5], fwd, right, up);
            l.set_number(a[0] + fwd.x * a[6] + right.x * a[7] + up.x * a[8]);
            l.set_number(a[1] + fwd.y * a[6] + right.y * a[7] + up.y * a[8]);
            l.set_number(a[2] + fwd.z * a[6] + right.z * a[7] + up.z * a[8]);
            return 3;
        });

        // AstroSlotExt_world_rot_to_rel(pPitch,pYaw,pRoll, cPitch,cYaw,cRoll) -> rPitch, rYaw, rRoll
        // Computes M_rel = M_parent^T * M_child in exact UE4 Z-up basis.
        lua.register_function("AstroSlotExt_world_rot_to_rel", [](const RC::LuaMadeSimple::Lua& l) -> int {
            double a[6]{};
            if (!PopNumbers(l, a, 6)) return 0;
            Vec3d pf{}, pr{}, pu{}, cf{}, cr{}, cu{};
            BuildUE4Basis(a[0], a[1], a[2], pf, pr, pu);
            BuildUE4Basis(a[3], a[4], a[5], cf, cr, cu);
            const Vec3d rf{ Dot(pf, cf), Dot(pr, cf), Dot(pu, cf) };
            const Vec3d rr{ Dot(pf, cr), Dot(pr, cr), Dot(pu, cr) };
            const Vec3d ru{ Dot(pf, cu), Dot(pr, cu), Dot(pu, cu) };
            double rp = 0.0, ry = 0.0, rl = 0.0;
            ExtractUE4Rotator(rf, rr, ru, rp, ry, rl);
            l.set_number(rp);
            l.set_number(ry);
            l.set_number(rl);
            return 3;
        });

        // AstroSlotExt_rel_rot_to_world(pPitch,pYaw,pRoll, rPitch,rYaw,rRoll) -> cPitch, cYaw, cRoll
        // Computes M_child = M_parent * M_rel in exact UE4 Z-up basis.
        lua.register_function("AstroSlotExt_rel_rot_to_world", [](const RC::LuaMadeSimple::Lua& l) -> int {
            double a[6]{};
            if (!PopNumbers(l, a, 6)) return 0;
            Vec3d pf{}, pr{}, pu{}, rf{}, rr{}, ru{};
            BuildUE4Basis(a[0], a[1], a[2], pf, pr, pu);
            BuildUE4Basis(a[3], a[4], a[5], rf, rr, ru);
            auto mulCol = [&](const Vec3d& v) -> Vec3d {
                return {
                    pf.x * v.x + pr.x * v.y + pu.x * v.z,
                    pf.y * v.x + pr.y * v.y + pu.y * v.z,
                    pf.z * v.x + pr.z * v.y + pu.z * v.z,
                };
            };
            const Vec3d cf = mulCol(rf);
            const Vec3d cr = mulCol(rr);
            const Vec3d cu = mulCol(ru);
            double cp = 0.0, cy = 0.0, cl = 0.0;
            ExtractUE4Rotator(cf, cr, cu, cp, cy, cl);
            l.set_number(cp);
            l.set_number(cy);
            l.set_number(cl);
            return 3;
        });
    }

    static void OnLuaStartSelf(RC::CppUserModBase*,
                               RC::LuaMadeSimple::Lua& lua,
                               RC::LuaMadeSimple::Lua& /*main_lua*/,
                               RC::LuaMadeSimple::Lua& /*async_lua*/,
                               RC::LuaMadeSimple::Lua* /*hook_lua*/)
    {
        RegisterLuaBindings(lua);
    }

    static void OnLuaStartAny(RC::CppUserModBase*,
                              RC::CStringView mod_name,
                              RC::LuaMadeSimple::Lua& lua,
                              RC::LuaMadeSimple::Lua& /*main_lua*/,
                              RC::LuaMadeSimple::Lua& /*async_lua*/,
                              RC::LuaMadeSimple::Lua* /*hook_lua*/)
    {
        // Bind into BackpackProgression's Lua state regardless of mod load order.
        if (mod_name.data != nullptr && mod_name.size > 0)
        {
            const std::wstring_view name(mod_name.data, mod_name.size);
            if (name.find(L"BackpackProgression") != std::wstring_view::npos)
            {
                RegisterLuaBindings(lua);
            }
        }
    }
} // namespace

class AstroSlotExtMod : public RC::CppUserModBase
{
  public:
    AstroSlotExtMod() : CppUserModBase()
    {
        ModName = STR("AstroSlotExt");
        ModVersion = STR("5.6.0");
        ModDescription = STR("Native Win64 engine extension for BackpackProgression (double-precision 3D pos+rot math, QPC clock, SEH memory primitives).");
        ModAuthors = STR("slimeking29");
        ModIntendedSDKVersion = STR("4.0.0");

        register_on_lua_start(&OnLuaStartSelf);
        register_on_lua_start(&OnLuaStartAny);
    }

    ~AstroSlotExtMod() override = default;
};

#define ASTRO_SLOT_EXT_API __declspec(dllexport)

extern "C"
{
    ASTRO_SLOT_EXT_API RC::CppUserModBase* start_mod()
    {
        return new AstroSlotExtMod();
    }

    ASTRO_SLOT_EXT_API void uninstall_mod(RC::CppUserModBase* mod)
    {
        delete mod;
    }
}
