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
    /// of the Aldea, the Bosque by D1 and the enfermería (IV-05…07) and the last cooperative puzzle (IV-08). Room captures.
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
    }
}
