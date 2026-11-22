"""Build the Windows player (scenes from Build Settings) in batchmode with the user's Aura/MCP/Autopilot Editor
packages temporarily removed (they are Editor-only tools), then restore manifest + lock byte-for-byte.
usage: python build_windows.py <logdir> [outExe]"""
import json, os, shutil, subprocess, sys, filecmp

PROJ = r"a:/Unity_Projects/InnerAbyss2D"
UNITY = r"C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe"
DROP = ("com.coplaydev.unity-mcp", "com.ramenvr.aura-unity", "com.ramenvr.autopilot")

out = os.path.abspath(sys.argv[1]); os.makedirs(out, exist_ok=True)
exe = sys.argv[2] if len(sys.argv) > 2 else r"A:/Unity_Projects/InnerAbyss2D_Builds/Windows/InnerAbyss2D.exe"
man = os.path.join(PROJ, "Packages", "manifest.json")
lock = os.path.join(PROJ, "Packages", "packages-lock.json")
bman, block = os.path.join(out, "manifest.bak"), os.path.join(out, "lock.bak")
shutil.copyfile(man, bman); shutil.copyfile(lock, block)
try:
    for path in (man, lock):
        j = json.load(open(path, encoding="utf-8"))
        for k in DROP: j["dependencies"].pop(k, None)
        open(path, "w", encoding="utf-8", newline="\n").write(json.dumps(j, indent=2) + "\n")
    args = [UNITY, "-batchmode", "-quit", "-projectPath", PROJ, "-buildTarget", "Win64",
            "-buildWindows64Player", exe, "-logFile", os.path.join(out, "build.log")]
    rc = subprocess.call(args)
    print("unity exit", rc)
finally:
    shutil.copyfile(bman, man); shutil.copyfile(block, lock)
    print("manifest restored identical:", filecmp.cmp(bman, man, shallow=False),
          "lock restored identical:", filecmp.cmp(block, lock, shallow=False))
log = os.path.join(out, "build.log")
if os.path.exists(log):
    for line in open(log, encoding="utf-8", errors="replace"):
        if "Build Finished" in line or "error CS" in line or "Build completed" in line or "Build Failed" in line:
            print(line.rstrip()[:240])
