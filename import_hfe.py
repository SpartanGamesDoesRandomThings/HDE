"""Stage the original HFE player package beside its pinned source, without running it."""
import hashlib
import json
import subprocess
import sys
from io import BytesIO
from pathlib import Path
from tempfile import TemporaryDirectory
from urllib.request import urlopen
from zipfile import ZipFile

BASE = Path(__file__).resolve().parent
SOURCE = BASE / "upstream/Hellforge-Expansion"
REV = "c0ed025d383f56f4518892edf7f2853ce868895c"
NAME = "HellForge-Expansion-0.9.5"
URL = ("https://github.com/SpartanGamesDoesRandomThings/Hellforge-Expansion/"
       f"releases/download/v0.9.5-experimental/{NAME}-experimental-{REV[:12]}.zip")
DIGEST = "e8c2907e4ea82eb95e43c9e5900d3a742c1520d09ecbe81bb74d949880909739"
DLL = "hfe_field_console.dll"
DLL_SHA = "cac2304a994b93ff0ad2e3ec534c0889dbab5f1c0a2b8dbe740aa22c8f42df29"


def stage(data, destination):
    if hashlib.sha256(data).hexdigest() != DIGEST:
        raise ValueError("Expected the original HFE 0.9.5 experimental release")
    if destination.exists():
        raise FileExistsError(f"Refusing to replace {destination}")
    head = subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=SOURCE, text=True).strip()
    if head != REV or subprocess.call(["git", "diff", "--quiet", "HEAD", "--", "native"], cwd=SOURCE):
        raise ValueError("Initialize the pinned submodule with a clean native tree")
    native = SOURCE / "native"
    subprocess.run([sys.executable, native / "tools/restore-runtime-data.py"], check=True, cwd=SOURCE)
    destination.parent.mkdir(parents=True, exist_ok=True)
    with TemporaryDirectory(dir=destination.parent) as tmp, ZipFile(BytesIO(data)) as archive:
        if len(archive.namelist()) != 68 or archive.testzip() is not None:
            raise ValueError("Incomplete release")
        archive.extractall(tmp)
        root = Path(tmp) / NAME
        manifest = json.loads((root / "hellforge-mod.json").read_text(encoding="utf8"))
        if manifest["id"] != "hfe.field-console" or manifest["code"]["dll"] != DLL:
            raise ValueError("Unexpected mod identity")
        if REV not in (root / "EXPERIMENTAL.txt").read_text():
            raise ValueError("Unexpected source revision")
        if hashlib.sha256((root / DLL).read_bytes()).hexdigest() != DLL_SHA:
            raise ValueError("Unexpected DLL")
        subprocess.run([sys.executable, native / "tools/verify-dll.py", root / DLL], check=True)
        matched = 0
        for file in root.rglob("*"):
            if file.is_file() and file.name not in {DLL, "EXPERIMENTAL.txt"}:
                relative = file.relative_to(root)
                if file.read_bytes() != (native / relative).read_bytes():
                    raise ValueError(f"Release differs from source: {relative}")
                matched += 1
        if matched != 66:
            raise ValueError("Incomplete source match")
        root.rename(destination)
    print(f"Imported {destination} with {matched} matching files, verified DLL and release marker.")
    print("Native HellForge package only. No Arsenal runtime adapter is available.")


if __name__ == "__main__":
    if len(sys.argv) > 1:
        data = Path(sys.argv[1]).read_bytes()
    else:
        with urlopen(URL, timeout=120) as response:
            data = response.read()
    stage(data, BASE / "dist" / NAME)
