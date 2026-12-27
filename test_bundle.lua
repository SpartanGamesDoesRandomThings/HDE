-- Give the real loader a simulated Windows data folder and a stub game init.
local folder = assert(arg[1]).."/"
local archive = "9ba626afa44a3aa3.patch_"
local open = io.open
local file = assert(open(folder..archive.."0","rb"))
local bytes = file:read("*a")
file:close()
local function word(pos)
    local a,b,c,d = bytes:byte(pos+1,pos+4)
    return a+256*b+65536*c+16777216*d
end
local offset = word(120)
assert(word(offset+4)==2)
local source = bytes:sub(offset+9,offset+8+word(offset))
local count
source,count = source:gsub('local ORIGINAL = "[^"]+"','local ORIGINAL = "function init(v) return v end"',1)
assert(count==1)
local logs, label, button, calls = "", "", "", 0
package.path = "X:\\game\\bin\\lua\\?.lua"
os.getenv=function(k) if k=="APPDATA" then return "fake" end end
io.open=function(path,mode)
    local n = path:match("^X:\\game\\data\\9ba626afa44a3aa3%.patch_(%d+)$")
    if n and (n=="0" or n=="1") then return open(folder..archive..n,"rb") end
    if path:match("boot_mod_loader%.log$") then
        return {write=function(_,s) logs=logs..s end,close=function() end}
    end
    return nil
end
local function vec(...) return {...} end
stingray={
    Application={main_world=function() return 1 end, worlds=function() return {1,2} end},
    World={create_screen_gui=function() calls=calls+1; return 1 end,
           destroy_gui=function() label="" end},
    Gui={resolution=function() return 1920,1080 end,rect=function() end,
         text=function(_,s) label=label..s end},
    Keyboard={button_name=function(i) if i>=97 and i<=122 then return string.char(i) end end,button_id=function(name) return name end,pressed=function(id) return id==button end},
    Color=vec,Vector3=vec,Vector2=vec
}
update=function(dt,v) return v end
local fov, rendered, cameras=1,nil,1
local unit={}
stingray.Camera={vertical_fov=function() return fov end,set_vertical_fov=function(_,v) fov=v end}
stingray.Unit={alive=function() return true end, num_cameras=function() return cameras end,
    camera=function(_,i) assert(i==1); return "cam" end}
stingray.World.units=function() return {unit} end
render=function() rendered=fov; return 7,nil,3 end
assert(loadstring(source))()
assert(init(42)==42 and init(43)==43)
assert(logs:find("started 1 of 1 mods",1,true),logs)
button="f7"
assert(update(0.016,23)==23)
assert(label:find("HELLFORGE",1,true) and label:find("HFE / Interface",1,true) and calls==1, logs)
button=""
update(0.016)
button="f7"
update(0.016)
assert(label=="")
print("Bundled loader found HFE, started it once, preserved callbacks and toggled F7")
local observed={}
local menu=ModOptionsMenu
assert(menu.register_option("example.power",{type="slider",mod="Example",label="Power",min=0,max=10,step=0.5,default=1}))
assert(menu.register_option("example.state",{type="toggle",mod="Example",label="Enabled",default=true}))
assert(menu.register_option("example.style",{type="choice",mod="Example",label="Style",choices={"A","B"}}))
assert(menu.on_change("example.power",function(v) observed[#observed+1]=v end))
local function step(k)
    button=k
    update(0.016)
    return label
end
step("f7")
step("tab"); step("tab")
assert(step("tab"):find("Example"))
step("enter")
assert(step("right"):find("Apply (1)",1,true))
assert(menu.get("example.power")==1)
step("delete")
assert(menu.get("example.power")==1)
step("right"); step("down"); step("left"); step("down"); step("right")
assert(step("f10"):find("Loader accepted 3"))
assert(#observed==1 and observed[1]==1.5)
assert(menu.get("example.state")==false and menu.get("example.style")==2)
step("up"); step("up"); step("home")
assert(menu.set("example.power",5))
assert(step("f10"):find("Changed elsewhere"))
assert(menu.get("example.power")==5)
step("delete"); step("home"); step("f10")
assert(menu.get("example.power")==1 and #observed==2)
print("Loader sliders, toggles, choices, callbacks, discard, conflict detection and reset passed")


assert(menu.get("hfea.scale")==100 and menu.get("hfea.theme")==1)
assert(menu.get("hfea.fovEnabled")==false)
assert(menu.set("hfea.fov",10)); assert(menu.set("hfea.fovEnabled",true))
local a,b,c=render()
assert(a==7 and b==nil and c==3)
assert(math.abs(rendered-1-math.rad(10))<0.00001 and fov==1)
fov=0.4; render(); assert(rendered==0.4 and fov==0.4)
cameras=2; fov=1; render(); assert(rendered==1 and fov==1)
assert(menu.set("hfea.fovEnabled",false))
print("Camera render scope, readback, original angle, scope guard and multi-camera guard passed")

step("insert"); step("2"); step("."); step("5"); step("enter")
step("f10"); assert(menu.get("example.power")==2.5)
step("insert"); step("9"); step("9")
assert(step("enter"):find("Invalid value")); step("escape")
assert(menu.get("example.power")==2.5)
local files={}
local normalOpen=io.open
io.open=function(name,mode)
    if not name:find("hfe_arsenal_",1,true) then return normalOpen(name,mode) end
    if mode=="w" then files[name]="" end
    return {write=function(_,s) files[name]=files[name]..s;return true end,
        read=function() return files[name] end,close=function() return true end}
end
assert(step("f3"):find("Saved section"))
step("f6");step("f10");assert(menu.get("example.power")==1)
assert(step("f2"):find("staged"));step("f10");assert(menu.get("example.power")==2.5)
assert(step("end"):find("Default:"))
assert(step("f11"):find("Exported"))
step("f9")
for ch in ("opacity"):gmatch(".") do step(ch) end
assert(step("enter"):find("Panel opacity"))
step("left"); step("f10")
assert(menu.get("hfea.alpha")==92)
print("Typed decimals, bounds, preset round trip, reset, changed fields, diagnostics and search passed")

assert(ModBindingsMenu.register_binding("sample.key","Action",nil,{default="j",backend="extended",category="Example"}))
step("f7");step("f7")
step("f9")
for ch in ("action"):gmatch(".") do step(ch) end
assert(step("enter"):find("Action"))
step("insert");step("k");step("f10")
assert(menu.get("sample.key")=="k")
step("home");step("f10");assert(menu.get("sample.key")=="j")
print("Key capture and reset passed")
step("f12")
assert(label:find("CHANGED") and label:find("Power") and not label:find("Example / Keys"))
step("f6");step("f10");assert(menu.get("example.power")==1)
print("Changed settings filter and selective reset passed")
