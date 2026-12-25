#pragma once
// Minimal stub for fmt/core.h: AstroSlotExt never invokes LuaMadeSimple template error formatters.
#include <string>
#include <string_view>

namespace fmt
{
    template <typename... Args>
    inline std::string format(std::string_view fmt_str, Args&&...)
    {
        return std::string(fmt_str);
    }
} // namespace fmt
