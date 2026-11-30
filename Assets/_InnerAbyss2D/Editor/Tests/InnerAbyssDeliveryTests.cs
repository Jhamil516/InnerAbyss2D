using System.Collections;
using System.IO;
using System.Linq;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using InnerAbyss2D.Gameplay;
using InnerAbyss2D.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace InnerAbyss2D.EditorTests
{
    /// <summary>
    /// The delivery build (2026-11-30): the main menu is played with a gamepad (A accepts, B goes back, the d-pad
    /// moves) as well as with the keyboard; «PROBAR UN ACTO» stays an internal aid; Kael's barrier is a looping
    /// bubble behind him for exactly the ward's duration; the sword cuts are the new crescents and never outlast the
    /// swing; the menu has its own track.
    /// </summary>
    public sealed class InnerAbyssDeliveryTests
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

        private static IEnumerator WaitRealtime(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                var ui = Ui;
                if (ui != null && ui.Dialogue.IsOpen) ui.Dialogue.Skip();
                yield return null;
            }
        }

        private static void Capture(string name, Vector2? focus = null, float size = 3.4f)
        {
            string dir = CaptureDir;
            var cam = Camera.main;
            if (string.IsNullOrEmpty(dir) || cam == null) return;
            var keep = cam.transform.position;
            float keepSize = cam.orthographicSize;
            if (focus.HasValue) { cam.transform.position = new Vector3(focus.Value.x, focus.Value.y, keep.z); cam.orthographicSize = size; }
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
            cam.orthographicSize = keepSize;
            cam.transform.position = keep;
        }

        private static IEnumerator Press(Gamepad pad, GamepadButton button)
        {
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button));
            InputSystem.Update();
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState());
            InputSystem.Update();
            yield return null;
            yield return null;
        }

        private static GameObject Selected => EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;

        [UnityTest]
        public IEnumerator Delivery_MainMenu_GamepadAcceptBackNavigate()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssDelivery_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            var load = SceneManager.LoadSceneAsync("SC_MainMenu");
            while (!load.isDone) yield return null;
            AbyssMainMenu menu = null;
            for (float end = Time.realtimeSinceStartup + 10f; Time.realtimeSinceStartup < end && menu == null;)
            {
                menu = Object.FindAnyObjectByType<AbyssMainMenu>();
                yield return null;
            }
            Assert.NotNull(menu, "the main menu");
            yield return WaitRealtime(1.3f);   // the fade in

            // the testing aid stays internal: the Editor shows it, a release build never does
            Assert.IsTrue(AbyssMainMenu.ActSelectAvailable, "in the Editor «PROBAR UN ACTO» stays available for testing");
            Assert.NotNull(GameObject.Find("Act select (test)"));
            Assert.AreEqual(Application.isEditor || Debug.isDebugBuild, AbyssMainMenu.ActSelectAvailable, "only the Editor, development builds or -innerabyss-actselect");

            // the menu track (an authorised Kevin MacLeod track, reused)
            yield return MusicExpect.Context(MusicContext2D.Menu, "km_cryptic_sorrow", MusicDirector2D.FadeSeconds + 3f);

            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                var newGame = GameObject.Find("NUEVA PARTIDA");
                var options = GameObject.Find("OPCIONES");
                var credits = GameObject.Find("CRÉDITOS");
                Assert.NotNull(newGame); Assert.NotNull(options); Assert.NotNull(credits);
                Assert.NotNull(Selected, "a button is selected for the gamepad and the keyboard");

                // the d-pad moves through the buttons
                EventSystem.current.SetSelectedGameObject(options);
                yield return null;
                yield return Press(pad, GamepadButton.DpadDown);
                Assert.AreEqual(credits, Selected, "d-pad down moves to the next button");
                yield return Press(pad, GamepadButton.DpadUp);
                Assert.AreEqual(options, Selected, "d-pad up moves back");

                // A accepts: the options open; B goes back
                yield return Press(pad, GamepadButton.South);
                yield return WaitRealtime(.3f);
                Assert.NotNull(GameObject.Find("Options overlay"), "A opens the options");
                Capture("delivery_menu_options_gamepad");
                yield return Press(pad, GamepadButton.East);
                yield return WaitRealtime(.3f);
                Assert.IsNull(GameObject.Find("Options overlay"), "B closes the options");
                Assert.NotNull(Selected, "the selection comes back to the menu");

                // new game: the save slots open with A and close with B
                EventSystem.current.SetSelectedGameObject(newGame);
                yield return null;
                yield return Press(pad, GamepadButton.South);
                yield return WaitRealtime(.4f);
                Assert.NotNull(GameObject.Find("[INNER ABYSS] Save slots"), "A opens the save slots");
                Capture("delivery_menu_slots_gamepad");
                yield return Press(pad, GamepadButton.East);
                yield return WaitRealtime(.4f);
                Assert.IsNull(GameObject.Find("[INNER ABYSS] Save slots"), "B closes the save slots");

                // the credits too. (Keyboard Enter/Esc are checked with a real keyboard in the Windows build: in the Editor
                // the Input System only delivers keyboard input while the Game view has the focus, gamepads always.)
                yield return WaitRealtime(.5f);
                EventSystem.current.SetSelectedGameObject(credits);
                yield return null;
                Assert.AreEqual(credits, Selected);
                yield return Press(pad, GamepadButton.South);
                yield return WaitRealtime(.3f);
                Assert.NotNull(GameObject.Find("Credits overlay"), "A opens the credits");
                yield return Press(pad, GamepadButton.East);
                yield return WaitRealtime(.3f);
                Assert.IsNull(GameObject.Find("Credits overlay"), "B closes the credits");
            }
            finally { InputSystem.RemoveDevice(pad); }
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator Delivery_KaelBarrierLoopsBehindHim_CutsNeverOutlastTheSwing_PauseClosesWithB()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssDelivery_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            GameSession.StartNew(SaveSystem.DebugSlot);
            var previous = GameplayDirector2D.Instance;
            var load = SceneManager.LoadSceneAsync("SC_Act1_Prototype");
            while (!load.isDone) yield return null;
            float deadline = Time.realtimeSinceStartup + 15f;
            while (Time.realtimeSinceStartup < deadline && (GameplayDirector2D.Instance == null || GameplayDirector2D.Instance == previous || Ui == null))
                yield return null;
            yield return null;
            PrologueCinematic2D.Skip();
            yield return WaitRealtime(.5f);
            GameSession.SetFlag(GameSession.CeroSwordFlag);
            GameSession.SetFlag(SisterSwordCeremony2D.MeetingFlag);
            var director = GameplayDirector2D.Instance;
            director.ApplyWeaponState();
            yield return WaitRealtime(.2f);
            var cero = director.Cero;
            var kael = director.Kael;
            var ground = new Vector2(-20f, -3.1f);   // Pliegue del Encuentro: long continuous floor
            cero.TryWarpTo(ground + new Vector2(-1.6f, 0f));
            kael.TryWarpTo(ground);
            director.Switcher.SetActiveCharacter(kael);
            yield return WaitRealtime(.6f);
            Assert.AreEqual(kael, director.Active, "Kael is the active character");

            // 1. Kael's barrier: the bubble appears, loops while the ward lasts, behind his rig, and goes with it
            GameSession.AddEnergy(3);
            var power = kael.GetComponent<CharacterPower2D>();
            Assert.IsTrue(power.TryActivate(), "the barrier fires");
            Assert.IsTrue(power.IsWardActive);
            yield return WaitRealtime(.25f);
            var ward = power.WardEffect;
            Assert.NotNull(ward, "the barrier look is on");
            Assert.IsTrue(ward.ShellVisible, "the forcefield bubble is drawn while the ward protects");
            var rig = kael.GetComponent<CutoutRig2D>();
            Assert.Less(ward.Shell.sortingOrder, rig.Sorting.sortingOrder, "the bubble is behind Kael (never covers him)");
            Assert.AreEqual(rig.Sorting.sortingLayerID, ward.Shell.sortingLayerID);
            int firstFrame = ward.Frame;
            Capture("delivery_kael_barrier_a", (Vector2)kael.transform.position + Vector2.up, 3f);
            yield return WaitRealtime(.45f);
            Assert.IsTrue(power.IsWardActive && ward.ShellVisible, "still visible in the middle of the ward");
            Assert.AreNotEqual(firstFrame, ward.Frame, "the forcefield loops");
            Capture("delivery_kael_barrier_b", (Vector2)kael.transform.position + Vector2.up, 3f);
            for (float end = Time.realtimeSinceStartup + 3f; Time.realtimeSinceStartup < end && power.IsWardActive;) yield return null;
            Assert.IsFalse(power.IsWardActive, "the ward ends");
            yield return null;
            Assert.IsTrue(power.WardEffect == null, "the bubble ends with it");
            yield return WaitRealtime(.6f);
            Capture("delivery_kael_barrier_after", (Vector2)kael.transform.position + Vector2.up, 3f);

            // 2. the cuts: the new crescents, gone well before the swing's recovery ends
            foreach (var who in new[] { kael, cero })
            {
                director.Switcher.SetActiveCharacter(who);
                yield return WaitRealtime(.4f);
                var melee = who.GetComponent<MeleeAttack2D>();
                int alive = Fx2D.Alive;
                Assert.IsTrue(melee.TryAttack(), who.name + " swings");
                yield return null;
                Assert.Greater(Fx2D.Alive, alive, "the crescent appears with the swing");
                Capture("delivery_cut_" + (who == kael ? "kael" : "cero"), (Vector2)who.transform.position + Vector2.up, 2.6f);
                yield return WaitRealtime(.35f);
                Assert.LessOrEqual(Fx2D.Alive, alive, "no trail lingers after the movement");
            }

            // 3. B on a gamepad closes the pause, like Start / Esc
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                Ui.Pause.Open();
                yield return WaitRealtime(.3f);
                Assert.IsTrue(Ui.Pause.IsOpen);
                yield return Press(pad, GamepadButton.East);
                yield return WaitRealtime(.2f);
                Assert.IsFalse(Ui.Pause.IsOpen, "B closes the pause");
                Assert.AreEqual(1f, Time.timeScale, "time runs again");
            }
            finally { InputSystem.RemoveDevice(pad); }
            yield return new ExitPlayMode();
        }
        [UnityTest]
        public IEnumerator Delivery_SaveFlow_NewGameCheckpointSanctuarySwitchContinue()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssDeliverySave_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            var load = SceneManager.LoadSceneAsync("SC_MainMenu");
            while (!load.isDone) yield return null;
            yield return WaitRealtime(1.3f);
            Assert.AreEqual(-1, AbyssMainMenu.LatestSlot(out _), "no saves yet: Continue is off");
            Assert.IsFalse(GameObject.Find("CONTINUAR").GetComponent<Button>().interactable);

            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                // 1. new game with the gamepad: NUEVA PARTIDA → slot 1 → JUGAR
                EventSystem.current.SetSelectedGameObject(GameObject.Find("NUEVA PARTIDA"));
                yield return null;
                yield return Press(pad, GamepadButton.South);
                yield return WaitRealtime(.5f);
                Assert.NotNull(GameObject.Find("[INNER ABYSS] Save slots"));
                Assert.AreEqual("Play", Selected != null ? Selected.name : null, "the first slot's button is selected");
                var previous = GameplayDirector2D.Instance;
                yield return Press(pad, GamepadButton.South);
                float deadline = Time.realtimeSinceStartup + 20f;
                while (Time.realtimeSinceStartup < deadline && (GameplayDirector2D.Instance == null || GameplayDirector2D.Instance == previous || Ui == null)) yield return null;
            }
            finally { InputSystem.RemoveDevice(pad); }
            var director = GameplayDirector2D.Instance;
            Assert.NotNull(director, "the new game starts");
            Assert.AreEqual("SC_Act1_Prototype", SceneManager.GetActiveScene().name);
            Assert.AreEqual(0, GameSession.Slot, "in the chosen slot");
            Assert.IsTrue(SaveSystem.Exists(0), "the new game is saved at once");
            yield return null;
            PrologueCinematic2D.Skip();
            yield return WaitRealtime(.5f);
            GameSession.SetFlag(GameSession.CeroSwordFlag);
            GameSession.SetFlag(SisterSwordCeremony2D.MeetingFlag);
            director.ApplyWeaponState();
            yield return WaitRealtime(.3f);
            var cero = director.Cero;
            var kael = director.Kael;

            // 2. a checkpoint: touching it makes it the retry point; a death brings both back there
            Checkpoint2D checkpoint = null;
            foreach (var cp in Object.FindObjectsByType<Checkpoint2D>())
                if (checkpoint == null || Mathf.Abs(cp.transform.position.x - cero.transform.position.x) < Mathf.Abs(checkpoint.transform.position.x - cero.transform.position.x)) checkpoint = cp;
            Assert.NotNull(checkpoint);
            cero.TryWarpTo((Vector2)checkpoint.transform.position + Vector2.up * .2f);
            yield return WaitRealtime(.5f);
            Assert.AreEqual(checkpoint.Id, GameSession.RetryCheckpoint.id, "the checkpoint is registered");
            cero.TryWarpTo((Vector2)checkpoint.transform.position + new Vector2(6f, 2f));
            yield return WaitRealtime(.2f);
            director.RespawnAtCheckpoint();
            yield return WaitRealtime(.3f);
            Assert.Less(Vector2.Distance(cero.transform.position, checkpoint.transform.position), 2.5f, "back at the checkpoint");

            // 3. a sanctuary saves; switching to Kael changes only who is active
            Vector2 rest = cero.transform.position;
            director.RestAtSanctuary("test.delivery.sanctuary", rest, "Santuario de prueba", true, false);
            var before = SaveSystem.Read(0);
            Assert.IsTrue(before.hasRespawn, "the sanctuary saved a respawn point");
            director.Switcher.SetActiveCharacter(kael);
            yield return WaitRealtime(.3f);
            Assert.IsTrue(GameSession.Save("test.switch"));
            var after = SaveSystem.Read(0);
            Assert.AreEqual("Kael", after.activeCharacter, "the save knows Kael is active");
            CollectionAssert.AreEquivalent(before.flags, after.flags, "switching does not touch the story");
            CollectionAssert.AreEquivalent(before.powers, after.powers, "nor the powers");
            Assert.AreEqual(before.respawnId, after.respawnId, "nor the respawn point");
            Assert.AreEqual(before.mutagen, after.mutagen);

            // 4. back to the menu; Continue resumes there, with Kael
            director.ReturnToMenu();
            AbyssMainMenu menu = null;
            for (float end = Time.realtimeSinceStartup + 10f; Time.realtimeSinceStartup < end && menu == null;) { menu = Object.FindAnyObjectByType<AbyssMainMenu>(); yield return null; }
            yield return WaitRealtime(1.3f);
            var cont = GameObject.Find("CONTINUAR").GetComponent<Button>();
            Assert.IsTrue(cont.interactable, "Continue is on");
            Assert.AreEqual(0, AbyssMainMenu.LatestSlot(out _));
            var previousDirector = GameplayDirector2D.Instance;
            cont.onClick.Invoke();
            float wait = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < wait && (GameplayDirector2D.Instance == null || GameplayDirector2D.Instance == previousDirector)) yield return null;
            yield return WaitRealtime(1f);
            director = GameplayDirector2D.Instance;
            Assert.NotNull(director, "Continue loads the game");
            Assert.AreEqual(director.Kael, director.Active, "Kael is active again");
            Assert.Less(Vector2.Distance(director.Active.transform.position, rest), 3f, "at the sanctuary");
            Assert.IsTrue(GameSession.HasFlag(SisterSwordCeremony2D.MeetingFlag), "the story is kept");
            Capture("delivery_continue_kael");
            yield return new ExitPlayMode();
        }
    }
}
