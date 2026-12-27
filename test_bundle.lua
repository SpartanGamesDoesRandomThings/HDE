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
    Keyboard={button_id=function(name) return name end,pressed=function(id) return id==button end},
    Color=vec,Vector3=vec,Vector2=vec
}
update=function(dt,v) return v end
assert(loadstring(source))()
assert(init(42)==42 and init(43)==43)
assert(logs:find("started 1 of 1 mods",1,true),logs)
button="f7"
assert(update(0.016,23)==23)
assert(label:find("HELLFORGE",1,true) and calls==1, logs)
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
