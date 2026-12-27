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

-- Reticles are selected manually. Never infer which weapon is equipped.
local definitions = {
    {label="Style",choices={"Cross","Dot","Cross + dot","Corners"},default=3},
    {label="Colour",choices={"White","Crimson","Lime","Cyan","Amber"},default=1},
    {label="Arm length",min=2,max=30,default=10},
    {label="Centre gap",min=0,max=25,default=5},
    {label="Thickness",min=1,max=6,default=2},
    {label="Opacity (%)",min=10,max=100,step=5,default=95},
    {label="Horizontal offset",min=-80,max=80,default=0},
    {label="Vertical offset",min=-80,max=80,default=0}
}
local function clamp(v,a,b) return math.min(b,math.max(a,v)) end
local function defaults()
    local t={}
    for i,o in ipairs(definitions) do t[i]=o.default end
    return t
end
local reticles, active = {}, nil
local config = path and path:gsub("v1.txt$","reticles_v1.txt")
local function readStyles()
    local file=assert(io.open(config,"r"))
    for line in file:lines() do
        local key,values=line:match("^(%d+:%d+)|(.+)$")
        if key then
            local row=defaults()
            local n=0
            for value in values:gmatch("[^,]+") do
                n=n+1
                local o=definitions[n]
                if o and tonumber(value) then
                    row[n]=clamp(math.floor(tonumber(value)),o.min or 1,o.max or #o.choices)
                end
            end
            reticles[key]=row
        elseif line:match("^active=") then active=line:match("^active=(%d+:%d+)$") end
    end
    file:close()
    if not reticles[active] then active=nil end
end
if config then pcall(readStyles) end
local function saveStyles()
    local file=assert(io.open(config,"w"))
    assert(file:write("active="..(active or "").."\n"))
    for key,t in pairs(reticles) do assert(file:write(key.."|"..table.concat(t,",").."\n")) end
    assert(file:close())
end

local mode, focused, field, modIndex = 1,false,1,1
local tabs={"Reticles","Mod options","Loadout plans"}
local mods, hits = {}, {}
local pending, target = {}, nil
local function key() return group..":"..index end
local function rows()
    if mode==1 then return definitions end
    if mode==2 and mods[modIndex] then return mods[modIndex][2] end
    return {}
end
local function current(i)
    if mode==1 then return (reticles[key()] or defaults())[i] end
    return HFEOptions.get(rows()[i].id)
end
local function value(i)
    if pending[i] then return pending[i].value end
    return current(i)
end
local function formatted(o,v)
    if o.kind=="key" and v=="" then return "Unbound" end
    if o.choices then return tostring(o.choices[v] or "?") end
    if o.kind=="toggle" then return v and "On" or "Off" end
    return tostring(v)
end
local function count()
    local n=target~=nil and 1 or 0
    for _ in pairs(pending) do n=n+1 end
    return n
end
local function clear()
    pending,target={},nil
    status="Edits discarded"
    dirty=true
end
local function canLeave()
    if count()==0 then return true end
    status="Apply or discard pending edits first"
    dirty=true
    return false
end
local function change(i,d)
    local o=rows()[i]
    if not o then return end
    focused,field,dirty=true,i,true
    local v=value(i)
    if d==0 then v=o.default
    elseif o.kind=="key" then
        local keys={""}
        for c in ("abcdefghijklmnopqrstuvwxyz0123456789"):gmatch(".") do keys[#keys+1]=c end
        for n=1,12 do if n~=7 then keys[#keys+1]="f"..n end end
        local at=1
        for n,k in ipairs(keys) do if k==v then at=n end end
        v=keys[(at-1+d)%#keys+1]
    elseif o.kind=="toggle" then v=not v
    elseif o.choices then v=(v-1+d)%#o.choices+1
    else
        v=clamp(v+d*(o.step or 1),o.min,o.max)
        v=tonumber(string.format("%."..(o.decimals or 0).."f",v))
    end
    local original=current(i)
    if pending[i] then original=pending[i].original end
    if v==original then pending[i]=nil else pending[i]={original=original,value=v} end
    status="Yellow values are pending"
end
--TOOLS--
local function toggle()
    if mode~=1 then return end
    if target~=nil then target=nil else target=active==nil end
    dirty=true
    status="Apply to update the centre overlay"
end
local function apply()
    dirty=true
    if mode==1 then
        if target==false and active~=key() and count()==1 then
            active,target=nil,nil
            status=pcall(saveStyles) and "Reticle off" or "Session only. Save failed."
            return
        end
        local t=defaults()
        for i=1,#definitions do t[i]=value(i) end
        reticles[key()]=t
        if target==false then active=nil else active=key() end
        pending,target={},nil
        status=pcall(saveStyles) and (active and "Reticle active. F7 to view." or "Reticle off") or "Applied for this session only. Save failed."
    elseif mode==2 then
        local n,err=0,nil
        for i,o in ipairs(rows()) do
            local edit=pending[i]
            if edit then
                local ran,ok,why=pcall(HFEOptions.apply,o.id,edit.original,edit.value)
                if ran and ok then pending[i]=nil; n=n+1
                else err=ran and why or "Option error"; break end
            end
        end
        status=err or ("Loader accepted "..n.." settings. Timing depends on the mod.")
    end
end
local function selectMode(m)
    if not canLeave() then return end
    review=false
    mode,focused,field,searching,dirty=m,false,1,false,true
    if m==2 then
        mods=HFEOptions and HFEOptions.list() or {}
        table.sort(mods,function(a,b)
            local x,y=a[1]:match("^HFE /")~=nil,b[1]:match("^HFE /")~=nil
            if x~=y then return not x end
            return a[1]<b[1]
        end)
        modIndex=1
        status="Enter to edit   /   Insert to type   /   F9 to search all settings"
    elseif m==1 then status="Apply activates this preset. Weapon selection is manual."
    else status="Planning only  /  Equip gear manually" end
end
selectMode(HFEOptions and 2 or 1)
local function searchOptions(skip)
    if #mods==0 then return false end
    local found={}
    for m,g in ipairs(mods) do
        for i,o in ipairs(g[2]) do
            if (g[1].." "..o.label.." "..o.id):lower():find(query,1,true) then
                found[#found+1]={m,i}
            end
        end
    end
    if #found==0 then return false end
    local pick=found[1]
    if skip then
        for n,item in ipairs(found) do
            if item[1]==modIndex and item[2]==field then pick=found[n%#found+1] end
        end
    end
    modIndex,field,focused=pick[1],pick[2],true
    return true
end
local function changedWorkspace()
    if not canLeave() then return end
    selectMode(2)
    local changed={}
    for _,g in ipairs(mods) do
        local subset={}
        for _,o in ipairs(g[2]) do
            if HFEOptions.get(o.id)~=o.default then subset[#subset+1]=o end
        end
        if #subset>0 then changed[#changed+1]={g[1],subset} end
    end
    if #changed==0 then status="All registered settings at defaults"; return end
    mods=changed
    review=true
    status="Changed fields only. Select Mod options to see all settings."
end
local function nextChanged()
    local list=rows()
    for j=1,#list do
        local i=(field+j-1)%#list+1
        if pending[i] or current(i)~=list[i].default then
            field,focused,dirty=i,true,true
            status="Default: "..formatted(list[i],list[i].default).."   Current: "..formatted(list[i],current(i))
            return
        end
    end
    dirty=true; status="All fields at defaults"
end
local function selectItem(n)
    if not canLeave() then return end
    if mode==2 then modIndex=n else index=n end
    if mode==1 then status="Apply activates this preset. Weapon selection is manual." end
    focused,field,dirty=false,1,true
end
local function category(n)
    if mode==2 or not canLeave() then return end
    group=n
    selectItem(1)
end
local function mouse()
    local m=sr.Mouse
    if not m or type(sr.Vector3)~="table" then return false end
    local right=m.pressed(m.button_id("right"))
    if not right and not m.pressed(m.button_id("left")) then return false end
    local p=m.axis(m.axis_id("cursor"))
    local x,y=sr.Vector3.x(p),sr.Vector3.y(p)
    for _,r in ipairs(hits) do
        if x>=r[1] and x<=r[3] and y>=r[2] and y<=r[4] then
            if right then
                if r[6] then change(r[6],0) end
            else r[5]() end
            dirty=true
            return true
        end
    end
    return false
end
local function input()
    if pressed("f7") then
        opened,dirty,typed,searching=not opened,true,nil,false
        if opened and not setting("remember",true) and count()==0 then group,index,field,focused=1,1,1,false end
        if opened and mode==2 and count()==0 then
            local old=rows()[field]
            selectMode(2)
            if old and setting("remember",true) then
                for m,g in ipairs(mods) do
                    for i,o in ipairs(g[2]) do if o.id==old.id then modIndex,field=m,i end end
                end
            end
        end
        return
    end
    if not opened then hotkeys(); return end
    if typed then typeInput(); return end
    if not searching then
        if pressed("f4") then compact=not compact; dirty=true; return end
        if pressed("f5") then running=not running; dirty=true; return end
        if pressed("f12") then changedWorkspace(); return end
        if pressed("f11") then command(export); return end
        if mode~=3 then
            if pressed("insert") then startEdit(field); return end
            if pressed("end") then nextChanged(); return end
            if pressed("f1") then slot=slot%6+1; dirty=true; return end
            if pressed("f3") then command(preset,true); return end
            if pressed("f2") then command(preset,false); return end
            if pressed("f6") then
                for i=1,#rows() do change(i,0) end
                status="Section defaults staged"; dirty=true; return
            end
        end
        local ok,clicked=pcall(mouse)
        if ok and clicked then return end
        if pressed("tab") then selectMode(mode%3+1); return end
        if pressed("f10") then apply(); return end
        if pressed("delete") then clear(); return end
        if pressed("f8") then toggle(); return end
        if pressed("f9") and not canLeave() then return end
    end
    if pressed("f9") then
        searching, query, dirty = not searching, "", true
        focused=false
        status = mode==2 and "Search options by name or ID" or "Search equipment by name"
        return
    end
    if searching then
        local before = query
        if pressed("enter") or pressed("return") then
            searching, dirty = false, true
            status = mode==2 and "Search options by name or ID" or "Search equipment by name"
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
            local match
            if mode==2 then match=searchOptions(nextHit) else match=findNext(nextHit) end
            status=match and "Match" or "No match"
        end
        return
    end
    local enter=pressed("enter") or pressed("return")
    local delta=pressed("down") and 1 or pressed("up") and -1 or 0
    local step=pressed("right") and 1 or pressed("left") and -1 or 0
    local page=pressed("page down") and 1 or pressed("page up") and -1 or 0
    if focused then
        local n=#rows()
        if enter or pressed("backspace") then focused=false
        elseif step~=0 then change(field,step)
        elseif pressed("home") then change(field,0)
        elseif delta~=0 or page~=0 then field=clamp(field+delta+page*8,1,n)
        else return end
    elseif mode==2 then
        if #mods==0 then return end
        if enter then focused=true
        elseif delta~=0 or page~=0 then selectItem(clamp(modIndex+delta+page*7,1,#mods))
        else return end
    elseif step~=0 then category((group-1+step)%#groups+1)
    elseif delta~=0 then selectItem((index-1+delta)%#groups[group][2]+1)
    elseif page~=0 then selectItem(clamp(index+page*7,1,#groups[group][2]))
    elseif enter and mode==1 then focused=true
    elseif pressed("f2") then profile = profile % 3 + 1
    elseif pressed("f3") then pinned = not pinned
    elseif pressed("f6") then elapsed = 0; running = false
    elseif pressed("enter") or pressed("return") then
        local name = groups[group][2][index][1]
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
local hidden=false
local function draw()
    if not opened and not pinned and not active and not setting("clock",false) and not handle then return end
    local main, uiWorld, live = app.main_world(), nil, false
    for _, w in ipairs(app.worlds()) do
        if w == owner then live = true end
        if w ~= main and not uiWorld then uiWorld = w end
    end
    if handle and not live then discard(false) end
    if not opened and not pinned and not active and not setting("clock",false) then discard(live); return end
    local w, h = gui.resolution()
    if live and owner ~= main and not dirty and lastW == w and lastH == h then return end
    discard(live)
    if not uiWorld then return end
    owner, handle = uiWorld, world.create_screen_gui(uiWorld,"scale",1,1)
    if not handle then return end
    lastW, lastH = w, h
    local scale = setting("scale",100)/100 * math.min(w/1920,h/1080) * (compact and 0.82 or 1)
    local x, y = 44*scale, h-70*scale
    local function box(a,b,width,height,c)
        gui.rect(handle,sr.Vector3(x+a*scale,y-(b+height)*scale,80),
                 sr.Vector2(width*scale,height*scale),c)
    end
    local white, muted = sr.Color(255,248,246,243), sr.Color(255,182,190,205)
    local theme=({{228,61,58},{246,156,31},{59,188,243},{181,108,246}})[setting("theme",1)]
    local red,dark=sr.Color(255,unpack(theme)),sr.Color(math.floor(setting("alpha",94)*2.55),16,18,23)
    local function label(a,b,text,color,size)
        gui.text(handle,text,font,(size or 20)*scale,font,
                 sr.Vector3(x+a*scale,y-b*scale,90),color or white)
    end
    local duration=setting("timer",0)*60
    local seconds=duration>0 and math.max(0,math.ceil(duration-elapsed)) or math.floor(elapsed)
    local clock=string.format("%02d:%02d",math.floor(seconds/60),seconds%60)
    local plan = plans[profile]
    hits={}
    local function hit(a,b,width,height,fn,i)
        hits[#hits+1]={x+a*scale,y-(b+height)*scale,x+(a+width)*scale,y-b*scale,fn,i}
    end
    local yellow=sr.Color(255,255,207,72)
    local tile=sr.Color(255,38,39,46)
    local crimson=sr.Color(255,math.floor(theme[1]*0.65),math.floor(theme[2]*0.55),math.floor(theme[3]*0.65))
    local function button(a,b,width,text,fn,on,i)
        box(a,b,width,36,on and crimson or tile)
        label(a+12,b+25,text,white,18)
        hit(a,b,width,36,fn,i)
    end
    local function reticle(t,cx,cy,s)
        local rgb=({{255,255,255},{255,54,73},{139,255,45},{42,228,255},{255,190,23}})[t[2]]
        local c=sr.Color(math.floor(t[6]*255/100),unpack(rgb))
        local function stroke(a,b,l,r)
            gui.rect(handle,sr.Vector3(cx+a*s,cy+b*s,86),sr.Vector2(l*s,r*s),c)
        end
        local l,g,d=t[3],t[4],t[5]
        if t[1]==4 then
            for _,a in ipairs({-1,1}) do
                for _,b in ipairs({-1,1}) do
                    stroke(a*g+(a<0 and -l or 0),b*(g+l)-d/2,l,d)
                    stroke(a*(g+l)-d/2,b*g+(b<0 and -l or 0),d,l)
                end
            end
        elseif t[1]~=2 then
            stroke(-g-l,-d/2,l,d); stroke(g,-d/2,l,d)
            stroke(-d/2,g,d,l); stroke(-d/2,-g-l,d,l)
        end
        if t[1]==2 or t[1]==3 then stroke(-d/2,-d/2,d,d) end
    end
    if not opened then
        local corner=setting("corner",1)
        if corner%2==0 then x=w-590*scale end
        if corner>2 then y=(pinned and 420 or 100)*scale end
        if active and not hidden then
            local t=reticles[active]
            local s=math.min(w/1920,h/1080)
            reticle(t,w/2+t[7]*s,h/2+t[8]*s,s)
        end
        if setting("clock",false) and not pinned then
            if corner%2==0 then x=w-185*scale end
            box(0,0,148,56,dark)
            label(22,39,clock,seconds==0 and duration>0 and red or white,26)
        end
        if pinned then
            box(0,0,550,378,dark)
            label(24,42,"HELLFORGE",white,26)
            label(195,42,"EXPANSION",red,26)
            label(390,42,clock)
            label(24,89,"LOADOUT  0"..profile,red,22)
            for g,section in ipairs(groups) do
                label(24,96+g*26,section[1],muted,16)
                label(161,96+g*26,(plan[g] or "-"):sub(1,33),white,17)
            end
        end
        dirty=false
        return
    end
    x,y=(w-1740*scale)/2,(h+948*scale)/2
    box(0,0,1740,948,dark)
    box(0,0,1740,5,crimson)
    label(32,56,"HELLFORGE",white,31)
    label(225,56,"EXPANSION",red,31)
    label(443,55,"ARSENAL   /   0.3.0",muted,18)
    button(659,25,208,"Changed settings",changedWorkspace,review)
    label(890,52,clock..(running and "  RUN" or "  STOP"),muted,18)
    button(1100,25,165,"Plans   0"..profile,function() selectMode(3) end,mode==3)
    button(1275,25,135,"Back",function() focused=false end)
    button(1420,25,215,compact and "Scale   82%" or "Scale   100%",function() compact=not compact end)
    button(1650,25,56,"X",function() opened=false end)
    for i,title in ipairs(tabs) do button(32+(i-1)*240,91,228,title,function() selectMode(i) end,i==mode) end
    label(790,117,"Tab   Workspace",muted,18)
    label(1210,117,searching and ("Search   "..query) or mode==2 and "F9   Search mod settings" or "F9   Search equipment",muted,18)
    box(32,147,1674,2,crimson)
    local entries=mode==2 and mods or groups[group][2]
    local pos=mode==2 and modIndex or index
    label(32,193,mode==2 and "SOURCE" or "CATEGORY",red,19)
    label(315,193,mode==2 and (review and "CHANGED" or "INSTALLED MODS") or "EQUIPMENT",red,19)
    label(644,193,#entries>0 and (pos.." / "..#entries) or "0",muted,18)
    if mode==2 then label(36,245,"Lua options",white,20)
    else
        for g,section in ipairs(groups) do
            button(32,213+(g-1)*49,252,section[1],function() category(g) end,g==group)
        end
    end
    if mode~=3 then
        button(32, mode==2 and 294 or 710,252,"F1   Preset  0"..slot,function() slot=slot%6+1 end)
        local y0=mode==2 and 338 or 752
        button(32,y0,122,"F2  Load",function() command(preset,false) end)
        button(162,y0,122,"F3  Save",function() command(preset,true) end)
    end
    if mode==2 then
        button(32,400,252,"End   Changed fields",nextChanged)
        button(32,446,252,"F11   Export log",function() command(export) end)
        button(32,492,252,"F6    Reset section",function() for i=1,#rows() do change(i,0) end end)
        button(32,548,252,"Interface",function()
            if not canLeave() then return end
            selectMode(2)
            for n,g in ipairs(mods) do if g[1]=="HFE / Interface" then selectItem(n); return end end
            status="Interface not registered"
        end)
        button(32,594,252,"Camera status",function() status=cameraStatus end)
    end
    local first=math.max(1,math.min(pos-5,#entries-11))
    for i=first,math.min(#entries,first+11) do
        local title=entries[i][1]
        button(315,213+(i-first)*44,440,title:sub(1,36),function() selectItem(i) end,i==pos)
    end
    label(315,776,focused and "Enter   Return to list" or "Up / Down    PgUp / PgDn",muted,18)
    local selected=entries[pos]
    label(792,193,selected and selected[1]:sub(1,56) or "No registered settings",white,23)
    if mode==3 then
        label(795,244,"LOADOUT  0"..profile,red,20)
        for g,section in ipairs(groups) do
            label(795,250+g*38,section[1],muted,18)
            label(1010,250+g*38,(plan[g] or "-"):sub(1,55),white,18)
        end
        label(795,699,"Enter  Pick / clear    F2  Cycle plan    F3  Pin HUD",white,18)
        label(795,740,"F5  Start / pause    F6  Reset stopwatch",muted,18)
    elseif not selected then
        label(795,258,"No compatible mod has registered editable fields.",muted,20)
        label(795,302,"Enable a Lua mod that uses Mod Options Menu, then relaunch.",muted,18)
    else
        local options=rows()
        local start=math.max(1,math.min(field-3,#options-7))
        for i=start,math.min(start+7,#options) do
            local o=options[i]
            local top=215+(i-start)*54
            local v=value(i)
            local accent=pending[i] and yellow or v~=o.default and red or white
            box(790,top,405,40,focused and field==i and crimson or tile)
            label(801,top+27,o.label:sub(1,32),white,18)
            hit(790,top,405,40,function() field=i; focused=true end,i)
            button(1204,top,42,"-",function() change(i,-1) end,false,i)
            local shown=typed and field==i and (typed.."_") or formatted(o,v)
            label(1262,top+26,shown:sub(1,21),accent,18)
            hit(1248,top,265,40,function() startEdit(i) end,i)
            button(1520,top,42,"+",function() change(i,1) end,false,i)
            button(1573,top,130,"Reset",function() change(i,0) end,false,i)
        end
        if mode==1 then
            local t={}
            for i=1,#definitions do t[i]=value(i) end
            box(791,661,170,130,tile)
            reticle(t,x+876*scale,y-726*scale,math.min(1.4,58/(t[3]+t[4]+t[5]))*scale)
            local on=active~=nil
            if target~=nil then on=target end
            button(994,666,320,on and "F8   Disable overlay" or "F8   Enable overlay",toggle,on)
            label(995,742,"Manual screen overlay. Apply selects this preset.",muted,18)
            label(995,778,"F10  Apply     F7  Close to view     Home  Reset field",muted,18)
        else
            local o=options[field]
            label(795,687,o.label:sub(1,60),red,19)
            label(795,724,(o.description or "Uses the installed mod's own setting."):sub(1,74),muted,18)
            label(795,766,selected[1]=="HFE / Camera" and cameraStatus or
                ("Field "..field.." / "..#options.."     Insert  Type     Home  Reset field"),muted,18)
        end
    end
    box(32,814,1674,2,tile)
    label(34,858,status:sub(1,86),count()>0 and yellow or white,19)
    if mode~=3 and selected then
        button(1270,831,182,"Discard   Del",clear)
        button(1464,831,242,"Apply ("..count()..")   F10",apply,true)
    end
    label(34,912,"F7  Close     Enter  Edit / back     Up / Down  Select     Left / Right  Adjust     F4  Scale     Game input remains active",muted,18)
    dirty=false
end
local previous = update
local function tick(dt)
    input()
    if active and not opened and setting("hide",false) and sr.Mouse then
        local ok,v=pcall(function() return sr.Mouse.button(sr.Mouse.button_id("right")) end)
        local hide=ok and (v==true or (tonumber(v) or 0)>0.5)
        if hide~=hidden then hidden=hide; dirty=true end
    elseif hidden then hidden=false; dirty=true end
    if running then
        elapsed=elapsed+math.max(0,tonumber(dt) or 0)
        local limit=setting("timer",0)*60
        if limit>0 and elapsed>=limit then elapsed,running=limit,false; dirty=true end
    end
    if math.floor(elapsed) ~= lastTime then lastTime = math.floor(elapsed); if opened or pinned or setting("clock",false) then dirty = true end end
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
