using System.Collections;
using System.Collections.Generic;
using System.IO;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using InnerAbyss2D.Gameplay;
using InnerAbyss2D.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace InnerAbyss2D.EditorTests
{
    /// <summary>
    /// The Act II twin sphincter (C04) from the state of a real save: the high conduit and the floor crust done, the
    /// pair standing before it as a player stands — then the Synchrony (F / LB) must open it.
    /// </summary>
    public sealed class InnerAbyssTwinSphincterTests
    {
        private static AbyssUiRoot Ui => Object.FindAnyObjectByType<AbyssUiRoot>();

        private static string CaptureDir
        {
            get
            {
                var env = System.Environment.GetEnvironmentVariable("INNER_ABYSS_CAPTURE_DIR");
                if (!string.IsNullOrEmpty(env)) return env;
                const string file = "Library/InnerAbyss_CaptureDir.txt";
                return File.Exists(file) ? File.ReadAllText(file).Trim() : null;
            }
        }

        private static IEnumerator Hold(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                var ui = Ui;
                if (ui != null && ui.Dialogue.IsOpen) ui.Dialogue.Skip();
                yield return null;
            }
        }

        private static void Capture(string name)
        {
            string dir = CaptureDir;
            var cam = Camera.main;
            if (string.IsNullOrEmpty(dir) || cam == null) return;
            Directory.CreateDirectory(dir);
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Object.Destroy(rt);
        }

        // the flags of the reported save (2026-12-06): every Act II task before C04's sphincter done
        private static readonly string[] SaveFlags =
        {
            "act1.dialogue.alone", "act1.dialogue.shaft", "act1.shortcut.cavebridge", "CeroHasSisterSword", "act1.dialogue.sister_sword",
            "act1.dialogue.awakening", "act1.coop.first_steps", "synchrony.unlocked", "act1.sample", "act1.dialogue.village", "act1.npc.luma",
            "act1.npc.daren", "act1.npc.orven", "act1.shortcut.lowerlift", "act1.dialogue.conduits_enter", "act1.dialogue.wounded_membrane",
            "act1.dialogue.conduit_heart", "act1.conduits.flow_restored", "act1.dialogue.village_return", "act1.boss.crimson_sentinel.intro_seen",
            "act1.dialogue.sentinel", "act1.barrier.stabilized", "act1.boss.crimson_sentinel", "act1.complete", "act2.entered",
            "act2.dialogue.breathing", "act2.dialogue.current", "act2.dialogue.trunk", "act2.shortcut.b02", "act2.dialogue.double_pulse",
            "ability.double_jump", "act2.mirador", "act2.dialogue.withered", "act2.dialogue.focus", "act2.gate.emerald_veil",
            "act2.dialogue.intervention", "act2.dialogue.false_healing", "act2.gate.intervention_crust", "act2.gate.shadow_crust",
            "act2.gate.shadow_veil", "act2.dialogue.silent_echo", "act2.gate.silent_shortcut",
        };

        [UnityTest, Timeout(240000)]
        public IEnumerator Act2_TwinSphincter_OpensToTheSynchronyFromASave()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssTwin_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            GameSession.StartNew(SaveSystem.DebugSlot);
            foreach (var f in SaveFlags) GameSession.SetFlag(f);
            foreach (var p in new[] { "cero.pulse", "kael.barrier", "cero.infiltration", "kael.purifying_cut" }) GameSession.UnlockPower(p);
            var previous = GameplayDirector2D.Instance;
            var load = SceneManager.LoadSceneAsync("SC_Act1_Prototype");
            while (!load.isDone) yield return null;
            float deadline = Time.realtimeSinceStartup + 15f;
            while (Time.realtimeSinceStartup < deadline && (GameplayDirector2D.Instance == null || GameplayDirector2D.Instance == previous || Ui == null))
                yield return null;
            yield return null;
            PrologueCinematic2D.Skip();
            yield return Hold(.6f);
            var director = GameplayDirector2D.Instance;
            var cero = director.Cero;
            var kael = director.Kael;
            AbilityGate2D gate = null;
            foreach (var g in Object.FindObjectsByType<AbilityGate2D>()) if (g.Id == "act2.gate.twin_sphincter") gate = g;
            Assert.NotNull(gate, "the twin sphincter exists");
            Assert.IsFalse(gate.IsOpen, "closed in the save");
            Debug.Log($"[Twin] gate at {(Vector2)gate.transform.position}, enabled {gate.isActiveAndEnabled}");

            // as in the report: Kael active, a step from the sphincter; Cero following behind
            director.Switcher.SetActiveCharacter(kael);
            yield return Hold(.3f);
            kael.TryWarpTo(new Vector2(225.4f, 27.3f));
            cero.TryWarpTo(new Vector2(223.6f, 27.3f));
            kael.FaceDirection(1);
            yield return Hold(1.2f);
            Capture("twin_before");
            // touching it says what is left: with both tasks done, only the Synchrony (it used to repeat the full task hint)
            var touch = typeof(AbilityGate2D).GetMethod("SyncTouchText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            string said = touch.Invoke(gate, null) as string;
            Debug.Log("[Twin] touching it says: " + said);
            StringAssert.Contains("F / LB", said, "with both tasks done it asks for the Synchrony");
            StringAssert.DoesNotContain("debe infiltrar", said, "and no longer sends the player back to tasks already done");
            var sync = Synchrony2D.Instance;
            var reasons = new List<string>();
            sync.Rejected += reasons.Add;
            sync.ResetCooldown();
            var lockField = typeof(GameplayDirector2D).GetField("locks", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var locks = lockField != null ? lockField.GetValue(director) as HashSet<string> : null;
            Debug.Log($"[Twin] kael {(Vector2)kael.transform.position} cero {(Vector2)cero.transform.position} inRange {sync.PartnersInRange} " +
                      $"unlocked {sync.IsUnlocked} locked {director.IsLocked} [{(locks != null ? string.Join(",", locks) : "?")}] controlLocked {kael.ControlLocked}");
            // the player's way: F on the keyboard (then LB on a pad if that did nothing)
            int performed = 0;
            sync.Performed += () => performed++;
            // batch mode has no focused Game View, and by default the keyboard only reaches a focused one
            var focusRule = InputSystem.settings.editorInputBehaviorInPlayMode;
            var background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var kb = InputSystem.AddDevice<Keyboard>();
            var syncAction = typeof(Synchrony2D).GetField("action", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(sync) as InputAction;
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.F));
            yield return null;
            Debug.Log($"[Twin] key F pressed={kb.fKey.isPressed} keyboards={Keyboard.all.Count} action enabled={syncAction?.enabled} controls=[{(syncAction != null ? string.Join(",", syncAction.controls) : "-")}] phase={syncAction?.phase} map enabled={syncAction?.actionMap?.enabled}");
            var moveAction = cero.GameplayActions.FindAction("Gameplay/Move");
            Debug.Log($"[Twin] move controls=[{string.Join(",", moveAction.controls)}] enabled={moveAction.enabled}; kael asset same={kael.GameplayActions == cero.GameplayActions}");
            yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            yield return Hold(.8f);
            bool started = performed > 0;
            Debug.Log($"[Twin] F pressed: performed {performed} performing {sync.IsPerforming} rejected: {string.Join(" | ", reasons)} gate open {gate.IsOpen}");
            InputSystem.RemoveDevice(kb);
            InputSystem.settings.editorInputBehaviorInPlayMode = focusRule;
            InputSystem.settings.backgroundBehavior = background;
            if (!gate.IsOpen)
            {
                var pad = InputSystem.AddDevice<Gamepad>();
                sync.ResetCooldown();
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.LeftShoulder));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(pad, new GamepadState());
                yield return Hold(.8f);
                Debug.Log($"[Twin] LB pressed: performed {performed} rejected: {string.Join(" | ", reasons)} gate open {gate.IsOpen}");
                InputSystem.RemoveDevice(pad);
                started = performed > 0;
            }
            yield return Hold(1.2f);
            Capture("twin_after");
            Assert.IsTrue(started, "the Synchrony starts | " + string.Join(" | ", reasons));
            Assert.IsTrue(gate.IsOpen, "the twin sphincter opens to the Synchrony of the pair");
            yield return new ExitPlayMode();
        }
    }
}
