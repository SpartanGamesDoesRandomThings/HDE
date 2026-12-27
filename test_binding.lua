-- Run with Lua 5.3+ on the patch extracted from the Arsenal ZIP.
local file = assert(io.open(arg[1], "rb"))
local data = file:read("*a")
file:close()
local length, version, start = string.unpack("<I4I4", data, 193)
assert(version == 2 and length == 3026)
local addon = assert(load(data:sub(start, start+length-1), "binding", "t"))
local wire = {[0]=0,0,0,0,0,0}
local live, down, registrations = false, false, 0
package.loaded.ffi = {
    cdef=function() end, cast=function(_,p) return p end,
    C={
        GetCurrentProcessId=function() return 22 end,
        OpenFileMappingA=function(_,_,name)
            assert(name == "Local\\HFE.FieldEditor.Binding.v1.22")
            if live then return 1 end
        end,
        MapViewOfFile=function() return wire end,
        CloseHandle=function() end
    }
}
update=function(_,v) return v end
addon()
assert(update(1, 55)==55 and wire[0]==0)
live=true
update(2)
assert(wire[0]==0)
ModBindingsMenu={
    extended=true,
    register_binding=function(id,_,_,opts)
        assert(id=="hfe.field_console.open" and opts.default=="f7")
        registrations=registrations+1
        return true
    end,
    is_down=function() return down end,
    set_binding=function(_,spec) return spec[1]=="f9" end
}
update(1)
assert(wire[0]==1)
down=true
update(1)
update(1)
assert(wire[1]==1 and registrations==1)
wire[2],wire[3]=1,120
update(1)
assert(wire[4]==1 and wire[5]==1)
ModBindingsMenu=nil
assert(update(1, 42)==42 and wire[0]==0)
print("Binding simulation passed")
