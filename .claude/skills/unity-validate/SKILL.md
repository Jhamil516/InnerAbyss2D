---
name: unity-validate
description: Compile, run EditMode tests and capture in-engine screenshots for INNER ABYSS 2D (Unity 6000.5.5f1), both when the user's Editor is open and when it is closed. Use after any C#/JSON/asset change before claiming it compiles, passes tests or looks right.
---
# Validating INNER ABYSS changes

Report each level separately and only claim what was actually run: static inspection → compile → EditMode tests → in-engine capture → user Play Mode/Game View.

## 0. Is the Editor open?
`tasklist | grep -i Unity.exe` (or check `Temp/UnityLockfile` exists and is locked). Batchmode fails with "another Unity instance is running" if the project is open.

## 1. Compile without Unity (works with Editor open)
Use Unity's bundled Roslyn with the rsp files Unity generated:
- Compiler: `"C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Data/DotNetSdk/dotnet.exe" exec "<same dir>/sdk/8.0.318/Roslyn/bincore/csc.dll" @<rsp>`
- Take `Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.rsp` (and `Assembly-CSharp-Editor.rsp`), copy to the scratchpad, update the source list if files were added, and redirect `-out:` (and `-refout`/`-doc` if present) into the scratchpad. Never write into `Library/`.
- If paths differ, locate with `ls "C:/Program Files/Unity/Hub/Editor/"` and `find Library/Bee -name "*.rsp"`.
- Write helper scripts to files (Git Bash heredocs mangle backslashes/quotes).

## 2. EditMode tests
- **Editor open:** create the marker `Library/InnerAbyss_RunTests.request` (runner: `Assets/_InnerAbyss2D/Editor/Tools/InnerAbyssTestRunner.cs`); the Editor runs the suite when focused/idle; read `Logs/InnerAbyss_TestResults.txt`. Ask the user to focus Unity if nothing happens.
- **Editor closed:** run in background (~3 min):
  `"C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe" -batchmode -projectPath "a:/Unity_Projects/InnerAbyss2D" -runTests -testPlatform EditMode -testFilter InnerAbyss2D -testResults <scratchpad>/results.xml -logFile <scratchpad>/unity.log`
  then parse the XML (total/passed/failed + failure messages) and grep the log for `error CS` and `Exception`.
- Suites: `Editor/Tests/InnerAbyssCoreTests.cs`, `InnerAbyssAct1SmokeTests.cs`, `InnerAbyssAct1IntegrationTests.cs`, `InnerAbyssBossTests.cs`. Add/adjust tests proportionate to the change.

## 3. In-engine captures (visual evidence)
Set `INNER_ABYSS_CAPTURE_DIR=<scratchpad>/captures` for the batchmode run (or write the path to `Library/InnerAbyss_CaptureDir.txt` for Editor runs); `InnerAbyssBossTests` renders `Camera.main` to PNG at key moments (URP works in batchmode with graphics). Read the PNGs. These have caught real bugs that Python previews missed (scale, placeholder rects).

## 4. Gotchas
- Enter Play Mode has domain reload disabled: any static state must reset in `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.
- Don't run `Inner Abyss > Build …` menu builders as a "test" — they can overwrite scenes/prefabs.
- Automated tests and captures are not visual approval; ask the user to check the Game View for animation/art quality.
