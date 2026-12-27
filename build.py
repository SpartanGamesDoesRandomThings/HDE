"""Build the HFE Arsenal Lua addon from the pinned upstream catalog."""
import hashlib
import json
import struct
import sys
from io import BytesIO
from pathlib import Path
from urllib.request import urlopen
from zipfile import ZipFile, ZipInfo

URL = ("https://github.com/SpartanGamesDoesRandomThings/Hellforge-Expansion/releases/"
       "download/v0.9.5-experimental/HellForge-Expansion-0.9.5-experimental-c0ed025d383f.zip")
DIGEST = "e8c2907e4ea82eb95e43c9e5900d3a742c1520d09ecbe81bb74d949880909739"
ROOT = "HellForge-Expansion-0.9.5/"
PATCH = "9ba626afa44a3aa3.patch_0"
CATEGORIES = "primary secondary throwables boosters perks support backpacks offensive defensive vehicles".split()
ADDON = "mods/hfe/arsenal"
OUTPUT = "HFE-Arsenal-0.3.0-addon.zip"


def resource_id(name):
    # Stingray resource names use MurmurHash64A with seed zero.
    data = name.encode()
    m = 0xc6a4a7935bd1e995
    mask = (1 << 64) - 1
    h = len(data) * m & mask
    for offset in range(0, len(data), 8):
        chunk = data[offset:offset+8]
        k = int.from_bytes(chunk, "little")
        if len(chunk) == 8:
            k = k * m & mask
            k = (k ^ (k >> 47)) * m & mask
        h = (h ^ k) * m & mask
    h = (h ^ (h >> 47)) * m & mask
    return h ^ (h >> 47)


def catalog(src):
    groups = []
    for key in CATEGORIES:
        raw = json.loads(src.read(ROOT + "catalog/editor-catalog-" + key + ".json"))
        if raw["build"] != "25480438" or raw["category"] != key:
            raise ValueError(key)
        items = []
        for obj in raw["objects"]:
            pages = list(dict.fromkeys(p["title"] for p in obj["page"] if p.get("title")))
            items.append([obj["name"], obj.get("subtitle") or "", " / ".join(pages)])
        groups.append([key.upper(), items])
    print(sum(len(g[1]) for g in groups), "items")
    def encode(x):
        if isinstance(x, str):
            return json.dumps(" ".join(x.split()), ensure_ascii=False)
        return "{" + ",".join(map(encode, x)) + "}"
    return encode(groups)


def build(data):
    if hashlib.sha256(data).hexdigest() != DIGEST:
        raise ValueError("Expected the original c0ed025d383f player ZIP")
    with ZipFile(BytesIO(data)) as src:
        header = bytearray(src.read(ROOT + "data/" + PATCH)[:192])
        code = Path("arsenal.lua").read_text(encoding="utf8").replace("--CATALOG--", catalog(src)).replace("--TOOLS--", Path("tools.lua").read_text(encoding="utf8")).encode()
    if not code.startswith(("-- HD2-Addon: " + ADDON + "\n").encode()):
        raise ValueError("Wrong Lua addon identity")
    if struct.unpack_from("<Q", header, 104)[0] != resource_id("mods/hfe/field_editor_binding"):
        raise ValueError("Unexpected upstream resource")
    payload = struct.pack("<II", len(code), 2) + code
    struct.pack_into("<Q", header, 104, resource_id(ADDON))
    struct.pack_into("<I", header, 160, len(payload))
    patch = header + payload + bytes(-len(payload) % 16)
    struct.pack_into("<I", patch, 32, len(patch))
    with ZipFile(OUTPUT, "w") as out:
        for suffix in ("", ".gpu_resources", ".stream"):
            entry = ZipInfo(PATCH + suffix)
            entry.compress_type = 8
            entry.create_system = 3
            entry.external_attr = 0o100644 << 16
            out.writestr(entry, b"" if suffix else patch)
    print(hashlib.sha256(Path(OUTPUT).read_bytes()).hexdigest(), OUTPUT)


if __name__ == "__main__":
    if len(sys.argv) == 2:
        build(Path(sys.argv[1]).read_bytes())
    else:
        with urlopen(URL, timeout=120) as response:
            build(response.read())
