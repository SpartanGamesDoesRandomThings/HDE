"""Combine the verified upstream loader and HFE as one Arsenal option."""
import hashlib
import json
import sys
import struct
from io import BytesIO
from pathlib import Path
from urllib.request import urlopen
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED

from build import PATCH, OUTPUT

RELEASE = ("https://github.com/pat-pat-patrick/boot-mod-loader/releases/download/"
           "v0.14.1/Boot.Mod.Loader.v0.14.1.zip")
SHA256 = "9245b12c031a8d3b7cdf780a637fb140983626524c180378b56d32d361bf2831"
BUNDLE = "HFE-Arsenal-0.3.0.zip"
FOLDER = "HFE Arsenal"
MANIFEST = {
    "Version": 1,
    "Guid": "ad0dae68-90b2-49aa-a43f-87ff72c04ca1",
    "Name": "HFE Arsenal 0.3.0",
    "Description": "F7 reticle and mod settings editor with Boot Mod Loader 0.14.1 included. Disable other boot replacements.",
    "Targets": ["Official"],
    "Options": [{"Name": "HFE Arsenal + Boot Mod Loader", "Include": [FOLDER],
                 "Description": "Enable this single option for both components."}],
}


def extend_loader(patch):
    # Preserve the original boot payload and startup chain. Insert a small
    # option interface inside the loader scope, before its public API.
    offset = struct.unpack_from("<Q", patch, 120)[0]
    length, kind = struct.unpack_from("<II", patch, offset)
    source = patch[offset+8:]
    anchor = b"local API = { __index = function(_, k)"
    if kind != 2 or len(source) != length or source.count(anchor) != 1:
        raise ValueError("Unexpected loader layout")
    extension = Path("options.lua").read_bytes()
    code = source.replace(anchor, extension + b"\n" + anchor)
    header = bytearray(patch[:offset])
    struct.pack_into("<I", header, 160, len(code)+8)
    return header + struct.pack("<II", len(code), kind) + code


def bundle(data, addon=OUTPUT, target=BUNDLE):
    if hashlib.sha256(data).hexdigest() != SHA256:
        raise ValueError("Expected the unmodified Boot Mod Loader v0.14.1 ZIP")
    files = {"manifest.json": json.dumps(MANIFEST, indent=2).encode(),
             "BOOT-LOADER-LICENSE.txt": Path("BOOT-LOADER-LICENSE.txt").read_bytes()}
    with ZipFile(BytesIO(data)) as loader, ZipFile(addon) as hfe:
        files["Boot Mod Loader README.txt"] = loader.read("README.txt")
        for ext in ("", ".gpu_resources", ".stream"):
            files[FOLDER + "/" + PATCH + ext] = loader.read("Boot Mod Loader/" + PATCH + ext)
            files[FOLDER + "/" + PATCH[:-1] + "1" + ext] = hfe.read(PATCH + ext)
    key = FOLDER + "/" + PATCH
    files[key] = extend_loader(files[key])
    with ZipFile(target, "w") as out:
        for name, content in files.items():
            entry = ZipInfo(name)
            entry.create_system = 3
            entry.external_attr = 0o100644 << 16
            entry.compress_type = ZIP_DEFLATED
            out.writestr(entry, content)
    with ZipFile(target) as check:
        if {k: check.read(k) for k in check.namelist()} != files:
            raise ValueError("Bundle verification failed")
    print(hashlib.sha256(Path(target).read_bytes()).hexdigest(), target)


if __name__ == "__main__":
    if len(sys.argv) == 2:
        bundle(Path(sys.argv[1]).read_bytes())
    else:
        with urlopen(RELEASE, timeout=120) as response:
            bundle(response.read())
