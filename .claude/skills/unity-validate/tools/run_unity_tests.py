"""Run InnerAbyss2D EditMode tests in batchmode with the user's Aura/MCP/Autopilot packages
temporarily removed, then restore manifest + lock byte-for-byte.
usage: python run_unity_tests.py <outdir> [testFilter] [capture:0|1]"""
import json, os, shutil, subprocess, sys, filecmp

PROJ = r"a:/Unity_Projects/InnerAbyss2D"
UNITY = r"C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe"
DROP = ("com.coplaydev.unity-mcp", "com.ramenvr.aura-unity", "com.ramenvr.autopilot")

out = os.path.abspath(sys.argv[1]); os.makedirs(out, exist_ok=True)
flt = sys.argv[2] if len(sys.argv) > 2 else "InnerAbyss2D"
cap = len(sys.argv) > 3 and sys.argv[3] == "1"
man = os.path.join(PROJ, "Packages", "manifest.json")
lock = os.path.join(PROJ, "Packages", "packages-lock.json")
bman, block = os.path.join(out, "manifest.bak"), os.path.join(out, "lock.bak")
shutil.copyfile(man, bman); shutil.copyfile(lock, block)
try:
    m = json.load(open(man, encoding="utf-8"))
    for k in DROP: m["dependencies"].pop(k, None)
    open(man, "w", encoding="utf-8", newline="\n").write(json.dumps(m, indent=2) + "\n")
    l = json.load(open(lock, encoding="utf-8"))
    for k in DROP: l["dependencies"].pop(k, None)
    open(lock, "w", encoding="utf-8", newline="\n").write(json.dumps(l, indent=2) + "\n")
    env = dict(os.environ)
    if cap:
        cd = os.path.join(out, "captures"); os.makedirs(cd, exist_ok=True)
        env["INNER_ABYSS_CAPTURE_DIR"] = cd
    args = [UNITY, "-batchmode", "-projectPath", PROJ, "-runTests", "-testPlatform", "EditMode",
            "-testFilter", flt, "-testResults", os.path.join(out, "results.xml"),
            "-logFile", os.path.join(out, "unity.log")]
    rc = subprocess.call(args, env=env)
    print("unity exit", rc)
finally:
    shutil.copyfile(bman, man); shutil.copyfile(block, lock)
    print("manifest restored identical:", filecmp.cmp(bman, man, shallow=False),
          "lock restored identical:", filecmp.cmp(block, lock, shallow=False))
res = os.path.join(out, "results.xml")
if os.path.exists(res):
    import re
    t = open(res, encoding="utf-8").read()
    head = re.search(r"<test-run[^>]*>", t)
    print(head.group(0) if head else "no test-run")
    for mm in re.finditer(r'<test-case [^>]*name="([^"]+)"[^>]*result="(Failed)"', t):
        print("FAILED", mm.group(1))
