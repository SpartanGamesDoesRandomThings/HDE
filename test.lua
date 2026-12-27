-- Run with Lua 5.1 on the extracted patch, without touching player files.
local f = assert(io.open(arg[1],"rb"))
local data = f:read("*a")
f:close()
local function u32(offset)
    local a,b,c,d = data:byte(offset+1,offset+4)
    return a+b*256+c*65536+d*16777216
end
assert(u32(0)==0xf0000011 and u32(32)==#data and u32(120)==192)
assert(u32(196)==2 and u32(160)==u32(192)+8)
local code = data:sub(201,200+u32(192))
assert(code:find("^%-%- HD2%-Addon: mods/hfe/arsenal\n"))
local function loadMod() assert(loadstring(code))() end
local key, screen, scene, saved, destroys = "", {}, 2, "", 0
local function vector(...) return {...} end
local function reset() update=function(dt,v) return v end end
reset()
os.getenv=function() return "fake" end
io.open=function(path,mode)
    assert(path=="fake\\Arrowhead\\Helldivers2\\hfe_arsenal_v1.txt")
    if mode=="w" then saved="" end
    return {close=function() return true end,
        write=function(_,...) saved=saved..table.concat({...}); return true end,
        lines=function() return saved:gmatch("[^\n]+") end}
end
stingray={
    Application={main_world=function() return 1 end, worlds=function() return {1,scene} end},
    World={create_screen_gui=function(w) assert(w==scene); screen={}; return 42 end,
           destroy_gui=function(w) assert(w==scene); destroys=destroys+1; screen={} end},
    Gui={resolution=function() return 1920,1080 end,rect=function() end,
         text=function(_,text) screen[#screen+1]=text end},
    Keyboard={button_id=function(name) return name end,pressed=function(id) return id==key end},
    Color=vector,Vector3=vector,Vector2=vector
}
local function step(k,dt)
    key=k
    assert(update(dt or 0,123)==123)
    return table.concat(screen,"\n")
end
loadMod()
assert(step("")=="")
assert(step("f7"):find("PRIMARY"))
assert(step("left"):find("VEHICLES"))
step("right")
assert(step("page down"):find("8 / 56"))
step("f9")
for c in ("liberator"):gmatch(".") do step(c) end
assert(step(""):find("Match"))
step("enter")
step("enter")
assert(saved:find("Liberator"))
assert(step("f2"):find("LOADOUT  02"))
step("f2"); step("f2")
step("f5")
assert(step("",65):find("01:05"))
assert(step("f6"):find("00:00"))
step("f3")
assert(step("f7"):find("Liberator"))
local n=destroys
scene=3
assert(step(""):find("Liberator") and destroys==n)
step("f7"); step("f3")
assert(step("f7")=="")
reset()
loadMod()
assert(step("f7"):find("Liberator"))
io.open=function() return nil end
assert(step("enter"):find("Session only"))
print("F7, paging, search, plans, persistence, stopwatch, HUD, world changes and fallback passed")
