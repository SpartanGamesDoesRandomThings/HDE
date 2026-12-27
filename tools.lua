-- Built-in settings use the same persistence and validation as other addons.
local menu=rawget(_G,"ModOptionsMenu")
local function setting(name,fallback)
    if menu then
        local v=menu.get("hfea."..name)
        if v~=nil then return v end
    end
    return fallback
end
local function option(group,name,title,default,lo,hi,step,help)
    if not menu then return end
    local spec={mod="HFE / "..group,mod_id="hfea."..group,label=title,description=help,default=default}
    if type(default)=="boolean" then spec.type="toggle"
    elseif type(lo)=="table" then spec.type="choice"; spec.choices=lo
    else spec.type="slider"; spec.min=lo; spec.max=hi; spec.step=step end
    local id="hfea."..name
    if menu.register_option(id,spec) then menu.on_change(id,function() dirty=true end) end
end
option("Interface","scale","Editor scale (%)",100,65,100,5,"F4 compact mode multiplies this scale.")
option("Interface","alpha","Panel opacity (%)",94,40,100,2,"Lower values reveal more of the game.")
option("Interface","theme","Accent",1,{"Crimson","Amber","Ice","Violet"})
option("Interface","remember","Remember list position",true)
option("Interface","clock","Show stopwatch in HUD",false)
option("Interface","timer","Countdown minutes",0,0,60,1,"Zero counts up. F5 starts or pauses. F6 resets. Local display only.")
option("Interface","corner","HUD corner",1,{"Top left","Top right","Bottom left","Bottom right"})
option("Interface","presetKey","Cycle saved reticles",1,{"Off","F1","F2","F3","F4","F5","F6"} )
option("Interface","hide","Hide reticle while aiming",false,nil,nil,nil,"Hides the overlay while holding the right mouse button.")
local cam=sr.Camera
local function cameraAvailable()
    return cam and cam.vertical_fov and cam.set_vertical_fov and world.units and sr.Unit
       and sr.Unit.num_cameras and sr.Unit.camera and sr.Unit.alive and type(render)=="function"
end
local cameraStatus="Camera API unavailable"
local function cameraNote(s)
    if cameraStatus~=s then cameraStatus=s; if opened then dirty=true end end
end
if cameraAvailable() then
    option("Camera","fovEnabled","Adjust vertical FOV",false,nil,nil,nil,"Experimental. Only during render with one camera. Off restores game control.")
    option("Camera","fov","Vertical FOV shift (degrees)",0,-15,25,1,"Adds to the game angle. Narrow scope views are left alone.")
    cameraStatus="Camera adjustment off"
    local oldRender=render
    local unit,scene,retry,failed=nil,nil,0,false
    local function begin()
        local w=app.main_world()
        if scene~=w then scene,unit,retry=w,nil,0 end
        if not w then cameraNote("Waiting for a scene"); return end
        if unit and not sr.Unit.alive(unit) then unit=nil; retry=0 end
        if retry<=0 then
            retry=120
            unit=nil
            for _,u in ipairs(world.units(w)) do
                if sr.Unit.alive(u) then
                    local n=sr.Unit.num_cameras(u)
                    if n>0 then
                        if unit or n~=1 then unit=nil; cameraNote("Multiple cameras. Paused."); return end
                        unit=u
                    end
                end
            end
            if not unit then cameraNote("Waiting for a camera") end
        else retry=retry-1 end
        if not unit then return end
        if sr.Unit.num_cameras(unit)~=1 then unit=nil; retry=0; return end
        local c=sr.Unit.camera(unit,1)
        local stock=cam.vertical_fov(c)
        if not (stock>math.rad(35) and stock<math.rad(110)) then cameraNote("Outside normal view. Paused."); return end
        local desired=clamp(stock+math.rad(setting("fov",0)),math.rad(35),math.rad(110))
        if desired==stock then cameraNote("No angle change"); return end
        cam.set_vertical_fov(c,desired)
        return c,stock,desired
    end
    local function finish(c,stock,desired)
        if scene~=app.main_world() or not sr.Unit.alive(unit) then unit=nil; return end
        local seen=cam.vertical_fov(c)
        if math.abs(seen-desired)<0.0001 then
            cam.set_vertical_fov(c,stock)
            cameraNote("FOV readback matched during render")
        else cameraNote("Game overrode FOV") end
    end
    local function results(...) return {n=select("#",...),...} end
    render=function(...)
        if failed or not setting("fovEnabled",false) then
            if not failed then cameraNote("Camera adjustment off") end
            return oldRender(...)
        end
        local ok,c,stock,desired=pcall(begin)
        if not ok then failed=true; cameraNote("Camera API error. Disabled for session.") end
        if not ok or not c then return oldRender(...) end
        local out=results(pcall(oldRender,...))
        if not pcall(finish,c,stock,desired) then failed=true; cameraNote("Camera restore failed. Restart session.") end
        if not out[1] then error(out[2],0) end
        return unpack(out,2,out.n)
    end
end

local slot,typed,review=1,nil,false
local function localFile(name)
    assert(path)
    return (path:gsub("v1.txt$",name..".txt"))
end
local function hotkeys()
    local k=setting("presetKey",1)
    if k==1 or not pressed("f"..(k-1)) then return end
    local keys={}
    for name in pairs(reticles) do keys[#keys+1]=name end
    table.sort(keys)
    if #keys==0 then return end
    local at=0
    for i,name in ipairs(keys) do if active==name then at=i end end
    active=keys[at%#keys+1]; dirty=true
end
local function stage(i,v)
    local original=current(i)
    if pending[i] then original=pending[i].original end
    if original==v then pending[i]=nil else pending[i]={original=original,value=v} end
    dirty=true
end
local function fieldID(i,o) return o.id or ("reticle."..i) end
local function encode(v)
    return type(v)=="boolean" and (v and "true" or "false") or tostring(v)
end
local function valid(o,s)
    if o.kind=="toggle" then
        if s=="true" then return true elseif s=="false" then return false end
        return
    end
    if o.kind=="key" then
        if #s<=40 and not s:find("%c") then return s end
        return
    end
    local v=tonumber(s)
    if not v or v~=v or math.abs(v)==math.huge then return end
    if o.choices then
        if v%1==0 and o.choices[v] then return v end
    elseif v>=o.min and v<=o.max then
        local q=(v-o.min)/(o.step or 1)
        if math.abs(q-math.floor(q+0.5))<0.00001 or v==o.max then return v end
    end
end
local function preset(write)
    if #rows()==0 then return end
    local filename=localFile("preset_"..slot)
    if write then
        local f=assert(io.open(filename,"w"))
        assert(f:write("HFEA1\n"))
        for i,o in ipairs(rows()) do assert(f:write(fieldID(i,o).."\t"..encode(value(i)).."\n")) end
        assert(f:write("#end\n")); assert(f:close())
        status="Saved section to preset "..slot
    else
        if not canLeave() then return end
        local f=assert(io.open(filename,"r"))
        local data=f:read(65537); f:close()
        if not data or #data>65536 then error("size") end
        data=data:gsub("\r","")
        if not data:match("^HFEA1\n") or not data:match("\n#end\n?$") then error("format") end
        local seen,edits={},{}
        for id,s in data:gmatch("([^\n\t]+)\t([^\n]*)") do
            if seen[id] then error("duplicate") end
            seen[id]=s
        end
        for i,o in ipairs(rows()) do
            local s=seen[fieldID(i,o)]
            if s~=nil then
                local v=valid(o,s)
                if v==nil then error("bad field") end
                edits[i]=v
            end
        end
        if not next(edits) then status="No matching fields for this section"; return end
        for i,v in pairs(edits) do stage(i,v) end
        status="Preset "..slot.." staged. Check values and apply."
    end
end
local function export()
    local f=assert(io.open(localFile("diagnostics"),"w"))
    assert(f:write("HFE Arsenal 0.3.0\n"..cameraStatus.."\nPending: "..count().."\n"))
    for _,g in ipairs(HFEOptions and HFEOptions.list() or {}) do
        assert(f:write(g[1].."  fields: "..#g[2].."\n"))
    end
    assert(f:close()); status="Exported hfe_arsenal_diagnostics.txt"
end
local function command(fn,...)
    dirty=true
    if not pcall(fn,...) then status="File unavailable or invalid. Check the slot and folder." end
end
local function startEdit(i)
    local o=rows()[i]
    if not o then return end
    field,focused,dirty=i,true,true
    if o.kind=="toggle" or o.choices then change(i,1); return end
    typed=""
    status=o.kind=="key" and "Press a key. Delete clears it. Escape cancels." or
        ("Type "..o.min.." to "..o.max.."  Step "..(o.step or 1).."   Enter confirms. Escape cancels.")
end
local function typeInput()
    if pressed("esc") or pressed("escape") then typed=nil; dirty=true; status="Cancelled"; return end
    local o=rows()[field]
    if o.kind=="key" then
        local s=nil
        if pressed("delete") then s="" end
        for c in ("abcdefghijklmnopqrstuvwxyz0123456789"):gmatch(".") do if pressed(c) then s=c end end
        for i=1,12 do if i~=7 and pressed("f"..i) then s="f"..i end end
        if s then stage(field,s); typed=nil; status="Binding staged" end
    elseif pressed("enter") or pressed("return") then
        local v=valid(o,typed)
        if v~=nil then stage(field,v); typed=nil; status="Value staged"
        else status="Invalid value or step. Backspace edits. Escape cancels." end
        dirty=true
    elseif pressed("backspace") then typed=typed:sub(1,-2); dirty=true
    elseif #typed<14 then
        for c in ("0123456789.-"):gmatch(".") do
            if pressed(c) then typed=typed..c; dirty=true; break end
        end
    end
end
