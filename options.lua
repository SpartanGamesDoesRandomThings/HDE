-- HFE extension to Boot Mod Loader v0.14.1. Only loader-managed options.
-- Keep the loader's own tables private. The editor gets display copies.
HFEOptions = {}
function HFEOptions.list()
    local result = {}
    for _, g in ipairs(MOM.list) do
        local rows = {}
        if not g.own then
            for _, o in ipairs(g.options) do
                if o.kind == "slider" or o.kind == "choice" or o.kind == "toggle" or (o.kind=="key" and MBB.bindings[o.id]) then
                    local copy = {}
                    for _, k in ipairs({"id","kind","label","description","default","min","max","step","decimals"}) do
                        copy[k] = o[k]
                    end
                    if o.choices then copy.choices = {unpack(o.choices)} end
                    rows[#rows+1] = copy
                end
            end
        end
        if #rows > 0 then result[#result+1] = {g.title..(g.keys and " / Keys" or ""),rows} end
    end
    return result
end
function HFEOptions.get(id) return MOM.values[id] end
function HFEOptions.apply(id, expected, value)
    local o = MOM.options[id]
    if not o or o.group.own then return false,"Unavailable" end
    if MOM.values[id] ~= expected then return false,"Changed elsewhere. Discard and retry." end
    if o.kind=="key" then
        if not MBB.bindings[id] or type(value)~="string" then return false,"Invalid key" end
        if value==o.default then return MBB.set_binding(id,nil) end
        if value~="" and (value=="f7" or not MBB.resolve(value)) then return false,"Reserved or unknown key" end
        if value~="" then
            for other in pairs(MBB.bindings) do
                if other~=id and MOM.values[other]==value then return false,"Key already bound in another mod" end
            end
        end
        return MBB.set_binding(id,value=="" and {} or {value})
    end
    local ok, reason = MOM.set(id,value)
    if not ok then return false,reason end
    local updated = MOM.values[id]
    local failed = false
    if updated ~= expected then
        for _, fn in ipairs(MOM.callbacks[id] or {}) do
            if not pcall(fn,updated,id) then failed = true end
        end
    end
    if failed then return false,"Mod callback failed. Check the mod." end
    if MOM.values[id] ~= updated then return false,"Mod changed the value." end
    return true
end
