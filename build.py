"""Split an authenticated HFE release without changing the native editor."""
import argparse
import hashlib
from pathlib import Path
from urllib.request import urlopen
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED

URL = ("https://github.com/SpartanGamesDoesRandomThings/Hellforge-Expansion/releases/"
       "download/v0.9.5-experimental/HellForge-Expansion-0.9.5-experimental-c0ed025d383f.zip")
DIGEST = "e8c2907e4ea82eb95e43c9e5900d3a742c1520d09ecbe81bb74d949880909739"
ROOT = "HellForge-Expansion-0.9.5/"
PATCH = "9ba626afa44a3aa3.patch_0"
FILES = [PATCH + ext for ext in ("", ".gpu_resources", ".stream")]
BRIDGE = "HFE-Bindings-Arsenal-0.9.5.zip"
CORE = "HFE-Core-HellForge-0.9.5.zip"


def build(data, output):
    from io import BytesIO
    if hashlib.sha256(data).hexdigest() != DIGEST:
        raise ValueError("Expected the original c0ed025d383f player ZIP")
    output.mkdir(parents=True, exist_ok=True)
    patches = {ROOT + "data/" + name: name for name in FILES}
    with ZipFile(BytesIO(data)) as src:
        with ZipFile(output / BRIDGE, "w") as bridge:
            for path, name in patches.items():
                entry = ZipInfo(name)
                entry.create_system = 3
                entry.external_attr = 0o100644 << 16
                bridge.writestr(entry, src.read(path))
        with ZipFile(output / CORE, "w", ZIP_DEFLATED) as core:
            for entry in src.infolist():
                if entry.filename not in patches:
                    core.writestr(entry.filename, src.read(entry))
        with ZipFile(output / CORE) as core, ZipFile(output / BRIDGE) as bridge:
            if bridge.namelist() != FILES or set(core.namelist()) != set(src.namelist()) - patches.keys():
                raise ValueError("Unexpected output file list")
            for path in src.namelist():
                actual = bridge.read(patches[path]) if path in patches else core.read(path)
                if actual != src.read(path):
                    raise ValueError("Content mismatch: " + path)
    for name in (BRIDGE, CORE):
        print(hashlib.sha256((output / name).read_bytes()).hexdigest(), name)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("player", nargs="?", type=Path, help="Original player ZIP (downloads if omitted)")
    args = parser.parse_args()
    if args.player:
        data = args.player.read_bytes()
    else:
        with urlopen(URL, timeout=120) as response:
            data = response.read()
    build(data, Path("dist"))
