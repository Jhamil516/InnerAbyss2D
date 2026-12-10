using System.Collections;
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
    /// Acto IV — Santuario del Pulso (09_docs/Acto_4). Increment 2: the common world IV00–IV06 — the Salida del Silencio
    /// opens after the Act III, the look back at the city (IV-01), the veins (IV-02), the sister blades examined with E
    /// (IV-03), the return artery that wakes as a shortcut, the bridge of pulses and the crust Kael cuts (IV-04), the echoes
    /// of the Aldea, the Bosque by D1 and the enfermería (IV-05…07) and the last cooperative puzzle (IV-08). Increment 3:
    /// the injection (IV-09/10), the argument (IV-11), the Dos Umbrales with the protected snapshot, the confirmation and
    /// the separation (IV-12/13); the route survives a reload and the fork restores the moment before it. Room captures.
    /// </summary>
    public sealed class InnerAbyssAct4Tests
    {
        private const float F = 37.8f;
        private static AbyssUiRoot Ui => Object.FindAnyObjectByType<AbyssUiRoot>();
        private static GameplayDirector2D director;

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

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                var ui = Ui;
                if (ui != null && ui.Dialogue.IsOpen) ui.Dialogue.Skip();
                yield return null;
            }
        }

        private static IEnumerator WaitFor(System.Func<bool> condition, float timeout)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (Time.realtimeSinceStartup < end && !condition())
            {
                var ui = Ui;
                if (ui != null && ui.Dialogue.IsOpen) ui.Dialogue.Skip();
                yield return null;
            }
        }

        /// <summary>Camera plus the UI canvas (so dialogue portraits show in the capture).</summary>
        private static void Capture(string name)
        {
            string dir = CaptureDir;
            var cam = Camera.main;
            if (string.IsNullOrEmpty(dir) || cam == null) return;
            Directory.CreateDirectory(dir);
            var canvases = Object.FindObjectsByType<Canvas>();
            var modes = new RenderMode[canvases.Length];
            var cams = new Camera[canvases.Length];
            for (int i = 0; i < canvases.Length; i++)
            {
                modes[i] = canvases[i].renderMode; cams[i] = canvases[i].worldCamera;
                if (canvases[i].isRootCanvas && modes[i] == RenderMode.ScreenSpaceOverlay) { canvases[i].renderMode = RenderMode.ScreenSpaceCamera; canvases[i].worldCamera = cam; canvases[i].planeDistance = 1f; }
            }
            Canvas.ForceUpdateCanvases();
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            for (int i = 0; i < canvases.Length; i++) { canvases[i].renderMode = modes[i]; canvases[i].worldCamera = cams[i]; }
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Object.Destroy(rt);
        }

        private static IEnumerator Visit(CharacterMotor2D a, CharacterMotor2D b, Vector2 at, string capture, float settle = 1.3f)
        {
            a.TryWarpTo(at);
            b.TryWarpTo(at + new Vector2(-1.1f, 0f));
            yield return Wait(settle);
            Capture(capture);
        }

        private static AbilityGate2D Gate(string id)
        {
            foreach (var g in Object.FindObjectsByType<AbilityGate2D>()) if (g.Id == id) return g;
            return null;
        }

        private static T Find<T>(System.Predicate<T> match) where T : Object
        {
            foreach (var o in Object.FindObjectsByType<T>()) if (match(o)) return o;
            return null;
        }

        private static IEnumerator Push(CharacterMotor2D m, float vx, float seconds, System.Func<bool> until)
        {
            for (float t = 0f; t < seconds && (until == null || !until()); t += Time.deltaTime)
            {
                m.ApplyImpulseVelocity(new Vector2(vx, m.Velocity.y));
                yield return null;
            }
        }

        private static IEnumerator LoadSanctuary(params string[] extra)
        {
            GameSession.StartNew(SaveSystem.DebugSlot);
            var previous = GameplayDirector2D.Instance;
            var load = SceneManager.LoadSceneAsync("SC_Act1_Prototype");
            while (!load.isDone) yield return null;
            float deadline = Time.realtimeSinceStartup + 15f;
            while (Time.realtimeSinceStartup < deadline && (GameplayDirector2D.Instance == null || GameplayDirector2D.Instance == previous || Ui == null))
                yield return null;
            yield return null;
            PrologueCinematic2D.Skip();
            yield return Wait(.4f);
            foreach (var f in new[] { GameSession.CeroSwordFlag, SisterSwordCeremony2D.MeetingFlag, "act1.reveal.heart", "act1.boss.crimson_sentinel", "act1.complete",
                                      "act2.entered", "ability.double_jump", "ability.triple_jump", "act2.synchrony_solved", Synchrony2D.UnlockFlag,
                                      "act2.boss.spore_mother", "act2.complete", "A3_ArrivalSeen", "A3_CityEntryAuthorized", "A3_CityHubVisited",
                                      "A3_GuardianDefeated", "act3.boss.threshold_guardian", "A3_OriginRevealed", "A3_HealingAttemptDisasterComplete",
                                      "A3_CityAftermathSeen", "A3_ExitConversationSeen", "Act3Completed" })
                GameSession.SetFlag(f);
            foreach (var f in extra) GameSession.SetFlag(f);
            foreach (var p in new[] { PowerIds.CeroInfiltration, PowerIds.CeroRupture, PowerIds.KaelPurifyingCut, PowerIds.KaelContainmentImpact })
                GameSession.UnlockPower(p);
            director = GameplayDirector2D.Instance;
            director.ApplyWeaponState();
        }

        [UnityTest, Timeout(480000)]
        public IEnumerator Act4_Common_IV00toIV06_LastSynchrony()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct4_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadSanctuary();
            yield return Wait(.4f);
            var cero = director.Cero;
            var kael = director.Kael;
            var switcher = director.Switcher;
            foreach (var id in new[] { "a4iv00", "a4iv01", "a4iv02", "a4iv03", "a4iv04", "a4iv05", "a4iv06" })
                Assert.IsTrue(System.Array.Exists(director.Layout.rooms, r => r.id == id && r.area == "sanctuary"), "room " + id);
            Assert.AreEqual("Santuario del Pulso", director.Layout.AreaNameAt(700f));
            Assert.AreEqual("_act4", director.Layout.TerrainVariantAt(700f));
            var exit = Find<FlowDoor2D>(x => x.Id == "act4.door.pulse");
            yield return WaitFor(() => exit.IsOpen, 3f);
            Assert.IsTrue(exit.IsOpen, "after the Act III the Salida del Silencio opens on the Sanctuary");
            foreach (var m in new[] { cero, kael }) m.GetComponent<CombatHealth2D>().GrantInvulnerability(9999f);

            // IV-01: the look back at the city
            yield return Visit(cero, kael, new Vector2(655.0f, F + .1f), "act4_iv00_door", .8f);
            yield return Visit(cero, kael, new Vector2(659.0f, F + .1f), "act4_iv00_reveal", 1.2f);
            yield return WaitFor(() => GameSession.HasFlag("Act4Entered") && !director.IsLocked, 12f);
            Assert.IsTrue(GameSession.HasFlag("Act4Entered"), "IV-01 · Act4Entered");
            var music = MusicDirector2D.Instance;
            yield return WaitFor(() => music.Context == MusicContext2D.Sanctuary, 2f);
            Assert.AreEqual(MusicContext2D.Sanctuary, music.Context, "the Sanctuary has its own music context");
            yield return Visit(cero, kael, new Vector2(668.0f, F + .1f), "act4_iv00");

            // IV-02: the veins, the climb of illustrated platforms
            yield return Visit(cero, kael, new Vector2(679.0f, F + .1f), "act4_iv01_talk", .3f);
            yield return WaitFor(() => GameSession.HasFlag("A4_VeinsEchoSeen"), 4f);
            Assert.IsTrue(GameSession.HasFlag("A4_VeinsEchoSeen"), "IV-02");
            yield return WaitFor(() => !director.IsLocked, 4f);
            int art = 0;
            foreach (var go in Object.FindObjectsByType<PlatformEffector2D>()) if (go.name.StartsWith("Art platform act4/")) art++;
            Assert.GreaterOrEqual(art, 15, "the Sanctuary platforms are drawn with the illustrated pieces of the sheets");
            yield return Visit(cero, kael, new Vector2(691.0f, 43.9f), "act4_iv01_climb");
            float step = cero.JumpHeight - .1f;
            foreach (var climb in new[] { new[] { F, 39.8f, 41.8f, 43.8f, 45.8f, 47.8f, 49.8f }, new[] { 25.8f, 27.8f, 29.8f, 31.8f, 33.8f, 35.8f, F },
                                          new[] { F, 39.8f, 41.8f, 43.8f, 45.8f, 47.8f, 49.8f } })
                for (int i = 1; i < climb.Length; i++) Assert.LessOrEqual(climb[i] - climb[i - 1], step, "single-jump step " + climb[i - 1] + "→" + climb[i]);

            // IV-03: the sister blades, examined with E
            var blades = Find<EchoInteractable2D>(e => e.Flag == "SisterBladesEchoSeen");
            Assert.NotNull(blades);
            yield return Visit(cero, kael, new Vector2(713.6f, 49.9f), "act4_iv02", .8f);
            blades.Interact(cero);
            for (float end = Time.realtimeSinceStartup + .6f; Time.realtimeSinceStartup < end;) yield return null;   // let it be read
            Assert.IsTrue(Ui.Dialogue.IsOpen, "the engraving speaks");
            Capture("act4_iv02_blades_talk");
            yield return WaitFor(() => GameSession.HasFlag("SisterBladesEchoSeen"), 6f);
            Assert.IsTrue(GameSession.HasFlag("SisterBladesEchoSeen"), "IV-03 · sister_blades_echo_seen");
            yield return WaitFor(() => !director.IsLocked, 3f);

            // IV03: the fallen ventricle; the return artery wakes as a shortcut to the bridge
            yield return Visit(cero, kael, new Vector2(700.0f, 25.9f), "act4_iv03");
            yield return Visit(cero, kael, new Vector2(735.0f, 25.9f), "act4_iv03_artery", .8f);
            var lift = Find<MovingPlatform2D>(m => m.Id == "act4.lift.ventricle");
            Assert.NotNull(lift);
            Assert.IsFalse(lift.IsAwake, "the return artery sleeps");
            Find<MoverValve2D>(v => Mathf.Abs(v.transform.position.x - 736f) < 1f).Interact(cero);
            Assert.IsTrue(lift.IsAwake, "its valve wakes it (shortcut IV03 → IV04)");

            // IV-04: the bridge — pressure pulses, a crust only Kael cuts (the ventricle below is the side path)
            yield return Visit(cero, kael, new Vector2(729.5f, 43.9f), "act4_iv04_talk", .3f);
            yield return WaitFor(() => GameSession.HasFlag("A4_PulseWaitSeen"), 4f);
            Assert.IsTrue(GameSession.HasFlag("A4_PulseWaitSeen"), "IV-04");
            yield return WaitFor(() => !director.IsLocked, 4f);
            Assert.GreaterOrEqual(Object.FindObjectsByType<PulseMembrane2D>().Length, 2);
            yield return Visit(cero, kael, new Vector2(744.5f, 43.9f), "act4_iv04_bridge");
            var crust = Gate("act4.gate.bridge_crust");
            Assert.IsFalse(crust.IsOpen);
            switcher.SetActiveCharacter(kael);
            yield return Wait(.3f);
            Assert.IsTrue(kael.GetComponent<PowerLoadout2D>().TrySelect(1), "Kael equips the Corte purificador");
            kael.TryWarpTo(new Vector2(750.4f, 43.9f));
            kael.FaceDirection(1);
            GameSession.RestoreEnergyFull();
            yield return Wait(.3f);
            Assert.IsTrue(kael.GetComponent<CharacterPower2D>().TryActivate());
            yield return WaitFor(() => crust.IsOpen, 2f);
            Assert.IsTrue(crust.IsOpen, "the purifying cut clears the crust of the bridge");
            switcher.SetActiveCharacter(cero);
            yield return Wait(.3f);

            // IV-05…07: the chamber of echoes; the Bosque by D1 (neutral / contain / regenerate)
            var forest = Find<EchoInteractable2D>(e => e.Flag == "EchoForestSeen");
            System.Func<string> said = () => string.Join(" ", System.Array.ConvertAll(forest.LinesForThisSave(), l => l.text));
            StringAssert.Contains("respiraba con nosotros", said(), "a save without D1 hears a neutral line");
            GameSession.SetFlag(MembraneChoice2D.ContainFlag);
            StringAssert.Contains("detener el daño", said(), "D1 = contener");
            GameSession.SetFlag(MembraneChoice2D.RegenerateFlag);
            StringAssert.Contains("parecía que la membrana sanaba", said(), "D1 = regenerar");
            yield return Visit(cero, kael, new Vector2(758.0f, F + .1f), "act4_iv05", .8f);
            Find<EchoInteractable2D>(e => e.Flag == "EchoVillageSeen").Interact(cero);
            yield return WaitFor(() => GameSession.HasFlag("EchoVillageSeen"), 6f);
            Assert.IsTrue(GameSession.HasFlag("EchoVillageSeen"), "IV-05 · echo_village_seen");
            yield return WaitFor(() => !director.IsLocked, 3f);
            forest.Interact(cero);
            yield return WaitFor(() => GameSession.HasFlag("EchoForestSeen"), 6f);
            Assert.IsTrue(GameSession.HasFlag("EchoForestSeen"), "IV-06 · echo_forest_seen");
            yield return WaitFor(() => !director.IsLocked, 3f);
            yield return Visit(cero, kael, new Vector2(774.0f, F + .1f), "act4_iv05_infirmary", .3f);
            yield return WaitFor(() => GameSession.HasFlag("EchoInfirmarySeen"), 4f);
            Assert.IsTrue(GameSession.HasFlag("EchoInfirmarySeen"), "IV-07 · echo_infirmary_seen");
            yield return WaitFor(() => !director.IsLocked, 4f);

            // IV-08: the last Synchrony — Kael wakes the diastolic anchor, Cero infiltrates the systolic niche, then F together
            var gate = Gate("act4.gate.last_sync");
            Assert.IsFalse(gate.IsOpen);
            yield return Visit(cero, kael, new Vector2(785.0f, F + .1f), "act4_iv06");
            switcher.SetActiveCharacter(kael);
            yield return Wait(.3f);
            Assert.IsTrue(kael.GetComponent<PowerLoadout2D>().TrySelect(2), "Kael equips the Impacto de contención");
            var kaelPower = kael.GetComponent<CharacterPower2D>();
            bool fired = false;
            // the purifying cut of the bridge left its cooldown (it runs while Kael is the active one): wait it out
            for (float end = Time.realtimeSinceStartup + 8f; Time.realtimeSinceStartup < end && !fired;)
            {
                kael.TryWarpTo(new Vector2(796.0f, F + 1.4f));
                GameSession.RestoreEnergyFull();
                yield return null;
                fired = kaelPower.TryActivate();
            }
            Assert.IsTrue(fired, "Kael's Impacto fires on the anchor");
            yield return WaitFor(() => !kaelPower.IsCasting, 2f);
            Assert.IsTrue(Gate("act4.seal.diastole").IsOpen, "the diastolic anchor wakes");
            switcher.SetActiveCharacter(cero);
            yield return Wait(.3f);
            cero.TryWarpTo(new Vector2(788.0f, 49.9f));
            kael.TryWarpTo(new Vector2(791.0f, F + .1f));
            yield return Wait(.4f);
            Capture("act4_iv06_systole_veil");
            yield return Push(cero, -4f, 1.5f, () => Gate("act4.veil.systole").IsOpen);
            Assert.IsTrue(Gate("act4.veil.systole").IsOpen, "Cero infiltrates the systolic veil");
            cero.TryWarpTo(new Vector2(783.8f, 49.9f));
            yield return Wait(.3f);
            Find<FlowValve2D>(v => v.Id == "act4.seal.systole").Interact(cero);
            Assert.IsTrue(GameSession.HasFlag("act4.seal.systole"), "the systolic valve beats");
            Assert.IsFalse(gate.IsOpen, "the gate waits for the two of them");
            yield return Visit(cero, kael, new Vector2(796.4f, F + .1f), "act4_iv06_talk", .3f);
            yield return WaitFor(() => GameSession.HasFlag("A4_LastSyncTalkSeen"), 4f);
            Assert.IsTrue(GameSession.HasFlag("A4_LastSyncTalkSeen"), "IV-08 talk");
            yield return WaitFor(() => !director.IsLocked, 5f);
            cero.TryWarpTo(new Vector2(797.4f, F + .1f));
            kael.TryWarpTo(new Vector2(796.2f, F + .1f));
            yield return Wait(.4f);
            var sync = Synchrony2D.Instance;
            sync.ResetCooldown();
            Assert.IsTrue(sync.TryPerform(), "the Synchrony is still available (before the choice)");
            yield return WaitFor(() => gate.IsOpen, 3f);
            Assert.IsTrue(gate.IsOpen, "the last Synchrony opens the tower");
            Capture("act4_iv06_open");
            yield return Visit(cero, kael, new Vector2(801.0f, F + .1f), "act4_iv06_beyond", .6f);
            yield return WaitFor(() => GameSession.HasFlag("LastSyncGateOpen"), 3f);
            Assert.IsTrue(GameSession.HasFlag("LastSyncGateOpen"), "last_sync_gate_open");
            Assert.IsTrue(GameSession.Save("act4.common"));
            yield return new ExitPlayMode();
        }

        private static IEnumerator RawFrames(float seconds)
        {
            for (float end = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < end;) yield return null;
        }

        /// <summary>Reloads the scene from whatever GameSession holds now (a slot or the fork just loaded).</summary>
        private static IEnumerator ReloadScene()
        {
            var previous = GameplayDirector2D.Instance;
            var load = SceneManager.LoadSceneAsync("SC_Act1_Prototype");
            while (!load.isDone) yield return null;
            float deadline = Time.realtimeSinceStartup + 15f;
            while (Time.realtimeSinceStartup < deadline && (GameplayDirector2D.Instance == null || GameplayDirector2D.Instance == previous || Ui == null))
                yield return null;
            yield return null;
            PrologueCinematic2D.Skip();
            yield return Wait(.8f);
            director = GameplayDirector2D.Instance;
        }

        private static bool SavedFlag(string flag, bool fork = false)
        {
            var data = SaveSystem.Read(GameSession.Slot, fork);
            return data != null && data.flags.Contains(flag);
        }

        [UnityTest, Timeout(480000)]
        public IEnumerator Act4_Injection_And_FinalChoice_IV07toIV08()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct4b_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadSanctuary("Act4Entered", "A4_VeinsEchoSeen", "SisterBladesEchoSeen", "A4_PulseWaitSeen", "EchoVillageSeen",
                                       "EchoForestSeen", "EchoInfirmarySeen", "A4_LastSyncTalkSeen", "act4.lift.ventricle", "act4.seal.diastole",
                                       "act4.seal.systole", "act4.gate.last_sync", "LastSyncGateOpen");
            yield return Wait(.4f);
            var cero = director.Cero;
            var kael = director.Kael;
            var switcher = director.Switcher;
            foreach (var id in new[] { "a4iv07", "a4iv08", "a4c01", "a4k01" })
                Assert.IsTrue(System.Array.Exists(director.Layout.rooms, r => r.id == id && r.area == "sanctuary"), "room " + id);
            foreach (var m in new[] { cero, kael }) m.GetComponent<CombatHealth2D>().GrantInvulnerability(9999f);
            var atrium = Find<FlowDoor2D>(x => x.Id == "act4.door.atrium");
            Assert.NotNull(atrium);
            Assert.IsFalse(atrium.IsOpen, "the Dos Umbrales stay shut until the injection exists");
            Assert.IsNull(kael.GetComponent<KaelInjection2D>(), "no injection before IV-10");

            // IV-09: the record of the containment injection (a reveal on the human window)
            yield return Visit(cero, kael, new Vector2(805.5f, F + .1f), "act4_iv07", 1.0f);
            cero.TryWarpTo(new Vector2(811.5f, F + .1f));
            kael.TryWarpTo(new Vector2(810.2f, F + .1f));
            yield return RawFrames(1.6f);
            Capture("act4_iv07_record");
            yield return WaitFor(() => GameSession.HasFlag(KaelInjection2D.DiscoveredFlag) && !director.IsLocked, 14f);
            Assert.IsTrue(GameSession.HasFlag(KaelInjection2D.DiscoveredFlag), "IV-09 · injection_discovered");
            Assert.IsFalse(GameSession.HasFlag(KaelInjection2D.Flag));

            // IV-10: Kael administers it — the overlay on his own design (cyan aura, magenta cracks), saved at the end
            cero.TryWarpTo(new Vector2(816.0f, F + .1f));
            yield return WaitFor(() => GameSession.HasFlag(KaelInjection2D.Flag), 10f);
            Assert.IsTrue(GameSession.HasFlag(KaelInjection2D.Flag), "IV-10 · kael_injected");
            yield return RawFrames(.7f);
            Capture("act4_iv07_surge");
            yield return WaitFor(() => Object.FindAnyObjectByType<InjectionScene2D>() == null && !director.IsLocked, 12f);
            Assert.IsFalse(director.IsLocked, "the injection scene releases the controls");
            var overlay = kael.GetComponent<KaelInjection2D>();
            Assert.NotNull(overlay, "Kael carries the injection");
            Assert.IsTrue(overlay.HasAura, "containment aura");
            Assert.GreaterOrEqual(overlay.CrackCount, 3, "magenta cracks on the torso and the front arm");
            Assert.IsNull(cero.GetComponent<KaelInjection2D>(), "Cero never receives it");
            Assert.IsTrue(SavedFlag(KaelInjection2D.Flag), "the injection is saved (irreversible)");
            yield return WaitFor(() => atrium.IsOpen, 3f);
            Assert.IsTrue(atrium.IsOpen, "the membrane into the Dos Umbrales opens");
            kael.TryWarpTo(new Vector2(820.0f, F + .1f));
            yield return RawFrames(.5f);
            Capture("act4_iv07_injected_kael");

            // IV-11: the argument; the companion keeps working outside the dialogue
            yield return Visit(cero, kael, new Vector2(826.0f, F + .1f), "act4_iv07_argument", .3f);
            yield return WaitFor(() => GameSession.HasFlag("A4_CannotSaveSameWay") && !director.IsLocked, 10f);
            Assert.IsTrue(GameSession.HasFlag("A4_CannotSaveSameWay"), "IV-11");
            Assert.IsTrue(switcher.SwitchingAllowed, "Tab still works before the decision");

            // IV-12: the Dos Umbrales — the protected snapshot is written on arrival, before any confirmation
            Assert.IsNull(SaveSystem.Read(GameSession.Slot, true), "no fork before IV08");
            yield return Visit(cero, kael, new Vector2(831.0f, F + .1f), "act4_iv08_arrival", .6f);
            yield return WaitFor(() => GameSession.HasFlag(FinalRoute2D.SnapshotFlag), 3f);
            Assert.IsTrue(GameSession.HasFlag(FinalRoute2D.SnapshotFlag), "PreFinalChoiceSnapshot");
            Assert.IsTrue(SavedFlag(KaelInjection2D.Flag, true), "the fork holds the injected state");
            Assert.IsFalse(SavedFlag(FinalRoute2D.CommittedFlag, true));
            yield return Visit(cero, kael, new Vector2(835.0f, F + .1f), "act4_iv08_talk", .3f);
            yield return WaitFor(() => GameSession.HasFlag("A4_TwoThresholdsSeen") && !director.IsLocked, 10f);
            Assert.IsTrue(GameSession.HasFlag("A4_TwoThresholdsSeen"), "IV-12");
            float step = cero.JumpHeight - .1f;
            foreach (var pair in new[] { (F, 39.8f), (39.8f, 41.8f), (41.8f, 43.8f), (43.8f, 45.8f) })
                Assert.LessOrEqual(pair.Item2 - pair.Item1, step, "single-jump step to Cero's ledge");

            var ceroDoor = Find<FinalThreshold2D>(x => x.Route == CharacterId.Cero);
            var kaelDoor = Find<FinalThreshold2D>(x => x.Route == CharacterId.Kael);
            Assert.NotNull(ceroDoor); Assert.NotNull(kaelDoor);
            // walking past never decides
            yield return Visit(cero, kael, new Vector2(849.6f, F + .1f), "act4_iv08_thresholds", 1.2f);
            Assert.IsFalse(FinalRoute2D.Committed, "walking past a threshold never commits");
            Assert.IsFalse(Ui.Confirm.IsOpen);
            // the confirmation says what changes; «Volver» cancels
            kaelDoor.Interact(cero);
            yield return RawFrames(.3f);
            Assert.IsTrue(Ui.Confirm.IsOpen, "an explicit confirmation");
            StringAssert.Contains("KAEL", Ui.Confirm.Title);
            StringAssert.Contains("controlarás únicamente a Kael", Ui.Confirm.Body);
            StringAssert.Contains("revivir la decisión", Ui.Confirm.Body);
            Capture("act4_iv08_confirm");
            Ui.Confirm.Answer(false);
            yield return RawFrames(.3f);
            Assert.IsFalse(FinalRoute2D.Committed, "«Volver» keeps the choice open");
            Assert.IsFalse(director.IsLocked);
            Assert.IsTrue(switcher.SwitchingAllowed);

            // «Cruzar» on Cero's threshold: the route is fixed, the separation plays (IV-13)
            cero.TryWarpTo(new Vector2(849.6f, 45.9f));
            kael.TryWarpTo(new Vector2(846.0f, F + .1f));
            yield return RawFrames(.4f);
            ceroDoor.Interact(cero);
            yield return RawFrames(.3f);
            Assert.IsTrue(Ui.Confirm.IsOpen);
            Ui.Confirm.Answer(true);
            yield return WaitFor(() => FinalRoute2D.Committed, 3f);
            Assert.IsTrue(FinalRoute2D.Committed, "FinalChoiceCommitted");
            Assert.AreEqual(CharacterId.Cero, FinalRoute2D.Route);
            Assert.IsTrue(SavedFlag(FinalRoute2D.CeroFlag), "the route is saved");
            yield return RawFrames(.9f);
            Capture("act4_iv08_separation");
            yield return WaitFor(() => !ceroDoor.Busy && !director.IsLocked, 14f);
            Assert.IsFalse(ceroDoor.Busy);
            Assert.AreSame(cero, director.Active, "Cero is the only protagonist");
            Assert.IsFalse(switcher.SwitchingAllowed, "Tab is locked for good");
            Assert.IsFalse(switcher.TrySwitchCharacter());
            Assert.IsTrue(director.CompanionAbsent);
            Assert.IsFalse(kael.GetComponent<Rigidbody2D>().simulated, "Kael has gone through his membrane");
            Assert.IsFalse(Ui.Hud.CompanionShown, "the HUD shows no companion portrait");
            var sync = Synchrony2D.Instance;
            sync.ResetCooldown();
            Assert.IsFalse(sync.TryPerform(), "no Synchrony after the decision");
            yield return WaitFor(() => Find<FlowDoor2D>(x => x.Id == "act4.door.route_cero").IsOpen, 3f);
            Assert.IsTrue(Find<FlowDoor2D>(x => x.Id == "act4.door.route_cero").IsOpen, "Cero's membrane opens");
            Assert.IsFalse(Find<FlowDoor2D>(x => x.Id == "act4.door.route_kael").IsOpen, "Kael's stays closed for Cero");
            kaelDoor.Interact(cero);
            yield return RawFrames(.2f);
            Assert.IsFalse(Ui.Confirm.IsOpen, "the other threshold cannot be taken any more");
            yield return Visit(cero, cero, new Vector2(851.0f, 45.9f), "act4_iv08_cero_alone", .8f);

            // reload the slot: the route holds
            Assert.IsTrue(GameSession.Load(GameSession.Slot));
            yield return ReloadScene();
            Assert.IsTrue(FinalRoute2D.Committed);
            Assert.AreSame(director.Cero, director.Active);
            Assert.IsFalse(director.Switcher.SwitchingAllowed, "Tab stays locked after reloading");
            Assert.IsFalse(director.Kael.GetComponent<Rigidbody2D>().simulated, "the companion stays away after reloading");
            Assert.IsFalse(Ui.Hud.CompanionShown);
            Assert.NotNull(director.Kael.GetComponent<KaelInjection2D>(), "the injection persists");

            // «Revive la decisión» (next increments) loads the fork: back before the choice, injected, both together
            Assert.IsTrue(GameSession.Load(GameSession.Slot, true));
            yield return ReloadScene();
            Assert.IsFalse(FinalRoute2D.Committed, "the fork is before the decision");
            Assert.IsTrue(GameSession.HasFlag(KaelInjection2D.Flag), "and after the injection");
            Assert.IsTrue(director.Switcher.SwitchingAllowed, "Tab works again in the fork");
            Assert.IsTrue(director.Kael.GetComponent<Rigidbody2D>().simulated);
            yield return WaitFor(() => Ui.Hud.CompanionShown, 2f);
            Assert.IsTrue(Ui.Hud.CompanionShown);
            yield return new ExitPlayMode();
        }

        private static readonly string[] AfterChoiceCero =
        {
            "Act4Entered", "A4_VeinsEchoSeen", "SisterBladesEchoSeen", "A4_PulseWaitSeen", "EchoVillageSeen", "EchoForestSeen",
            "EchoInfirmarySeen", "A4_LastSyncTalkSeen", "act4.lift.ventricle", "act4.seal.diastole", "act4.seal.systole",
            "act4.gate.last_sync", "LastSyncGateOpen", "KaelInjectionDiscovered", "KaelInjected", "A4_CannotSaveSameWay",
            "FinalChoiceAvailable", "PreFinalChoiceSnapshot", "A4_TwoThresholdsSeen", "FinalRouteCero", "FinalChoiceCommitted",
            "FinalSeparationDone"
        };

        private static Crumble2D Piece(string id) => Find<Crumble2D>(c => c.name == $"Crumble [{id}]");

        [UnityTest, Timeout(600000)]
        public IEnumerator Act4_CeroRoute_C01toC06_GreenCollapse()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct4c_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadSanctuary(AfterChoiceCero);
            yield return Wait(.6f);
            var cero = director.Cero;
            var kael = director.Kael;
            foreach (var id in new[] { "a4c01", "a4c02", "a4c03", "a4c04", "a4c05a", "a4c05b", "a4c05c", "a4c05d", "a4c05e", "a4c05f", "a4c06" })
                Assert.IsTrue(System.Array.Exists(director.Layout.rooms, r => r.id == id && r.area == "sanctuary"), "room " + id);
            Assert.AreSame(cero, director.Active, "the route of Cero is played by Cero alone");
            Assert.IsFalse(director.Switcher.SwitchingAllowed);
            Assert.IsFalse(kael.GetComponent<Rigidbody2D>().simulated);
            var health = director.HealthOf(cero);

            // IV-C01: the conduit; membranes that recognise her (Infiltración)
            yield return WaitFor(() => Find<FlowDoor2D>(x => x.Id == "act4.door.route_cero").IsOpen, 3f);
            yield return Visit(cero, cero, new Vector2(855.5f, 45.9f), "act4_c01", .3f);
            yield return WaitFor(() => GameSession.HasFlag("A4C_ConduitSeen") && !director.IsLocked, 8f);
            Assert.IsTrue(GameSession.HasFlag("A4C_ConduitSeen"), "IV-C01");
            foreach (var (veil, x) in new[] { ("act4.c01.veil_a", 857.4f), ("act4.c01.veil_b", 863.9f) })
            {
                Assert.IsFalse(Gate(veil).IsOpen);
                cero.TryWarpTo(new Vector2(x, 45.9f));
                yield return Wait(.2f);
                yield return Push(cero, 4f, 1.5f, () => Gate(veil).IsOpen);
                Assert.IsTrue(Gate(veil).IsOpen, "Cero infiltrates " + veil);
            }

            // IV-C02: the spine — double-jump steps, a fragile branch, a last step only the triple jump reaches
            yield return Visit(cero, cero, new Vector2(872.0f, 45.9f), "act4_c02_foot", .3f);
            yield return WaitFor(() => GameSession.HasFlag("A4C_SpineSeen") && !director.IsLocked, 6f);
            Assert.IsTrue(GameSession.HasFlag("A4C_SpineSeen"), "IV-C02");
            Assert.AreEqual(2, cero.ExtraAirJumps, "Cero has the triple jump");
            System.Func<int, float> reach = air => cero.JumpHeight * (1f + .9f * air) - .35f;
            foreach (var (from, to) in new[] { (45.8f, 49.8f), (49.8f, 53.8f), (53.8f, 55.8f), (55.8f, 61.8f) })
                Assert.LessOrEqual(to - from, reach(2), $"the spine step {from}→{to} is within the triple jump");
            Assert.Greater(61.8f - 55.8f, reach(1), "the last step asks for the triple jump");
            var branch = Piece("act4.c02.branch");
            Assert.NotNull(branch, "the fragile branch");
            cero.TryWarpTo(new Vector2(877.2f, 53.9f));
            yield return RawFrames(.25f);
            Capture("act4_c02_branch");
            yield return RawFrames(1.2f);
            Assert.AreEqual(Crumble2D.State.Fallen, branch.Current, "the branch gives way under her");
            cero.TryWarpTo(new Vector2(872.0f, 45.9f));
            yield return WaitFor(() => branch.Current == Crumble2D.State.Solid, 6f);
            Assert.AreEqual(Crumble2D.State.Solid, branch.Current, "and grows back (never a softlock)");
            yield return Visit(cero, cero, new Vector2(872.2f, 55.9f), "act4_c02_spine", .8f);
            yield return Visit(cero, cero, new Vector2(886.0f, 61.9f), "act4_c02_ledge", .8f);

            // IV-C03: the optional pit — the membrane she «restored»
            yield return Visit(cero, cero, new Vector2(884.0f, 37.9f), "act4_c03", .8f);
            Find<EchoInteractable2D>(e => e.Flag == "A4C_MutationEchoSeen").Interact(cero);
            yield return WaitFor(() => GameSession.HasFlag("A4C_MutationEchoSeen"), 6f);
            Assert.IsTrue(GameSession.HasFlag("A4C_MutationEchoSeen"), "IV-C03");
            yield return WaitFor(() => !director.IsLocked, 3f);
            foreach (var (from, to) in new[] { (37.8f, 41.8f), (41.8f, 45.8f), (45.8f, 49.8f), (49.8f, 53.8f) })
                Assert.LessOrEqual(to - from, reach(1), "the way back up from the pit");

            // IV-C04: the inverted artery — the Ruptura opens the fragile wall
            var wall = Gate("act4.c04.rupture_wall");
            Assert.IsFalse(wall.IsOpen);
            yield return Visit(cero, cero, new Vector2(900.0f, 53.9f), "act4_c04", .8f);
            Assert.IsTrue(cero.GetComponent<PowerLoadout2D>().TrySelect(2), "Cero equips the Ruptura");
            var power = cero.GetComponent<CharacterPower2D>();
            for (float end = Time.realtimeSinceStartup + 8f; Time.realtimeSinceStartup < end && !wall.IsOpen;)
            {
                cero.TryWarpTo(new Vector2(909.4f, 53.9f));
                cero.FaceDirection(1);
                GameSession.RestoreEnergyFull();
                yield return null;
                if (power.TryActivate()) yield return WaitFor(() => !power.IsCasting, 2f);
            }
            Assert.IsTrue(wall.IsOpen, "the Ruptura opens the inverted artery");
            health.RestoreFull(.1f);

            // IV-C05: the escape — ten sections of one collapse (A … F), checkpoints at every transition
            string[] order = { "act4.esc.a", "act4.esc.b", "act4.esc.c1", "act4.esc.c2", "act4.esc.d", "act4.esc.e1", "act4.esc.e2", "act4.esc.e3", "act4.esc.f1", "act4.esc.f2" };
            var sections = new System.Collections.Generic.List<CollapseChase2D>();
            foreach (var id in order)
            {
                var s = CollapseChase2D.Find(id);
                Assert.NotNull(s, id);
                Assert.AreEqual("act4.chase.green", s.Group, "one escape");
                Assert.AreEqual(CollapseChase2D.Phase.Dormant, s.Current);
                sections.Add(s);
            }
            Assert.IsTrue(sections[9].IsFinal, "only the last section saves and seals");
            int ups = 0, downs = 0, lefts = 0, rights = 0;
            foreach (var s in sections) { if (s.Direction.y > 0) ups++; else if (s.Direction.y < 0) downs++; else if (s.Direction.x < 0) lefts++; else rights++; }
            Assert.GreaterOrEqual(ups, 2, "ascents"); Assert.GreaterOrEqual(downs, 3, "descents"); Assert.GreaterOrEqual(lefts, 2, "escapes back west");
            float faster = 0f;
            foreach (var s in sections) if (s.Direction.y == 0f) faster = Mathf.Max(faster, s.Speed);
            Assert.Greater(faster, 4.4f, "the collapse runs faster than before (3.4)");
            float pathLength = 0f;
            for (int i = 0; i < sections.Count; i++)
                pathLength += Mathf.Abs(sections[i].ProgressOf(sections[i].FinishPoint) - sections[i].ProgressOf(sections[i].transform.position));
            Debug.Log($"[ESCAPE] path length {pathLength:0} u over {sections.Count} sections");
            Assert.Greater(pathLength, 450f, "a long escape (the old one was 59 u)");

            // the reach of every mandatory step (Cero: double ≤ reach(1), triple ≤ reach(2))
            foreach (var (from, to) in new[] { (51.8f, 55.8f), (55.8f, 57.8f), (57.8f, 61.4f), (61.4f, 65.0f), (67.4f, 71.4f), (71.4f, 75.4f), (80.2f, 84.2f),
                                               (84.2f, 88.2f), (88.2f, 92.2f), (92.2f, 96.2f), (96.2f, 100.2f), (100.2f, 103.2f), (103.2f, 106.0f) })
                Assert.LessOrEqual(to - from, reach(1), $"ascent step {from}→{to} (double jump)");
            // (playtest 2026-12-10: the 88.2→94.0 triple-jump step of B was too hard to hit and is now +4 steps)
            foreach (var (from, to) in new[] { (75.4f, 80.2f), (61.0f, 67.0f), (40.0f, 46.0f) })
            {
                Assert.LessOrEqual(to - from, reach(2), $"triple-jump step {from}→{to}");
                Assert.Greater(to - from, reach(1) - .3f, $"{from}→{to} asks for the triple jump");
            }
            // energy right before every Ruptura (and the restart refills it)
            foreach (var wallId in new[] { "act4.esc.d.rupture", "act4.esc.f.rupture" })
            {
                var g = Gate(wallId);
                Assert.NotNull(g, wallId);
                int nodes = 0;
                foreach (var n in Object.FindObjectsByType<ResourceNode2D>())
                {
                    float dx = Mathf.Abs(n.transform.position.x - g.transform.position.x), dy = Mathf.Abs(n.transform.position.y - g.transform.position.y);
                    if (dx < 8f && dy < 12f) nodes++;   // the gate's position is the centre of its (tall) wall
                }
                Assert.GreaterOrEqual(nodes, 2, "two energy nodes before " + wallId + " (Ruptura costs 2)");
            }

            // A · the first collapse: a chamber that seemed stable
            cero.TryWarpTo(new Vector2(925.0f, 53.9f));
            yield return Wait(.4f);
            cero.TryWarpTo(new Vector2(931.0f, 53.9f));
            yield return RawFrames(1.0f);
            Capture("act4_esc_a_intro");
            yield return WaitFor(() => sections[0].Current == CollapseChase2D.Phase.Running, 12f);
            Assert.AreEqual(CollapseChase2D.Phase.Running, sections[0].Current, "the first collapse");
            yield return MusicExpect.Context(MusicContext2D.EscapeCero, "km_feral_chase");
            yield return RawFrames(.6f);
            Capture("act4_esc_a");
            var watched = Piece("act4.esc.a/02");
            bool warned = false;
            cero.TryWarpTo(new Vector2(958.5f, 53.5f));
            for (float end = Time.realtimeSinceStartup + 10f; Time.realtimeSinceStartup < end && watched.Current != Crumble2D.State.Fallen;)
            {
                if (watched.Current == Crumble2D.State.Warning) warned = true;
                yield return null;
            }
            Assert.IsTrue(warned, "a piece warns before it falls");
            Assert.AreEqual(Crumble2D.State.Fallen, watched.Current, "and falls when the collapse arrives");
            Assert.IsFalse(watched.IsSolid, "a fallen piece no longer holds anyone (visual and collision in sync)");

            // through each section: its trigger starts it (the previous one hands over), its finish ends it
            string[] captures = { null, "act4_esc_b", "act4_esc_c1", "act4_esc_c2", "act4_esc_d", "act4_esc_e1", "act4_esc_e2", "act4_esc_e3", "act4_esc_f1", "act4_esc_f2" };
            for (int i = 0; i < sections.Count; i++)
            {
                var s = sections[i];
                if (i > 0)
                {
                    cero.TryWarpTo((Vector2)s.transform.position + Vector2.up * .1f);
                    yield return WaitFor(() => s.Current == CollapseChase2D.Phase.Running, 6f);
                    Assert.AreEqual(CollapseChase2D.Phase.Running, s.Current, s.Id + " starts at its trigger");
                    Assert.AreNotEqual(CollapseChase2D.Phase.Running, sections[i - 1].Current, "one front at a time");
                    yield return RawFrames(1.1f);
                    if (captures[i] != null) Capture(captures[i]);
                }
                if (s.Id == "act4.esc.b")
                {
                    // the collapse rises below: stand still on the middle slab — a hit, back with the same lead and full energy
                    cero.TryWarpTo(new Vector2(989.0f, 80.3f));
                    yield return RawFrames(.3f);
                    Assert.Less(Vector2.Distance(new Vector2(989f, 80.2f), GameSession.RetryCheckpoint.position), .4f, "the middle checkpoint of the ascent");
                    GameSession.TrySpendEnergy(GameSession.Data.energy);
                    int hp0 = health.CurrentHealth, hits0 = s.Hits;
                    yield return WaitFor(() => s.Hits > hits0, 20f);
                    Assert.Greater(s.Hits, hits0, "the rising collapse reaches her");
                    Assert.AreEqual(hp0 - 1, health.CurrentHealth, "one point of health");
                    Assert.AreEqual(80.2f - s.LeadDistance, s.Front, .6f, "the same lead");
                    Assert.Greater(GameSession.Data.energy, 0, "energy restored at the restart");
                    yield return RawFrames(.4f);
                    Capture("act4_esc_b_retry");
                    health.RestoreFull(.1f);
                }
                if (s.Id == "act4.esc.c2")
                {
                    var hazards = Object.FindObjectsByType<FallingHazard2D>();
                    Assert.GreaterOrEqual(hazards.Length, 3, "chunks that fall from above (marked first)");
                    cero.TryWarpTo(new Vector2(1087.0f, 98.5f));
                    for (float end = Time.realtimeSinceStartup + 6f; Time.realtimeSinceStartup < end;)
                    {
                        int drops = 0;
                        foreach (var h in hazards) drops += h.Drops;
                        if (drops > 0) break;
                        yield return null;
                    }
                    int total = 0;
                    foreach (var h in hazards) total += h.Drops;
                    Assert.Greater(total, 0, "they fall while the descent runs");
                    health.RestoreFull(.1f);
                }
                if (s.Id == "act4.esc.d")
                {
                    // Infiltración through the infected veil, then the Ruptura on the fragile wall (energy from the nodes)
                    var veil = Gate("act4.esc.d.veil");
                    cero.TryWarpTo(new Vector2(1139.6f, 67.1f));
                    yield return RawFrames(.15f);
                    yield return Push(cero, 4f, 1.5f, () => veil.IsOpen);
                    Assert.IsTrue(veil.IsOpen, "Infiltración");
                    yield return RuptureAt(cero, "act4.esc.d.rupture", new Vector2(1153.6f, 61.1f));
                }
                if (s.Id == "act4.esc.f1")
                {
                    // the floor gives way under her feet: she falls through the chamber of D to the bottom band
                    cero.TryWarpTo(new Vector2(1117.0f, 80.1f));
                    yield return WaitFor(() => cero.transform.position.y < 50f, 6f);
                    Assert.Less(cero.transform.position.y, 50f, "the slab cracks and she falls through");
                    health.RestoreFull(.1f);
                }
                if (s.Id == "act4.esc.f2")
                {
                    var veil = Gate("act4.esc.f.veil");
                    cero.TryWarpTo(new Vector2(1083.4f, 46.1f));
                    yield return RawFrames(.15f);
                    yield return Push(cero, -4f, 1.5f, () => veil.IsOpen);
                    Assert.IsTrue(veil.IsOpen, "Infiltración, again");
                    yield return RuptureAt(cero, "act4.esc.f.rupture", new Vector2(1077.4f, 46.1f));
                    yield return RawFrames(.3f);
                    Capture("act4_esc_f2_last");
                }
                // she reaches the end of the section
                cero.TryWarpTo(s.FinishPoint + Vector2.up * .1f - s.Direction * .2f + s.Direction * .6f);
                yield return WaitFor(() => s.Current == CollapseChase2D.Phase.Done, 4f);
                Assert.AreEqual(CollapseChase2D.Phase.Done, s.Current, s.Id + " is crossed");
                health.RestoreFull(.1f);
            }
            Assert.IsTrue(GameSession.HasFlag("act4.chase.green"), "the escape is complete");
            Assert.IsTrue(SavedFlag("act4.chase.green"), "saved after the escape");
            yield return RawFrames(1.2f);
            Capture("act4_esc_pullback");
            yield return WaitFor(() => GameObject.Find("Collapsed corridor (sealed)") != null, 4f);
            Assert.NotNull(GameObject.Find("Collapsed corridor (sealed)"), "the way behind stays collapsed");
            foreach (var s in sections) Assert.AreEqual(CollapseChase2D.Phase.Done, s.Current, s.Id + " collapsed");

            // IV-C06: the antechamber — the last safe point, a free sanctuary, the sister blade
            yield return Visit(cero, cero, new Vector2(1050.0f, F + .1f), "act4_c06", .3f);
            for (float end = Time.realtimeSinceStartup + 2.2f; Time.realtimeSinceStartup < end && !Ui.Dialogue.IsOpen;) yield return null;
            yield return RawFrames(.6f);
            Capture("act4_c06_blade");
            yield return WaitFor(() => GameSession.HasFlag("A4C_AnteroomSeen") && !director.IsLocked, 14f);
            Assert.IsTrue(GameSession.HasFlag("A4C_AnteroomSeen"), "IV-C06");
            Assert.NotNull(Find<Sanctuary2D>(s => s.transform.position.x > 1042f && s.transform.position.x < 1074f), "a free sanctuary after the escape");
            foreach (var e in director.Layout.enemies)
                Assert.IsFalse(e.x > 1040f && e.x < 1076f && e.y < 46f, "no enemy between the post-escape checkpoint and the duel");

            // reload: the escape is not repeated, Cero starts after it (in front of the arena)
            Assert.IsTrue(GameSession.Load(GameSession.Slot));
            yield return ReloadScene();
            Assert.Less(Mathf.Abs(director.Cero.transform.position.x - 1068f), 6f, "the respawn is in the Antesala");
            Assert.Less(director.Cero.transform.position.y, 42f);
            foreach (var id in order) Assert.AreEqual(CollapseChase2D.Phase.Done, CollapseChase2D.Find(id).Current, id + " does not replay");
            Assert.NotNull(GameObject.Find("Collapsed corridor (sealed)"));
            Assert.AreSame(director.Cero, director.Active);
            yield return new ExitPlayMode();
        }

        /// <summary>Cero selects the Ruptura and opens a fragile wall (the energy nodes before it are touched first).</summary>
        /// <summary>Kael's Impacto de contención on a fracture plate or an anchor (energy topped up if needed).</summary>
        private static IEnumerator ImpactAt(CharacterMotor2D kael, string gateId, Vector2 stand)
        {
            var gate = Gate(gateId);
            Assert.NotNull(gate, gateId);
            Assert.IsTrue(kael.GetComponent<PowerLoadout2D>().TrySelect(2), "Impacto de contención");
            var power = kael.GetComponent<CharacterPower2D>();
            for (float end = Time.realtimeSinceStartup + 10f; Time.realtimeSinceStartup < end && !gate.IsOpen;)
            {
                kael.TryWarpTo(stand);
                if (GameSession.Data.energy < 2) GameSession.RestoreEnergyFull();
                yield return null;
                if (power.TryActivate()) yield return WaitFor(() => !power.IsCasting, 2f);
            }
            Assert.IsTrue(gate.IsOpen, "the Impacto opens " + gateId);
        }

        /// <summary>Kael's Corte purificador on a crust.</summary>
        private static IEnumerator CutAt(CharacterMotor2D kael, string gateId, Vector2 stand, int face)
        {
            var gate = Gate(gateId);
            Assert.NotNull(gate, gateId);
            Assert.IsTrue(kael.GetComponent<PowerLoadout2D>().TrySelect(1), "Corte purificador");
            var power = kael.GetComponent<CharacterPower2D>();
            for (float end = Time.realtimeSinceStartup + 8f; Time.realtimeSinceStartup < end && !gate.IsOpen;)
            {
                kael.TryWarpTo(stand);
                kael.FaceDirection(face);
                if (GameSession.Data.energy < 2) GameSession.RestoreEnergyFull();
                yield return null;
                if (power.TryActivate()) yield return WaitFor(() => !power.IsCasting, 2f);
            }
            Assert.IsTrue(gate.IsOpen, "the Corte purificador clears " + gateId);
        }

        private static IEnumerator RuptureAt(CharacterMotor2D cero, string wallId, Vector2 stand)
        {
            var wall = Gate(wallId);
            Assert.IsTrue(cero.GetComponent<PowerLoadout2D>().TrySelect(2), "Ruptura");
            var power = cero.GetComponent<CharacterPower2D>();
            for (float end = Time.realtimeSinceStartup + 8f; Time.realtimeSinceStartup < end && !wall.IsOpen;)
            {
                cero.TryWarpTo(stand);
                cero.FaceDirection(wall.transform.position.x > stand.x ? 1 : -1);
                if (GameSession.Data.energy < 2) GameSession.RestoreEnergyFull();
                yield return null;
                if (power.TryActivate()) yield return WaitFor(() => !power.IsCasting, 2f);
            }
            Assert.IsTrue(wall.IsOpen, "Ruptura opens " + wallId);
        }

        private static PressureWave2D WaveNear(CharacterMotor2D m, float distance)
        {
            foreach (var w in Object.FindObjectsByType<PressureWave2D>())
                if (Mathf.Abs(w.transform.position.x - m.transform.position.x) < distance) return w;
            return null;
        }

        /// <summary>Kael stands before a membrane facing it and guards (or parries at the last moment) until it recoils.</summary>
        private static IEnumerator DefendAt(CharacterMotor2D kael, PressureGate2D gate, Vector2 stand, bool parry, string capture, int face = 1)
        {
            var defense = kael.GetComponent<ProtagonistDefense2D>();
            kael.TryWarpTo(stand);
            kael.FaceDirection(face);
            defense.SimulatedGuard = !parry;
            bool shot = capture == null;
            for (float end = Time.realtimeSinceStartup + 8f; Time.realtimeSinceStartup < end && !gate.IsOpen;)
            {
                kael.FaceDirection(face);
                var wave = WaveNear(kael, 1.6f);
                if (!shot && WaveNear(kael, 3.2f) != null) { shot = true; Capture(capture); }
                if (parry && wave != null) { defense.SimulatedGuard = true; defense.PressDefendNow(); }
                yield return null;
            }
            defense.SimulatedGuard = false;
        }

        private static readonly string[] AfterChoiceKael =
        {
            "Act4Entered", "A4_VeinsEchoSeen", "SisterBladesEchoSeen", "A4_PulseWaitSeen", "EchoVillageSeen", "EchoForestSeen",
            "EchoInfirmarySeen", "A4_LastSyncTalkSeen", "act4.lift.ventricle", "act4.seal.diastole", "act4.seal.systole",
            "act4.gate.last_sync", "LastSyncGateOpen", "KaelInjectionDiscovered", "KaelInjected", "A4_CannotSaveSameWay",
            "FinalChoiceAvailable", "PreFinalChoiceSnapshot", "A4_TwoThresholdsSeen", "FinalRouteKael", "FinalChoiceCommitted",
            "FinalSeparationDone"
        };

        [UnityTest, Timeout(600000)]
        public IEnumerator Act4_KaelRoute_K01toK06_CyanCollapse()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct4k_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadSanctuary(AfterChoiceKael);
            yield return Wait(.6f);
            var kael = director.Kael;
            var cero = director.Cero;
            foreach (var id in new[] { "a4k01", "a4k02", "a4k03", "a4k04", "a4k05a", "a4k05b", "a4k05c", "a4k05d", "a4k05e", "a4k05f", "a4k06" })
                Assert.IsTrue(System.Array.Exists(director.Layout.rooms, r => r.id == id && r.area == "sanctuary"), "room " + id);
            Assert.AreSame(kael, director.Active, "the route of Kael is played by Kael alone");
            Assert.IsFalse(director.Switcher.SwitchingAllowed);
            Assert.IsFalse(cero.GetComponent<Rigidbody2D>().simulated);
            Assert.NotNull(kael.GetComponent<KaelInjection2D>(), "he carries the injection");
            Assert.AreEqual(1, kael.ExtraAirJumps, "Kael has the double jump, not Cero's triple");
            var health = director.HealthOf(kael);
            System.Func<int, float> reach = air => kael.JumpHeight * (1f + .9f * air) - .35f;

            // IV-K01: containment; the first membrane — an unguarded wave hurts, the barrier opens it, a parry opens it longer
            yield return WaitFor(() => Find<FlowDoor2D>(x => x.Id == "act4.door.route_kael").IsOpen, 3f);
            yield return Visit(kael, kael, new Vector2(855.0f, F + .1f), "act4_k01", .3f);
            yield return WaitFor(() => GameSession.HasFlag("A4K_ContainmentSeen") && !director.IsLocked, 8f);
            Assert.IsTrue(GameSession.HasFlag("A4K_ContainmentSeen"), "IV-K01");
            var k01 = Find<PressureGate2D>(g => g.Id == "act4.k01.membrane");
            Assert.NotNull(k01);
            Assert.IsFalse(k01.IsOpen, "a closed containment membrane");
            int hp = health.CurrentHealth;
            kael.TryWarpTo(new Vector2(857.4f, F + .1f));
            kael.FaceDirection(1);
            yield return WaitFor(() => health.CurrentHealth < hp, 7f);
            Assert.AreEqual(hp - 1, health.CurrentHealth, "an unguarded wave costs one point of health");
            Assert.IsFalse(k01.IsOpen, "and the membrane stays shut");
            health.RestoreFull(.1f);
            yield return RawFrames(1.2f);   // the hit's invulnerability passes
            yield return DefendAt(kael, k01, new Vector2(857.4f, F + .1f), false, "act4_k01_wave");
            Assert.IsTrue(k01.IsOpen, "the barrier makes it recoil open");
            Assert.AreEqual("block", k01.LastOpenedBy);
            Capture("act4_k01_open");
            yield return WaitFor(() => !k01.IsOpen, 4f);
            Assert.IsFalse(k01.IsOpen, "it closes again after a short window");
            yield return DefendAt(kael, k01, new Vector2(857.4f, F + .1f), true, null);
            Assert.IsTrue(k01.IsOpen);
            Assert.AreEqual("parry", k01.LastOpenedBy, "a parry opens it longer");
            Assert.Greater(PressureGate2D.ParryWindow, PressureGate2D.BlockWindow);

            // IV-K02: the radial column — double-jump steps, a membrane exhaling along the ledge
            yield return Visit(kael, kael, new Vector2(860.0f, 21.9f), "act4_k02_junction", .6f);
            yield return Visit(kael, kael, new Vector2(873.0f, 21.9f), "act4_k02", .3f);
            yield return WaitFor(() => GameSession.HasFlag("A4K_ColumnsSeen") && !director.IsLocked, 6f);
            Assert.IsTrue(GameSession.HasFlag("A4K_ColumnsSeen"), "IV-K02");
            foreach (var (from, to) in new[] { (21.8f, 25.4f), (25.4f, 29.0f) })
                Assert.LessOrEqual(to - from, reach(1), $"the column step {from}→{to} is within Kael's double jump");
            var k02 = Find<PressureGate2D>(g => g.Id == "act4.k02.membrane");
            yield return DefendAt(kael, k02, new Vector2(893.6f, 29.1f), false, "act4_k02_wave");
            Assert.IsTrue(k02.IsOpen, "the ledge membrane recoils");

            // IV-K03: the optional pit — the record of the injection
            yield return Visit(kael, kael, new Vector2(882.0f, 9.9f), "act4_k03", .8f);
            Find<EchoInteractable2D>(e => e.Flag == "A4K_MandatesRecordSeen").Interact(kael);
            yield return WaitFor(() => GameSession.HasFlag("A4K_MandatesRecordSeen"), 6f);
            Assert.IsTrue(GameSession.HasFlag("A4K_MandatesRecordSeen"), "IV-K03");
            yield return WaitFor(() => !director.IsLocked, 3f);
            foreach (var (from, to) in new[] { (9.8f, 13.64f), (13.64f, 17.48f), (17.48f, 21.32f), (21.32f, 25.16f), (25.16f, 29.0f) })
                Assert.LessOrEqual(to - from, reach(1), "the shaft back up from the pit");

            // IV-K04: the ring of pressure — the crust (Corte purificador), the anchor (Impacto), the column it wakes
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
                if (e.transform.position.x > 908f && e.transform.position.x < 927f) e.gameObject.SetActive(false);   // not this test's subject
            yield return Visit(kael, kael, new Vector2(909.5f, 29.1f), "act4_k04", .8f);
            var crust = Gate("act4.k04.crust");
            var anchor = Gate("act4.k04.anchor");
            var column = Find<MovingPlatform2D>(m => m.Id == "act4.k04.column");
            Assert.NotNull(column);
            Assert.IsFalse(column.IsAwake, "the column sleeps");
            Assert.IsNull(Find<MoverValve2D>(v => Mathf.Abs(v.transform.position.x - 924.5f) < 6f), "no valve: only the Impacto wakes it");
            Assert.Greater(35.8f - 29.0f, reach(1), "the conduit above is out of reach without the column");
            var power = kael.GetComponent<CharacterPower2D>();
            Assert.IsTrue(kael.GetComponent<PowerLoadout2D>().TrySelect(1), "Corte purificador");
            for (float end = Time.realtimeSinceStartup + 8f; Time.realtimeSinceStartup < end && !crust.IsOpen;)
            {
                kael.TryWarpTo(new Vector2(911.4f, 29.1f));
                kael.FaceDirection(1);
                GameSession.RestoreEnergyFull();
                yield return null;
                if (power.TryActivate()) yield return WaitFor(() => !power.IsCasting, 2f);
            }
            Assert.IsTrue(crust.IsOpen, "the purifying cut clears the passage");
            Assert.IsTrue(kael.GetComponent<PowerLoadout2D>().TrySelect(2), "Impacto de contención");
            for (float end = Time.realtimeSinceStartup + 10f; Time.realtimeSinceStartup < end && !anchor.IsOpen;)
            {
                kael.TryWarpTo(new Vector2(920.6f, 30.4f));
                GameSession.RestoreEnergyFull();
                yield return null;
                if (power.TryActivate()) yield return WaitFor(() => !power.IsCasting, 2f);
            }
            Assert.IsTrue(anchor.IsOpen, "the Impacto wakes the anchor");
            yield return WaitFor(() => column.IsAwake, 2f);
            Assert.IsTrue(column.IsAwake, "and the column rises to the conduit");
            yield return Visit(kael, kael, new Vector2(922.0f, 29.1f), "act4_k04_column", 1.6f);
            health.RestoreFull(.1f);

            // IV-K05: the escape — six sections A–F (twelve fronts), checkpoints at every transition
            string[] order = { "act4.kesc.a1", "act4.kesc.a2", "act4.kesc.a3", "act4.kesc.a4", "act4.kesc.a5", "act4.kesc.b", "act4.kesc.c",
                               "act4.kesc.d", "act4.kesc.e", "act4.kesc.f1", "act4.kesc.f2", "act4.kesc.f3" };
            var sections = new System.Collections.Generic.List<CollapseChase2D>();
            foreach (var id in order)
            {
                var s = CollapseChase2D.Find(id);
                Assert.NotNull(s, id);
                Assert.AreEqual("act4.chase.cyan", s.Group, "one escape");
                Assert.AreEqual(CollapseChase2D.Phase.Dormant, s.Current);
                Assert.Less(s.Speed, 4.4f, "a speed adapted to Kael's base movement: " + id);
                sections.Add(s);
            }
            Assert.IsTrue(sections[sections.Count - 1].IsFinal, "only the last section saves and seals");
            int ups = 0, downs = 0, lefts = 0, rights = 0;
            foreach (var s in sections) { if (s.Direction.y > 0) ups++; else if (s.Direction.y < 0) downs++; else if (s.Direction.x < 0) lefts++; else rights++; }
            Assert.GreaterOrEqual(ups, 3, "ascents"); Assert.GreaterOrEqual(downs, 1, "a descent"); Assert.GreaterOrEqual(lefts, 3, "changes of direction");
            Assert.GreaterOrEqual(rights, 4);
            float pathLength = 0f;
            for (int i = 0; i < sections.Count; i++)
                pathLength += Mathf.Abs(sections[i].ProgressOf(sections[i].FinishPoint) - sections[i].ProgressOf(sections[i].transform.position));
            Debug.Log($"[KAEL ESCAPE] path length {pathLength:0} u over {sections.Count} sections");
            Assert.Greater(pathLength, 880f, "a long escape (the old one was 50 u; Cero's is 564 u)");
            // every mandatory step within the double jump (B: the ascent; C: where the routes meet; F: ribs and dips)
            for (float y = -20f; y < 10.6f - .01f; y += 3.4f)
                Assert.LessOrEqual(3.4f, reach(1), $"ascent step {y:0.0}");
            foreach (var (from, to) in new[] { (0f, 3.2f), (22f, 24.8f), (19.4f, 22f), (-72.6f, -70f), (-36f, -32f) })
                Assert.LessOrEqual(to - from, reach(1), $"step {from}→{to}");
            // energy before every mandatory power (the restart also refills it)
            foreach (var gateId in new[] { "act4.kesc.d.plate1", "act4.kesc.d.plate2", "act4.kesc.e.crust1", "act4.kesc.e.crust2", "act4.kesc.e.anchor",
                                           "act4.kesc.f2.crust", "act4.kesc.f3.anchor" })
            {
                var g = Gate(gateId);
                Assert.NotNull(g, gateId);
                int nodes = 0;
                foreach (var n in Object.FindObjectsByType<ResourceNode2D>())
                {
                    float dx = Mathf.Abs(n.transform.position.x - g.transform.position.x), dy = Mathf.Abs(n.transform.position.y - g.transform.position.y);
                    if (dx < 12f && dy < 14f) nodes++;
                }
                Assert.GreaterOrEqual(nodes, 2, "two energy nodes before " + gateId + " (2 energy)");
            }
            Assert.GreaterOrEqual(Object.FindObjectsByType<SpitPod2D>().Length, 12, "pods that spit (guard / parry)");
            Assert.GreaterOrEqual(Object.FindObjectsByType<CollapseWave2D>().Length, 3, "waves of the collapse (barrier)");
            var defense = kael.GetComponent<ProtagonistDefense2D>();
            var injection = kael.GetComponent<KaelInjection2D>();

            // A · the sanctuary breaks: the chest, the knee, the collapse, and he takes his body back
            int seizures = injection.Seizures;
            kael.TryWarpTo(new Vector2(941.0f, 35.9f));
            yield return Wait(.4f);
            kael.TryWarpTo(new Vector2(944.0f, 35.9f));
            yield return RawFrames(1.6f);
            Capture("act4_kesc_a_chest");
            yield return RawFrames(2.4f);
            Capture("act4_kesc_a_knee");
            yield return WaitFor(() => sections[0].Current == CollapseChase2D.Phase.Running, 30f);
            Assert.AreEqual(CollapseChase2D.Phase.Running, sections[0].Current, "the sanctuary breaks");
            yield return MusicExpect.Context(MusicContext2D.EscapeKael, "km_chase");
            Assert.Greater(injection.Seizures, seizures, "the injection takes his arm for a moment (IV-K05)");
            Assert.IsFalse(director.IsLocked, "and the escape is played");
            yield return RawFrames(.6f);
            Capture("act4_kesc_a1");

            string[] captures = { null, "act4_kesc_a2", "act4_kesc_a3", "act4_kesc_a4", "act4_kesc_a5", "act4_kesc_b", "act4_kesc_c",
                                  "act4_kesc_d", "act4_kesc_e", "act4_kesc_f1", "act4_kesc_f2", "act4_kesc_f3" };
            for (int i = 1; i < sections.Count; i++)
            {
                var s = sections[i];
                health.RestoreFull(.1f);
                kael.TryWarpTo((Vector2)s.transform.position + Vector2.up * .1f);
                if (s.Id == "act4.kesc.d")
                {
                    // the plate across the top of the shaft: Impacto (two energy, the nodes stand by it)
                    yield return ImpactAt(kael, "act4.kesc.d.plate1", new Vector2(1175.6f, 4.6f));
                }
                if (s.Id == "act4.kesc.f3")
                {
                    yield return ImpactAt(kael, "act4.kesc.f3.anchor", new Vector2(996.4f, 22.1f));
                    var col = Find<MovingPlatform2D>(m => m.Id == "act4.kesc.f3.column");
                    yield return WaitFor(() => col.IsAwake, 2f);
                    Assert.IsTrue(col.IsAwake, "the anchor wakes the last column");
                    kael.TryWarpTo((Vector2)s.transform.position + Vector2.up * .1f);
                }
                yield return WaitFor(() => s.Current == CollapseChase2D.Phase.Running, 8f);
                Assert.AreEqual(CollapseChase2D.Phase.Running, s.Current, s.Id + " starts at its trigger");
                Assert.AreNotEqual(CollapseChase2D.Phase.Running, sections[i - 1].Current, "one front at a time");
                yield return RawFrames(1.1f);
                Capture(captures[i]);
                if (s.Id == "act4.kesc.b")
                {
                    // the pods: the guard blocks a shot, a parry sends one back (and gives energy)
                    var pod = Find<SpitPod2D>(p => p.Section == "act4.kesc.b" && p.transform.position.x < 1010f && p.transform.position.y < 0f);
                    Assert.NotNull(pod);
                    kael.TryWarpTo(new Vector2(1010.0f, -9.7f));
                    defense.SimulatedGuard = true;
                    for (float end = Time.realtimeSinceStartup + 10f; Time.realtimeSinceStartup < end && pod.Blocked == 0;)
                    {
                        kael.FaceDirection(-1);
                        yield return null;
                    }
                    Assert.Greater(pod.Blocked, 0, "his guard blocks the organic projectile");
                    Capture("act4_kesc_b_block");
                    GameSession.TrySpendEnergy(GameSession.Data.energy);
                    GameSession.Data.energyCharge = 0f;
                    for (float end = Time.realtimeSinceStartup + 14f; Time.realtimeSinceStartup < end && pod.Parried == 0;)
                    {
                        kael.TryWarpTo(new Vector2(1010.0f, -9.7f));
                        kael.FaceDirection(-1);
                        foreach (var shotNear in Object.FindObjectsByType<SpitShot2D>())
                            if (Vector2.Distance(shotNear.transform.position, (Vector2)kael.transform.position + Vector2.up * .95f) < 1.5f) defense.PressDefendNow();
                        yield return null;
                    }
                    defense.SimulatedGuard = false;
                    Assert.Greater(pod.Parried, 0, "a parry sends it back");
                    Assert.Greater(GameSession.Data.energy + GameSession.Data.energyCharge, 0f, "and gives energy (half a sphere per parry)");
                    // the ascent: the front rises below; a checkpoint in the middle
                    kael.TryWarpTo(new Vector2(1016.0f, 0.5f));
                    yield return RawFrames(.3f);
                    Assert.Less(Vector2.Distance(new Vector2(1016f, 0.4f), GameSession.RetryCheckpoint.position), .5f, "the middle checkpoint of the ascent");
                    health.RestoreFull(.1f);
                }
                if (s.Id == "act4.kesc.c")
                {
                    // a bridge gives way under his weight; he lands on the lower route (never a fall out of the world)
                    var bridge = Piece("act4.kesc.c.bridge00");
                    Assert.NotNull(bridge);
                    kael.TryWarpTo(new Vector2(1041.0f, 10.8f));
                    yield return WaitFor(() => bridge.Current == Crumble2D.State.Fallen, 6f);
                    Assert.AreEqual(Crumble2D.State.Fallen, bridge.Current, "the bridge gives way under him");
                    yield return WaitFor(() => kael.transform.position.y < 3f && kael.IsGrounded, 4f);
                    Assert.Less(kael.transform.position.y, 3f, "the lower route catches him");
                    Capture("act4_kesc_c_lower");
                    var membrane = Find<PressureGate2D>(g => g.Id == "act4.kesc.c.membrane");
                    yield return DefendAt(kael, membrane, new Vector2(1092.6f, 0.1f), false, null);
                    Assert.IsTrue(membrane.IsOpen, "the lower route's membrane");
                }
                if (s.Id == "act4.kesc.d")
                {
                    Assert.IsTrue(Gate("act4.kesc.d.plate1").IsOpen);
                    yield return ImpactAt(kael, "act4.kesc.d.plate2", new Vector2(1175.6f, -32.6f));
                    kael.TryWarpTo(new Vector2(1176.0f, -36.6f));
                    yield return WaitFor(() => kael.transform.position.y < -64f, 14f);
                    Assert.Less(kael.transform.position.y, -64f, "the current lets him sink to the bottom");
                    Capture("act4_kesc_d_current");
                }
                if (s.Id == "act4.kesc.e")
                {
                    yield return CutAt(kael, "act4.kesc.e.crust1", new Vector2(1205.4f, -69.9f), 1);
                    var membrane = Find<PressureGate2D>(g => g.Id == "act4.kesc.e.membrane");
                    yield return DefendAt(kael, membrane, new Vector2(1234.4f, -69.9f), true, "act4_kesc_e_membrane");
                    Assert.IsTrue(membrane.IsOpen, "a parry opens the membrane");
                    yield return CutAt(kael, "act4.kesc.e.crust2", new Vector2(1254.4f, -69.9f), 1);
                    yield return ImpactAt(kael, "act4.kesc.e.anchor", new Vector2(1292.2f, -68.6f));
                    var col = Find<MovingPlatform2D>(m => m.Id == "act4.kesc.e.column");
                    yield return WaitFor(() => col.IsAwake, 2f);
                    Assert.IsTrue(col.IsAwake, "the anchor wakes the column of the east shaft");
                    Capture("act4_kesc_e_column");
                }
                if (s.Id == "act4.kesc.f1")
                {
                    // the great wave: only the barrier holds
                    var great = Find<CollapseWave2D>(w => w.Section == "act4.kesc.f1");
                    kael.TryWarpTo(new Vector2(1312.0f, -39.9f));
                    defense.SimulatedGuard = true;
                    int hp0 = health.CurrentHealth, waves0 = great.Waves;
                    bool captured = false;
                    for (float end = Time.realtimeSinceStartup + 12f; Time.realtimeSinceStartup < end;)
                    {
                        kael.TryWarpTo(new Vector2(1312.0f, -39.9f));
                        kael.FaceDirection(1);
                        if (!captured && WaveNear(kael, 4f) != null) { captured = true; Capture("act4_kesc_f1_great_wave"); }
                        if (great.Waves > waves0 && WaveNear(kael, 30f) == null) break;
                        yield return null;
                    }
                    defense.SimulatedGuard = false;
                    Assert.Greater(great.Waves, waves0, "the great wave crosses the sanctuary");
                    Assert.AreEqual(hp0, health.CurrentHealth, "the barrier holds it");
                }
                if (s.Id == "act4.kesc.f2")
                {
                    yield return CutAt(kael, "act4.kesc.f2.crust", new Vector2(1181.6f, 22.1f), -1);
                    var membrane = Find<PressureGate2D>(g => g.Id == "act4.kesc.f2.membrane");
                    yield return DefendAt(kael, membrane, new Vector2(1037.6f, 22.1f), false, "act4_kesc_f2_membrane", -1);
                    Assert.IsTrue(membrane.IsOpen, "the last membrane");
                }
            }
            // F3: the column rises into K06; the conduit collapses behind
            kael.TryWarpTo(new Vector2(986.0f, 23.0f));
            yield return WaitFor(() => GameSession.HasFlag("act4.chase.cyan"), 14f);
            Assert.IsTrue(GameSession.HasFlag("act4.chase.cyan"), "act4.chase.cyan");
            Assert.IsTrue(SavedFlag("act4.chase.cyan"), "saved after the chase (the checkpoint before the duel)");
            yield return RawFrames(1.4f);
            Capture("act4_kesc_pullback");
            yield return WaitFor(() => CollapseChase2D.Find("act4.kesc.f3").Current == CollapseChase2D.Phase.Done
                                       && Piece("act4.kesc.f2/02") == null, 6f);
            Assert.IsNull(Piece("act4.kesc.f2/02"), "the collapse took the floor behind him");

            // IV-K06: the last breath
            yield return Visit(kael, kael, new Vector2(996.0f, F + .1f), "act4_k06", .3f);
            for (float end = Time.realtimeSinceStartup + 2.2f; Time.realtimeSinceStartup < end && !Ui.Dialogue.IsOpen;) yield return null;
            yield return RawFrames(.6f);
            Capture("act4_k06_sword");
            yield return WaitFor(() => GameSession.HasFlag("A4K_LastBreathSeen") && !director.IsLocked, 14f);
            Assert.IsTrue(GameSession.HasFlag("A4K_LastBreathSeen"), "IV-K06");
            Assert.NotNull(Find<Sanctuary2D>(s => s.transform.position.x > 982f && s.transform.position.x < 1004f && s.transform.position.y < 40f),
                           "a free sanctuary after the chase");
            foreach (var e in director.Layout.enemies)
                Assert.IsFalse(e.x > 978f && e.x < 1010f && e.y < 46f && e.y > 30f, "no enemy between the post-chase checkpoint and the duel");

            // reload: the chase is not repeated
            Assert.IsTrue(GameSession.Load(GameSession.Slot));
            yield return ReloadScene();
            Assert.Greater(director.Kael.transform.position.x, 980f, "the respawn is after the chase");
            Assert.Less(director.Kael.transform.position.y, 42f, "on Kael's level");
            Assert.AreEqual(CollapseChase2D.Phase.Done, CollapseChase2D.Find("act4.kesc.f3").Current, "the chase does not replay");
            Assert.AreEqual(CollapseChase2D.Phase.Done, CollapseChase2D.Find("act4.kesc.a1").Current, "none of its sections");
            Assert.AreSame(director.Kael, director.Active);
            Assert.NotNull(director.Kael.GetComponent<KaelInjection2D>());
            yield return new ExitPlayMode();
        }

        // ------------------------------------------------------------------ increment 6: the duel of B01
        private static IEnumerator EnterDuel(CharacterMotor2D player, string capture)
        {
            player.TryWarpTo(new Vector2(1009.0f, F + .1f));
            player.FaceDirection(1);
            for (float end = Time.realtimeSinceStartup + 4f; Time.realtimeSinceStartup < end && !Ui.Dialogue.IsOpen && (FinalDuel2D.Instance == null || !FinalDuel2D.Instance.Running);) yield return null;
            yield return RawFrames(.8f);
            if (capture != null) Capture(capture);
            // the scene of the encounter: silences and close-ups of Kael (each one captured)
            Sprite lastClose = null;
            int shots = 0;
            for (float end = Time.realtimeSinceStartup + 45f; Time.realtimeSinceStartup < end;)
            {
                var rv = FinalDuel2D.Instance != null ? FinalDuel2D.Instance.Rival : null;
                if (rv != null && rv.State != DuelState2D.Dormant && rv.State != DuelState2D.Intro && !director.IsLocked) break;
                var close = Ui.Cinema != null ? Ui.Cinema.CurrentCloseUp : null;
                if (capture != null && close != null && close != lastClose)
                {
                    lastClose = close;
                    yield return RawFrames(.7f);
                    Capture($"{capture}_closeup_{++shots}");
                }
                if (Ui.Dialogue.IsOpen) { yield return RawFrames(.15f); Ui.Dialogue.Skip(); }
                yield return null;
            }
        }

        private static IEnumerator WaitState(DuelRival2D rival, DuelState2D state, float timeout)
        {
            for (float end = Time.realtimeSinceStartup + timeout; Time.realtimeSinceStartup < end && rival.State != state;) yield return null;
        }

        /// <summary>A sword blow from the player (the same call a MeleeAttack2D makes).</summary>
        private static void Strike(CharacterMotor2D player, DuelRival2D rival, int amount, Component source = null)
        {
            rival.GetComponent<CombatHealth2D>().ApplyDamage(amount, CombatTeam2D.Protagonists, Vector2.zero,
                source != null ? source : player.GetComponent<MeleeAttack2D>());
        }

        private static IEnumerator ToPhaseTwo(CharacterMotor2D player, DuelRival2D rival)
        {
            for (float end = Time.realtimeSinceStartup + 10f; Time.realtimeSinceStartup < end && !rival.IsPhaseTwo;)
            {
                if (rival.State == DuelState2D.Stalk || rival.State == DuelState2D.Recover) Strike(player, rival, Mathf.Max(2, DuelRival2D.MaxHealth / 12));
                yield return null;
            }
        }

        private static IEnumerator FinishDuel(CharacterMotor2D player, DuelRival2D rival, string prefix)
        {
            var hp = player.GetComponent<CombatHealth2D>();
            yield return WaitFor(() => rival.State == DuelState2D.Stalk, 6f);
            Strike(player, rival, 99);
            Assert.AreEqual(DuelRival2D.FinalThreshold, rival.GetComponent<CombatHealth2D>().CurrentHealth, "the rival never falls before the last clash");
            hp.GrantInvulnerability(6f);
            yield return WaitState(rival, DuelState2D.Telegraph, 3f);
            Assert.AreEqual(DuelAttack2D.FinalClash, rival.Attack, "F03 · the last clash");
            Assert.GreaterOrEqual(rival.TelegraphSeconds, 1.0f, "the longest, universal tell");
            yield return RawFrames(.5f);
            Capture(prefix + "_final_tell");
            yield return WaitState(rival, DuelState2D.FinalOpen, 4f);
            Assert.AreEqual(DuelState2D.FinalOpen, rival.State, "survived, the clash leaves an opening");
            yield return RawFrames(.3f);
            Strike(player, rival, 1);   // a normal hit decides it — no QTE
            Assert.AreEqual(DuelState2D.Defeated, rival.State);
            Assert.IsTrue(GameSession.HasFlag(FinalDuel2D.WonFlag), "FinalDuelWon");
            Assert.IsTrue(SavedFlag(FinalDuel2D.WonFlag), "saved");
            yield return RawFrames(1.0f);
            Capture(prefix + "_fall");
        }

        /// <summary>
        /// The escape of Kael on foot: the route test warps to every trigger, so it never proved the way between them.
        /// A climber that plays with a virtual gamepad (stick, A to jump and air jump: the player's own input) takes the ascent of B ledge by ledge and
        /// the top of the east shaft of F1 (the current, then the landing onto the band of F2 — it was missing), and the
        /// section of F2 must wake by itself when he walks into it.
        /// </summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Act4_KaelEscape_ClimbsOnFoot_B_And_F1Top_WakeF2()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct4kw_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadSanctuary(AfterChoiceKael);
            yield return Wait(.6f);
            var kael = director.Kael;
            Assert.AreSame(kael, director.Active);
            var health = director.HealthOf(kael);
            const string group = "act4.chase.cyan";
            GameSession.SetFlag(group);              // the fronts stay asleep while he climbs B (the climb itself is tested)
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                // B · the ascent, every ledge reached with a jump and an air jump
                kael.TryWarpTo(new Vector2(1025.0f, -19.9f));
                yield return Wait(.4f);
                // the near edge of each ledge, where a player lands
                var ledges = new[] { (1022.5f, -16.6f), (1015.5f, -13.2f), (1013.0f, -9.8f), (1021.5f, -6.4f), (1015.5f, -3.0f),
                                     (1014.0f, 0.4f), (1012.5f, 3.8f), (1014.5f, 7.2f), (1022.0f, 10.6f) };
                foreach (var (x, top) in ledges)
                {
                    health.GrantInvulnerability(10f);
                    bool ok = false;
                    yield return Climb(kael, pad, new Vector2(x, top), 7f, r => ok = r);
                    Assert.IsTrue(ok, $"B: the ledge at y {top} is reachable on foot (stuck at {(Vector2)kael.transform.position})");
                }
                Capture("act4_kesc_walk_b_top");

                // F1 · the current lifts him to the top of the east shaft; he walks off it onto the landing and the band of F2
                GameSession.Data.flags.Remove(group);
                var f2 = CollapseChase2D.Find("act4.kesc.f2");
                Assert.NotNull(f2);
                Assert.AreEqual(CollapseChase2D.Phase.Dormant, f2.Current);
                kael.TryWarpTo(new Vector2(1322.5f, -36.5f));
                health.GrantInvulnerability(30f);
                yield return WaitFor(() => kael.transform.position.y > 21.5f, 14f);
                Assert.Greater(kael.transform.position.y, 21.5f, "the current lifts him to the top of the shaft");
                bool landed = false;
                yield return Climb(kael, pad, new Vector2(1308.0f, 22.0f), 8f, r => landed = r);
                Assert.IsTrue(landed, $"F1: a landing at the top of the shaft (stuck at {(Vector2)kael.transform.position})");
                Capture("act4_kesc_walk_f1_top");
                bool band = false;
                yield return Climb(kael, pad, new Vector2(1295.0f, 22.0f), 6f, r => band = r);
                Assert.IsTrue(band, "F1 → F2: on foot onto the band");
                yield return WaitFor(() => f2.Current != CollapseChase2D.Phase.Dormant, 4f);
                Assert.AreNotEqual(CollapseChase2D.Phase.Dormant, f2.Current, "walking into F2 wakes its section");
            }
            finally { InputSystem.RemoveDevice(pad); }
            yield return new ExitPlayMode();
        }

        /// <summary>
        /// Playtest 2026-12-10, Cero's route: the escape must start as soon as she walks into the first section (not only
        /// deeper in the chamber). Cero walks in from C04 with a virtual gamepad; the first front wakes within a few metres.
        /// </summary>
        [UnityTest, Timeout(240000)]
        public IEnumerator Act4_CeroEscape_StartsWhenWalkingIn()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct4cs_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadSanctuary(AfterChoiceCero);
            yield return Wait(.6f);
            var cero = director.Cero;
            var a = CollapseChase2D.Find("act4.esc.a");
            Assert.NotNull(a);
            Assert.AreEqual(CollapseChase2D.Phase.Dormant, a.Current);
            var pad = InputSystem.AddDevice<Gamepad>();
            float startedAt = float.NaN;
            try
            {
                cero.TryWarpTo(new Vector2(921.0f, 53.9f));
                yield return Wait(.5f);
                for (float end = Time.realtimeSinceStartup + 12f; Time.realtimeSinceStartup < end && cero.transform.position.x < 980f;)
                {
                    if (a.Current != CollapseChase2D.Phase.Dormant) { startedAt = cero.transform.position.x; break; }
                    InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = new Vector2(director.IsLocked ? 0f : 1f, 0f) });
                    yield return new WaitForFixedUpdate();
                }
                InputSystem.QueueStateEvent(pad, new GamepadState());
            }
            finally { InputSystem.RemoveDevice(pad); }
            Debug.Log($"[QA] Cero escape A started at x {startedAt} (phase {a.Current}); she walked from 921 at {(Vector2)cero.transform.position}");
            Capture("act4_cesc_start_walk");
            Assert.IsFalse(float.IsNaN(startedAt), $"walking in wakes the escape (reached {(Vector2)cero.transform.position})");
            Assert.Less(startedAt, 934f, "within a few metres of the entrance");
            yield return new ExitPlayMode();
        }

        /// <summary>
        /// Playtest 2026-12-10: «hay un error en la pelea final si controlamos a Cero». A minute of the real duel on Cero's
        /// route (Kael attacks on his own; the player approaches, strikes with X, guards with LT and jumps), watching for any
        /// error or exception in the log (they fail the test), the rival leaving the arena, and an early end.
        /// </summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Act4_Duel_CeroRoute_PlayedForAMinute()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct4dp_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            var flags = new System.Collections.Generic.List<string>(AfterChoiceCero) { "act4.chase.green", "A4C_AnteroomSeen" };
            yield return LoadSanctuary(flags.ToArray());
            yield return Wait(.6f);
            var cero = director.Cero;
            yield return EnterDuel(cero, "act4_duel_probe_intro");
            var duel = FinalDuel2D.Instance;
            var rival = duel.Rival;
            Assert.NotNull(rival);
            var rh = rival.GetComponent<CombatHealth2D>();
            var ph = cero.GetComponent<CombatHealth2D>();
            var states = new System.Collections.Generic.Dictionary<string, int>();
            int playerHits = 0, lastPlayerHp = ph.CurrentHealth, shots = 0;
            float minRx = 9999f, maxRx = -9999f, minRy = 9999f;
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                float next = 0f, nextShot = Time.realtimeSinceStartup + 4f;
                for (float end = Time.realtimeSinceStartup + 60f; Time.realtimeSinceStartup < end && rival.State != DuelState2D.Defeated;)
                {
                    string key = rival.State + (rival.Attack != DuelAttack2D.None ? ":" + rival.Attack : "");
                    states[key] = states.TryGetValue(key, out int n) ? n + 1 : 1;
                    Vector2 rp = rival.transform.position, cp = cero.transform.position;
                    minRx = Mathf.Min(minRx, rp.x); maxRx = Mathf.Max(maxRx, rp.x); minRy = Mathf.Min(minRy, rp.y);
                    if (ph.CurrentHealth < lastPlayerHp) playerHits++;
                    if (ph.CurrentHealth <= 2) ph.RestoreFull(.3f);
                    lastPlayerHp = ph.CurrentHealth;
                    float dx = rp.x - cp.x;
                    var st = new GamepadState { leftStick = new Vector2(Mathf.Abs(dx) > 1.6f ? Mathf.Sign(dx) : 0f, 0f) };
                    if (rival.State == DuelState2D.Telegraph) st.leftTrigger = 1f;   // LT: guard
                    else if (Mathf.Abs(dx) < 2.4f && Time.realtimeSinceStartup >= next) { st = st.WithButton(GamepadButton.West); next = Time.realtimeSinceStartup + .45f; }
                    else if (Random.value < .01f) st = st.WithButton(GamepadButton.South);
                    InputSystem.QueueStateEvent(pad, st);
                    if (Time.realtimeSinceStartup >= nextShot && shots < 6) { nextShot += 8f; Capture($"act4_duel_probe_{shots++}"); }
                    yield return new WaitForFixedUpdate();
                }
                InputSystem.QueueStateEvent(pad, new GamepadState());
            }
            finally { InputSystem.RemoveDevice(pad); }
            var sb = new System.Text.StringBuilder();
            foreach (var kv in states) sb.Append($" {kv.Key}={kv.Value}");
            Debug.Log($"[QA] duel probe (Cero route): rival {rh.CurrentHealth}/{rh.MaximumHealth} state {rival.State} phase2={rival.IsPhaseTwo} clash={rival.FinalClashActive} " +
                      $"x [{minRx:0.0}, {maxRx:0.0}] minY {minRy:0.0} (arena [{duel.MinX:0.0}, {duel.MaxX:0.0}] floor {duel.FloorY:0.0}) player hit {playerHits}× | states{sb}");
            Capture("act4_duel_probe_end");
            Assert.GreaterOrEqual(minRx, duel.MinX - 1f, "the rival stays in the arena (west)");
            Assert.LessOrEqual(maxRx, duel.MaxX + 1f, "the rival stays in the arena (east)");
            Assert.Greater(minRy, duel.FloorY - 2f, "the rival never falls through the floor");
            yield return new ExitPlayMode();
        }

        /// <summary>
        /// Playtest 2026-12-10, Cero's route: «no se puede subir arriba» in B · Ascenso vascular (stuck at y≈98: a +5.8 step
        /// for a perfect triple jump, then a solid top slab right over the last pad). Cero climbs the whole shaft with a
        /// virtual gamepad, ledge by ledge, up to the top ledge where section C begins.
        /// </summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Act4_CeroEscape_ClimbsB_OnFoot()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct4cb_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadSanctuary(AfterChoiceCero);
            yield return Wait(.6f);
            var cero = director.Cero;
            Assert.AreSame(cero, director.Active);
            var health = director.HealthOf(cero);
            const string group = "act4.chase.green";
            GameSession.SetFlag(group);              // the fronts stay asleep while she climbs (the climb itself is tested)
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                cero.TryWarpTo(new Vector2(988.0f, 51.9f));
                yield return Wait(.4f);
                var ledges = new[] { (985.5f, 55.8f), (992.0f, 57.8f), (999.0f, 61.4f), (994.0f, 65.0f), (987.0f, 67.4f), (990.75f, 71.4f),
                                     (1000.5f, 75.4f), (995.5f, 80.2f), (987.0f, 84.2f), (993.0f, 88.2f), (1000.5f, 92.2f), (994.0f, 96.2f),
                                     (986.5f, 100.2f), (990.0f, 103.2f), (989.0f, 106.0f) };
                MovingPlatform2D membrane = null;
                foreach (var m in Object.FindObjectsByType<MovingPlatform2D>()) if (m.Id == "act4.esc.b.membrane") membrane = m;
                Assert.NotNull(membrane, "the moving membrane of B");
                var membraneBox = membrane.GetComponent<Collider2D>();
                foreach (var (x, top) in ledges)
                {
                    health.GrantInvulnerability(10f);
                    bool ok = false;
                    if (top == 71.4f)
                    {
                        // a player waits on the branch for the membrane to stop above it, jumps on, and rides it east
                        yield return WaitFor(() => membraneBox.bounds.center.x < 988.5f && membrane.Velocity.sqrMagnitude < .01f, 15f);
                        yield return Climb(cero, pad, new Vector2(membraneBox.bounds.center.x, top), 3f, r => ok = r);
                        Debug.Log($"[QA] Cero B onto the moving membrane: {ok} at {(Vector2)cero.transform.position}");
                        Assert.IsTrue(ok, $"B: onto the moving membrane (stuck at {(Vector2)cero.transform.position})");
                        yield return WaitFor(() => membraneBox.bounds.center.x > 996f && membrane.Velocity.sqrMagnitude < .01f, 15f);
                        Assert.Greater(cero.transform.position.y, 71f, "riding the membrane east");
                        continue;
                    }
                    yield return Climb(cero, pad, new Vector2(x, top), 8f, r => ok = r);
                    Debug.Log($"[QA] Cero B climb to ({x}, {top}): {ok} at {(Vector2)cero.transform.position}");
                    if (top == 96.2f || top == 106.0f) Capture($"act4_cesc_walk_b_{top:0}");
                    Assert.IsTrue(ok, $"B: the ledge at y {top} is reachable on foot (stuck at {(Vector2)cero.transform.position})");
                }
                Capture("act4_cesc_walk_b_top");
            }
            finally { InputSystem.RemoveDevice(pad); }
            yield return new ExitPlayMode();
        }

        /// <summary>
        /// Plays toward <paramref name="target"/> (x, floor top) with a virtual gamepad, like a player: the stick toward it,
        /// A held through the rise when the ledge is near, released at the apex and pressed again for the air jump while still below it.
        /// Done when he stands on it.
        /// </summary>
        private static IEnumerator Climb(CharacterMotor2D m, Gamepad pad, Vector2 target, float timeout, System.Action<bool> done)
        {
            var body = m.GetComponent<Rigidbody2D>();
            bool south = false, rising = false;
            float held = 0f, released = 0f;
            // settle first: standing, A released (a press buffered on the landing would fire a short hop)
            InputSystem.QueueStateEvent(pad, new GamepadState());
            // (a real landing: grounded and no longer rising through a one-way ledge, so the air jump is back)
            for (float settle = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < settle && !(m.IsGrounded && body.linearVelocity.y <= .01f);)
                yield return new WaitForFixedUpdate();
            for (int i = 0; i < 4; i++) yield return new WaitForFixedUpdate();
            for (float end = Time.realtimeSinceStartup + timeout; Time.realtimeSinceStartup < end;)
            {
                Vector2 p = m.transform.position;
                float dx = target.x - p.x;
                bool above = target.y > p.y + .25f;
                if (m.IsGrounded && body.linearVelocity.y <= .01f && Mathf.Abs(dx) < 1.2f && p.y > target.y - .3f && p.y < target.y + 1.5f)
                {
                    InputSystem.QueueStateEvent(pad, new GamepadState());
                    done(true);
                    yield break;
                }
                float dir = Mathf.Abs(dx) < .2f ? 0f : Mathf.Sign(dx);
                bool wantGround = m.IsGrounded && above && Mathf.Abs(dx) < 6.5f;
                bool wantAir = !m.IsGrounded && above && body.linearVelocity.y < 1.5f && p.y < target.y + .6f;
                if (south)
                {
                    // held through the rise (an early release cuts the jump, as for a player), let go at the apex
                    // (the press reaches the motor a few frames later: wait to see him rise before letting go)
                    held += Time.fixedDeltaTime;
                    if (body.linearVelocity.y > 2f) rising = true;
                    if ((rising && body.linearVelocity.y < .5f) || held > 1.2f) { south = false; released = 0f; }
                }
                else if ((released += Time.fixedDeltaTime) > .06f && (wantGround || wantAir)) { south = true; rising = false; held = 0f; }   // a real release between presses
                var state = new GamepadState { leftStick = new Vector2(dir, 0f) };
                if (south) state = state.WithButton(GamepadButton.South);
                InputSystem.QueueStateEvent(pad, state);
                yield return new WaitForFixedUpdate();
            }
            InputSystem.QueueStateEvent(pad, new GamepadState());
            done(false);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Act4_Duel_CeroRoute_KaelIsTheRival()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct4d_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            var flags = new System.Collections.Generic.List<string>(AfterChoiceCero) { "act4.chase.green", "A4C_AnteroomSeen" };
            yield return LoadSanctuary(flags.ToArray());
            yield return Wait(.6f);
            var cero = director.Cero;
            var kael = director.Kael;
            Assert.IsTrue(System.Array.Exists(director.Layout.rooms, r => r.id == "a4b01"), "room B01");
            var act4Spaces = new System.Collections.Generic.HashSet<string>();
            foreach (var r in director.Layout.rooms) if (r.area == "sanctuary") act4Spaces.Add(r.id.StartsWith("a4c05") ? "a4c05" : r.id.StartsWith("a4k05") ? "a4k05" : r.id);
            Assert.AreEqual(22, act4Spaces.Count, "the 22 spaces of the Act IV (C05 is drawn as six sections)");
            Assert.IsFalse(kael.GetComponent<Rigidbody2D>().simulated, "Kael is not in the world before the duel");

            // IV-C07 / F01: the friend in front of me
            yield return EnterDuel(cero, "act4_b01_cero_intro");
            // the painted faces and illustrated close-ups were removed at the user's request (2026-12-10, another art style)
            Assert.AreEqual(0, Ui.Cinema.CloseUpsShown, "IV-C07 plays without the painted faces of Kael");
            Assert.IsFalse(Ui.Cinema.Letterboxed, "the bars leave when the fight begins");
            var duel = FinalDuel2D.Instance;
            var rival = duel.Rival;
            Assert.NotNull(rival, "the duel begins");
            Assert.AreSame(kael.gameObject, rival.gameObject, "the rival is Kael himself — no clone");
            Assert.IsTrue(rival.IsKael);
            Assert.IsTrue(kael.GetComponent<Rigidbody2D>().simulated, "he stands in the arena");
            Assert.NotNull(kael.GetComponent<KaelInjection2D>(), "with the injection");
            Assert.AreEqual(CombatTeam2D.Hostile, kael.GetComponent<CombatHealth2D>().Team);
            Assert.AreEqual(DuelRival2D.MaxHealth, kael.GetComponent<CombatHealth2D>().MaximumHealth);
            Assert.IsTrue(duel.Sealed, "the arena seals behind");
            Assert.IsTrue(director.CompanionAbsent);
            Assert.IsFalse(director.Switcher.SwitchingAllowed, "no Tab in the duel");
            Assert.IsFalse(Ui.Hud.CompanionShown);
            Assert.IsTrue(GameSession.HasFlag(FinalDuel2D.IntroSeenFlag));
            yield return WaitFor(() => director.ActiveBoss != null, 3f);
            Assert.NotNull(director.ActiveBoss, "the boss bar");
            rival.AutoAttacks = false;
            yield return WaitState(rival, DuelState2D.Stalk, 3f);
            var ceroHealth = cero.GetComponent<CombatHealth2D>();

            // phase I: the protective cut of two beats — a readable tell, then real hits
            cero.TryWarpTo(new Vector2(kael.transform.position.x - 1.6f, F + .1f));
            yield return RawFrames(.2f);
            int hp = ceroHealth.CurrentHealth;
            rival.ForceAttack(DuelAttack2D.ProtectiveCut);
            Assert.AreEqual(DuelState2D.Telegraph, rival.State);
            Assert.GreaterOrEqual(rival.TelegraphSeconds, .5f, "a readable tell");
            yield return RawFrames(.35f);
            Capture("act4_b01_cero_tell");
            yield return WaitState(rival, DuelState2D.Recover, 3f);
            Assert.Less(ceroHealth.CurrentHealth, hp, "standing still in front of the cut costs health");
            Assert.AreEqual(DuelState2D.Recover, rival.State, "and leaves a window");
            ceroHealth.RestoreFull(.1f);
            yield return WaitState(rival, DuelState2D.Stalk, 3f);

            // the announced guard: a strike on it is parried and answered
            cero.TryWarpTo(new Vector2(kael.transform.position.x - 1.5f, F + .1f));
            rival.ForceAttack(DuelAttack2D.Guard);
            yield return RawFrames(.2f);
            int rivalHp = kael.GetComponent<CombatHealth2D>().CurrentHealth;
            Strike(cero, rival, 2);
            Assert.AreEqual(rivalHp, kael.GetComponent<CombatHealth2D>().CurrentHealth, "the guard negates the blow");
            Assert.AreEqual(DuelState2D.Riposte, rival.State, "and answers it");
            yield return WaitState(rival, DuelState2D.Stalk, 3f);
            ceroHealth.RestoreFull(.1f);

            yield return MusicExpect.Context(MusicContext2D.DuelPhaseOne, "km_halls_of_the_undead");
            // phase II: the injection opens (F02), once
            yield return ToPhaseTwo(cero, rival);
            Assert.IsTrue(rival.IsPhaseTwo, "phase II at half health");
            Assert.AreEqual(DuelState2D.PhaseShift, rival.State, "a single, brief transition");
            yield return RawFrames(.5f);
            Capture("act4_b01_cero_phase2");
            yield return MusicExpect.Context(MusicContext2D.DuelPhaseTwo, "km_rising_game");
            yield return WaitFor(() => rival.State == DuelState2D.Stalk && !director.IsLocked, 10f);
            Assert.IsTrue(GameSession.HasFlag(FinalDuel2D.PhaseTwoSeenFlag), "F02");
            Assert.AreEqual(1, rival.PhaseTransitions);

            // the wider barrier: a sword rings on it, a power breaks it
            rival.ForceAttack(DuelAttack2D.ContainmentDome);
            yield return WaitState(rival, DuelState2D.Active, 3f);
            cero.TryWarpTo(new Vector2(kael.transform.position.x - 4.0f, F + .1f));
            rivalHp = kael.GetComponent<CombatHealth2D>().CurrentHealth;
            Strike(cero, rival, 1);
            Assert.AreEqual(rivalHp, kael.GetComponent<CombatHealth2D>().CurrentHealth, "the sword rings on the barrier");
            Strike(cero, rival, 1, cero.GetComponent<CharacterPower2D>());
            Assert.AreEqual(DuelState2D.Stunned, rival.State, "Infiltración / Ruptura break it open");
            yield return WaitState(rival, DuelState2D.Stalk, 4f);
            // the impact ring rides the floor
            cero.TryWarpTo(new Vector2(kael.transform.position.x - 3.0f, F + .1f));
            cero.FaceDirection(1);
            hp = ceroHealth.CurrentHealth;
            rival.ForceAttack(DuelAttack2D.ImpactRing);
            Assert.GreaterOrEqual(rival.TelegraphSeconds, .7f);
            yield return WaitState(rival, DuelState2D.Recover, 4f);
            Assert.Less(ceroHealth.CurrentHealth, hp, "the ring hits who stays on the floor");
            Capture("act4_b01_cero_ring");

            // a defeat repeats the duel only, fully reset
            ceroHealth.ClearInvulnerability();
            ceroHealth.ApplyDamage(99, CombatTeam2D.Hostile, Vector2.zero, rival);
            yield return WaitFor(() => director.IsDeathSequence, 3f);
            Assert.IsTrue(director.IsDeathSequence, "the player falls");
            yield return RawFrames(1.5f);
            var deathScreen = Object.FindAnyObjectByType<AbyssDeathScreen>();
            if (deathScreen != null && deathScreen.IsOpen) deathScreen.Close();
            director.RespawnAtCheckpoint();   // «Despertar en el último pulso»
            yield return WaitFor(() => !director.IsDeathSequence, 5f);
            yield return RawFrames(.25f);
            Assert.IsFalse(director.IsDeathSequence, "respawned");
            Assert.Less(Mathf.Abs(cero.transform.position.x - 1007.2f), 1.5f, "at the mouth of the arena (not before the chase)");
            Assert.AreEqual(DuelRival2D.MaxHealth, kael.GetComponent<CombatHealth2D>().CurrentHealth, "the rival's health is restored");
            Assert.IsFalse(rival.IsPhaseTwo, "phase I again");
            Assert.AreEqual(DuelState2D.Dormant, rival.State);
            Assert.IsFalse(duel.Sealed);
            Assert.IsTrue(GameSession.HasFlag("act4.chase.green"), "the chase is never repeated");
            yield return EnterDuel(cero, null);
            Assert.IsTrue(duel.Running, "the duel restarts (short intro)");
            rival.AutoAttacks = false;
            yield return ToPhaseTwo(cero, rival);
            yield return WaitFor(() => rival.State == DuelState2D.Stalk && !director.IsLocked, 10f);

            // F03: the last clash, decided by a normal hit
            yield return FinishDuel(cero, rival, "act4_b01_cero");
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Act4_Duel_KaelRoute_CeroIsTheRival()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct4e_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            var flags = new System.Collections.Generic.List<string>(AfterChoiceKael) { "act4.chase.cyan", "A4K_LastBreathSeen" };
            yield return LoadSanctuary(flags.ToArray());
            yield return Wait(.6f);
            var cero = director.Cero;
            var kael = director.Kael;

            // IV-K07: the threat has a face
            yield return EnterDuel(kael, "act4_b01_kael_intro");
            // the painted faces and illustrated close-ups were removed at the user's request (2026-12-10, another art style)
            Assert.AreEqual(0, Ui.Cinema.CloseUpsShown, "IV-K07 plays without the painted faces and illustrated shots");
            Assert.GreaterOrEqual(kael.GetComponent<KaelInjection2D>().Seizures, 2, "the injection takes his arm before the duel");
            Assert.IsFalse(kael.GetComponent<KaelInjection2D>().Seized, "and he plays with full control");
            var duel = FinalDuel2D.Instance;
            var rival = duel.Rival;
            Assert.AreSame(cero.gameObject, rival.gameObject, "the rival is Cero herself");
            Assert.IsFalse(rival.IsKael);
            Assert.AreSame(kael, director.Active);
            rival.AutoAttacks = false;
            yield return WaitState(rival, DuelState2D.Stalk, 3f);
            var kaelHealth = kael.GetComponent<CombatHealth2D>();
            var defense = kael.GetComponent<ProtagonistDefense2D>();

            // the infectious pulse: centre and expansion readable — Kael's guard answers it
            kael.TryWarpTo(new Vector2(cero.transform.position.x - 2.5f, F + .1f));
            kael.FaceDirection(1);
            defense.SimulatedGuard = true;
            yield return RawFrames(.1f);
            int hp = kaelHealth.CurrentHealth;
            rival.ForceAttack(DuelAttack2D.InfectPulse);
            yield return RawFrames(.4f);
            Capture("act4_b01_kael_pulse");
            yield return WaitState(rival, DuelState2D.Recover, 3f);
            defense.SimulatedGuard = false;
            Assert.AreEqual(hp, kaelHealth.CurrentHealth, "the barrier stops the pulse");

            // a brief infiltration between two marked points (never an unfair teleport)
            yield return WaitState(rival, DuelState2D.Stalk, 3f);
            rival.ForceAttack(DuelAttack2D.Infiltrate);
            var mark = rival.InfiltrateTarget;
            Assert.Greater(Mathf.Abs(mark.x - kael.transform.position.x), 2.9f, "it emerges away from Kael, at a marked point");
            Assert.GreaterOrEqual(rival.TelegraphSeconds, .5f);
            yield return WaitFor(() => rival.Attack == DuelAttack2D.DashCut, 3f);
            yield return RawFrames(.1f);
            Assert.Less(Mathf.Abs(cero.transform.position.x - mark.x), 1.2f, "she reappears where it was marked");
            kaelHealth.GrantInvulnerability(2f);
            yield return WaitState(rival, DuelState2D.Recover, 3f);
            yield return WaitState(rival, DuelState2D.Stalk, 3f);

            // phase II: more light and green marks, same silhouette
            yield return ToPhaseTwo(kael, rival);
            Assert.IsTrue(rival.IsPhaseTwo);
            yield return RawFrames(.6f);
            Capture("act4_b01_kael_phase2");
            Assert.NotNull(cero.transform.Find("Infection aura (phase II)"), "the green aura of phase II");
            yield return WaitFor(() => rival.State == DuelState2D.Stalk && !director.IsLocked, 10f);
            // the rupture lane: jump it or guard it
            kael.TryWarpTo(new Vector2(cero.transform.position.x - 3f, F + .1f));
            yield return RawFrames(.1f);   // the body stands there before she reads where he is
            hp = kaelHealth.CurrentHealth;
            kaelHealth.ClearInvulnerability();
            rival.ForceAttack(DuelAttack2D.RuptureLane);
            Assert.GreaterOrEqual(rival.TelegraphSeconds, .7f, "the lane is announced");
            yield return WaitState(rival, DuelState2D.Recover, 3f);
            Assert.Less(kaelHealth.CurrentHealth, hp, "standing in the lane costs health");
            kaelHealth.RestoreFull(.1f);
            // the triple jump and the dive (phase II): the mark locks on the floor; stepping off it is enough, the landing is open
            yield return WaitFor(() => rival.State == DuelState2D.Stalk, 4f);
            kael.TryWarpTo(new Vector2(cero.transform.position.x - 4f, F + .1f));
            yield return RawFrames(.1f);
            hp = kaelHealth.CurrentHealth;
            kaelHealth.ClearInvulnerability();
            int dives = rival.SkyDashes;
            rival.ForceAttack(DuelAttack2D.SkyDash);
            Assert.GreaterOrEqual(rival.TelegraphSeconds, .85f, "the dive is announced by three jumps and a mark");
            yield return RawFrames(.35f);
            Capture("act4_b01_kael_skydash");
            kael.TryWarpTo(new Vector2(kael.transform.position.x - 3.5f, F + .1f));   // he steps off the mark
            yield return WaitState(rival, DuelState2D.Recover, 4f);
            Assert.Greater(rival.SkyDashes, dives, "the triple jump played");
            Assert.AreEqual(DuelState2D.Recover, rival.State, "the landing leaves her open");
            Assert.AreEqual(hp, kaelHealth.CurrentHealth, "off the mark, it misses");
            kaelHealth.RestoreFull(.1f);

            yield return FinishDuel(kael, rival, "act4_b01_kael");
            yield return new ExitPlayMode();
        }

        // ------------------------------------------------------------------ increment 7: the endings and «Revive la decisión»
        /// <summary>Plays the ending (resumed from a save left after the duel) and captures each stage and plate.</summary>
        /// <summary>Names of the montage shots and close-ups the last watched ending showed, in order.</summary>
        private static readonly System.Collections.Generic.List<string> SeenShots = new System.Collections.Generic.List<string>();
        private static readonly System.Collections.Generic.List<string> SeenCloseUps = new System.Collections.Generic.List<string>();

        // the anime plates retired by the redesign (2026-12-06): kept in Resources as a fallback, never shown when the keyframes exist
        private static readonly string[] RetiredPlates =
        {
            "kael_reach", "cero_tear", "organism_collapse", "cero_faces_infection", "cero_release", "lab_", "sci_worried", "city_", "planet_",
            "cero_alone", "kael_resist", "k2_", "k3_", "k4_", "k5_", "k6_", "k7_", "k8_", "pose_help_up", "pose_dissolve", "distant_heart",
            "far_organs", "far_terraces", "perdida_control", "arrepentimiento", "ultima_mirada", "ira_contenida", "dolor", "agotamiento",
            "tristeza", "determinacion"
        };

        /// <summary>The redesigned keyframes of a route were shown scene by scene, in order, and no retired plate.</summary>
        private static void AssertRedesignedMontage(string route, int scenes)
        {
            Assert.IsTrue(FinalEnding2D.RedesignAvailable, "the fifteen keyframes are in Resources/Cinematics/Finales");
            // every shot the screen showed (the watcher may miss a short one at test speed)
            SeenShots.Clear();
            foreach (var n in Ui.Ending.ShotHistory) { int slash = n.LastIndexOf('/'); SeenShots.Add(slash >= 0 ? n.Substring(slash + 1) : n); }
            int last = -1;
            for (int i = 1; i <= scenes; i++)
            {
                string key = route + i + "_";
                int at = SeenShots.FindIndex(n => n.StartsWith(key));
                if (at < 0) at = SeenCloseUps.Exists(n => n.StartsWith(key)) ? last : -1;
                Assert.GreaterOrEqual(at, 0, $"{route}{i} is shown | shots: {string.Join(", ", SeenShots)}");
                Assert.GreaterOrEqual(at, last, $"{route}{i} comes after {route}{i - 1}");
                last = at;
            }
            foreach (var n in SeenShots)
                foreach (var r in RetiredPlates) Assert.IsFalse(n.StartsWith(r), "a retired plate is still shown: " + n);
            foreach (var n in SeenCloseUps)
                foreach (var r in RetiredPlates) Assert.IsFalse(n.StartsWith(r), "a retired close-up is still shown: " + n);
        }

        private static IEnumerator WatchEnding(CharacterMotor2D player, string prefix)
        {
            SeenShots.Clear();
            SeenCloseUps.Clear();
            FinalEnding2D.Speed = 5f;
            player.TryWarpTo(new Vector2(1010.0f, F + .1f));
            yield return WaitFor(() => FinalEnding2D.Instance != null, 5f);
            Assert.NotNull(FinalEnding2D.Instance, "a save left after the duel resumes its ending in B01");
            var ending = FinalEnding2D.Instance;
            string lastStage = null;
            Sprite lastPlate = null;
            Sprite lastShot = null, lastClose = null;
            int meltShots = 0, releaseShots = 0;
            for (float end = Time.realtimeSinceStartup + 300f; Time.realtimeSinceStartup < end && !ending.Finished;)
            {
                var ui = Ui;
                // the two new effects, half-way: Cero's melt (route of Kael, K3) and Kael's release (K5)
                if (FinalEnding2D.MeltProgress > (meltShots == 0 ? .3f : .7f) && meltShots < 2) Capture($"{prefix}_melt_{meltShots++}");
                if (FinalEnding2D.ReleaseProgress > (releaseShots == 0 ? .45f : .75f) && releaseShots < 2) Capture($"{prefix}_release_{releaseShots++}");
                if (ui != null && ui.Dialogue.IsOpen) { yield return RawFrames(.1f); if (ui.Dialogue.IsOpen) ui.Dialogue.Skip(); }
                if (ending.Stage != lastStage) { lastStage = ending.Stage; yield return RawFrames(.25f); Capture($"{prefix}_{lastStage}"); }
                var plate = ui != null && ui.Ending != null ? ui.Ending.CurrentPlate : null;
                if (plate != null && plate != lastPlate) { lastPlate = plate; yield return RawFrames(.45f); Capture($"{prefix}_plate_{plate.texture.name}"); }
                var shot = ui != null && ui.Ending != null ? ui.Ending.CurrentShot : null;
                if (shot != null && shot != lastShot) { lastShot = shot; SeenShots.Add(ShotName(shot)); yield return RawFrames(.5f); Capture($"{prefix}_{ending.Stage}_shot_{ShotName(shot)}"); }
                var close = ui != null && ui.Cinema != null ? ui.Cinema.CurrentCloseUp : null;
                if (close != null && close != lastClose) { lastClose = close; SeenCloseUps.Add(ShotName(close)); yield return RawFrames(.5f); Capture($"{prefix}_{ending.Stage}_close_{ShotName(close)}"); }
                yield return null;
            }
            yield return RawFrames(.8f);
            Capture(prefix + "_final");
            FinalEnding2D.Speed = 1f;
        }

        private static string ShotName(Sprite s)
        {
            string n = s.name;
            int slash = n.LastIndexOf('/');
            return slash >= 0 ? n.Substring(slash + 1) : (s.texture != null ? s.texture.name : n);
        }

        /// <summary>
        /// QA 2026-12-10 (human playtest): «con dos golpes te mostraba el final en cualquier ruta». Every sword hit that lands
        /// charges energy, and a change of resources used to set both protagonists' maximum health back to a protagonist's —
        /// the rival included —, so its 48 points dropped to ~5 and the second blow already started the last clash. The
        /// Strike helper of the duel tests applies damage directly (no energy), which is why they never saw it. Here the
        /// player swings the real sword with a virtual gamepad (X / West) with an energy reserve that is not full.
        /// </summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Act4_Duel_RealSwordHitsKeepTheRivalsHealth_CeroRoute()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct4h_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            var flags = new System.Collections.Generic.List<string>(AfterChoiceCero) { "act4.chase.green", "A4C_AnteroomSeen", FinalDuel2D.IntroSeenFlag };
            yield return LoadSanctuary(flags.ToArray());
            yield return Wait(.6f);
            yield return RealSwordHits(director.Cero, "cero");
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Act4_Duel_RealSwordHitsKeepTheRivalsHealth_KaelRoute()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyss4hk_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            var flags = new System.Collections.Generic.List<string>(AfterChoiceKael) { "act4.chase.cyan", "A4K_LastBreathSeen", FinalDuel2D.IntroSeenFlag };
            yield return LoadSanctuary(flags.ToArray());
            yield return Wait(.6f);
            yield return RealSwordHits(director.Kael, "kael");
            yield return new ExitPlayMode();
        }

        private static IEnumerator RealSwordHits(CharacterMotor2D player, string route)
        {
            Assert.AreSame(player, director.Active, "the protagonist of the route plays the duel");
            yield return EnterDuel(player, null);
            var duel = FinalDuel2D.Instance;
            Assert.IsTrue(duel != null && duel.Running, "the duel begins");
            // after either escape the objective line names the duel (on Cero's route it used to fall back to the first
            // prototype's «Encuentra la muestra biológica», because the escape was listed after the duel)
            Assert.AreEqual("La Cámara de las Espadas Hermanas", director.CurrentObjective, "the objective of the duel");
            var rival = duel.Rival;
            rival.AutoAttacks = false;
            var rivalHealth = rival.GetComponent<CombatHealth2D>();
            var playerHealth = player.GetComponent<CombatHealth2D>();
            yield return WaitState(rival, DuelState2D.Stalk, 4f);
            Assert.AreEqual(DuelRival2D.MaxHealth, rivalHealth.MaximumHealth);
            string who = route == "kael" ? GameSession.KaelId : GameSession.CeroId;
            Assert.IsTrue(GameSession.TrySpendEnergy(GameSession.EnergyOf(who), who) || GameSession.EnergyOf(who) == 0, "the reserve is emptied");
            var pad = InputSystem.AddDevice<Gamepad>();
            int hits = 0, last = rivalHealth.CurrentHealth, swings = 0;
            try
            {
                InputSystem.QueueStateEvent(pad, new GamepadState());
                yield return null;
                for (float end = Time.realtimeSinceStartup + 25f; Time.realtimeSinceStartup < end && hits < 5 && swings < 40;)
                {
                    playerHealth.RestoreFull(.5f);
                    bool open = rival.State == DuelState2D.Stalk || rival.State == DuelState2D.Recover || rival.State == DuelState2D.GuardOpen
                                || rival.State == DuelState2D.Stunned;
                    if (!open || director.IsLocked) { yield return null; continue; }
                    // the player stands at sword reach, facing the rival, and presses the attack button
                    float side = Mathf.Sign(player.transform.position.x - rival.transform.position.x);
                    if (side == 0f) side = -1f;
                    player.TryWarpTo(new Vector2(rival.transform.position.x + side * 1.2f, F + .1f));
                    player.FaceDirection(-(int)side);
                    yield return RawFrames(.05f);
                    InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.West));
                    yield return RawFrames(.08f);
                    InputSystem.QueueStateEvent(pad, new GamepadState());
                    swings++;
                    yield return RawFrames(.45f);
                    if (rivalHealth.CurrentHealth < last) { hits++; last = rivalHealth.CurrentHealth; }
                }
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
            }
            Debug.Log($"[QA] duel {route}: {hits} real hits in {swings} swings -> rival {rivalHealth.CurrentHealth}/{rivalHealth.MaximumHealth} " +
                      $"state={rival.State} clash={rival.FinalClashActive} energy={GameSession.EnergyOf(who)}+{GameSession.EnergyChargeOf(who):F2}");
            Capture($"qa_duel_{route}_after_real_hits");
            Assert.GreaterOrEqual(hits, 3, "real sword hits land on the rival");
            Assert.Greater(GameSession.EnergyOf(who) + GameSession.EnergyChargeOf(who), 0f, "and charge the player's energy (the trigger of the bug)");
            Assert.AreEqual(DuelRival2D.MaxHealth, rivalHealth.MaximumHealth, "a change of resources never cuts the rival's boss health");
            Assert.Greater(rivalHealth.CurrentHealth, DuelRival2D.MaxHealth / 2, "a few blows leave the rival far from its last clash");
            Assert.IsFalse(rival.FinalClashActive, "no last clash after a few blows");
            Assert.AreNotEqual(DuelState2D.Defeated, rival.State, "and no ending");
            Assert.IsFalse(GameSession.HasFlag(FinalDuel2D.WonFlag));
            // any other change of resources (a sanctuary upgrade, a sphere) leaves it alone too
            GameSession.NotifyResourcesChanged();
            Assert.AreEqual(DuelRival2D.MaxHealth, rivalHealth.MaximumHealth);
            Assert.AreEqual(GameSession.MaxHealth, playerHealth.MaximumHealth, "the player keeps a protagonist's health");
        }

        private static readonly string[] AfterDuelCero = { "act4.chase.green", "A4C_AnteroomSeen", "FinalDuelIntroSeen", "FinalDuelPhaseTwoSeen", "FinalDuelWon" };
        private static readonly string[] AfterDuelKael = { "act4.chase.cyan", "A4K_LastBreathSeen", "FinalDuelIntroSeen", "FinalDuelPhaseTwoSeen", "FinalDuelWon" };

        [UnityTest, Timeout(600000)]
        public IEnumerator Act4_Ending_CeroRoute_LaCreacion_AndReviveTheDecision()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct4f_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            var flags = new System.Collections.Generic.List<string>(AfterChoiceCero);
            flags.AddRange(AfterDuelCero);
            yield return LoadSanctuary(flags.ToArray());
            yield return Wait(.5f);
            // the protected pre-decision fork of this save (written at the Dos Umbrales, before D2)
            var preDecision = GameSession.Data.Clone();
            preDecision.flags.RemoveAll(f => f == FinalRoute2D.CommittedFlag || f == FinalRoute2D.CeroFlag || f == "FinalSeparationDone"
                                             || f.StartsWith("A4C_") || f.StartsWith("act4.chase") || f.StartsWith("FinalDuel"));
            Assert.IsTrue(SaveSystem.WriteFork(GameSession.Slot, preDecision));
            Assert.IsTrue(GameSession.Save("test.after_duel"));
            Assert.IsFalse(EndingsProfile.Has(EndingsProfile.Cero));
            var cero = director.Cero;
            var kael = director.Kael;

            yield return WatchEnding(cero, "act4_end_cero");
            var ending = FinalEnding2D.Instance;
            Assert.IsTrue(ending.Finished, "the ending plays to its end");
            CollectionAssert.AreEqual(new[] { "C1", "C2", "C3", "C4", "C5", "C6", "C7" }, ending.Stages, "the seven scenes in order");
            yield return MusicExpect.Context(MusicContext2D.EndingCero, "km_despair_and_triumph");
            Assert.GreaterOrEqual(Ui.Ending.ShotsShown, 18, "the montage: the infection, the scientists, the cities, the planet, Cero alone");
            Assert.GreaterOrEqual(Ui.Cinema.CloseUpsShown, 4, "the faces of Kael and the memories");
            AssertRedesignedMontage("C", 7);
            Assert.IsFalse(kael.GetComponent<Rigidbody2D>().simulated, "Kael has fallen");
            bool twoSwords = false;
            foreach (var r in cero.GetComponentsInChildren<SpriteRenderer>(true)) if (r.name == "Sister sword (Kael's)") twoSwords = true;
            Assert.IsTrue(twoSwords, "C2 · Cero holds both sister swords");
            StringAssert.Contains("LA CREACIÓN", Ui.Ending.TitleText);
            Assert.IsTrue(Ui.Ending.MenuShown, "the final menu");
            Assert.IsTrue(EndingsProfile.Has(EndingsProfile.Cero), "EndingCeroUnlocked in the global profile");
            Assert.IsFalse(EndingsProfile.Has(EndingsProfile.Kael));
            Assert.IsTrue(SavedFlag(FinalEnding2D.SeenFlag), "the final progress is saved in the slot");
            Assert.Contains("cero", SaveSystem.Read(GameSession.Slot).endingsCompleted);
            Assert.IsNotNull(SaveSystem.Read(GameSession.Slot, true), "the pre-decision fork is never erased");
            Assert.IsFalse(SavedFlag(FinalRoute2D.CommittedFlag, true));
            Ui.Ending.ShowCredits();
            yield return RawFrames(.6f);
            Assert.IsTrue(Ui.Ending.CreditsShown, "Créditos");
            Capture("act4_end_cero_credits");
            Ui.Ending.HideCredits();

            // «Revive la decisión»: the moment before the thresholds, both of them, Tab back — the ending stays unlocked
            var previous = GameplayDirector2D.Instance;
            Assert.IsTrue(FinalEnding2D.ReviveDecision());
            float deadline = Time.realtimeSinceStartup + 15f;
            while (Time.realtimeSinceStartup < deadline && (GameplayDirector2D.Instance == null || GameplayDirector2D.Instance == previous || Ui == null)) yield return null;
            yield return Wait(1.0f);
            director = GameplayDirector2D.Instance;
            Assert.IsFalse(FinalRoute2D.Committed, "before the decision");
            Assert.IsTrue(GameSession.HasFlag(KaelInjection2D.Flag), "after the injection");
            Assert.IsTrue(director.Switcher.SwitchingAllowed, "Tab again");
            Assert.IsTrue(director.Kael.GetComponent<Rigidbody2D>().simulated, "Kael is there again");
            Assert.Less(Mathf.Abs(director.Active.transform.position.x - 831f), 3f, "at the Dos Umbrales");
            Assert.IsTrue(EndingsProfile.Has(EndingsProfile.Cero), "the ending already seen stays unlocked");
            Capture("act4_end_revive");
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Act4_Ending_CeroRoute_SkipKeepsStoryAndSave()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct4s_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            // the scene before the duel can be skipped too: the fight still begins, the scene counts as seen
            var flagsDuel = new System.Collections.Generic.List<string>(AfterChoiceCero) { "act4.chase.green", "A4C_AnteroomSeen" };
            yield return LoadSanctuary(flagsDuel.ToArray());
            yield return Wait(.5f);
            var cero = director.Cero;
            cero.TryWarpTo(new Vector2(1009.0f, F + .1f));
            cero.FaceDirection(1);
            yield return WaitFor(() => Ui.Cinema != null && Ui.Cinema.Letterboxed, 8f);
            Assert.IsTrue(Ui.Cinema.Letterboxed, "the encounter is a scene (letterbox, «Mantén Esc para omitir»)");
            yield return RawFrames(1.2f);
            CinematicScript2D.ForceSkip();
            yield return WaitFor(() => FinalDuel2D.Instance.Rival != null && FinalDuel2D.Instance.Rival.State != DuelState2D.Intro
                                       && FinalDuel2D.Instance.Rival.State != DuelState2D.Dormant && !director.IsLocked, 10f);
            Assert.IsTrue(GameSession.HasFlag(FinalDuel2D.IntroSeenFlag), "the skipped scene counts as seen");
            Assert.IsFalse(director.IsLocked, "control is back");
            Assert.IsTrue(FinalDuel2D.Instance.Sealed, "the duel is on");
            yield return new ExitPlayMode();

            // the ending: skipped in the middle of the scientists, everything it leaves is still left
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct4s2_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            var flags = new System.Collections.Generic.List<string>(AfterChoiceCero);
            flags.AddRange(AfterDuelCero);
            yield return LoadSanctuary(flags.ToArray());
            yield return Wait(.5f);
            Assert.IsTrue(GameSession.Save("test.after_duel"));
            cero = director.Cero;
            var kael = director.Kael;
            FinalEnding2D.Speed = 4f;
            cero.TryWarpTo(new Vector2(1010.0f, F + .1f));
            yield return WaitFor(() => FinalEnding2D.Instance != null && FinalEnding2D.Instance.Stage == "C4", 120f);
            var ending = FinalEnding2D.Instance;
            Assert.AreEqual("C4", ending.Stage, "the ending reached the scientists");
            CinematicScript2D.ForceSkip();
            yield return WaitFor(() => ending.Finished, 10f);
            FinalEnding2D.Speed = 1f;
            Assert.IsTrue(ending.Finished, "skipping goes to the end");
            Assert.IsFalse(Ui.Dialogue.IsOpen);
            StringAssert.Contains("LA CREACIÓN", Ui.Ending.TitleText);
            Assert.IsTrue(Ui.Ending.MenuShown, "the final menu");
            Assert.IsFalse(kael.GetComponent<Rigidbody2D>().simulated, "Kael has fallen");
            bool twoSwords = false;
            foreach (var r in cero.GetComponentsInChildren<SpriteRenderer>(true)) if (r.name == "Sister sword (Kael's)") twoSwords = true;
            Assert.IsTrue(twoSwords, "Cero holds both sister swords");
            Assert.IsTrue(EndingsProfile.Has(EndingsProfile.Cero), "the ending is unlocked");
            Assert.IsTrue(SavedFlag(FinalEnding2D.SeenFlag), "and saved");
            Assert.Contains("cero", SaveSystem.Read(GameSession.Slot).endingsCompleted);
            yield return RawFrames(2.6f);
            Capture("act4_end_cero_skipped");
            CinematicScript2D.ResetSkip();
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Act4_Ending_KaelRoute_ElCicloContinua()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct4g_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            var flags = new System.Collections.Generic.List<string>(AfterChoiceKael);
            flags.AddRange(AfterDuelKael);
            yield return LoadSanctuary(flags.ToArray());
            yield return Wait(.5f);
            var cero = director.Cero;
            var kael = director.Kael;
            int releasesBefore = FinalEnding2D.ContainmentReleases;
            yield return WatchEnding(kael, "act4_end_kael");
            var ending = FinalEnding2D.Instance;
            Assert.IsTrue(ending.Finished);
            CollectionAssert.AreEqual(new[] { "K1", "K2", "K3", "K4", "K5", "K6", "K7", "K8" }, ending.Stages, "the eight scenes in order");
            Assert.GreaterOrEqual(FinalEnding2D.MeltFramesShown, 14, "Cero thins into strands to the last melt frame");
            Assert.Greater(FinalEnding2D.ContainmentReleases, releasesBefore, "Kael's sacrifice is the release of the containment, not the dissolve");
            Assert.IsNull(GameObject.Find("Containment bubble"), "nothing of the release is left over");
            Assert.IsNull(GameObject.Find("Melt mask"));
            yield return MusicExpect.Context(MusicContext2D.EndingKaelEpilogue, "km_rains_will_fall");   // the epilogue (K6-K8)
            Assert.GreaterOrEqual(Ui.Ending.ShotsShown, 24, "the storyboard: the encounter, the dissolve, the sacrifice, the organism, the scientists");
            Assert.GreaterOrEqual(Ui.Cinema.CloseUpsShown, 7, "the faces of Kael and the memory of the Act I");
            AssertRedesignedMontage("K", 8);
            var inj = kael.GetComponent<KaelInjection2D>();
            Assert.GreaterOrEqual(inj.Seizures, 2, "the mandate tries to take him (K1, K4)");
            Assert.IsFalse(cero.GetComponent<Rigidbody2D>().simulated, "Cero has faded into green and white light");
            Assert.IsFalse(kael.GetComponent<Rigidbody2D>().simulated, "Kael gave his life to the containment");
            Assert.IsNull(GameObject.Find("Kael's sword (on the floor)"), "he took his sword again for the sacrifice");
            StringAssert.Contains("EL CICLO CONTINÚA", Ui.Ending.TitleText);
            Assert.IsTrue(Ui.Ending.MenuShown);
            Assert.IsTrue(EndingsProfile.Has(EndingsProfile.Kael), "EndingKaelUnlocked in the global profile");
            Assert.Contains("kael", SaveSystem.Read(GameSession.Slot).endingsCompleted);
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Act4_Ending_KaelRoute_SkipKeepsStoryAndSave()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct4ks_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            var flags = new System.Collections.Generic.List<string>(AfterChoiceKael);
            flags.AddRange(AfterDuelKael);
            yield return LoadSanctuary(flags.ToArray());
            yield return Wait(.5f);
            Assert.IsTrue(GameSession.Save("test.after_duel"));
            var kael = director.Kael;
            var cero = director.Cero;
            FinalEnding2D.Speed = 4f;
            kael.TryWarpTo(new Vector2(1010.0f, F + .1f));
            yield return WaitFor(() => FinalEnding2D.Instance != null && FinalEnding2D.Instance.Stage == "K5", 160f);
            var ending = FinalEnding2D.Instance;
            Assert.AreEqual("K5", ending.Stage, "the ending reached the sacrifice");
            yield return MusicExpect.Context(MusicContext2D.EndingKael, "km_at_rest");
            CinematicScript2D.ForceSkip();
            yield return WaitFor(() => ending.Finished, 10f);
            FinalEnding2D.Speed = 1f;
            Assert.IsTrue(ending.Finished, "skipping goes to the end");
            yield return RawFrames(2.6f);
            StringAssert.Contains("EL CICLO CONTINÚA", Ui.Ending.TitleText);
            Assert.IsTrue(Ui.Ending.MenuShown);
            Assert.IsFalse(kael.GetComponent<Rigidbody2D>().simulated);
            Assert.IsFalse(cero.GetComponent<Rigidbody2D>().simulated);
            Assert.IsTrue(EndingsProfile.Has(EndingsProfile.Kael), "the ending is unlocked");
            Assert.IsTrue(SavedFlag(FinalEnding2D.SeenFlag), "and saved");
            Assert.Contains("kael", SaveSystem.Read(GameSession.Slot).endingsCompleted);
            Capture("act4_end_kael_skipped");
            CinematicScript2D.ResetSkip();
            yield return new ExitPlayMode();
        }

        /// <summary>
        /// Both endings at their real speed (Speed 1), one small frame per second of the montage, for the review of the
        /// rhythm of the redesigned keyframes (camera set-ups, fades, captions). Frames go to the capture folder as rt_*.
        /// </summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator Act4_Endings_RealTimeSequence()
        {
            foreach (var cero in new[] { true, false })
            {
                SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct4rt_" + System.Guid.NewGuid().ToString("N"));
                yield return new EnterPlayMode();
                var flags = new System.Collections.Generic.List<string>(cero ? AfterChoiceCero : AfterChoiceKael);
                flags.AddRange(cero ? AfterDuelCero : AfterDuelKael);
                yield return LoadSanctuary(flags.ToArray());
                yield return Wait(.5f);
                Assert.IsTrue(GameSession.Save("test.after_duel"));
                var player = cero ? director.Cero : director.Kael;
                FinalEnding2D.Speed = 1f;
                player.TryWarpTo(new Vector2(1010.0f, F + .1f));
                yield return WaitFor(() => FinalEnding2D.Instance != null, 5f);
                var ending = FinalEnding2D.Instance;
                Assert.NotNull(ending);
                int frame = 0;
                float next = Time.realtimeSinceStartup, talking = 0f;
                for (float end = Time.realtimeSinceStartup + 420f; Time.realtimeSinceStartup < end && !ending.Finished;)
                {
                    var ui = Ui;
                    talking = ui != null && ui.Dialogue.IsOpen ? talking + Time.unscaledDeltaTime : 0f;
                    if (talking > 2.5f) { ui.Dialogue.Skip(); talking = 0f; }   // the lines read for a moment, then on (nobody presses E)
                    if (Time.realtimeSinceStartup >= next)
                    {
                        next += 1f;
                        Capture($"rt_{(cero ? "cero" : "kael")}_{frame++:000}_{ending.Stage}");
                    }
                    yield return null;
                }
                Assert.IsTrue(ending.Finished, "the ending plays to its end at real speed");
                Debug.Log($"[Endings] {(cero ? "Cero" : "Kael")} at real speed: {frame} s, stages {string.Join(" ", ending.Stages)}");
                yield return new ExitPlayMode();
            }
        }

        // ------------------------------------------------------------------ testing aid: start at any act (temporary)
        private static IEnumerator WaitForGameplay(GameplayDirector2D previous)
        {
            float deadline = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < deadline && (GameplayDirector2D.Instance == null || GameplayDirector2D.Instance == previous || Ui == null))
                yield return null;
            yield return Wait(1.0f);
            director = GameplayDirector2D.Instance;
        }

        private static IEnumerator StartAtPoint(string id)
        {
            var point = ActSelect2D.Find(id);
            Assert.NotNull(point, id);
            var previous = GameplayDirector2D.Instance;
            string scene = ActSelect2D.Prepare(point, false);
            var load = SceneManager.LoadSceneAsync(scene);
            while (!load.isDone) yield return null;
            yield return WaitForGameplay(previous);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ActSelect_StartsAnyActInTheTestSlot()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssActSelect_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            // a player's own slot that must never be touched
            GameSession.StartNew(0);
            GameSession.SetFlag("player.own.progress");
            Assert.IsTrue(GameSession.Save("player"));

            // the main menu offers it and starts the Act III from there
            if (Application.CanStreamedLevelBeLoaded("SC_MainMenu"))
            {
                var menuLoad = SceneManager.LoadSceneAsync("SC_MainMenu");
                while (!menuLoad.isDone) yield return null;
                yield return RawFrames(1.5f);
                var menu = Object.FindAnyObjectByType<AbyssMainMenu>();
                Assert.NotNull(menu, "main menu");
                Assert.NotNull(GameObject.Find("Act select (test)"), "the button «PROBAR UN ACTO»");
                menu.OpenActSelect();
                yield return RawFrames(.6f);
                foreach (var p in ActSelect2D.Points) Assert.NotNull(GameObject.Find("Start " + p.Id), "a button for " + p.Id);
                Capture("actselect_menu");
                var previous = GameplayDirector2D.Instance;
                menu.StartAt(ActSelect2D.Find("act3"));
                yield return WaitForGameplay(previous);
                Assert.AreEqual(SaveSystem.DebugSlot, GameSession.Slot, "always the test slot");
                Assert.Less(Vector2.Distance(director.Active.transform.position, new Vector2(310.6f, 27.2f)), 2f, "Act III: at the arrival in the city");
                Assert.IsTrue(GameSession.HasFlag("act2.complete") && GameSession.HasFlag("act1.complete"), "the earlier acts are lived");
                Assert.IsTrue(GameSession.HasFlag(MembraneChoice2D.ContainFlag), "D1 = contener by default");
                Assert.IsTrue(GameSession.IsPowerUnlocked(PowerIds.CeroInfiltration), "Act II powers");
                Assert.IsFalse(GameSession.IsPowerUnlocked(PowerIds.CeroRupture), "not yet the Act III ones");
                Assert.AreEqual(1, director.Cero.ExtraAirJumps, "double jump, not yet the triple");
                Assert.IsNull(PrologueCinematic2D.Current, "no prologue");
                Capture("actselect_act3");
            }

            // Act II: just after the Act I
            yield return StartAtPoint("act2");
            Assert.Less(Vector2.Distance(director.Active.transform.position, new Vector2(90f, -3.15f)), 2f, "Act II: the threshold of the forest");
            Assert.AreEqual(0, director.Cero.ExtraAirJumps, "no double jump yet");
            yield return WaitFor(() => !director.IsLocked, 20f);   // the arrival scene of the forest plays first
            Assert.IsFalse(director.IsLocked);
            Assert.IsTrue(director.Switcher.SwitchingAllowed, "Tab works");
            Assert.IsFalse(GameSession.HasFlag("act2.complete"));
            Capture("actselect_act2");

            // Act IV, route of Kael: Kael alone, the fork for «Revive la decisión» exists
            yield return StartAtPoint("act4.kael");
            Assert.AreSame(director.Kael, director.Active, "the route of Kael");
            Assert.IsTrue(director.CompanionAbsent);
            Assert.Less(Vector2.Distance(director.Kael.transform.position, new Vector2(855.2f, 37.8f)), 2f, "K01");
            Assert.IsNotNull(SaveSystem.Read(SaveSystem.DebugSlot, true), "a pre-decision fork for «Revive la decisión»");
            Assert.IsFalse(SaveSystem.Read(SaveSystem.DebugSlot, true).flags.Contains(FinalRoute2D.CommittedFlag));
            Capture("actselect_kael_route");

            // Act IV, the duel of the route of Cero: after the chase
            yield return StartAtPoint("act4.duel.cero");
            Assert.AreSame(director.Cero, director.Active);
            Assert.Less(Vector2.Distance(director.Cero.transform.position, new Vector2(1062.0f, 37.8f)), 2f, "the antechamber of the sword");
            Assert.AreEqual(CollapseChase2D.Phase.Done, CollapseChase2D.Find("act4.esc.f2").Current, "the escape is behind");
            Assert.AreEqual(2, director.Cero.ExtraAirJumps, "triple jump");
            Capture("actselect_duel_cero");

            // the player's own slot is untouched
            var own = SaveSystem.Read(0);
            Assert.NotNull(own);
            Assert.Contains("player.own.progress", own.flags);
            Assert.IsFalse(own.flags.Contains("act1.complete"), "never overwritten by a test start");
            yield return new ExitPlayMode();
        }
    }
}
