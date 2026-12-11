"""Assemble the release: one mod folder holding both full builds.

    python -I tools/package_release.py <main build dll> <output dir>

<main build dll> is UndoAndRestart.dll from the release-0.111 branch: the DLL
every game loads, built for the main-branch game. On a beta game it starts
UndoAndRestart.Beta.dll (this branch), which the manifest lists in extra_dlls.
Run from the repository root after building both. Produces
<output>/UndoAndRestart/ (the mod folder, also the Workshop content) and
<output>/UndoAndRestart-<version>.zip with that folder at its root, so
extracting it into mods/ gives mods/UndoAndRestart/.
"""
import glob
import json
import os
import shutil
import sys
import zipfile

BETA = "bin/Release/net9.0/UndoAndRestart.Beta.dll"


def main():
    main_build, out_dir = sys.argv[1], sys.argv[2]
    if os.path.basename(main_build) != "UndoAndRestart.dll":
        sys.exit(f"Expected UndoAndRestart.dll from the release-0.111 branch, got {main_build}")
    for path in (BETA, main_build):
        if not os.path.isfile(path):
            sys.exit(f"Missing build output {path}; build Undo.csproj and the release-0.111 branch first.")

    with open("UndoAndRestart.json", encoding="utf-8") as handle:
        manifest = json.load(handle)
    version = manifest["version"]
    if manifest.get("extra_dlls") != [os.path.basename(BETA)]:
        sys.exit(f"UndoAndRestart.json must list {os.path.basename(BETA)} in extra_dlls; the beta game loads it from there.")
    mod_dir = os.path.join(out_dir, "UndoAndRestart")
    shutil.rmtree(mod_dir, ignore_errors=True)
    os.makedirs(os.path.join(mod_dir, "language"))
    for path in (BETA, main_build, "UndoAndRestart.json"):
        shutil.copy(path, mod_dir)
    for path in sorted(glob.glob("language/*.json")):
        shutil.copy(path, os.path.join(mod_dir, "language"))

    zip_path = os.path.join(out_dir, f"UndoAndRestart-{version}.zip")
    with zipfile.ZipFile(zip_path, "w", zipfile.ZIP_DEFLATED) as archive:
        for root, _dirs, files in os.walk(mod_dir):
            for name in sorted(files):
                full = os.path.join(root, name)
                archive.write(full, os.path.relpath(full, out_dir).replace(os.sep, "/"))
    print(zip_path)
    for name in zipfile.ZipFile(zip_path).namelist():
        print("  " + name)


if __name__ == "__main__":
    main()
