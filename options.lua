-- HFE extension to Boot Mod Loader v0.14.1. Only loader-managed options.
-- Keep the loader's own tables private. The editor gets display copies.
HFEOptions = {}
function HFEOptions.list()
    local result = {}
    for _, g in ipairs(MOM.list) do
        local rows = {}
        if not g.own then
            for _, o in ipairs(g.options) do
                if o.kind == "slider" or o.kind == "choice" or o.kind == "toggle" then
                    local copy = {}
                    for _, k in ipairs({"id","kind","label","description","default","min","max","step","decimals"}) do
                        copy[k] = o[k]
                    end
                    if o.choices then copy.choices = {unpack(o.choices)} end
                    rows[#rows+1] = copy
                end
            end
        end
        if #rows > 0 then result[#result+1] = {g.title,rows} end
    end
    return result
end
function HFEOptions.get(id) return MOM.values[id] end
function HFEOptions.apply(id, expected, value)
    local o = MOM.options[id]
    if not o or o.group.own or o.kind == "key" then return false,"Unavailable" end
    if MOM.values[id] ~= expected then return false,"Changed elsewhere. Discard and retry." end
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
