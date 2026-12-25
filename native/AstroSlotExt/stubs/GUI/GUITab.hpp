#pragma once
// Minimal ABI-compatible stub of UE4SS GUI/GUITab.hpp so AstroSlotExt compiles without ImGui/TextEditor.
#include <String/StringType.hpp>

namespace RC
{
    class CppUserModBase;
}

namespace RC::GUI
{
    class GUITab
    {
      public:
        using RenderFunctionType = void (*)(CppUserModBase*);
    };
} // namespace RC::GUI
