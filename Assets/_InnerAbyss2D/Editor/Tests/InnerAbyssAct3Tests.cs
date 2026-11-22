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
    /// Acto III, increment 1 (C01–C06, 09_docs/acto_3): the Act II conduit opens on the city without any wall, the arrival
    /// and the portico scenes play once, the city inhabitants are illustrated and alive, the arterial lift carries a
    /// protagonist from the bottom of C03 up to the C04 walkway, the valve opens the shortcut back to the Cámara del
    /// Retorno, the plaza is a safe hub with a sanctuary, and the region has its own name, terrain and music context.
    /// Room captures for review.
    /// </summary>
    public sealed class InnerAbyssAct3Tests
    {
        private const float F1 = 27.2f, F5 = 21.6f, F2 = 31.2f, F4 = 37.4f, F6 = 29.4f;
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

        private static IEnumerator Visit(CharacterMotor2D a, CharacterMotor2D b, Vector2 at, string capture, float settle = 1.3f)
        {
            a.TryWarpTo(at);
            b.TryWarpTo(at + new Vector2(-1.1f, 0f));
            yield return Wait(settle);
            Capture(capture);
        }

        [UnityTest]
        public IEnumerator Act3_CityGates_C01toC06()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct3_" + System.Guid.NewGuid().ToString("N"));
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
            yield return Wait(.4f);
            foreach (var f in new[] { GameSession.CeroSwordFlag, SisterSwordCeremony2D.MeetingFlag, "act1.boss.crimson_sentinel", "act1.complete",
                                      "act2.entered", "act2.mirador", "ability.double_jump", "act2.synchrony_solved", Synchrony2D.UnlockFlag,
                                      "act2.boss.spore_mother", "act2.boss_defeated", "act2.choice.contain", "act2.complete" })
                GameSession.SetFlag(f);
            GameSession.UnlockPower(PowerIds.CeroInfiltration);
            GameSession.UnlockPower(PowerIds.KaelPurifyingCut);
            var director = GameplayDirector2D.Instance;
            director.ApplyWeaponState();
            var cero = director.Cero;
            var kael = director.Kael;

            // 0. the region is data: six rooms with stable IDs, its own name, terrain set and music context
            foreach (var id in new[] { "a3c01", "a3c02", "a3c03", "a3c04", "a3c05", "a3c06" })
                Assert.IsTrue(System.Array.Exists(director.Layout.rooms, r => r.id == id), "room " + id);
            Assert.AreEqual("Puertas de la Ciudad", director.Layout.AreaNameAt(315f));
            Assert.AreEqual("Distritos Orgánicos", director.Layout.AreaNameAt(360f));
            Assert.AreEqual("_act3", director.Layout.TerrainVariantAt(330f), "the city has its own terrain colours");

            // 1. walking (no warps) from D04 through the open conduit into C01: the arrival scene plays once
            cero.TryWarpTo(new Vector2(301.0f, F1 + .1f));
            kael.TryWarpTo(new Vector2(299.8f, F1 + .1f));
            yield return Wait(.4f);
            float walk = 0f, lastX = cero.transform.position.x, stuck = 0f;
            bool arrivalCaptured = false;
            while (cero.transform.position.x < 313.0f && walk < 14f)
            {
                walk += Time.deltaTime;
                if (director.IsLocked)
                {
                    if (!arrivalCaptured) { Capture("act3_c01_arrival"); arrivalCaptured = true; }
                    if (Ui.Dialogue.IsOpen) Ui.Dialogue.Skip();
                    yield return null;
                    continue;
                }
                cero.ApplyImpulseVelocity(new Vector2(6.5f, cero.Velocity.y));
                float x = cero.transform.position.x;
                stuck = Mathf.Abs(x - lastX) < .002f ? stuck + Time.deltaTime : 0f;
                lastX = x;
                if (stuck > .25f && cero.IsGrounded) { cero.ApplyImpulseVelocity(new Vector2(6.5f, 9f)); stuck = 0f; }
                yield return null;
            }
            Assert.Greater(cero.transform.position.x, 313.0f, "Cero walks from the Membrana de la Elección into the city | x=" + cero.transform.position.x);
            Assert.IsTrue(GameSession.HasFlag("A3_ArrivalSeen"), "escena 01 · A3_ArrivalSeen");
            yield return WaitFor(() => !director.IsLocked, 3f);
            yield return Wait(.6f);
            Capture("act3_c01_ingress");
            var music = MusicDirector2D.Instance;
            Assert.NotNull(music);
            yield return WaitFor(() => music.Context == MusicContext2D.CityOfFlesh, 2f);
            Assert.AreEqual(MusicContext2D.CityOfFlesh, music.Context, "the city has its own music context");

            // 2. C05 under C01: the return chamber with its sanctuary
            yield return Visit(cero, kael, new Vector2(313.6f, F5 + .1f), "act3_c05_return");
            Assert.IsTrue(director.InsideAnyRoom(cero.transform.position));
            bool sanctuary = false;
            foreach (var s in Object.FindObjectsByType<Sanctuary2D>()) if (Vector2.Distance(s.transform.position, new Vector2(312.4f, F5)) < 1.5f) sanctuary = true;
            Assert.IsTrue(sanctuary, "Cámara del Retorno sanctuary");

            // 3. C02: the portico guards (escena 02), illustrated and alive
            yield return Visit(cero, kael, new Vector2(326.0f, F2 + .1f), "act3_c02_portico_talk", .3f);
            yield return WaitFor(() => GameSession.HasFlag("A3_CityEntryAuthorized"), 3f);
            Assert.IsTrue(GameSession.HasFlag("A3_CityEntryAuthorized"), "escena 02 · A3_CityEntryAuthorized");
            yield return WaitFor(() => !director.IsLocked, 3f);
            yield return Visit(cero, kael, new Vector2(330.0f, F2 + .1f), "act3_c02_portico");
            int guards = 0, citizens = 0;
            foreach (var npc in Object.FindObjectsByType<NpcSpeaker2D>())
            {
                if (npc.name.Contains("Guardián del Pórtico") || npc.name.Contains("Vigía")) { guards++; Assert.IsTrue(npc.IsArticulated, npc.name + " is illustrated"); }
                if ((npc.name.Contains("Portador") || npc.name.Contains("Tejedora")) && npc.transform.position.x > 347f && npc.transform.position.x < 373f && npc.transform.position.y > 28f) { citizens++; Assert.IsTrue(npc.IsArticulated, npc.name + " is illustrated"); }
            }
            Assert.AreEqual(2, guards, "two portico guards");
            Assert.AreEqual(3, citizens, "three plaza citizens");

            // 4. C03: the arterial lift carries the protagonist from the bottom to the walkway bridge (C04)
            MovingPlatform2D lift = null;
            foreach (var m in Object.FindObjectsByType<MovingPlatform2D>()) if (m.Id == "act3.mover.arterial_lift") lift = m;
            Assert.NotNull(lift, "the arterial lift exists");
            yield return WaitFor(() => lift.transform.position.y < 23.0f, 14f);
            cero.TryWarpTo((Vector2)lift.transform.position + new Vector2(0f, .4f));
            kael.TryWarpTo(new Vector2(343.6f, F5 + .1f));
            yield return Wait(.4f);
            Capture("act3_c03_lift_bottom");
            yield return WaitFor(() => cero.transform.position.y > 34.6f, 14f);
            yield return WaitFor(() => cero.transform.position.y > F4 - .15f, 6f);
            Assert.Greater(cero.transform.position.y, F4 - .15f, "the lift rises flush with the walkway | y=" + cero.transform.position.y + " lift=" + lift.transform.position);
            Capture("act3_c03_lift_top");
            // step off east onto the bridge (no jump needed)
            float stepEnd = Time.realtimeSinceStartup + 1.2f;
            while (Time.realtimeSinceStartup < stepEnd) { cero.ApplyImpulseVelocity(new Vector2(4f, cero.Velocity.y)); yield return null; }
            yield return Wait(.6f);
            Assert.Greater(cero.transform.position.x, 341.0f, "Cero steps off the lift onto the walkway | x=" + cero.transform.position.x);
            Assert.Greater(cero.transform.position.y, F4 - .2f, "and stays up on the walkway | y=" + cero.transform.position.y);
            yield return Visit(cero, kael, new Vector2(334.0f, F4 + .1f), "act3_c04_walkway");
            yield return Visit(cero, kael, new Vector2(358.2f, 39.2f), "act3_c04_bridges");

            // 5. the valve at the bottom of the shaft opens the shortcut back to the Cámara del Retorno (loop C05↔C03)
            FlowValve2D valve = null;
            foreach (var v in Object.FindObjectsByType<FlowValve2D>()) if (v.Id == "a3.valve.return") valve = v;
            Assert.NotNull(valve);
            cero.TryWarpTo(new Vector2(341.8f, F5 + .1f));
            yield return Wait(.3f);
            valve.Interact(cero);
            FlowDoor2D shortcut = null;
            foreach (var door in Object.FindObjectsByType<FlowDoor2D>()) if (door.Id == "act3.door.return_shortcut") shortcut = door;
            Assert.NotNull(shortcut);
            yield return WaitFor(() => shortcut.IsOpen, 2f);
            Assert.IsTrue(shortcut.IsOpen, "the shortcut door opens");
            yield return Visit(cero, kael, new Vector2(333.0f, F5 + .1f), "act3_c03_shortcut");

            // 6. C06: the plaza hub (escena 05): sanctuary, porters on their routes
            yield return Visit(cero, kael, new Vector2(357.6f, F6 + .1f), "act3_c06_plaza_talk", .3f);
            yield return WaitFor(() => GameSession.HasFlag("A3_CityHubVisited"), 3f);
            Assert.IsTrue(GameSession.HasFlag("A3_CityHubVisited"), "escena 05 · A3_CityHubVisited");
            yield return WaitFor(() => !director.IsLocked, 3f);
            NpcSpeaker2D porter = null;
            foreach (var npc in Object.FindObjectsByType<NpcSpeaker2D>()) if (npc.name.Contains("Portador") && !npc.name.Contains("Portadora")) porter = npc;
            Assert.NotNull(porter);
            cero.TryWarpTo(new Vector2(352.0f, F6 + .1f));
            kael.TryWarpTo(new Vector2(350.8f, F6 + .1f));
            float px = porter.transform.position.x;
            yield return Wait(2.0f);
            Assert.Greater(Mathf.Abs(porter.transform.position.x - px), .3f, "porters walk their routes when nobody is near");
            yield return Visit(cero, kael, new Vector2(362.0f, F6 + .1f), "act3_c06_plaza");
            Assert.IsFalse(director.IsDeathSequence);
            Assert.IsTrue(GameSession.Save("test"), "the city progress saves");
            yield return new ExitPlayMode();
        }

        private static GameplayDirector2D director;

        /// <summary>Call right after <c>yield return new EnterPlayMode()</c> in the test itself.</summary>
        private static IEnumerator LoadCity(bool regenerated)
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
                                      "act2.entered", "act2.mirador", "ability.double_jump", "act2.synchrony_solved", Synchrony2D.UnlockFlag,
                                      "act2.boss.spore_mother", "act2.boss_defeated", regenerated ? "act2.choice.regenerate" : "act2.choice.contain", "act2.complete",
                                      "A3_ArrivalSeen", "A3_CityEntryAuthorized", "A3_CityHubVisited" })
                GameSession.SetFlag(f);
            GameSession.UnlockPower(PowerIds.CeroInfiltration);
            GameSession.UnlockPower(PowerIds.KaelPurifyingCut);
            director = GameplayDirector2D.Instance;
            director.ApplyWeaponState();
        }

        [UnityTest]
        public IEnumerator Act3_Districts_C07toC11()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct3_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadCity(false);
            var cero = director.Cero;
            var kael = director.Kael;
            const float F7 = 21.6f, F8 = 29.4f, F10 = 15.6f, F11 = 29.4f;
            foreach (var id in new[] { "a3c07", "a3c08", "a3c09", "a3c10", "a3c11" })
                Assert.IsTrue(System.Array.Exists(director.Layout.rooms, r => r.id == id), "room " + id);

            // 1. C07 (escena 04): the first sick citizen
            yield return Visit(cero, kael, new Vector2(382.6f, F7 + .1f), "act3_c07_talk", .3f);
            yield return WaitFor(() => GameSession.HasFlag("A3_FirstSickCitizenSeen"), 3f);
            Assert.IsTrue(GameSession.HasFlag("A3_FirstSickCitizenSeen"), "escena 04 · A3_FirstSickCitizenSeen");
            yield return WaitFor(() => !director.IsLocked, 3f);
            yield return Visit(cero, kael, new Vector2(384.0f, F7 + .1f), "act3_c07_porters");

            // 2. the porters' lift carries the protagonist from C07 up into the market (C08)
            MovingPlatform2D lift = null;
            foreach (var m in Object.FindObjectsByType<MovingPlatform2D>()) if (m.Id == "act3.mover.porter_lift") lift = m;
            Assert.NotNull(lift);
            yield return WaitFor(() => lift.transform.position.y < 22.6f, 14f);
            cero.TryWarpTo((Vector2)lift.transform.position + new Vector2(0f, .4f));
            yield return WaitFor(() => cero.transform.position.y > F8 - .2f, 12f);
            Assert.Greater(cero.transform.position.y, F8 - .2f, "the porters' lift rises into the market | y=" + cero.transform.position.y);
            yield return Visit(cero, kael, new Vector2(385.0f, F8 + .1f), "act3_c08_market");

            // 3. C09: housing pods; the sealed lab is out of reach without the triple jump
            yield return Visit(cero, kael, new Vector2(379.0f, 38.4f), "act3_c09_low");
            yield return Visit(cero, kael, new Vector2(391.0f, 50.0f), "act3_c09_balcony");
            Assert.Less(49.8f + cero.JumpHeight * 2.05f, 56.4f, "the sealed lab ledge is beyond a double jump from the balcony");
            Assert.Greater(49.8f + cero.JumpHeight * 3f, 56.4f, "... but within a triple jump (C15, next increment)");

            // 4. C10: the canal under the city: acid pools crossed on pulsing membranes; the hatch shortcut to C03
            int pulses = 0;
            foreach (var pm in Object.FindObjectsByType<PulseMembrane2D>()) if (pm.transform.position.x > 320f && pm.transform.position.x < 360f) pulses++;
            Assert.GreaterOrEqual(pulses, 4, "pulsing membranes over the canal pools");
            yield return Visit(cero, kael, new Vector2(324.6f, F10 + .1f), "act3_c10_canal");
            FlowValve2D valve = null;
            foreach (var v in Object.FindObjectsByType<FlowValve2D>()) if (v.Id == "act3.valve.canal") valve = v;
            Assert.NotNull(valve);
            cero.TryWarpTo(new Vector2(348.0f, F10 + .1f));
            yield return Wait(.3f);
            valve.Interact(cero);
            FlowDoor2D hatch = null;
            foreach (var door in Object.FindObjectsByType<FlowDoor2D>()) if (door.Id == "act3.door.canal_hatch") hatch = door;
            Assert.NotNull(hatch);
            yield return WaitFor(() => hatch.IsOpen, 2f);
            Assert.IsTrue(hatch.IsOpen, "the canal hatch opens the shortcut into the arterial shaft");
            yield return Visit(cero, kael, new Vector2(352.0f, F10 + .1f), "act3_c10_pools");

            // 5. the region's enemies wear their own art and keep their species' behaviour
            var found = new System.Collections.Generic.Dictionary<string, WaveEnemy2D>();
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
                if (!string.IsNullOrEmpty(e.AnimationProfile) && e.AnimationProfile.StartsWith("a3_") && !found.ContainsKey(e.AnimationProfile)) found[e.AnimationProfile] = e;
            var expected = new System.Collections.Generic.Dictionary<string, WaveEnemyKind2D>
            {
                { "a3_fragment", WaveEnemyKind2D.CorruptedFragment }, { "a3_patroller", WaveEnemyKind2D.ImmuneSentinel }, { "a3_blade", WaveEnemyKind2D.CorruptedFragment }
            };
            foreach (var kv in expected)
            {
                Assert.IsTrue(found.ContainsKey(kv.Key), "regional enemy " + kv.Key);
                Assert.AreEqual(kv.Value, found[kv.Key].Kind, kv.Key + " behaviour");
                var anim = found[kv.Key].GetComponentInChildren<EnemyAnimator2D>();
                Assert.NotNull(anim);
                Assert.NotNull(anim.Warp, kv.Key + " has visible art");
                Assert.Greater(anim.Warp.GetComponent<Renderer>().bounds.size.y, .5f, kv.Key + " has a real size");
            }
            Assert.AreEqual("agile", found["a3_blade"].Variant, "the tissue blade dashes in two beats");
            foreach (var kv in found)
            {
                Vector2 at = kv.Value.transform.position;
                cero.TryWarpTo(at + new Vector2(-3.2f, 0f));
                kael.TryWarpTo(at + new Vector2(-4.2f, 0f));
                cero.GetComponent<CombatHealth2D>().GrantInvulnerability(3f);
                yield return Wait(1.0f);
                Capture("act3_enemy_" + kv.Key);
            }

            // 6. C11 (escena 08): the clinic; the Act II choice changes the memory (here: contained)
            cero.GetComponent<CombatHealth2D>().RestoreFull(2f);
            yield return Visit(cero, kael, new Vector2(400.8f, F11 + .1f), "act3_c11_talk", .3f);
            yield return WaitFor(() => GameSession.HasFlag("A3_ClinicVisited"), 3f);
            Assert.IsTrue(GameSession.HasFlag("A3_ClinicVisited"), "escena 08 · A3_ClinicVisited");
            yield return WaitFor(() => !director.IsLocked, 4f);
            yield return Visit(cero, kael, new Vector2(405.2f, F11 + .1f), "act3_c11_memory", .3f);
            yield return WaitFor(() => GameSession.HasFlag("act3.dialogue.clinic_contained"), 3f);
            Assert.IsTrue(GameSession.HasFlag("act3.dialogue.clinic_contained"), "the contained-membrane memory plays");
            Assert.IsFalse(GameSession.HasFlag("act3.dialogue.clinic_regenerated"), "never the other branch");
            yield return WaitFor(() => !director.IsLocked, 4f);
            yield return Wait(1f);
            Capture("act3_c11_clinic");
            Assert.IsFalse(director.IsDeathSequence);
            yield return new ExitPlayMode();
        }

        private static AbilityGate2D Gate(string id)
        {
            foreach (var g in Object.FindObjectsByType<AbilityGate2D>()) if (g.Id == id) return g;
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

        [UnityTest]
        public IEnumerator Act3_Labs_C12toC17_Abilities()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct3_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadCity(true);
            GameSession.SetFlag("A3_ClinicVisited");
            GameSession.SetFlag("A3_FirstSickCitizenSeen");
            var cero = director.Cero;
            var kael = director.Kael;
            var switcher = director.Switcher;
            const float F12 = 17.6f, FP = 13.6f, FJ = 21.6f, F14 = 39.8f, F16 = 11.6f, F17 = 21.6f;
            foreach (var id in new[] { "a3c12", "a3c13", "a3c14", "a3c15", "a3c16", "a3c17" })
                Assert.IsTrue(System.Array.Exists(director.Layout.rooms, r => r.id == id), "room " + id);
            Assert.AreEqual("Laboratorios Sepultados", director.Layout.AreaNameAt(440f));

            // 1. C12 (escena 09): Cero infiltrates the lower veil; the maintenance route runs above it
            yield return Visit(cero, kael, new Vector2(412.0f, 29.5f), "act3_c12_from_clinic");
            switcher.SetActiveCharacter(cero);
            cero.TryWarpTo(new Vector2(432.8f, F12 + .1f));
            kael.TryWarpTo(new Vector2(431.6f, F12 + .1f));
            yield return WaitFor(() => GameSession.HasFlag("A3_LabEntranceOpen"), 4f);
            Assert.IsTrue(GameSession.HasFlag("A3_LabEntranceOpen"), "escena 09 · A3_LabEntranceOpen");
            yield return WaitFor(() => !director.IsLocked, 3f);
            yield return Push(cero, 4f, 1.0f, () => Gate("act3.gate.lab_veil").IsOpen);
            Assert.IsTrue(Gate("act3.gate.lab_veil").IsOpen, "Cero infiltrates the sealed descent");
            yield return Visit(cero, kael, new Vector2(426.0f, 29.7f), "act3_c12_maintenance");
            yield return Visit(cero, kael, new Vector2(428.0f, F12 + .1f), "act3_c12_descent");

            // 2. C13 (escena 10): Sincronía puzzle — sample veil (Cero), pressure valve (Kael), then both at the sphincter
            var sync = Synchrony2D.Instance;
            var sphincter = Gate("act3.gate.sample_sphincter");
            Assert.NotNull(sphincter);
            cero.TryWarpTo(new Vector2(444.4f, FJ + .1f));
            kael.TryWarpTo(new Vector2(443.2f, FJ + .1f));
            yield return Wait(.4f);
            sync.ResetCooldown();
            Assert.IsTrue(sync.TryPerform());
            yield return Wait(1.0f);
            Assert.IsFalse(sphincter.IsOpen, "the sample sphincter waits for both tasks");
            cero.TryWarpTo(new Vector2(442.6f, FP + .1f));
            yield return Push(cero, -4f, 1.0f, () => Gate("act3.gate.sample_veil").IsOpen);
            Assert.IsTrue(Gate("act3.gate.sample_veil").IsOpen, "Cero infiltrates the sample veil");
            yield return Visit(cero, kael, new Vector2(441.6f, FP + .1f), "act3_c13_pit_bottom");
            FlowValve2D valve = null;
            foreach (var v in Object.FindObjectsByType<FlowValve2D>()) if (v.Id == "act3.valve.pressure") valve = v;
            Assert.NotNull(valve);
            switcher.SetActiveCharacter(kael);
            yield return Wait(.3f);
            kael.TryWarpTo(new Vector2(438.0f, 29.5f));
            yield return Wait(.3f);
            valve.Interact(kael);
            Assert.IsTrue(GameSession.HasFlag("act3.valve.pressure"), "Kael contains the pressure");
            switcher.SetActiveCharacter(cero);
            yield return Wait(.2f);
            cero.TryWarpTo(new Vector2(444.4f, FJ + .1f));
            kael.TryWarpTo(new Vector2(443.2f, FJ + .1f));
            yield return Wait(.4f);
            sync.ResetCooldown();
            Assert.IsTrue(sync.TryPerform());
            yield return Wait(1.0f);
            Assert.IsTrue(sphincter.IsOpen, "both tasks done: the Synchrony opens the sample sphincter");
            Capture("act3_c13_sphincter");

            // 3. C14 (escena 11): the archive fragments, never the full truth
            yield return Visit(cero, kael, new Vector2(444.0f, F14 + .1f), "act3_c14_talk", .3f);
            yield return WaitFor(() => GameSession.HasFlag("A3_ArchiveFragmentsRead"), 3f);
            Assert.IsTrue(GameSession.HasFlag("A3_ArchiveFragmentsRead"), "escena 11 · A3_ArchiveFragmentsRead");
            Assert.IsFalse(GameSession.HasFlag("A3_OriginRevealed"), "the origin is not revealed before the Guardian");
            yield return WaitFor(() => !director.IsLocked, 4f);
            yield return Visit(cero, kael, new Vector2(450.0f, F14 + .1f), "act3_c14_archive");

            // 4. C15 (escena 12): triple jump — beyond a double jump from the balcony, within a triple
            Assert.AreEqual(1, cero.ExtraAirJumps, "double jump before the tower");
            yield return Visit(cero, kael, new Vector2(427.6f, 50.0f), "act3_c15_balcony_talk", .3f);
            yield return WaitFor(() => GameSession.HasFlag("ability.triple_jump"), 4f);
            Assert.IsTrue(GameSession.HasFlag("CeroTripleJumpUnlocked") && GameSession.HasFlag("ability.triple_jump"), "escena 12 · triple jump");
            yield return WaitFor(() => !director.IsLocked, 3f);
            yield return Wait(.3f);
            Assert.AreEqual(2, cero.ExtraAirJumps, "Cero now jumps three times");
            Assert.AreEqual(1, kael.ExtraAirJumps, "Kael keeps his double jump");
            yield return Visit(cero, kael, new Vector2(416.0f, 56.6f), "act3_c15_high_ledge");
            yield return Visit(cero, kael, new Vector2(398.0f, 56.6f), "act3_c15_lab_corridor");

            // 5. C17 (escena 14): Kael's Containment Impact — the plate gives way, the anchor opens the archive hatch
            switcher.SetActiveCharacter(kael);
            yield return Wait(.3f);
            kael.TryWarpTo(new Vector2(466.6f, F17 + .1f));
            cero.TryWarpTo(new Vector2(465.2f, F17 + .1f));
            yield return WaitFor(() => GameSession.IsPowerUnlocked(PowerIds.KaelContainmentImpact), 4f);
            Assert.IsTrue(GameSession.IsPowerUnlocked(PowerIds.KaelContainmentImpact), "escena 14 · Impacto de contención");
            yield return WaitFor(() => !director.IsLocked, 4f);
            var kaelPower = kael.GetComponent<CharacterPower2D>();
            var kaelLoadout = kael.GetComponent<PowerLoadout2D>();
            Assert.IsTrue(kaelLoadout.TrySelect(2), "Kael equips the Impacto de contención");
            kael.GetComponent<CombatHealth2D>().GrantInvulnerability(30f);
            cero.GetComponent<CombatHealth2D>().GrantInvulnerability(30f);
            kael.TryWarpTo(new Vector2(477.2f, F17 + 1.6f));   // in the air: it dives down onto the anchor
            GameSession.RestoreEnergyFull();
            yield return null;
            Assert.IsTrue(kaelPower.TryActivate(), "the impact fires");
            yield return WaitFor(() => !kaelPower.IsCasting, 2f);
            Assert.IsTrue(GameSession.HasFlag("act3.anchor.intervention"), "the impact wakes the containment anchor");
            FlowDoor2D hatch = null;
            foreach (var door in Object.FindObjectsByType<FlowDoor2D>()) if (door.Id == "act3.door.archive_hatch") hatch = door;
            yield return WaitFor(() => hatch != null && hatch.IsOpen, 2f);
            Assert.IsTrue(hatch.IsOpen, "… and the archive hatch opens (loop C14↔C17)");
            Capture("act3_c17_anchor");
            kael.TryWarpTo(new Vector2(470.0f, F17 + .1f));
            GameSession.RestoreEnergyFull();
            yield return Wait(4.2f);   // power cooldown
            Assert.IsTrue(kaelPower.TryActivate(), "a second impact on the cracked plate");
            yield return WaitFor(() => !kaelPower.IsCasting, 2f);
            Assert.IsTrue(Gate("act3.gate.intervention_plate").IsOpen, "the plate gives way");
            yield return WaitFor(() => kael.transform.position.y < 13.0f, 3f);
            Assert.Less(kael.transform.position.y, 13.0f, "Kael drops through the broken floor into the Cámara de Ruptura | y=" + kael.transform.position.y);

            // 6. C16 (escena 13): Cero's Organic Rupture — the focus wall bursts, the mark it leaves, the shortcut to the pit
            switcher.SetActiveCharacter(cero);
            yield return Wait(.3f);
            cero.TryWarpTo(new Vector2(473.0f, F16 + .1f));
            kael.TryWarpTo(new Vector2(471.6f, F16 + .1f));
            yield return WaitFor(() => GameSession.IsPowerUnlocked(PowerIds.CeroRupture), 4f);
            Assert.IsTrue(GameSession.IsPowerUnlocked(PowerIds.CeroRupture), "escena 13 · Ruptura orgánica");
            yield return WaitFor(() => !director.IsLocked, 4f);
            var ceroPower = cero.GetComponent<CharacterPower2D>();
            Assert.IsTrue(cero.GetComponent<PowerLoadout2D>().TrySelect(2), "Cero equips the Ruptura orgánica");
            cero.TryWarpTo(new Vector2(475.6f, F16 + .1f));
            GameSession.RestoreEnergyFull();
            yield return Wait(.2f);
            int energy = GameSession.Energy;
            Assert.IsTrue(ceroPower.TryActivate(), "the rupture charges");
            Assert.AreEqual(energy - BalanceConfig.RuptureEnergyCost, GameSession.Energy, "it costs 2 energy");
            Assert.IsFalse(Gate("act3.gate.focus_fragile").IsOpen, "nothing breaks during the charge");
            yield return WaitFor(() => !ceroPower.IsCasting, 2f);
            Assert.IsTrue(Gate("act3.gate.focus_fragile").IsOpen, "the burst breaks the fragile tissue");
            Assert.NotNull(GameObject.Find("Rupture mark"), "and leaves a small green mark");
            yield return WaitFor(() => GameSession.HasFlag("act3.dialogue.rupture_mark"), 3f);
            Assert.IsTrue(GameSession.HasFlag("act3.dialogue.rupture_mark"), "«Abrió el paso... — Y dañó el tejido.»");
            yield return WaitFor(() => !director.IsLocked, 4f);
            yield return Wait(.6f);
            Capture("act3_c16_rupture");
            cero.TryWarpTo(new Vector2(448.6f, FP + .1f));
            GameSession.RestoreEnergyFull();
            yield return Wait(4.2f);
            Assert.IsTrue(ceroPower.TryActivate());
            yield return WaitFor(() => !ceroPower.IsCasting, 2f);
            Assert.IsTrue(Gate("act3.gate.sample_fragile").IsOpen, "the fragile divider opens the shortcut back to the pit (loop C12↔C16)");
            yield return Visit(cero, kael, new Vector2(462.0f, F16 + .1f), "act3_c16_chamber");
            yield return Visit(cero, kael, new Vector2(462.0f, F17 + .1f), "act3_c17_room");
            Assert.IsFalse(director.IsDeathSequence);
            Assert.IsTrue(GameSession.Save("labs"), "the abilities save");
            yield return new ExitPlayMode();
        }
    }
}
