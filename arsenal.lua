-- HD2-Addon: mods/hfe/arsenal
-- Lua 5.1. No native bindings. The builder inserts only display metadata.
local groups = --CATALOG--
local sr = stingray
local app, world, gui, kb = sr.Application, sr.World, sr.Gui, sr.Keyboard
local opened, pinned, compact, dirty = false, false, false, true
local group, index, profile = 1, 1, 1
local plans = {{},{},{}}
local handle, owner, lastW, lastH
local elapsed, running, lastTime = 0, false, -1
local status = "Planning only  /  Equip gear manually"
local path = os.getenv("APPDATA")
if path then path = path .. "\\Arrowhead\\Helldivers2\\hfe_arsenal_v1.txt" end

local function restore()
    if not path then return end
    local f = io.open(path, "r")
    if not f then return end
    for line in f:lines() do
        local slot, category, name = line:match("^([123])|(%u+)|(.+)$")
        if slot then
            for g, section in ipairs(groups) do
                if section[1] == category then
                    for _, item in ipairs(section[2]) do
                        if item[1] == name then plans[tonumber(slot)][g] = name end
                    end
                end
            end
        end
    end
    f:close()
end
pcall(restore)

local function save()
    local f = assert(io.open(path, "w"))
    for slot, plan in ipairs(plans) do
        for g, section in ipairs(groups) do
            if plan[g] then assert(f:write(slot,"|",section[1],"|",plan[g],"\n")) end
        end
    end
    assert(f:close())
end

local buttons = {}
local function pressed(name)
    if buttons[name] == nil then
        local ok, id = pcall(kb.button_id, name)
        buttons[name] = ok and id or false
    end
    return buttons[name] and kb.pressed(buttons[name])
end

local query, searching = "", false
local function findNext(skip)
    local g, i = group, index
    local function advance()
        i = i + 1
        if i > #groups[g][2] then g, i = g % #groups + 1, 1 end
    end
    if skip then advance() end
    local firstG, firstI = g, i
    repeat
        local item = groups[g][2][i]
        if (item[1].." "..item[2]):lower():find(query,1,true) then
            group, index = g, i
            return true
        end
        advance()
    until g == firstG and i == firstI
    return false
end

local function input()
    if pressed("f7") then opened = not opened; dirty = true; return end
    if not opened then return end
    if pressed("f9") then
        searching, query, dirty = not searching, "", true
        status = "Planning only  /  Equip gear manually"
        return
    end
    if searching then
        local before = query
        if pressed("enter") or pressed("return") then
            searching, dirty = false, true
            status = "Planning only  /  Equip gear manually"
            return
        elseif pressed("backspace") then query = query:sub(1,-2)
        elseif pressed("space") then query = query.." "
        else
            for c in ("abcdefghijklmnopqrstuvwxyz0123456789"):gmatch(".") do
                if pressed(c) then query = query..c; break end
            end
        end
        query = query:sub(1,24)
        local nextHit = pressed("down")
        if before ~= query or nextHit then
            dirty = true
            status = findNext(nextHit) and "Match" or "No match"
        end
        return
    end
    local items = groups[group][2]
    if pressed("left") or pressed("right") then
        group = (group - 1 + (pressed("right") and 1 or -1)) % #groups + 1
        index = 1
    elseif pressed("up") then index = (index - 2) % #items + 1
    elseif pressed("down") then index = index % #items + 1
    elseif pressed("page up") then index = math.max(1,index-7)
    elseif pressed("page down") then index = math.min(#items,index+7)
    elseif pressed("f2") then profile = profile % 3 + 1
    elseif pressed("f3") then pinned = not pinned
    elseif pressed("f4") then compact = not compact
    elseif pressed("f5") then running = not running
    elseif pressed("f6") then elapsed = 0; running = false
    elseif pressed("enter") or pressed("return") then
        local name = items[index][1]
        if plans[profile][group] == name then plans[profile][group] = nil
        else plans[profile][group] = name end
        status = pcall(save) and "Plan saved locally  /  Equip gear manually" or "Session only  /  Unable to save plan"
    else return end
    dirty = true
end

local function discard(live)
    if handle and live then pcall(world.destroy_gui,owner,handle) end
    handle, owner = nil, nil
end

local font = "core/performance_hud/debug"
local function draw()
    if not opened and not pinned and not handle then return end
    local main, target, live = app.main_world(), nil, false
    for _, w in ipairs(app.worlds()) do
        if w == owner then live = true end
        if w ~= main and not target then target = w end
    end
    if handle and not live then discard(false) end
    if not opened and not pinned then discard(live); return end
    local w, h = gui.resolution()
    if live and owner ~= main and not dirty and lastW == w and lastH == h then return end
    discard(live)
    if not target then return end
    owner, handle = target, world.create_screen_gui(target,"scale",1,1)
    if not handle then return end
    lastW, lastH = w, h
    local scale = math.min(w/1920,h/1080) * (compact and 0.82 or 1)
    local x, y = 44*scale, h-70*scale
    local function box(a,b,width,height,c)
        gui.rect(handle,sr.Vector3(x+a*scale,y-(b+height)*scale,80),
                 sr.Vector2(width*scale,height*scale),c)
    end
    local white, muted = sr.Color(255,248,246,243), sr.Color(255,182,190,205)
    local red, dark = sr.Color(255,228,61,58), sr.Color(239,16,18,23)
    local function label(a,b,text,color,size)
        gui.text(handle,text,font,(size or 20)*scale,font,
                 sr.Vector3(x+a*scale,y-b*scale,90),color or white)
    end
    local clock = string.format("%02d:%02d",math.floor(elapsed/60),math.floor(elapsed)%60)
    local plan = plans[profile]
    box(0,0,opened and 1120 or 550,opened and 622 or 378,dark)
    box(0,0,6,opened and 622 or 378,red)
    label(24,42,"HFE  /  ARSENAL",red,29)
    label(320,40,clock .. (running and "  RUN" or "  STOP"),white,22)
    local col = opened and 584 or 24
    label(col,89,"LOADOUT  0"..profile,red,22)
    for g, section in ipairs(groups) do
        label(col,96+g*26,section[1],muted,16)
        label(col+137,96+g*26,(plan[g] or "-"):sub(1,33),white,17)
    end
    if opened then
        local title, items = groups[group][1], groups[group][2]
        label(24,89,title.."    "..index.." / "..#items,white,22)
        local first = math.max(1,math.min(index-3,#items-6))
        for i=first,math.min(#items,first+6) do
            local line = 130+(i-first)*36
            if index==i then box(18,line-25,536,33,sr.Color(255,142,34,39)) end
            label(28,line,(items[i][1]==plan[group] and "+ " or "  ")..items[i][1]:sub(1,42),white,19)
        end
        label(24,383,items[index][1]:sub(1,56).."  "..items[index][2]:sub(1,26),white,20)
        label(24,414,"HFE reference   "..items[index][3]:sub(1,79),muted,17)
        label(24,459,searching and ("Search: "..query.."  /  "..status.."  /  Down next, Enter exit") or status,red,19)
        label(24,505,"Left/Right  Category     Up/Down  Item     PgUp/PgDn  Scroll     Enter  Pick/Clear",white,18)
        label(24,546,"F2  Plan     F3  Pin HUD: "..(pinned and "ON" or "OFF").."     F4  Scale     F5  Start/Pause     F6  Reset clock",white,18)
        label(24,590,"F7  Close   /   F9  Search   /   HFE 0.9.5 catalog     /     Game input stays active",muted,17)
    end
    dirty = false
end

local previous = update
local function tick(dt)
    input()
    if running then elapsed = elapsed + math.max(0,tonumber(dt) or 0) end
    if math.floor(elapsed) ~= lastTime then lastTime = math.floor(elapsed); dirty = true end
    draw()
end
local enabled = true
update = function(dt,...)
    if enabled then
        local ok, err = pcall(tick,dt)
        if not ok then
            enabled = false
            pcall(function()
                for _, w in ipairs(app.worlds()) do if w == owner then discard(true) end end
            end)
            pcall(print,"HFE Arsenal stopped: "..tostring(err))
        end
    end
    if previous then return previous(dt,...) end
end
