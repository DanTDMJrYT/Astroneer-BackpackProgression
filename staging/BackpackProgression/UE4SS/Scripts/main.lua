--[[
BackpackProgression v6.0.0 — Powered by AstroCore v1.1.0 + AstroSlotExt v2.0.0!

Required Dependency:
  AstroCore v1.1.0+ (with AstroSlotExt v2.0.0 native DLL) installed in ue4ss/Mods/

Progression Tiers (Additive, zero overlap):
  Tier 0 (Start):            8 Small slots (vanilla)
  Tier 1 (Desolo / Calidor): 8 Small + 3 Medium                                  - Cost: 1x Aluminum, 1x Copper, 1x Tungsten
  Tier 2 (Vesania / Novus):  8 Small + 6 Medium                                  - Cost: 1x Titanium Alloy, 1x Plastic, 1x Silicone
  Tier 3 (Glacio):           8 Small + 6 Medium + 1 Large + F9 S/M Platforms     - Cost: 1x Steel, 1x Diamond, 1x EXO Chip
  Tier 4 (Atrox):            8 Small + 6 Medium + 2 Large + F9 Large Platforms   - Cost: 1x Graphene, 1x Diamond, 1x EXO Chip
  Tier 5 (Endgame Mastery):  26 Small + 6 Medium + 2L + 1XL + F9 XL Platforms    - Cost: 1x Nanocarbon Alloy, 1x EXO Chip

Key v6.0.0 Improvements (via AstroCore + AstroSlotExt v2.0.0):
  - Recoded cleanly on top of AstroCore (`require("AstroCore")`) with zero duplicate DLLs.
  - Per-save unlimited-length CRC32 crash-safe snapshots (`snapshots/<save>.asex`) with rolling `.bak` recovery.
  - Complete 3-source slot capture (FSlot.SlottedItems + GetSlotItems + Attached/Children) — no lost solar panels!
  - True 6-layer-deep depth-batched chunked deployment — massive nested silos/canisters restore cleanly without freezes.
  - Automatic one-time migration from legacy `platform_snapshots.txt`.

Controls:
  F7 - Show current tier, next upgrade recipe, live ingredient progress, and platform state
  F8 - Consume required resources from your backpack and unlock the next tier
  F9 - Deploy / Store ANY Platform (Small, Medium, Large, XL) up to 6 layers deep
  Shift+F8 / Shift+F7 - Cheat / set backpack tier +1 / -1 (free, no resources consumed)
  Console (~ / F10): bp_tier <0-5>  |  bp_platform <stored|empty>  |  bp_selftest
--]]

local MOD_NAME    = "BackpackProgression"
local MOD_VERSION = "6.0.0"

local function log(msg)
    print(string.format("[%s] %s\n", MOD_NAME, tostring(msg)))
end

local okCore, AstroCore = pcall(require, "AstroCore")
if not okCore or type(AstroCore) ~= "table" then
    log("ERROR: Missing required dependency 'AstroCore' (ue4ss/Mods/shared/AstroCore/AstroCore.lua)!")
    log("Please install AstroCore v1.1.0+ into ue4ss/Mods/ and restart Astroneer.")
    log("Details: " .. tostring(AstroCore))
    return
end

local KEY_STATUS   = Key.F7
local KEY_UPGRADE  = Key.F8
local KEY_PLATFORM = Key.F9

local DEFAULT_PLATFORM_PATH  = "/Game/Slots/Pads/Platform_Standard_T3x1x2_P4.Platform_Standard_T3x1x2_P4_C"
local DEFAULT_PLATFORM_LABEL = "Platform of choice"
local PLATFORM_STORE_RADIUS  = 1600.0
local PLATFORM_UNLOCK_TIER   = 3
local SLOT_SCALE             = 0.25

local UPGRADES = {
    [1] = {
        title = "Tier 1: 8S + 3M",
        planet = "Sylva / Desolo / Calidor",
        recipe = {
            { itemClass = "Aluminum_C", label = "Aluminum", count = 1 },
            { itemClass = "Copper_C",   label = "Copper",   count = 1 },
            { itemClass = "Tungsten_C", label = "Tungsten", count = 1 },
        },
        indices = { 9, 10, 11 },
        backpackSlots = { "Medium Slot 1", "Medium Slot 2", "Medium Slot 3" },
        corpseSlots   = { "MediumSlot1",   "MediumSlot2",   "MediumSlot3" },
        visuals       = { "BPProgPanelT1Shell", "BPProgPanelT1Bay", "BPProgSockM1", "BPProgSockM2", "BPProgSockM3" },
    },
    [2] = {
        title = "Tier 2: 8S + 6M",
        planet = "Vesania / Novus",
        recipe = {
            { itemClass = "TitaniumAlloy_C", label = "Titanium Alloy", count = 1 },
            { itemClass = "Plastic_C",       label = "Plastic",        count = 1 },
            { itemClass = "Silicone_C",      label = "Silicone",       count = 1 },
        },
        indices = { 12, 13, 14 },
        backpackSlots = { "Medium Slot 4", "Medium Slot 5", "Medium Slot 6" },
        corpseSlots   = { "MediumSlot4",   "MediumSlot5",   "MediumSlot6" },
        visuals       = { "BPProgPanelT2Shell", "BPProgPanelT2Bay", "BPProgSockM4", "BPProgSockM5", "BPProgSockM6" },
    },
    [3] = {
        title = "Tier 3: 8S + 6M + 1L + F9 S/M Platforms",
        planet = "Glacio",
        recipe = {
            { itemClass = "Steel_C",       label = "Steel",    count = 1 },
            { itemClass = "Diamond_C",     label = "Diamond",  count = 1 },
            { itemClass = "EXO_Chip_IT_C", label = "EXO Chip", count = 1 },
        },
        indices = { 15 },
        backpackSlots = { "Large Slot 1" },
        corpseSlots   = { "LargeSlot1" },
        visuals       = { "BPProgPanelT3Shell", "BPProgPanelT3Bay", "BPProgSockL1" },
    },
    [4] = {
        title = "Tier 4: 8S + 6M + 2L + F9 Large Platforms",
        planet = "Atrox",
        recipe = {
            { itemClass = "Graphene_C",    label = "Graphene", count = 1 },
            { itemClass = "Diamond_C",     label = "Diamond",  count = 1 },
            { itemClass = "EXO_Chip_IT_C", label = "EXO Chip", count = 1 },
        },
        indices = { 16 },
        backpackSlots = { "Large Slot 2" },
        corpseSlots   = { "LargeSlot2" },
        visuals       = { "BPProgPanelT4Shell", "BPProgPanelT4Bay", "BPProgSockL2" },
    },
    [5] = {
        title = "Tier 5: 26S + 6M + 2L + 1XL + F9 XL Platforms",
        planet = "Endgame Mastery",
        recipe = {
            { itemClass = "NanocarbonAlloy_C", label = "Nanocarbon Alloy", count = 1 },
            { itemClass = "EXO_Chip_IT_C",     label = "EXO Chip",         count = 1 },
        },
        indices = {
            17,
            18, 19, 20, 21, 22, 23, 24, 25, 26,
            27, 28, 29, 30, 31, 32, 33, 34, 35,
        },
        backpackSlots = {
            "XL Slot 1",
            "Small Slot 1",  "Small Slot 2",  "Small Slot 3",  "Small Slot 4",  "Small Slot 5",  "Small Slot 6",  "Small Slot 7",  "Small Slot 8",  "Small Slot 9",
            "Small Slot 10", "Small Slot 11", "Small Slot 12", "Small Slot 13", "Small Slot 14", "Small Slot 15", "Small Slot 16", "Small Slot 17", "Small Slot 18",
        },
        corpseSlots = {
            "XLSlot1",
            "SmallSlot1",  "SmallSlot2",  "SmallSlot3",  "SmallSlot4",  "SmallSlot5",  "SmallSlot6",  "SmallSlot7",  "SmallSlot8",  "SmallSlot9",
            "SmallSlot10", "SmallSlot11", "SmallSlot12", "SmallSlot13", "SmallSlot14", "SmallSlot15", "SmallSlot16", "SmallSlot17", "SmallSlot18",
        },
        visuals = {
            "BPProgPanelT5Shell",  "BPProgPanelT5Bay",  "BPProgSockXL1",
            "BPProgPanelT5LShell", "BPProgPanelT5LBay",
            "BPProgPanelT5RShell", "BPProgPanelT5RBay",
            "BPProgSockS1",  "BPProgSockS2",  "BPProgSockS3",  "BPProgSockS4",  "BPProgSockS5",  "BPProgSockS6",  "BPProgSockS7",  "BPProgSockS8",  "BPProgSockS9",
            "BPProgSockS10", "BPProgSockS11", "BPProgSockS12", "BPProgSockS13", "BPProgSockS14", "BPProgSockS15", "BPProgSockS16", "BPProgSockS17", "BPProgSockS18",
        },
    },
}

local MAX_TIER = #UPGRADES

local modDir = debug.getinfo(1, "S").source:gsub("\\", "/"):match("@?(.+)/[Ss]cripts/") or "."
local SAVE_DB_PATH        = modDir .. "/progression_saves.txt"
local DISCOVERY_DB_PATH   = modDir .. "/discovered_backpacks.txt"
local PLATFORM_DB_PATH    = modDir .. "/platform_state.txt"
local LEGACY_SNAP_PATH    = modDir .. "/platform_snapshots.txt"
local SNAPSHOTS_DIR       = modDir .. "/snapshots"

local tierBySave               = {}
local discoveryTierByKey       = {}
local storedPlatformBySave     = {}
local storedPlatformPathBySave = {}
local deployInProgress         = false
local lastReadyToastTime       = 0
local loggedFirstApply         = false
local loggedBackpackComponents = false
local loggedFirstSeamless      = false

local DISCOVERY_TIER_WEIGHTS = {
    { tier = 0, weight = 15 },
    { tier = 1, weight = 25 },
    { tier = 2, weight = 22 },
    { tier = 3, weight = 18 },
    { tier = 4, weight = 12 },
    { tier = 5, weight = 8  },
}

math.randomseed(os.time())
math.random(); math.random()

local function showToast(text, soundEvent)
    log("HUD: " .. tostring(text))
    AstroCore.showToast(text, soundEvent)
end

--------------------------------------------------------------------------------
-- 1. Crash-Safe Atomic Persistence (via AstroCore + AstroSlotExt v2.0.0)
--------------------------------------------------------------------------------

local function loadSaveDb()
    tierBySave = {}
    local raw = AstroCore.readFile(SAVE_DB_PATH)
    if not raw then return end
    for line in raw:gmatch("[^\r\n]+") do
        local key, val = line:match("^(.-)=(%d+)$")
        if key and val then
            local t = math.max(0, math.min(MAX_TIER, tonumber(val) or 0))
            tierBySave[key] = t
        end
    end
end

local function writeSaveDb()
    local keys, lines = {}, {}
    for k in pairs(tierBySave) do table.insert(keys, k) end
    table.sort(keys)
    for _, k in ipairs(keys) do
        table.insert(lines, string.format("%s=%d", k, tierBySave[k]))
    end
    local content = (#lines > 0) and (table.concat(lines, "\n") .. "\n") or ""
    if not AstroCore.atomicWriteFile(SAVE_DB_PATH, content) then
        log("WARNING: Could not write save database at " .. SAVE_DB_PATH)
    end
end

local function loadDiscoveryDb()
    discoveryTierByKey = {}
    local raw = AstroCore.readFile(DISCOVERY_DB_PATH)
    if not raw then return end
    for line in raw:gmatch("[^\r\n]+") do
        local key, val = line:match("^(.-)=(%d+)$")
        if key and val then
            discoveryTierByKey[key] = math.max(0, math.min(MAX_TIER, tonumber(val) or 0))
        end
    end
end

local function writeDiscoveryDb()
    local keys, lines = {}, {}
    for k in pairs(discoveryTierByKey) do table.insert(keys, k) end
    table.sort(keys)
    for _, k in ipairs(keys) do
        table.insert(lines, string.format("%s=%d", k, discoveryTierByKey[k]))
    end
    local content = (#lines > 0) and (table.concat(lines, "\n") .. "\n") or ""
    if not AstroCore.atomicWriteFile(DISCOVERY_DB_PATH, content) then
        log("WARNING: Could not write discovery database at " .. DISCOVERY_DB_PATH)
    end
end

local function loadPlatformDb()
    storedPlatformBySave = {}
    storedPlatformPathBySave = {}
    local raw = AstroCore.readFile(PLATFORM_DB_PATH)
    if not raw then return end
    for line in raw:gmatch("[^\r\n]+") do
        local key, rawVal = line:match("^(.-)=(.+)$")
        if key and rawVal then
            if rawVal == "empty" then
                storedPlatformBySave[key] = "empty"
                storedPlatformPathBySave[key] = nil
            elseif rawVal == "stored" then
                storedPlatformBySave[key] = "stored"
                storedPlatformPathBySave[key] = DEFAULT_PLATFORM_PATH
            else
                local path = rawVal:match("^stored:(.+)$")
                if path and path ~= "" then
                    storedPlatformBySave[key] = "stored"
                    if not path:find("/", 1, true) then
                        local base = path:gsub("_C$", "")
                        path = "/Game/Slots/Pads/" .. base .. "." .. path
                    end
                    storedPlatformPathBySave[key] = path
                end
            end
        end
    end
end

local function writePlatformDb()
    local keys, lines = {}, {}
    for k in pairs(storedPlatformBySave) do table.insert(keys, k) end
    table.sort(keys)
    for _, k in ipairs(keys) do
        if storedPlatformBySave[k] == "stored" then
            table.insert(lines, string.format("%s=stored:%s", k, storedPlatformPathBySave[k] or DEFAULT_PLATFORM_PATH))
        else
            table.insert(lines, string.format("%s=empty", k))
        end
    end
    local content = (#lines > 0) and (table.concat(lines, "\n") .. "\n") or ""
    if not AstroCore.atomicWriteFile(PLATFORM_DB_PATH, content) then
        log("WARNING: Could not write platform state database at " .. PLATFORM_DB_PATH)
    end
end

local function getSnapshotPath(saveKey)
    local safe = AstroCore.sanitizeFileName(saveKey) or "default"
    return SNAPSHOTS_DIR .. "/" .. safe .. ".asex"
end

-- One-time automatic migration from v5.x flat platform_snapshots.txt into per-save CRC32 .asex files
local function migrateLegacySnapshots()
    local raw = AstroCore.readFile(LEGACY_SNAP_PATH)
    if not raw or raw == "" then return end
    local bySave = {}
    for line in raw:gmatch("[^\r\n]+") do
        local saveKey, nodeId, parentId, slotName, rest = line:match("^(.-)|(.-)|(.-)|(.-)|(.+)$")
        if saveKey and nodeId and parentId and slotName and rest and rest ~= "" then
            local clsPath, metaStr = rest:match("^([^|]+)|(.*)$")
            if not clsPath then clsPath, metaStr = rest, "" end
            bySave[saveKey] = bySave[saveKey] or {}
            table.insert(bySave[saveKey], {
                id = nodeId,
                parentId = parentId,
                slotName = slotName,
                path = clsPath,
                meta = AstroCore.parseMeta(metaStr),
            })
        end
    end
    local migrated = 0
    for saveKey, nodes in pairs(bySave) do
        local dest = getSnapshotPath(saveKey)
        local existing = AstroCore.loadTreeFromFile(dest, "bp_mig_" .. saveKey)
        if (not existing or #existing == 0) and #nodes > 0 then
            local ok = AstroCore.saveTreeToFile(dest, nodes, "bp_mig_" .. saveKey)
            if ok then migrated = migrated + 1 end
        end
    end
    if migrated > 0 then
        log(string.format("Migrated %d legacy snapshot(s) from platform_snapshots.txt -> snapshots/*.asex", migrated))
    end
end

local function getCurrentTier()
    if AstroCore.isCreativeMode() then return MAX_TIER end
    local key = AstroCore.getActiveSaveKey()
    if not key then return 0 end
    return tierBySave[key] or 0
end

local function setCurrentTier(newTier)
    local key = AstroCore.getActiveSaveKey()
    if not key then
        log("WARNING: Could not resolve active save name; progression not written to disk.")
        return
    end
    tierBySave[key] = math.max(0, math.min(MAX_TIER, newTier))
    writeSaveDb()
end

local function getStoredPlatformState()
    local key = AstroCore.getActiveSaveKey()
    if key and storedPlatformBySave[key] ~= nil then
        return storedPlatformBySave[key]
    end
    if AstroCore.isCreativeMode() then return "stored" end
    return "empty"
end

local function getStoredPlatformInfo()
    local key = AstroCore.getActiveSaveKey()
    local path = (key and storedPlatformPathBySave[key]) or DEFAULT_PLATFORM_PATH
    return { path = path, label = DEFAULT_PLATFORM_LABEL }
end

local function setStoredPlatformState(newState, clsPath)
    if newState ~= "stored" and newState ~= "empty" then return end
    local key = AstroCore.getActiveSaveKey()
    if not key then
        log("WARNING: Could not resolve active save name; platform state not written to disk.")
        return
    end
    storedPlatformBySave[key] = newState
    if newState == "stored" then
        storedPlatformPathBySave[key] = (type(clsPath) == "string" and clsPath ~= "") and clsPath or DEFAULT_PLATFORM_PATH
    else
        storedPlatformPathBySave[key] = nil
    end
    writePlatformDb()
end

--------------------------------------------------------------------------------
-- 2. Backpack & Corpse Slot Unlocking, Visuals & Power Activation
--------------------------------------------------------------------------------

local function isItemOnBackpackTree(bp, item)
    if not bp or not bp:IsValid() or not item or not item:IsValid() then return false end
    local bpAddr = bp:GetAddress()
    local cur = item
    for _ = 1, 8 do
        local okP, parent = pcall(function() return AstroCore.unwrap(cur:GetAttachParentActor()) end)
        if not okP or not parent then return false end
        if parent:GetAddress() == bpAddr then return true end
        cur = parent
    end
    return false
end

local function isResourceCanisterActor(actor)
    if not actor or not actor:IsValid() then return false end
    local okC, sc = pcall(function() return actor.StorageCanister end)
    if okC and AstroCore.unwrap(sc) ~= nil then return true end
    local okN, name = pcall(function() return actor:GetFName():ToString() end)
    if okN and type(name) == "string" and string.find(string.lower(name), "resourcecanister", 1, true) then
        return true
    end
    return false
end

local function didItemMove(item, slotsApi, sourceSlotRef, bp)
    if not item or not item:IsValid() then return true end
    if sourceSlotRef ~= nil and slotsApi and slotsApi:IsValid() then
        local okCur, cur = pcall(function() return slotsApi:GetSlotPrimaryItem(sourceSlotRef) end)
        if okCur then
            local curObj = AstroCore.unwrap(cur)
            if not curObj then return true end
            return curObj:GetAddress() ~= item:GetAddress()
        end
    end
    return isItemOnBackpackTree(bp, item)
end

local function setComponentVisible(comp, visible)
    if not comp or not comp:IsValid() then return end
    pcall(function() comp:SetHiddenInGame(not visible, true) end)
    pcall(function() comp:SetVisibility(visible, true) end)
end

local function getSlotRef(actor, slotsComp, slotIndex, slotName)
    local okComp, comp = pcall(function() return actor[slotName] end)
    if okComp and comp and comp:IsValid() then
        local okRef, ref = pcall(function() return comp:MakeReference() end)
        if okRef and ref ~= nil then return ref, "child" end
    end
    local okArr, resSlots = pcall(function() return actor["Resource Slots"] end)
    if okArr and resSlots ~= nil and slotIndex ~= nil then
        local okEl, ref = pcall(function() return resSlots[slotIndex] end)
        if okEl and ref ~= nil then return ref, "array" end
    end
    if slotsComp and slotsComp:IsValid() then
        local okRef, ref = pcall(function() return slotsComp:MakeReference(FName(slotName)) end)
        if okRef and ref ~= nil then return ref, "make" end
    end
    return nil, "none"
end

local function applySlotState(actor, slotsComp, slotIndex, slotName, unlocked)
    local slotRef, refSrc = getSlotRef(actor, slotsComp, slotIndex, slotName)
    local slotsApi = AstroCore.getSlotsStatics(slotsComp)
    local hiddenOk, clickOk, accOk = false, false, false

    if slotsApi and slotsApi:IsValid() and slotRef ~= nil then
        hiddenOk = pcall(function() slotsApi:SetSlotHidden(slotRef, not unlocked) end)
        clickOk  = pcall(function() slotsApi:SetSlotClickable(slotRef, unlocked) end)
        accOk    = pcall(function() slotsApi:SetSlotAcceptsItems(slotRef, unlocked) end)
    end

    local compFound = false
    local okComp, comp = pcall(function() return actor[slotName] end)
    if okComp and comp and comp:IsValid() then
        compFound = true
        setComponentVisible(comp, unlocked)
        pcall(function()
            local s = unlocked and SLOT_SCALE or 0.0001
            comp:SetRelativeScale3D({ X = s, Y = s, Z = s })
        end)
    end

    if not loggedFirstApply then
        loggedFirstApply = true
        log(string.format("First applySlotState(%s idx=%s unlocked=%s): ref=%s(%s) hidden=%s click=%s acc=%s comp=%s",
            tostring(slotName), tostring(slotIndex), tostring(unlocked),
            tostring(slotRef ~= nil), tostring(refSrc),
            tostring(hiddenOk), tostring(clickOk), tostring(accOk), tostring(compFound)))
    end
end

local function applyFSlotArrayFlags(slotsComp, isCorpse, tier)
    if not slotsComp or not slotsComp:IsValid() then return 0 end
    local stateByName = {}
    for t = 1, MAX_TIER do
        local unlocked = (t <= tier)
        local list = isCorpse and UPGRADES[t].corpseSlots or UPGRADES[t].backpackSlots
        for _, name in ipairs(list) do stateByName[name] = unlocked end
    end
    local okSlots, slotsArr = pcall(function() return slotsComp.Slots end)
    if not okSlots or slotsArr == nil then return 0 end
    local matched = 0
    pcall(function()
        slotsArr:ForEach(function(_, elem)
            local fslot = elem:get()
            if fslot ~= nil then
                local okN, fn = pcall(function() return fslot.Name:ToString() end)
                if okN and fn and stateByName[fn] ~= nil then
                    local unlocked = stateByName[fn]
                    matched = matched + 1
                    pcall(function() fslot.bHidden = not unlocked end)
                    pcall(function() fslot.bUnclickable = not unlocked end)
                    pcall(function() fslot.bAcceptsInputItems = unlocked end)
                    pcall(function() fslot.bCanHoldItem = unlocked end)
                    pcall(function() fslot.bAllowBodySlotAttach = unlocked end)
                    pcall(function() fslot.IndicatorScale = unlocked and 1.0 or 0.0 end)
                    pcall(function() fslot.TraceRadius = unlocked and 100.0 or 0.0 end)
                end
            end
        end)
    end)
    return matched
end

local function logBackpackVisualComponents(bp)
    if loggedBackpackComponents or not bp or not bp:IsValid() then return end
    loggedBackpackComponents = true
    local p1Ok, p1 = pcall(function() return bp["BPProgPanelT1Shell"] end)
    local m1Ok, m1 = pcall(function() return bp["BPProgSockM1"] end)
    local l1Ok, l1 = pcall(function() return bp["BPProgSockL1"] end)
    local x1Ok, x1 = pcall(function() return bp["BPProgSockXL1"] end)
    log(string.format("Visual mesh check: T1Shell=%s SockM1=%s SockL1=%s SockXL1=%s",
        tostring(p1Ok and p1 and p1:IsValid()),
        tostring(m1Ok and m1 and m1:IsValid()),
        tostring(l1Ok and l1 and l1:IsValid()),
        tostring(x1Ok and x1 and x1:IsValid())))
end

local function applyTierToActor(actor, isCorpse, tier)
    if not actor or not actor:IsValid() then return end
    local okSlots, slotsComp = pcall(function() return actor.Slots end)
    if not okSlots then slotsComp = nil end
    if not isCorpse then logBackpackVisualComponents(actor) end
    applyFSlotArrayFlags(slotsComp, isCorpse, tier)

    for t = 1, MAX_TIER do
        local def = UPGRADES[t]
        local active = (t <= tier)
        local slotList = isCorpse and def.corpseSlots or def.backpackSlots
        for i, slotName in ipairs(slotList) do
            applySlotState(actor, slotsComp, def.indices[i], slotName, active)
        end
        for _, visName in ipairs(def.visuals) do
            local okV, visComp = pcall(function() return actor[visName] end)
            if okV and visComp and visComp:IsValid() then setComponentVisible(visComp, active) end
        end
    end
end

local function rollDiscoveryTier()
    local total = 0
    for _, e in ipairs(DISCOVERY_TIER_WEIGHTS) do total = total + e.weight end
    local r, acc = math.random() * total, 0
    for _, e in ipairs(DISCOVERY_TIER_WEIGHTS) do
        acc = acc + e.weight
        if r <= acc then return e.tier end
    end
    return 0
end

local function getDiscoveryKey(corpse)
    if not corpse or not corpse:IsValid() then return nil end
    local okLoc, loc = pcall(function() return corpse:K2_GetActorLocation() end)
    if not okLoc or not loc then return nil end
    if type(loc.X) ~= "number" or type(loc.Y) ~= "number" or type(loc.Z) ~= "number" then return nil end
    if math.abs(loc.X) < 1.0 and math.abs(loc.Y) < 1.0 and math.abs(loc.Z) < 1.0 then return nil end
    local saveKey = AstroCore.getActiveSaveKey()
    if not saveKey then return nil end
    return string.format("%s|%d_%d_%d", saveKey,
        math.floor(loc.X / 100.0 + 0.5),
        math.floor(loc.Y / 100.0 + 0.5),
        math.floor(loc.Z / 100.0 + 0.5))
end

local processedDiscoveries = {}
local discoveryDirty = false

local function applyDiscoveryCorpse(corpse, forceReapply)
    if not corpse or not corpse:IsValid() then return end
    local okAddr, addr = pcall(function() return corpse:GetAddress() end)
    if okAddr and addr and not forceReapply and processedDiscoveries[addr] then return end
    local key = getDiscoveryKey(corpse)
    if not key then return end

    local tier = discoveryTierByKey[key]
    if tier == nil then
        tier = rollDiscoveryTier()
        discoveryTierByKey[key] = tier
        discoveryDirty = true
        log(string.format("Discovered explorer backpack [%s] rolled Tier %d", key, tier))
    end

    local okSlots, slotsComp = pcall(function() return corpse.Slots end)
    if not okSlots then slotsComp = nil end
    local slotsApi = AstroCore.getSlotsStatics(slotsComp)
    if slotsApi and slotsApi:IsValid() then
        for t = tier + 1, MAX_TIER do
            local def = UPGRADES[t]
            for i, slotName in ipairs(def.corpseSlots) do
                local slotRef = getSlotRef(corpse, slotsComp, def.indices[i], slotName)
                if slotRef ~= nil then
                    for _, item in ipairs(AstroCore.getAllItemsOnSlot(slotsApi, slotRef)) do
                        pcall(function() item:ReleaseFromSlot(false, false, false) end)
                        pcall(function() item:K2_DestroyActor() end)
                    end
                end
            end
        end
    end

    applyTierToActor(corpse, true, tier)
    if okAddr and addr then processedDiscoveries[addr] = true end
end

local function applyDiscoveryAll(forceReapply)
    local discoveries = FindAllOf("AstroCorpse_Discovery_C")
    if discoveries then
        for _, d in ipairs(discoveries) do
            if d and d:IsValid() then applyDiscoveryCorpse(d, forceReapply) end
        end
    end
    if discoveryDirty then
        discoveryDirty = false
        writeDiscoveryDb()
    end
end

local function enableBackpackPowerGenerators(bp, tier)
    if not bp or not bp:IsValid() or tier <= 0 then return end
    local okS, slotsComp = pcall(function() return bp.Slots end)
    if not okS or not slotsComp or not slotsComp:IsValid() then return end
    local slotsApi = AstroCore.getSlotsStatics(slotsComp)
    if not slotsApi or not slotsApi:IsValid() then return end

    local visited = {}
    local function visitActor(actor, depth)
        if not actor or not actor:IsValid() or depth > 3 then return end
        local addr = actor:GetAddress()
        if visited[addr] then return end
        visited[addr] = true

        local cPath = AstroCore.extractClassPath(actor)
        if AstroCore.isPowerGeneratorPath(cPath) then
            local pwr = AstroCore.getPowerComponent(actor)
            if pwr then
                pcall(function() pwr:SetEnabled(true) end)
                pcall(function() pwr.Enabled = true end)
            end
        end

        local childSlotsComp = AstroCore.getSlotsComponent(actor)
        if childSlotsComp then
            local okArr, arr = pcall(function() return childSlotsComp.Slots end)
            if okArr and arr ~= nil then
                pcall(function()
                    arr:ForEach(function(_, elem)
                        local fslot = elem:get()
                        if fslot ~= nil then
                            local okN, fn = pcall(function() return fslot.Name:ToString() end)
                            if okN and fn and fn ~= "" and fn ~= "None" then
                                local okR, childRef = pcall(function() return childSlotsComp:MakeReference(FName(fn)) end)
                                if okR and childRef ~= nil then
                                    for _, nestedItem in ipairs(AstroCore.getAllItemsOnSlot(slotsApi, childRef)) do
                                        visitActor(nestedItem, depth + 1)
                                    end
                                end
                            end
                        end
                    end)
                end)
            end
        end
    end

    for t = 1, tier do
        local def = UPGRADES[t]
        for i, name in ipairs(def.backpackSlots) do
            local ref = getSlotRef(bp, slotsComp, def.indices[i], name)
            if ref ~= nil then
                for _, slotted in ipairs(AstroCore.getAllItemsOnSlot(slotsApi, ref)) do
                    visitActor(slotted, 0)
                end
            end
        end
    end
end

local function applyTierToAll(includeDiscoveries)
    local tier = getCurrentTier()
    local backpacks = FindAllOf("BackpackRail_C")
    if backpacks then
        for _, bp in ipairs(backpacks) do
            if bp and bp:IsValid() then
                applyTierToActor(bp, false, tier)
                enableBackpackPowerGenerators(bp, tier)
            end
        end
    end
    local corpses = FindAllOf("AstroCorpse_C")
    if corpses then
        for _, c in ipairs(corpses) do
            if c and c:IsValid() then applyTierToActor(c, true, tier) end
        end
    end
    if includeDiscoveries then applyDiscoveryAll(false) end
end

--------------------------------------------------------------------------------
-- 3. Backpack Inventory Inspection, Upgrades & Seamless Routing
--------------------------------------------------------------------------------

local function getItemTypeClassName(item)
    if not item or not item:IsValid() then return nil end
    local okComp, ic = pcall(function() return item.ItemComponent end)
    if not okComp or not ic or not ic:IsValid() then return nil end
    local okType, itemType = pcall(function() return ic.ItemType end)
    if not okType or not itemType or not itemType:IsValid() then return nil end
    local okName, fname = pcall(function() return itemType:GetFName():ToString() end)
    return (okName and type(fname) == "string") and fname or nil
end

local function scanBackpackItems(bp, tier, debugLog)
    local counts, itemsByClass, seen, visitedContainers = {}, {}, {}, {}
    if not bp or not bp:IsValid() then return counts, itemsByClass end
    local okS, slotsComp = pcall(function() return bp.Slots end)
    if not okS or not slotsComp or not slotsComp:IsValid() then return counts, itemsByClass end
    local slotsApi = AstroCore.getSlotsStatics(slotsComp)

    local function recordItem(label, item, slotRef, depth)
        if not item or not item:IsValid() then return end
        local addr = item:GetAddress()
        if seen[addr] then return end
        seen[addr] = true

        local cls = getItemTypeClassName(item)
        if debugLog then
            log(string.format("  Backpack[%s] -> %s (%s)", label, tostring(cls), item:GetFName():ToString()))
        end
        if cls then
            local key = string.lower(cls)
            counts[key] = (counts[key] or 0) + 1
            itemsByClass[key] = itemsByClass[key] or {}
            table.insert(itemsByClass[key], { item = item, slotRef = slotRef })
        end

        if depth < 3 and not visitedContainers[addr] then
            visitedContainers[addr] = true
            local childSlotsComp = AstroCore.getSlotsComponent(item)
            if childSlotsComp then
                local okArr, arr = pcall(function() return childSlotsComp.Slots end)
                if okArr and arr ~= nil then
                    pcall(function()
                        arr:ForEach(function(_, elem)
                            local fslot = elem:get()
                            if fslot ~= nil then
                                local okN, fn = pcall(function() return fslot.Name:ToString() end)
                                if okN and fn and fn ~= "" and fn ~= "None" then
                                    local okR, childRef = pcall(function() return childSlotsComp:MakeReference(FName(fn)) end)
                                    if okR and childRef ~= nil then
                                        for _, nestedItem in ipairs(AstroCore.getAllItemsOnSlot(slotsApi, childRef)) do
                                            recordItem(label .. "/" .. fn, nestedItem, childRef, depth + 1)
                                        end
                                    end
                                end
                            end
                        end)
                    end)
                end
            end
        end
    end

    local function inspectRef(label, slotRef)
        if slotRef == nil then return end
        for _, item in ipairs(AstroCore.getAllItemsOnSlot(slotsApi, slotRef)) do
            recordItem(label, item, slotRef, 0)
        end
    end

    for idx = 1, 8 do
        inspectRef("Slot " .. idx, getSlotRef(bp, slotsComp, idx, "Item Slot " .. idx))
    end
    for t = 1, tier do
        local def = UPGRADES[t]
        for i, name in ipairs(def.backpackSlots) do
            inspectRef(name, getSlotRef(bp, slotsComp, def.indices[i], name))
        end
    end
    for _, auxName in ipairs({ "Aux Slot Left", "Aux Slot Right" }) do
        inspectRef(auxName, getSlotRef(bp, slotsComp, nil, auxName))
    end
    return counts, itemsByClass
end

local function placeItemIntoBackpackSeamless(bp, tier, item, sourceSlotRef)
    if not bp or not bp:IsValid() or not item or not item:IsValid() or tier <= 0 then return false end
    local okS, slotsComp = pcall(function() return bp.Slots end)
    if not okS or not slotsComp or not slotsComp:IsValid() then return false end
    local slotsApi = AstroCore.getSlotsStatics(slotsComp)
    if not slotsApi or not slotsApi:IsValid() then return false end

    local unlockedSlotRefs = {}
    for t = 1, tier do
        local def = UPGRADES[t]
        for i, name in ipairs(def.backpackSlots) do
            local ref = getSlotRef(bp, slotsComp, def.indices[i], name)
            if ref ~= nil then table.insert(unlockedSlotRefs, { name = name, ref = ref }) end
        end
    end

    -- Stage 1: Attached Resource Canisters first, then Storage Silos / Storage Racks
    local canisters, storages, seenActors = {}, {}, {}
    for _, entry in ipairs(unlockedSlotRefs) do
        for _, slotted in ipairs(AstroCore.getAllItemsOnSlot(slotsApi, entry.ref)) do
            local addr = slotted:GetAddress()
            if not seenActors[addr] then
                seenActors[addr] = true
                local ch = AstroCore.getStorageChassis(slotted)
                if ch then
                    if isResourceCanisterActor(slotted) then
                        table.insert(canisters, { chassis = ch, slot = entry.name })
                    else
                        table.insert(storages, { chassis = ch, slot = entry.name })
                    end
                end
            end
        end
    end

    for _, list in ipairs({ { tag = "canister", items = canisters }, { tag = "storage", items = storages } }) do
        for _, st in ipairs(list.items) do
            if st.chassis and st.chassis:IsValid() then
                pcall(function() st.chassis:AuthorityPlaceItemInLocalStorage(item) end)
                if didItemMove(item, slotsApi, sourceSlotRef, bp) then
                    if not loggedFirstSeamless then
                        loggedFirstSeamless = true
                        log(string.format("Seamless routing placed item via %s on %s", list.tag, st.slot))
                    end
                    return true
                end
            end
        end
    end

    -- Stage 2: Empty or partially-filled unlocked M/L/XL slots
    for _, entry in ipairs(unlockedSlotRefs) do
        local okAcc, accepts = pcall(function() return slotsApi:SlotAcceptsItem(entry.ref, item) end)
        if okAcc and accepts then
            pcall(function() slotsApi:EmplaceSlotItem(entry.ref, item, false, false) end)
            if didItemMove(item, slotsApi, sourceSlotRef, bp) then
                if not loggedFirstSeamless then
                    loggedFirstSeamless = true
                    log(string.format("Seamless routing placed item directly on %s", entry.name))
                end
                return true
            end
        end
    end

    -- Stage 3: BackpackRail native StorageChassis fallback
    local bpChassis = AstroCore.getStorageChassis(bp)
    if bpChassis and bpChassis:IsValid() then
        applyTierToActor(bp, false, tier)
        pcall(function() bpChassis:AuthorityPlaceItemInLocalStorage(item) end)
        if didItemMove(item, slotsApi, sourceSlotRef, bp) then
            if not loggedFirstSeamless then
                loggedFirstSeamless = true
                log("Seamless routing placed item via BackpackRail.StorageChassis")
            end
            return true
        end
    end
    return false
end

local function formatRecipeText(recipe, counts)
    local parts = {}
    for _, req in ipairs(recipe) do
        if counts then
            local have = counts[string.lower(req.itemClass)] or 0
            table.insert(parts, string.format("%s %d/%d", req.label, math.min(have, req.count), req.count))
        else
            table.insert(parts, string.format("%dx %s", req.count, req.label))
        end
    end
    return table.concat(parts, ", ")
end

local function canAffordTier(bp, currentTier, targetTier, debugLog)
    local def = UPGRADES[targetTier]
    if not def then return false, {}, {} end
    local counts, itemsByClass = scanBackpackItems(bp, currentTier, debugLog)
    for _, req in ipairs(def.recipe) do
        if (counts[string.lower(req.itemClass)] or 0) < req.count then
            return false, counts, itemsByClass
        end
    end
    return true, counts, itemsByClass
end

local function printFullRoadmap(currentTier)
    log("====================================================")
    local platInfo = (getStoredPlatformState() == "stored") and ("stored: " .. getStoredPlatformInfo().label) or "empty"
    log(string.format("Save: %s | Current Backpack Tier: %d / %d | Platform: %s",
        AstroCore.getActiveSaveKey() or "(unresolved)", currentTier, MAX_TIER, platInfo))
    for t = 1, MAX_TIER do
        local def = UPGRADES[t]
        local status = (t <= currentTier) and "[UNLOCKED]" or ((t == currentTier + 1) and "[NEXT]" or "[LOCKED]")
        log(string.format("  %s %s (%s) -> %s", status, def.title, def.planet, formatRecipeText(def.recipe)))
    end
    log("Controls: F7 = Check Status/Recipe | F8 = Upgrade Backpack | F9 = Deploy/Store any Platform (S-XL)")
    log("====================================================")
end

local function showStatus(includeHint, debugScan)
    if not AstroCore.isGameplayWorld() then return end
    local tier = getCurrentTier()
    printFullRoadmap(tier)
    if AstroCore.isCreativeMode() then
        showToast("Creative Mode: Full backpack + F9 Platform unlocked (26S+6M+2L+1XL)")
        return
    end
    if tier >= MAX_TIER then
        showToast(string.format("Backpack MAXED (%d/%d: 26S+6M+2L+1XL | Platform: %s)", tier, MAX_TIER, getStoredPlatformState()))
        return
    end
    local nextTier = tier + 1
    local def = UPGRADES[nextTier]
    local ready, counts = canAffordTier(AstroCore.getPlayerBackpack(), tier, nextTier, debugScan)
    if ready then
        showToast(string.format("UPGRADE READY! Press F8: %s", def.title))
    else
        local suffix = includeHint and " | F8: Upgrade, F7: Check" or " | F8: Upgrade"
        showToast(string.format("T%d->T%d (%s): %s%s", tier, nextTier, def.title, formatRecipeText(def.recipe, counts), suffix))
    end
end

local function tryUpgrade()
    if not AstroCore.isGameplayWorld() then return end
    local tier = getCurrentTier()
    if AstroCore.isCreativeMode() then
        showToast("Creative Mode: Full backpack already unlocked!")
        return
    end
    if tier >= MAX_TIER then
        showToast("Backpack MAXED (26S + 6M + 2L + 1XL)!")
        return
    end
    local bp = AstroCore.getPlayerBackpack()
    if not bp then
        log("Could not find player backpack.")
        return
    end

    local nextTier = tier + 1
    local def = UPGRADES[nextTier]
    local ready, counts, itemsByClass = canAffordTier(bp, tier, nextTier, true)
    if not ready then
        showToast(string.format("Need %s: %s", def.title, formatRecipeText(def.recipe, counts)), "play_sym_failed")
        printFullRoadmap(tier)
        return
    end

    local toConsume = {}
    for _, req in ipairs(def.recipe) do
        local list = itemsByClass[string.lower(req.itemClass)]
        if not list or #list < req.count then
            showToast(string.format("Need %s: %s", def.title, formatRecipeText(def.recipe, counts)), "play_sym_failed")
            return
        end
        for i = 1, req.count do
            local entry = list[i]
            if not entry or not entry.item or not entry.item:IsValid() then
                showToast("Ingredient moved — try F8 again!", "play_sym_failed")
                return
            end
            table.insert(toConsume, entry.item)
        end
    end

    for _, item in ipairs(toConsume) do
        if item and item:IsValid() then
            pcall(function() item:ReleaseFromSlot(false, false, false) end)
            pcall(function() item:K2_DestroyActor() end)
        end
    end

    setCurrentTier(nextTier)
    applyTierToAll(false)

    if nextTier == PLATFORM_UNLOCK_TIER then
        showToast(string.format("UNLOCKED %s! Press F9 near any platform to store/deploy!", def.title))
    elseif nextTier < MAX_TIER then
        showToast(string.format("UNLOCKED %s! Next: %s", def.title, formatRecipeText(UPGRADES[nextTier + 1].recipe)))
    else
        showToast(string.format("UNLOCKED %s! Backpack MAXED!", def.title))
    end
    printFullRoadmap(nextTier)
end

--------------------------------------------------------------------------------
-- 4. Pocket-Base Platform Storage (Powered by AstroCore + AstroSlotExt v2.0.0)
--------------------------------------------------------------------------------

local function isStorablePlatformClass(clsPath, clsName)
    if not clsPath or not clsName then return false end
    local lowPath = string.lower(clsPath)
    local lowName = string.lower(clsName)
    if lowName == "platform_base_c" then return false end
    if string.find(lowName, "printer", 1, true) ~= nil then return false end
    if string.find(lowName, "broken", 1, true) ~= nil then return false end
    if string.find(lowPath, "/slots/pads/", 1, true) ~= nil then return true end
    if string.find(lowName, "platform", 1, true) ~= nil then return true end
    if string.find(lowName, "platfrom", 1, true) ~= nil then return true end
    if string.find(lowName, "breadboard", 1, true) ~= nil then return true end
    return false
end

local function findNearestPlatform(pawn, maxDist)
    local okL, pLoc = pcall(function() return pawn:K2_GetActorLocation() end)
    if not okL or not pLoc then return nil, nil, nil end

    local best, bestInfo, bestDist = nil, nil, maxDist
    local seen = {}

    local function scanClass(baseClassName)
        local list = FindAllOf(baseClassName)
        if not list then return end
        for _, plat in ipairs(list) do
            if plat and plat:IsValid() then
                local okA, addr = pcall(function() return plat:GetAddress() end)
                if not okA or not addr or not seen[addr] then
                    if okA and addr then seen[addr] = true end
                    local okPL, loc = pcall(function() return plat:K2_GetActorLocation() end)
                    if okPL and loc ~= nil then
                        local dx, dy, dz = loc.X - pLoc.X, loc.Y - pLoc.Y, loc.Z - pLoc.Z
                        local dist = math.sqrt(dx * dx + dy * dy + dz * dz)
                        if dist <= bestDist then
                            local clsPath, clsName = AstroCore.extractClassPath(plat)
                            if isStorablePlatformClass(clsPath, clsName) then
                                best = plat
                                bestInfo = { path = clsPath, className = clsName, label = DEFAULT_PLATFORM_LABEL }
                                bestDist = dist
                            end
                        end
                    end
                end
            end
        end
    end

    for _, cls in ipairs({
        "Breadboard_BASE_C", "Breadboard_T2_C", "Breadboard_T2_Starter_C", "Platform_BASE_C",
        "Platform_Standard_T1x64_C", "Platform_Arch_t1x6_C", "Platform_Ring_t1x6_p2_C", "Platform_Ring_t1x6_p4_C",
        "Platform_Standard_T2x1_P3_BP_C", "Platform_Standard_T2x1_P4_C", "Platform_Standard_T2x1x2_P4_C",
        "Platform_Standard_T2x10_P4_C", "Platform_Long_T2x2_P6_BP_C", "Platform_Net_T2x6_T1x1_P4_BP_C",
        "Platform_Tall_T2x1_T1x4_P3_BP_C", "Platform_T_T2x2_BP_C",
        "Platform_Arch_t2x3_t1x3_p2_C", "Platform_Ring_t2x3_t1x3_p3_C", "Platform_Ring_t2x6_t1x6_p3_C",
        "Breadboard_T3_C", "Platform_Standard_T3x1_P4_C", "Platform_Standard_T3x1x2_P4_C",
        "Platform_Standard_T3x1_T1x20_P4_C", "Platform_Long_T3x1_T2x2_P4_BP_C",
        "platform_curve_t3x2_t2x1_p4_BP_C", "Platfrom_Curve_T3x1_P4_C", "Platform_T_T3x2_BP_C",
        "Platform_Standard_T4x1_P8_C", "Platform_Standard_T4x1_T3x2_P4_C",
        "PhysicalItem",
    }) do
        scanClass(cls)
    end
    return best, bestInfo, bestDist
end

local function getRequiredTierForPlatform(clsPath, clsName)
    local low = string.lower((clsName or "") .. " " .. (clsPath or ""))
    if string.find(low, "t4", 1, true) ~= nil or string.find(low, "extralarge", 1, true) ~= nil or string.find(low, "extra_large", 1, true) ~= nil then
        return 5, "XL"
    end
    if string.find(low, "t3", 1, true) ~= nil or string.find(low, "large", 1, true) ~= nil then
        return 4, "Large"
    end
    return PLATFORM_UNLOCK_TIER, "S/M"
end

local function deployStoredPlatform(pawn)
    if deployInProgress then
        showToast("Platform deploy already in progress...", "play_sym_failed")
        return false
    end

    local world = AstroCore.getWorld()
    local spawn = AstroCore.getPlanetarySpawnTransform(pawn, 350.0, 60.0)
    if not (world and spawn) then
        showToast("Could not resolve world/spawn transform", "play_sym_failed")
        return false
    end

    local saveKey = AstroCore.getActiveSaveKey()
    local info = getStoredPlatformInfo()
    local snapPath = saveKey and getSnapshotPath(saveKey) or nil
    local nodes, recovered = {}, false

    if snapPath then
        nodes, recovered = AstroCore.loadTreeFromFile(snapPath, "bp_snap_" .. saveKey)
        if recovered then
            log("Recovered snapshot from .bak backup for save: " .. tostring(saveKey))
        end
    end

    if not nodes or #nodes == 0 then
        nodes = { { id = "1", parentId = "0", slotName = "root", path = info.path, meta = {} } }
    end

    local childCount = math.max(0, #nodes - 1)
    deployInProgress = true
    if childCount > 0 then
        showToast(string.format("Deploying %s (%d items, up to 6 layers)...", info.label, childCount))
    end

    local root = AstroCore.restoreTree(world, nodes, spawn.loc, spawn.rot, {
        upVec = spawn.up,
        rootDelayMs = 450,
        stepDelayMs = 550,
        layerDelayMs = 120,
        chunkSize = 12,
        chunkDelayMs = 16,
        verifyDelayMs = 450,
        animateTopLevel = true,
        onComplete = function(_, restoredCount, attachedOk, totalAttach)
            deployInProgress = false
            if snapPath and saveKey then
                AstroCore.deleteTreeFile(snapPath, "bp_snap_" .. saveKey)
            end
            setStoredPlatformState("empty")
            log(string.format("Platform deploy verify: %d/%d attached (restored=%d)",
                tonumber(attachedOk or 0), tonumber(totalAttach or 0), tonumber(restoredCount or 0)))
            if restoredCount > 0 then
                showToast(string.format("Deployed %s with %d item(s)! (Platform: empty)", info.label, restoredCount))
            else
                showToast(string.format("Deployed %s! (Platform: empty) | F9 near any platform to store", info.label))
            end
        end,
        onCancel = function()
            deployInProgress = false
            log("Deploy cancelled mid-flight (world changed); snapshot preserved safely on disk.")
        end,
    })

    if not root then
        deployInProgress = false
        showToast("Failed to spawn " .. info.label, "play_sym_failed")
        return false
    end
    return true
end

local function togglePlatformStorage()
    if not AstroCore.isGameplayWorld() then return end
    local curTier = getCurrentTier()
    local pawn = AstroCore.getPlayerPawn()
    if not pawn then return end

    if getStoredPlatformState() == "stored" then
        if curTier < PLATFORM_UNLOCK_TIER then
            showToast("Platform storage is from Tier 3 (1x Steel, 1x Diamond, 1x EXO Chip)!", "play_sym_failed")
            return
        end
        deployStoredPlatform(pawn)
        return
    end

    local plat, info = findNearestPlatform(pawn, PLATFORM_STORE_RADIUS)
    if not plat or not info then
        if curTier < PLATFORM_UNLOCK_TIER then
            showToast("Platform storage is from Tier 3 (S/M), Tier 4 (Large), Tier 5 (XL)!", "play_sym_failed")
        else
            showToast("No platform nearby! (Platform: empty)", "play_sym_failed")
        end
        return
    end

    local reqTier, sizeLabel = getRequiredTierForPlatform(info.path, info.className)
    if curTier < reqTier then
        local msg
        if reqTier == 5 then
            msg = "XL platforms are from Tier 5 (1x Nanocarbon Alloy, 1x EXO Chip)!"
        elseif reqTier == 4 then
            msg = "Large platforms are from Tier 4 (1x Graphene, 1x Diamond, 1x EXO Chip)!"
        else
            msg = "Small/Medium platforms are from Tier 3 (1x Steel, 1x Diamond, 1x EXO Chip)!"
        end
        showToast(msg, "play_sym_failed")
        log(string.format("F9 blocked: %s platform (%s) requires Tier %d (current Tier %d)", sizeLabel, tostring(info.className), reqTier, curTier))
        return
    end

    local nodes, actorsBottomUp = AstroCore.captureTree(plat, { maxDepth = 6 })
    local valid, valErr = AstroCore.validateTree(nodes)
    if not valid then
        log("ERROR: Pre-storage check FAILED (" .. tostring(valErr) .. ") — aborting store so nothing is lost!")
        showToast("Store aborted: " .. tostring(valErr), "play_sym_failed")
        return
    end

    if AstroCore.isPlayerSeatedOnTree(pawn, actorsBottomUp) then
        showToast("Exit seat on platform before storing with F9!", "play_sym_failed")
        return
    end

    local saveKey = AstroCore.getActiveSaveKey()
    if not saveKey then
        showToast("Could not resolve save name!", "play_sym_failed")
        return
    end

    -- Atomic CRC32 save to disk BEFORE destroying a single actor!
    local snapPath = getSnapshotPath(saveKey)
    local okSave, crcHex, totalBytes = AstroCore.saveTreeToFile(snapPath, nodes, "bp_snap_" .. saveKey)
    if not okSave then
        log("ERROR: Failed to commit snapshot to " .. snapPath .. " — aborting store so nothing is lost!")
        showToast("Store aborted: disk write failed!", "play_sym_failed")
        return
    end

    log(string.format("Stored [%s]: %d node(s), %d bytes, CRC32=%s -> %s",
        tostring(info.className), #nodes, tonumber(totalBytes or 0), tostring(crcHex or "lua"), snapPath))
    for _, n in ipairs(nodes) do
        log(string.format("  Capture[%s] parent=%s slot='%s' sidx=%s cls=%s",
            tostring(n.id), tostring(n.parentId), tostring(n.slotName),
            tostring(n.meta and n.meta.sidx), tostring(n.path:match("%.([^%.]+)$") or n.path)))
    end

    setStoredPlatformState("stored", info.path)
    AstroCore.destroyTreeCleanly(actorsBottomUp)

    local itemCount = #nodes - 1
    if itemCount > 0 then
        showToast(string.format("Stored %s with %d item(s)! (Platform: stored)", info.label, itemCount))
    else
        showToast(string.format("Stored %s! (Platform: stored) | F9 to deploy", info.label))
    end
end

--------------------------------------------------------------------------------
-- 5. Hooks, Keybinds, Console Commands & Self-Test
--------------------------------------------------------------------------------

AstroCore.mkdir(SNAPSHOTS_DIR)
loadSaveDb()
loadDiscoveryDb()
loadPlatformDb()
migrateLegacySnapshots()

local actorSweepScheduled = false
local discoverySweepScheduled = false
local lastStatusToastTime = 0
local backpackCrackedHooked = false
local miningHooked = false
local quickClickHooked = false
local pendingQuickClickItem = nil

local function scheduleApplySweep()
    if actorSweepScheduled then return end
    actorSweepScheduled = true
    ExecuteWithDelay(1000, function()
        ExecuteInGameThread(function()
            actorSweepScheduled = false
            if AstroCore.isGameplayWorld() then applyTierToAll(false) end
        end)
    end)
end

local function scheduleDiscoverySweep()
    if discoverySweepScheduled then return end
    discoverySweepScheduled = true
    ExecuteWithDelay(1500, function()
        ExecuteInGameThread(function()
            discoverySweepScheduled = false
            if AstroCore.isGameplayWorld() then applyDiscoveryAll(false) end
        end)
    end)
end

local function ensureMiningHook()
    if miningHooked then return end
    local ok = pcall(function()
        RegisterHook("/Game/Components_Small/SmallDeform.SmallDeform_C:CLIENT Ping Symbol", function(selfParam, _, succeededParam)
            local okSelf, deformTool = pcall(function() return selfParam:get() end)
            if not okSelf or not deformTool or not deformTool:IsValid() then return end
            local okSucc, succeeded = pcall(function() return succeededParam:get() end)
            if not okSucc or succeeded == true then return end
            local tier = getCurrentTier()
            if tier <= 0 then return end
            local okRef, resSlotRef = pcall(function() return deformTool["Resource Slot"] end)
            if not okRef or resSlotRef == nil then return end
            local slotsApi = AstroCore.getSlotsStatics(nil)
            if not slotsApi or not slotsApi:IsValid() then return end
            local okItem, rawItem = pcall(function() return slotsApi:GetSlotPrimaryItem(resSlotRef) end)
            local item = okItem and AstroCore.unwrap(rawItem) or nil
            if not item then return end
            local bp = AstroCore.getPlayerBackpack()
            if bp and placeItemIntoBackpackSeamless(bp, tier, item, resSlotRef) then
                pcall(function() succeededParam:set(true) end)
            end
        end)
    end)
    if ok then
        miningHooked = true
        log("Hooked SmallDeform_C:CLIENT Ping Symbol for seamless M/L/XL + storage mining")
    end
end

local function ensureQuickClickHook()
    if quickClickHooked then return end
    local ok = pcall(function()
        RegisterHook(
            "/Game/Character/DesignAstro.DesignAstro_C:QuickItemClick",
            function(_, itemParam)
                pendingQuickClickItem = nil
                local tier = getCurrentTier()
                if tier <= 0 then return end
                local okItem, rawItem = pcall(function() return itemParam:get() end)
                local item = okItem and AstroCore.unwrap(rawItem) or nil
                if not item then return end
                local bp = AstroCore.getPlayerBackpack()
                if not bp or isItemOnBackpackTree(bp, item) then return end
                pendingQuickClickItem = item
            end,
            function(_, _, retParam)
                local item = pendingQuickClickItem
                pendingQuickClickItem = nil
                if not item or not item:IsValid() then return end
                if retParam ~= nil then
                    local okRet, retVal = pcall(function() return retParam:get() end)
                    if okRet and retVal == true then return end
                end
                local okP, parent = pcall(function() return AstroCore.unwrap(item:GetAttachParentActor()) end)
                if okP and parent then return end
                local bp = AstroCore.getPlayerBackpack()
                local tier = getCurrentTier()
                if bp and tier > 0 and placeItemIntoBackpackSeamless(bp, tier, item, nil) then
                    if retParam ~= nil then pcall(function() retParam:set(true) end) end
                end
            end
        )
    end)
    if ok then
        quickClickHooked = true
        log("Hooked DesignAstro_C:QuickItemClick for seamless M/L/XL + storage quick-click")
    end
end

local function ensureBackpackCrackedHook()
    if backpackCrackedHooked then return end
    local ok = pcall(function()
        RegisterHook("/Game/Items/BackpackRail.BackpackRail_C:Backpack Cracked", function(self)
            local okSelf, bp = pcall(function() return self:get() end)
            if not okSelf or not bp or not bp:IsValid() then return end
            local tier = getCurrentTier()
            applyTierToActor(bp, false, tier)
            enableBackpackPowerGenerators(bp, tier)
            if tier < MAX_TIER and AstroCore.isGameplayWorld() then
                local now = os.clock()
                local nextTier = tier + 1
                if canAffordTier(bp, tier, nextTier, false) and (now - lastReadyToastTime) > 10.0 then
                    lastReadyToastTime = now
                    showToast(string.format("UPGRADE READY! Press F8: %s", UPGRADES[nextTier].title))
                end
            end
        end)
    end)
    if ok then
        backpackCrackedHooked = true
        log("Hooked BackpackRail_C:Backpack Cracked")
    end
end

NotifyOnNewObject("/Game/Items/BackpackRail.BackpackRail_C", function(_)
    ensureBackpackCrackedHook()
    scheduleApplySweep()
end)
NotifyOnNewObject("/Game/Character/AstroCorpse.AstroCorpse_C", function(_) scheduleApplySweep() end)
NotifyOnNewObject("/Game/Character/AstroCorpse_Discovery.AstroCorpse_Discovery_C", function(_) scheduleDiscoverySweep() end)
NotifyOnNewObject("/Game/Components_Small/SmallDeform.SmallDeform_C", function(_) ensureMiningHook() end)
NotifyOnNewObject("/Game/Character/DesignAstro.DesignAstro_C", function(_) ensureQuickClickHook() end)

RegisterHook("/Script/Engine.PlayerController:ClientRestart", function()
    processedDiscoveries = {}
    deployInProgress = false
    scheduleApplySweep()
    scheduleDiscoverySweep()
    ExecuteWithDelay(3500, function()
        ExecuteInGameThread(function()
            if AstroCore.isGameplayWorld() then
                ensureBackpackCrackedHook()
                ensureMiningHook()
                ensureQuickClickHook()
                local now = os.clock()
                if (now - lastStatusToastTime) > 10.0 then
                    lastStatusToastTime = now
                    showStatus(true, false)
                end
            end
        end)
    end)
end)

local function cheatSetTier(targetTier)
    if not AstroCore.isGameplayWorld() then return end
    local t = tonumber(targetTier)
    if not t then
        showToast("Usage: bp_tier <0-5> (or Shift+F8 / Shift+F7)", "play_sym_failed")
        return
    end
    t = math.max(0, math.min(MAX_TIER, math.floor(t)))
    setCurrentTier(t)
    applyTierToAll(false)
    local label = (t == 0) and "Tier 0: 8S (vanilla)" or UPGRADES[t].title
    showToast(string.format("SET %s (Tier %d/%d)", label, t, MAX_TIER))
    printFullRoadmap(t)
end

RegisterKeyBind(KEY_STATUS, function() ExecuteInGameThread(function() showStatus(false, true) end) end)
RegisterKeyBind(KEY_UPGRADE, function() ExecuteInGameThread(function() tryUpgrade() end) end)
RegisterKeyBind(KEY_PLATFORM, function() ExecuteInGameThread(function() togglePlatformStorage() end) end)
RegisterKeyBind(KEY_UPGRADE, { ModifierKey.SHIFT }, function() ExecuteInGameThread(function() cheatSetTier(getCurrentTier() + 1) end) end)
RegisterKeyBind(KEY_STATUS,  { ModifierKey.SHIFT }, function() ExecuteInGameThread(function() cheatSetTier(getCurrentTier() - 1) end) end)

RegisterConsoleCommandHandler("bp_tier", function(_, Parameters, Ar)
    local arg = Parameters and Parameters[1] or nil
    ExecuteInGameThread(function() cheatSetTier(arg) end)
    if Ar and Ar.Log then pcall(function() Ar:Log("[BackpackProgression] Setting tier to " .. tostring(arg)) end) end
    return true
end)

RegisterConsoleCommandHandler("bp_platform", function(_, Parameters, Ar)
    local arg = Parameters and Parameters[1] and string.lower(tostring(Parameters[1])) or nil
    ExecuteInGameThread(function()
        if arg == "stored" or arg == "empty" then
            setStoredPlatformState(arg)
            showToast("Platform state set to: " .. arg)
        else
            showToast("Usage: bp_platform <stored|empty>", "play_sym_failed")
        end
    end)
    if Ar and Ar.Log then pcall(function() Ar:Log("[BackpackProgression] Platform state -> " .. tostring(arg)) end) end
    return true
end)

RegisterConsoleCommandHandler("bp_selftest", function(_, _, Ar)
    ExecuteInGameThread(function()
        local p, f = AstroCore.runSelfTest()
        local curTier = getCurrentTier()
        local pState = getStoredPlatformState()
        log(string.format("[BP SelfTest] AstroCore=%d/%d | Tier=%d/%d | Platform=%s | NativeStore=%s",
            p, p + f, curTier, MAX_TIER, tostring(pState), tostring(AstroCore.hasNativeStore())))
    end)
    if Ar and Ar.Log then pcall(function() Ar:Log("[BackpackProgression] Running v" .. MOD_VERSION .. " SelfTest...") end) end
    return true
end)

log(string.format("Loaded v%s (Powered by AstroCore v%s + AstroSlotExt v%s, nativeStore=%s)! F7: Status | F8: Upgrade | F9: 6-Layer Pocket-Base | 'bp_selftest' | 'bp_tier <0-5>'.",
    MOD_VERSION, tostring(AstroCore.VERSION), tostring(AstroCore.getNativeVersion() or "fallback"), tostring(AstroCore.hasNativeStore())))
