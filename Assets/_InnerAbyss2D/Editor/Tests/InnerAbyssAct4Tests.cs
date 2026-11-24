using System.Collections;
using System.IO;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using InnerAbyss2D.Gameplay;
using InnerAbyss2D.UI;
using NUnit.Framework;
using UnityEngine;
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
            foreach (var f in new[] { GameSession.CeroSwordFlag, SisterSwordCeremony2D.MeetingFlag, "act1.boss.crimson_sentinel", "act1.complete",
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
    }
}
