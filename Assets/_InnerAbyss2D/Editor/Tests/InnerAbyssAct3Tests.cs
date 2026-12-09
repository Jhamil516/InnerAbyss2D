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
            Assert.Greater(cero.transform.position.x, 340.7f, "Cero steps off the lift onto the walkway (east bridge starts at 340.7) | x=" + cero.transform.position.x);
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
                // the articulated body (2026-12-06) or, without its art, the warp mesh
                Assert.IsTrue(anim.Rig != null || anim.Warp != null, kv.Key + " has visible art");
                var bounds = new Bounds(found[kv.Key].transform.position, Vector3.zero);
                bool shown = false;
                if (anim.Rig != null)
                {
                    foreach (var r in anim.Rig.Renderers)
                        if (r.enabled) { if (shown) bounds.Encapsulate(r.bounds); else bounds = r.bounds; shown = true; }
                }
                else { bounds = anim.Warp.GetComponent<Renderer>().bounds; shown = true; }
                Assert.IsTrue(shown && bounds.size.y > .5f, kv.Key + " has a real size | " + bounds.size);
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
            yield return Push(cero, 4f, 2.0f, () => Gate("act3.gate.lab_veil").IsOpen);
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

        [UnityTest, Timeout(420000)]
        public IEnumerator Act3_Threshold_C18toC21_Guardian()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct3_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadCity(true);
            foreach (var f in new[] { "A3_ClinicVisited", "A3_LabEntranceOpen", "act3.gate.sample_sphincter", "A3_ArchiveFragmentsRead",
                                      "ability.triple_jump", "CeroTripleJumpUnlocked", "CeroOrganicRuptureUnlocked", "KaelContainmentImpactUnlocked" })
                GameSession.SetFlag(f);
            GameSession.UnlockPower(PowerIds.CeroRupture);
            GameSession.UnlockPower(PowerIds.KaelContainmentImpact);
            yield return Wait(.3f);
            var cero = director.Cero;
            var kael = director.Kael;
            var switcher = director.Switcher;
            const float F18 = 11.6f, FT = 39.8f, F21 = 31.8f;
            foreach (var id in new[] { "a3c18", "a3c19", "a3c20", "a3c21" })
                Assert.IsTrue(System.Array.Exists(director.Layout.rooms, r => r.id == id), "room " + id);
            Assert.AreEqual(2, cero.ExtraAirJumps, "triple jump carried into the threshold");

            // 1. C18 (escena 15): three seals, one per new ability, then the twin sphincter together
            var threshold = Gate("act3.gate.threshold");
            Assert.NotNull(threshold);
            var sync = Synchrony2D.Instance;
            // the high seal: a ledge only a triple jump reaches (6.6 above its platform)
            Assert.Greater(46.0f + cero.JumpHeight * 3f, 52.6f, "the high seal is within a triple jump");
            Assert.Less(46.0f + cero.JumpHeight * 2.05f, 52.6f, "… and beyond a double jump");
            yield return Visit(cero, kael, new Vector2(488.0f, 46.1f), "act3_c18_high_platform");
            FlowValve2D high = null;
            foreach (var v in Object.FindObjectsByType<FlowValve2D>()) if (v.Id == "act3.seal.high") high = v;
            cero.TryWarpTo(new Vector2(487.2f, 52.7f));
            yield return Wait(.3f);
            high.Interact(cero);
            Assert.IsTrue(GameSession.HasFlag("act3.seal.high"), "the high seal is released");
            // the fragile seal: Cero's Ruptura
            switcher.SetActiveCharacter(cero);
            Assert.IsTrue(cero.GetComponent<PowerLoadout2D>().TrySelect(2));
            cero.TryWarpTo(new Vector2(485.4f, 31.9f));
            kael.TryWarpTo(new Vector2(487.4f, 31.9f));
            GameSession.RestoreEnergyFull();
            yield return Wait(.3f);
            var ceroPower = cero.GetComponent<CharacterPower2D>();
            Assert.IsTrue(ceroPower.TryActivate());
            yield return WaitFor(() => !ceroPower.IsCasting, 2f);
            Assert.IsTrue(Gate("act3.seal.fragile").IsOpen, "the Ruptura breaks the fragile seal");
            // the anchor seal: Kael's Impacto
            switcher.SetActiveCharacter(kael);
            yield return Wait(.3f);
            Assert.IsTrue(kael.GetComponent<PowerLoadout2D>().TrySelect(2));
            kael.TryWarpTo(new Vector2(493.6f, F18 + 1.4f));
            GameSession.RestoreEnergyFull();
            yield return null;
            var kaelPower = kael.GetComponent<CharacterPower2D>();
            Assert.IsTrue(kaelPower.TryActivate());
            yield return WaitFor(() => !kaelPower.IsCasting, 2f);
            Assert.IsTrue(Gate("act3.seal.anchor").IsOpen, "the Impacto wakes the anchor seal");
            yield return Visit(kael, cero, new Vector2(495.0f, F18 + .1f), "act3_c18_floor");
            // together at the threshold
            switcher.SetActiveCharacter(cero);
            yield return Wait(.2f);
            cero.TryWarpTo(new Vector2(502.6f, FT + .1f));
            kael.TryWarpTo(new Vector2(501.4f, FT + .1f));
            yield return Wait(.4f);
            sync.ResetCooldown();
            Assert.IsTrue(sync.TryPerform());
            yield return Wait(1.0f);
            Assert.IsTrue(threshold.IsOpen, "the three seals and the Synchrony open the threshold");
            Capture("act3_c18_threshold");
            yield return Visit(cero, kael, new Vector2(507.2f, FT + .1f), "act3_c19_seals_talk", .3f);
            yield return WaitFor(() => GameSession.HasFlag("A3_ThreeSealsOpen"), 3f);
            Assert.IsTrue(GameSession.HasFlag("A3_ThreeSealsOpen"), "escena 15 · A3_ThreeSealsOpen");
            yield return WaitFor(() => !director.IsLocked, 3f);

            // 2. C19 (escena 16): the last quiet talk; sanctuary and checkpoint before the arena
            yield return Visit(cero, kael, new Vector2(513.2f, FT + .1f), "act3_c19_talk", .3f);
            yield return WaitFor(() => GameSession.HasFlag("A3_PreBossTalkSeen"), 3f);
            Assert.IsTrue(GameSession.HasFlag("A3_PreBossTalkSeen"), "escena 16 · A3_PreBossTalkSeen");
            yield return WaitFor(() => !director.IsLocked, 4f);
            yield return Visit(cero, kael, new Vector2(510.0f, FT + .1f), "act3_c19_antechamber");
            Assert.IsTrue(director.InsideAnyRoom(new Vector2(513.2f, 33.9f)), "the tunnel under the antechamber is part of the map");

            // 3. C20 (escena 17): the Guardián del Umbral
            var boss = ThresholdGuardianBoss2D.Instance;
            Assert.NotNull(boss, "the Guardian is spawned from the level data");
            var health = boss.GetComponent<CombatHealth2D>();
            var encounter = boss.GetComponent<BossEncounter2D>();
            Assert.NotNull(encounter);
            Assert.AreEqual(ThresholdGuardianBoss2D.MaxHealth, health.MaximumHealth);
            Assert.Less(ThresholdGuardianBoss2D.MaxHealth, 30, "difficulty from patterns, not health");
            cero.TryWarpTo(new Vector2(525.0f, FT + .1f));
            kael.TryWarpTo(new Vector2(515.0f, FT + .1f));   // left behind: brought inside on seal
            yield return WaitFor(() => boss.State != GuardianState2D.Dormant, 2f);
            Assert.AreEqual(GuardianState2D.Intro, boss.State, "the Guardian wakes | " + boss.History);
            Assert.IsTrue(boss.Sealed, "the arena seals behind the protagonists");
            Assert.AreSame(encounter, director.ActiveBoss, "boss bar on the HUD");
            yield return WaitFor(() => kael.transform.position.x > boss.ArenaMinX, 1.5f);
            Assert.Greater(kael.transform.position.x, boss.ArenaMinX, "the companion is never locked out");
            boss.AutoAttacks = false;
            kael.GetComponent<CompanionFollower2D>().enabled = false;
            yield return WaitFor(() => boss.State == GuardianState2D.Stalk, 5f);
            Capture("act3_c20_guardian");
            var ceroHealth = cero.GetComponent<CombatHealth2D>();
            var kaelHealth = kael.GetComponent<CombatHealth2D>();

            // a. corte de avance: marked line, then a fast cut; its back is exposed afterwards
            ceroHealth.RestoreFull(0f);
            int hp = ceroHealth.CurrentHealth;
            cero.TryWarpTo(new Vector2(boss.transform.position.x + (boss.transform.position.x - 4f > boss.ArenaMinX + .8f ? -4f : 4f), FT + .1f));
            yield return Wait(.2f);
            boss.ForceAttack(GuardianAttack2D.DashCut);
            Assert.AreEqual(GuardianState2D.Telegraph, boss.State);
            Assert.AreEqual(hp, ceroHealth.CurrentHealth, "no damage during the tell");
            yield return Wait(.3f);
            Capture("act3_c20_dash_tell");
            yield return WaitFor(() => boss.State == GuardianState2D.Recover, 3f);
            Assert.Less(ceroHealth.CurrentHealth, hp, "the dash-cut hits along its line");
            Assert.IsTrue(boss.Vulnerable, "recovery after the dash is an opening");
            yield return WaitFor(() => boss.State == GuardianState2D.Stalk, 3f);

            // b. Cero's evade crosses the same cut unharmed (real collision, no input reading)
            ceroHealth.RestoreFull(0f);
            hp = ceroHealth.CurrentHealth;
            int evadeSide = boss.transform.position.x - 3.5f > boss.ArenaMinX + .8f ? -1 : 1;
            cero.TryWarpTo(new Vector2(boss.transform.position.x + evadeSide * 3.5f, FT + .1f));
            cero.FaceDirection(-evadeSide);
            yield return Wait(.2f);
            boss.ForceAttack(GuardianAttack2D.DashCut);
            var ceroDefense = cero.GetComponent<ProtagonistDefense2D>();
            yield return WaitFor(() => boss.State == GuardianState2D.Active, 2f);
            yield return WaitFor(() => Mathf.Abs(boss.transform.position.x - cero.transform.position.x) < 2.2f, 1f);
            ceroDefense.PressDefendNow();
            yield return WaitFor(() => boss.State != GuardianState2D.Active, 2f);
            Assert.AreEqual(hp, ceroHealth.CurrentHealth, "an evade during the cut avoids it");
            yield return WaitFor(() => boss.State == GuardianState2D.Stalk, 3f);

            // c. Kael's parry staggers the duelist
            switcher.SetActiveCharacter(kael);
            yield return Wait(.3f);
            kaelHealth.RestoreFull(0f);
            int side = boss.transform.position.x - 3.4f > boss.ArenaMinX + .8f ? -1 : 1;   // stand on the free side of the arena
            kael.TryWarpTo(new Vector2(boss.transform.position.x + side * 3.4f, FT + .1f));
            kael.FaceDirection(-side);
            var kaelDefense = kael.GetComponent<ProtagonistDefense2D>();
            kaelDefense.SimulatedGuard = true;
            yield return Wait(.2f);
            boss.ForceAttack(GuardianAttack2D.DashCut);
            yield return WaitFor(() => boss.State == GuardianState2D.Active, 2f);
            yield return WaitFor(() => Mathf.Abs(boss.transform.position.x - kael.transform.position.x) < 1.9f, 1f);
            kaelDefense.PressDefendNow();
            yield return WaitFor(() => boss.State == GuardianState2D.Stunned || boss.State == GuardianState2D.Recover, 2f);
            Assert.AreEqual(GuardianState2D.Stunned, boss.State, "a parry staggers the Guardian | " + boss.History);
            Capture("act3_c20_parried");
            kaelDefense.SimulatedGuard = false;
            yield return WaitFor(() => boss.State == GuardianState2D.Stalk, 4f);
            switcher.SetActiveCharacter(cero);
            yield return Wait(.3f);

            // d. caída perforante: the mark follows, then locks; the landing never homes after the lock
            ceroHealth.RestoreFull(0f);
            cero.TryWarpTo(new Vector2(boss.transform.position.x + 3.5f, FT + .1f));
            yield return Wait(.2f);
            boss.ForceAttack(GuardianAttack2D.PiercingFall);
            float firstMark = boss.FallMarkX;
            cero.TryWarpTo(new Vector2(Mathf.Clamp(firstMark + 3f, boss.ArenaMinX + 1f, boss.ArenaMaxX - 1f), FT + .1f));
            yield return WaitFor(() => boss.FallMarkLocked, 2f);
            Assert.IsTrue(boss.FallMarkLocked, "the mark locks before the drop");
            float locked = boss.FallMarkX;
            Assert.Greater(Mathf.Abs(locked - firstMark), .5f, "the mark followed the protagonist before locking");
            Capture("act3_c20_fall_mark");
            hp = ceroHealth.CurrentHealth;
            cero.TryWarpTo(new Vector2(Mathf.Clamp(locked + (locked > (boss.ArenaMinX + boss.ArenaMaxX) * .5f ? -6f : 6f), boss.ArenaMinX + 1f, boss.ArenaMaxX - 1f), FT + .1f));
            yield return WaitFor(() => boss.State == GuardianState2D.Recover, 3f);
            Assert.AreEqual(locked, boss.transform.position.x, .1f, "it lands exactly on the locked mark (no homing)");
            Assert.AreEqual(hp, ceroHealth.CurrentHealth, "stepping away after the lock is safe");
            yield return WaitFor(() => boss.State == GuardianState2D.Stalk, 3f);

            // e. cortes cruzados: two cuts with different rhythm; the second comes back high
            ceroHealth.RestoreFull(0f);
            hp = ceroHealth.CurrentHealth;
            cero.TryWarpTo(new Vector2(boss.transform.position.x + (boss.Facing > 0 ? 1.6f : -1.6f), FT + .1f));
            yield return Wait(.15f);
            boss.ForceAttack(GuardianAttack2D.CrossCuts);
            yield return WaitFor(() => boss.State == GuardianState2D.Active, 2f);
            yield return Wait(.15f);
            Capture("act3_c20_cross");
            yield return WaitFor(() => boss.State == GuardianState2D.Recover, 2f);
            Assert.Less(ceroHealth.CurrentHealth, hp, "the crossed cuts hit in front");
            yield return WaitFor(() => boss.State == GuardianState2D.Stalk, 3f);

            // f. guard: striking it answers with a riposte; waiting it out opens a window (×1.5)
            // (scripted blows: the companion, which now cuts in the Guardian's openings, is kept out of this step so its own
            // cut cannot leave the boss in its invulnerability frames when the scripted blow arrives; step h frees it)
            kael.GetComponent<CompanionFollower2D>().enabled = false;
            yield return Wait(.6f);
            ceroHealth.GrantInvulnerability(30f);
            boss.ForceAttack(GuardianAttack2D.Guard);
            Assert.AreEqual(GuardianState2D.Guard, boss.State);
            int bossHp = health.CurrentHealth;
            health.ApplyDamage(2, CombatTeam2D.Protagonists, Vector2.zero, cero.GetComponent<MeleeAttack2D>());
            Assert.AreEqual(bossHp, health.CurrentHealth, "the guard negates the blow");
            Assert.AreEqual(GuardianState2D.Riposte, boss.State, "… and answers with a riposte");
            Capture("act3_c20_riposte");
            yield return WaitFor(() => boss.State == GuardianState2D.Stalk, 3f);
            boss.ForceAttack(GuardianAttack2D.Guard);
            yield return WaitFor(() => boss.State == GuardianState2D.GuardOpen, 3f);
            Assert.AreEqual(GuardianState2D.GuardOpen, boss.State, "waiting it out drops the guard");
            yield return WaitFor(() => !health.IsInvulnerable, 1f);
            bossHp = health.CurrentHealth;
            health.ApplyDamage(2, CombatTeam2D.Protagonists, Vector2.zero, cero.GetComponent<MeleeAttack2D>());
            Assert.AreEqual(bossHp - 3, health.CurrentHealth, "the opening takes ×1.5 damage");
            yield return WaitFor(() => boss.State == GuardianState2D.Stalk, 3f);

            // g. phase II at half health (once), then the Execution: the longest tell, a lunge across the arena
            yield return WaitFor(() => !health.IsInvulnerable, 1f);
            health.ApplyDamage(Mathf.Max(1, health.CurrentHealth - health.MaximumHealth / 2), CombatTeam2D.Protagonists);
            yield return null;
            Assert.IsTrue(boss.IsPhaseTwo, "phase II at half health | hp=" + health.CurrentHealth);
            Assert.AreEqual(GuardianState2D.PhaseShift, boss.State);
            yield return MusicExpect.Context(MusicContext2D.BossGuardian, "km_division");
            yield return WaitFor(() => boss.State == GuardianState2D.Stalk, 4f);
            Capture("act3_c20_phase2");
            ceroHealth.ClearInvulnerability();
            ceroHealth.RestoreFull(0f);
            hp = ceroHealth.CurrentHealth;
            cero.TryWarpTo(new Vector2(boss.transform.position.x + (boss.Facing > 0 ? 6f : -6f), FT + .1f));
            yield return Wait(.2f);
            float tellStart = Time.realtimeSinceStartup;
            boss.ForceAttack(GuardianAttack2D.Execution);
            yield return Wait(.6f);
            Capture("act3_c20_execution_tell");
            yield return WaitFor(() => boss.State == GuardianState2D.Active, 3f);
            Assert.GreaterOrEqual(Time.realtimeSinceStartup - tellStart, 1.3f, "the first Execution has the longest tell");
            yield return WaitFor(() => boss.State == GuardianState2D.Recover, 3f);
            Assert.AreEqual(hp - 2, ceroHealth.CurrentHealth, "standing in its lane costs 2");
            Assert.AreEqual(1, boss.ExecutionCount);
            yield return WaitFor(() => boss.State == GuardianState2D.Stalk, 3f);

            // h. free duel: varied attacks, never stuck, the companion never hit
            boss.AutoAttacks = true;
            kael.GetComponent<CompanionFollower2D>().enabled = true;
            kaelHealth.RestoreFull(0f);
            int kaelHp = kaelHealth.CurrentHealth;
            var seen = new System.Collections.Generic.HashSet<GuardianAttack2D>();
            float stateStart = Time.realtimeSinceStartup, longest = 0f;
            var lastState = boss.State;
            float runEnd = Time.realtimeSinceStartup + 16f;
            while (Time.realtimeSinceStartup < runEnd && !health.IsDead)
            {
                ceroHealth.GrantInvulnerability(5f);
                if (Mathf.Repeat(Time.realtimeSinceStartup, 3f) < .02f)
                    cero.TryWarpTo(new Vector2(Random.Range(boss.ArenaMinX + 1f, boss.ArenaMaxX - 1f), FT + .1f));
                if (boss.Attack != GuardianAttack2D.None) seen.Add(boss.Attack);
                if (boss.State != lastState) { longest = Mathf.Max(longest, Time.realtimeSinceStartup - stateStart); stateStart = Time.realtimeSinceStartup; lastState = boss.State; }
                var ui = Ui;
                if (ui != null && ui.Dialogue.IsOpen) ui.Dialogue.Skip();
                yield return null;
            }
            Assert.GreaterOrEqual(seen.Count, 3, "varied attacks in the free duel | " + string.Join(",", seen) + " | " + boss.History);
            Assert.Less(longest, 6f, "never stuck in one state | " + boss.History);
            // 2026-12-08 damage rule (ProtagonistBodies2D): the companion may be hurt by cuts that reach its body; it stays
            // standing or kneels as an incapacitated companion, never a broken state, never a defeat
            var flow = Object.FindAnyObjectByType<Act1GameFlow2D>();
            Debug.Log($"[Guardian] free duel: companion hits {kaelHp - kaelHealth.CurrentHealth}, health {kaelHealth.CurrentHealth}");
            Assert.IsTrue(!kaelHealth.IsDead || (flow != null && flow.IncapacitatedCompanion == kaelHealth), "the companion is standing or properly incapacitated");
            Assert.IsFalse(director.IsDeathSequence, "companion hits never cause a defeat");
            boss.AutoAttacks = false;
            yield return WaitFor(() => boss.State == GuardianState2D.Stalk || boss.State == GuardianState2D.Recover, 5f);

            // i. the closing: about to fall, a last desperate Execution; open afterwards; a normal final blow
            ceroHealth.GrantInvulnerability(60f);
            kaelHealth.GrantInvulnerability(60f);
            yield return WaitFor(() => !boss.Invulnerable && !health.IsInvulnerable, 3f);
            health.ApplyDamage(health.CurrentHealth + 5, CombatTeam2D.Protagonists);
            Assert.AreEqual(1, health.CurrentHealth, "it never falls before its last Execution");
            yield return WaitFor(() => boss.State == GuardianState2D.Telegraph && boss.Attack == GuardianAttack2D.Execution, 2f);
            Assert.IsTrue(boss.DesperateActive, "the desperate Execution begins");
            Capture("act3_c20_desperate");
            yield return WaitFor(() => boss.State == GuardianState2D.Recover, 5f);
            Assert.IsTrue(boss.DesperateDone, "… and leaves it open");
            yield return WaitFor(() => !health.IsInvulnerable, 1f);
            health.ApplyDamage(1, CombatTeam2D.Protagonists, Vector2.zero, cero.GetComponent<MeleeAttack2D>());
            Assert.IsTrue(health.IsDead, "a normal blow finishes the duel (no QTE)");
            Assert.AreEqual(GuardianState2D.Dying, boss.State);
            Capture("act3_c20_dying");
            yield return WaitFor(() => boss.State == GuardianState2D.Dead, 4f);
            Assert.IsTrue(GameSession.HasFlag(ThresholdGuardianBoss2D.DefaultId) && GameSession.HasFlag("A3_GuardianDefeated"), "defeat persists");
            Assert.IsFalse(boss.Sealed, "the arena opens");
            FlowDoor2D records = null;
            foreach (var door in Object.FindObjectsByType<FlowDoor2D>()) if (door.Id == "act3.door.records") records = door;
            yield return WaitFor(() => records != null && records.IsOpen, 2f);
            Assert.IsTrue(records.IsOpen, "the door of the records opens");
            Assert.IsFalse(director.IsLocked);

            // 4. C21 (escena 18): the truth, after the Guardian and not before; the tunnel back to the antechamber
            yield return Visit(cero, kael, new Vector2(566.4f, F21 + .1f), "act3_c21_talk", .3f);
            yield return WaitFor(() => GameSession.HasFlag("A3_OriginRevealed"), 4f);
            Assert.IsTrue(GameSession.HasFlag("A3_OriginRevealed"), "escena 18 · A3_OriginRevealed");
            yield return WaitFor(() => !director.IsLocked, 6f);
            yield return Visit(cero, kael, new Vector2(562.0f, F21 + .1f), "act3_c21_records");
            FlowValve2D recordsValve = null;
            foreach (var v in Object.FindObjectsByType<FlowValve2D>()) if (v.Id == "act3.valve.records") recordsValve = v;
            recordsValve.Interact(cero);
            FlowDoor2D tunnel = null;
            foreach (var door in Object.FindObjectsByType<FlowDoor2D>()) if (door.Id == "act3.door.records_shortcut") tunnel = door;
            yield return WaitFor(() => tunnel.IsOpen, 2f);
            Assert.IsTrue(tunnel.IsOpen, "the tunnel to the antechamber opens (shortcut C21↔C19)");
            Assert.IsTrue(GameSession.Save("threshold"));
            yield return new ExitPlayMode();
        }
        private static int CountNpcs(string name, float x0, float x1, float y)
        {
            int n = 0;
            foreach (var npc in Object.FindObjectsByType<NpcSpeaker2D>())
            {
                var p = npc.transform.position;
                if (npc.NpcName == name && p.x >= x0 && p.x <= x1 && Mathf.Abs(p.y - y) < 2.5f) n++;
            }
            return n;
        }

        private static T FindBy<T>(System.Predicate<T> match) where T : Object
        {
            foreach (var o in Object.FindObjectsByType<T>()) if (match(o)) return o;
            return null;
        }

        [UnityTest, Timeout(420000)]
        public IEnumerator Act3_Silence_C22toC25_HealingAttemptAndClose()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct3S_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadCity(true);
            foreach (var f in new[] { "A3_ClinicVisited", "A3_LabEntranceOpen", "A3_ArchiveFragmentsRead", "ability.triple_jump", "CeroTripleJumpUnlocked",
                                      "act3.gate.threshold", "A3_ThreeSealsOpen", "A3_PreBossTalkSeen", ThresholdGuardianBoss2D.DefaultId,
                                      "A3_GuardianDefeated", "A3_OriginRevealed" })
                GameSession.SetFlag(f);
            yield return Wait(.6f);
            var cero = director.Cero;
            var kael = director.Kael;
            const float F22 = 31.8f, F23 = 43.8f, F24 = 25.8f, F25 = 37.8f;
            foreach (var id in new[] { "a3c22", "a3c23", "a3c24", "a3c25" })
                Assert.IsTrue(System.Array.Exists(director.Layout.rooms, r => r.id == id), "room " + id);
            Assert.AreEqual(25, System.Array.FindAll(director.Layout.rooms, r => r.area == "city").Length, "the 25 rooms of the city C01–C25");
            var exitDoor = FindBy<FlowDoor2D>(x => x.Id == "act3.door.silence_exit");
            var act4Door = FindBy<FlowDoor2D>(x => x.Id == "act4.door.pulse");
            Assert.IsFalse(exitDoor.IsOpen, "the way out stays closed before the disaster");
            Assert.IsFalse(act4Door.IsOpen, "Act IV stays closed");
            // every mandatory step of the district is a single jump (a double jump only makes it comfortable)
            float step = cero.JumpHeight - .1f;
            foreach (var climb in new[] { new[] { F24, 27.8f, 29.8f, F22 }, new[] { F24, 27.8f, 29.8f, 31.8f, 33.8f, 35.8f, F25 },
                                          new[] { F22, 33.8f, 35.8f, 37.8f, 39.8f, 41.8f, F23 } })
                for (int i = 1; i < climb.Length; i++)
                    Assert.LessOrEqual(climb[i] - climb[i - 1], step, "step " + climb[i - 1] + " → " + climb[i]);

            // 1. C22 (escena 19): after the truth, Kael still at Cero's side; the echo of the Act II choice, never a branch
            yield return Visit(cero, kael, new Vector2(575.4f, F22 + .1f), "act3_c22_entry", .4f);
            yield return Visit(cero, kael, new Vector2(578.6f, F22 + .1f), "act3_c22_talk", .3f);
            yield return WaitFor(() => GameSession.HasFlag("A3_AfterTruthDialogue"), 4f);
            Assert.IsTrue(GameSession.HasFlag("A3_AfterTruthDialogue"), "escena 19 · A3_AfterTruthDialogue");
            yield return WaitFor(() => !director.IsLocked, 4f);
            Assert.IsTrue(director.Switcher.SwitchingAllowed, "Tab is not locked after the truth");
            yield return Visit(cero, kael, new Vector2(582.2f, F22 + .1f), "act3_c22_echo", .3f);
            yield return WaitFor(() => GameSession.HasFlag("act3.dialogue.echo_regenerated"), 4f);
            Assert.IsTrue(GameSession.HasFlag("act3.dialogue.echo_regenerated"), "the Act II choice echoes in a line");
            Assert.IsFalse(GameSession.HasFlag("act3.dialogue.echo_contained"));
            yield return WaitFor(() => !director.IsLocked, 4f);
            Assert.AreEqual(1, CountNpcs("Vecina del Eco", 574f, 598f, F22), "the street before the disaster");
            yield return Visit(cero, kael, new Vector2(588.0f, F22 + .1f), "act3_c22_street_before");

            // the vein: C22 → C11 and back, both protagonists together
            var vein = FindBy<VeinConduit2D>(v => v.transform.position.x > 570f);
            var back = FindBy<VeinConduit2D>(v => v.transform.position.x < 420f);
            Assert.NotNull(vein); Assert.NotNull(back);
            cero.TryWarpTo(new Vector2(576.4f, F22 + .1f));
            kael.TryWarpTo(new Vector2(575.4f, F22 + .1f));
            yield return Wait(.3f);
            vein.Interact(cero);
            yield return WaitFor(() => !director.IsLocked && Mathf.Abs(cero.transform.position.x - 410.2f) < 1.5f, 3f);
            yield return Wait(.6f);
            Assert.Less(Mathf.Abs(cero.transform.position.x - 410.2f), 1.5f, "the vein carries Cero to the Enfermería Celular | " + cero.transform.position);
            Assert.Less(Mathf.Abs(kael.transform.position.x - 410.2f), 3f, "… and Kael with him");
            Assert.AreEqual("a3c11", director.Layout.RoomAt(cero.transform.position)?.id);
            Capture("act3_c11_vein");
            back.Interact(cero);
            yield return WaitFor(() => !director.IsLocked && Mathf.Abs(cero.transform.position.x - 577.8f) < 1.5f, 3f);
            Assert.Less(Mathf.Abs(cero.transform.position.x - 577.8f), 1.5f, "the vein brings them back to the Calle del Eco");
            Assert.IsTrue(GameSession.HasFlag("act3.conduit.echo"));
            yield return Wait(.3f);

            // 2. C23 (escena 20): withered gardens, a family asks for help
            yield return Visit(cero, kael, new Vector2(590.0f, F23 + .1f), "act3_c23_gardens");
            yield return Visit(cero, kael, new Vector2(600.4f, 47.9f), "act3_c23_family_talk", .3f);
            yield return WaitFor(() => GameSession.HasFlag("A3_WitheredGardensSeen"), 4f);
            Assert.IsTrue(GameSession.HasFlag("A3_WitheredGardensSeen"), "escena 20 · A3_WitheredGardensSeen");
            yield return WaitFor(() => !director.IsLocked, 5f);
            Assert.AreEqual(1, CountNpcs("Habitante de los Jardines", 584f, 618f, F23), "the family in the gardens");
            Assert.IsNotNull(FindBy<CollectiblePickup2D>(p => p.PersistentId == "act3.mutagen.gardens"));

            // 3. C24 (escena 21): the healing attempt, mandatory, atomic
            yield return Visit(cero, kael, new Vector2(600.4f, F24 + .1f), "act3_c24_before", .8f);
            Assert.AreEqual(3, CountNpcs("Paciente", 598f, 622f, F24) + CountNpcs("Paciente dormido", 598f, 622f, F24), "the sick in the infirmary");
            var attempt = Object.FindAnyObjectByType<HealingAttempt2D>();
            Assert.NotNull(attempt);
            Assert.IsFalse(attempt.Stricken);
            cero.TryWarpTo(new Vector2(607.0f, F24 + .1f));
            kael.TryWarpTo(new Vector2(605.6f, F24 + .1f));
            yield return WaitFor(() => attempt.Playing, 3f);
            Assert.IsTrue(attempt.Playing, "the scene starts on arrival");
            Assert.IsTrue(director.IsLocked, "a cinematic: control locked");
            int shots = 0;
            float start = Time.realtimeSinceStartup, next = start + 1.2f, end = start + 60f, flagAt = -1f;
            while (attempt.Playing && Time.realtimeSinceStartup < end)
            {
                if (flagAt < 0f && GameSession.HasFlag(HealingAttempt2D.DisasterFlag)) flagAt = Time.realtimeSinceStartup - start;
                if (Time.realtimeSinceStartup >= next && shots < 12) { Capture($"act3_c24_attempt_{shots++:00}"); next = Time.realtimeSinceStartup + 1.4f; }
                var ui = Ui;
                if (ui != null && ui.Dialogue.IsOpen) ui.Dialogue.Skip();
                yield return null;
            }
            Assert.IsFalse(attempt.Playing, "the scene ends");
            Assert.Greater(flagAt, 10f, "the disaster flag is set only once every beat has played (atomic) | at " + flagAt);
            Assert.IsTrue(GameSession.HasFlag(HealingAttempt2D.DisasterFlag), "escena 21 · A3_HealingAttemptDisasterComplete");
            Assert.IsFalse(director.IsLocked, "control returns");
            Assert.IsTrue(attempt.AftermathBuilt);
            yield return Wait(.6f);
            Assert.AreEqual(0, CountNpcs("Paciente", 598f, 622f, F24) + CountNpcs("Paciente dormido", 598f, 622f, F24) + CountNpcs("Cuidadora", 598f, 622f, F24),
                            "the infirmary is evacuated");
            int blight = 0;
            foreach (var p in Object.FindObjectsByType<AcidPuddle2D>()) if (p.name == "Green blight") blight++;
            Assert.AreEqual(2, blight, "two pools of green blight");
            Assert.AreEqual(0, CountNpcs("Habitante de los Jardines", 584f, 618f, F23), "the family left the gardens");
            Capture("act3_c24_stricken");
            var music = MusicDirector2D.Instance;
            yield return WaitFor(() => music.Context == MusicContext2D.Silence, 2f);
            Assert.AreEqual(MusicContext2D.Silence, music.Context, "music almost absent after the disaster");
            Assert.IsFalse(exitDoor.IsOpen, "the exit waits for the aftermath walk");
            Assert.NotNull(BossAudio2D.Cue(BossCue2D.HopeChord));

            // 4. reload: the stricken world is saved (flag, evacuated sick, refugees, blight), the scene never replays
            Assert.IsTrue(GameSession.Load(SaveSystem.DebugSlot), "slot loads");
            var previous = GameplayDirector2D.Instance;
            var load = SceneManager.LoadSceneAsync("SC_Act1_Prototype");
            while (!load.isDone) yield return null;
            float deadline = Time.realtimeSinceStartup + 15f;
            while (Time.realtimeSinceStartup < deadline && (GameplayDirector2D.Instance == null || GameplayDirector2D.Instance == previous || Ui == null))
                yield return null;
            yield return null;
            PrologueCinematic2D.Skip();
            yield return Wait(.6f);
            director = GameplayDirector2D.Instance;
            cero = director.Cero; kael = director.Kael;
            Assert.IsTrue(GameSession.HasFlag(HealingAttempt2D.DisasterFlag), "the disaster persists");
            attempt = Object.FindAnyObjectByType<HealingAttempt2D>();
            Assert.IsTrue(attempt.AftermathBuilt, "the stricken infirmary is rebuilt from the save");
            yield return Visit(cero, kael, new Vector2(609.0f, F24 + .1f), "act3_c24_stricken_reload", 1.0f);
            Assert.IsFalse(attempt.Playing, "the healing attempt never replays");
            Assert.AreEqual(0, CountNpcs("Paciente dormido", 598f, 622f, F24));
            exitDoor = FindBy<FlowDoor2D>(x => x.Id == "act3.door.silence_exit");

            // 5. C22 (escena 22): the city in silence, refugees, the fallen flower; then the way out opens
            Assert.AreEqual(1, CountNpcs("Cuidadora", 574f, 598f, F22), "the carer among the refugees");
            Assert.AreEqual(0, CountNpcs("Vecina del Eco", 574f, 598f, F22), "the street is emptied");
            yield return Visit(cero, kael, new Vector2(584.0f, F22 + .1f), "act3_c22_silence", .6f);
            yield return Visit(cero, kael, new Vector2(588.2f, F22 + .1f), "act3_c22_aftermath_talk", .3f);
            yield return WaitFor(() => GameSession.HasFlag("A3_CityAftermathSeen"), 4f);
            Assert.IsTrue(GameSession.HasFlag("A3_CityAftermathSeen"), "escena 22 · A3_CityAftermathSeen");
            yield return WaitFor(() => !director.IsLocked, 5f);
            yield return WaitFor(() => exitDoor.IsOpen, 3f);
            Assert.IsTrue(exitDoor.IsOpen, "the sphincter towards the exit gives way");
            yield return Visit(cero, kael, new Vector2(590.0f, F22 + .1f), "act3_c22_refugees");

            // 5b. the return to the Aldea del Flujo (GDD v4 §2.4, 2026-12-07): the exit talk waits for it. The vein of the
            // Calle del Eco carries the pair down to the village (Luma ill, Daren on guard), the same way brings them back.
            VeinConduit2D villageVein = null;
            yield return WaitFor(() => (villageVein = FindBy<VeinConduit2D>(v => v.Flag == "act3.conduit.village")) != null, 2f);
            Assert.NotNull(villageVein, "the vein towards the Aldea appears after the aftermath");
            villageVein.Interact(director.Active);
            yield return WaitFor(() => GameSession.HasFlag("act3.conduit.village") && !director.IsLocked, 4f);
            yield return Visit(cero, kael, new Vector2(58.4f, -3.05f), "act3_village_return", .3f);
            yield return WaitFor(() => GameSession.HasFlag("A3_VillageReturnSeen") && !director.IsLocked, 20f);
            Assert.IsTrue(GameSession.HasFlag("A3_VillageReturnSeen"), "the return scene in the Aldea");
            var villageBack = FindBy<VeinConduit2D>(v => v.Flag == "act3.conduit.village_back");
            Assert.NotNull(villageBack, "the way back to the Calle del Eco");
            villageBack.Interact(director.Active);
            yield return WaitFor(() => GameSession.HasFlag("act3.conduit.village_back") && !director.IsLocked, 4f);
            Assert.Greater(director.Active.transform.position.x, 585f, "back in the Calle del Eco");

            // 6. C25 (escenas 23–24): the limit of trust, the door towards the pulse, the close of the act
            yield return Visit(cero, kael, new Vector2(627.6f, F25 + .1f), "act3_c25_entry", .6f);
            yield return Visit(cero, kael, new Vector2(631.6f, F25 + .1f), "act3_c25_talk", .3f);
            yield return WaitFor(() => GameSession.HasFlag("A3_ExitConversationSeen"), 4f);
            Assert.IsTrue(GameSession.HasFlag("A3_ExitConversationSeen"), "escena 23 · A3_ExitConversationSeen");
            yield return WaitFor(() => !director.IsLocked, 6f);
            Assert.IsFalse(GameSession.HasFlag("Act3Completed"));
            cero.TryWarpTo(new Vector2(645.0f, F25 + .1f));
            kael.TryWarpTo(new Vector2(643.8f, F25 + .1f));
            yield return Wait(1.2f);
            Capture("act3_c25_pulse_reveal");
            yield return WaitFor(() => GameSession.HasFlag("Act3Completed") && !director.IsLocked, 10f);
            Assert.IsTrue(GameSession.HasFlag("Act3Completed"), "escena 24 · Act3Completed");
            var pulseDoor = FindBy<FlowDoor2D>(x => x.Id == "act4.door.pulse");
            yield return WaitFor(() => pulseDoor.IsOpen, 3f);
            Assert.IsTrue(pulseDoor.IsOpen, "the close of the act opens the way to the Santuario del Pulso (Acto IV)");
            Assert.NotNull(BossAudio2D.Cue(BossCue2D.FriendshipPhrase));
            yield return Visit(cero, kael, new Vector2(648.0f, F25 + .1f), "act3_c25_door");
            // the act never closes the map: the way back is free
            Assert.IsTrue(exitDoor.IsOpen);
            Assert.IsTrue(GameSession.Save("silence"));
            yield return new ExitPlayMode();
        }

        private static void CaptureView(string name, Vector2 center, float size)
        {
            var cam = Camera.main;
            if (cam == null) return;
            var p = cam.transform.position;
            float s = cam.orthographicSize;
            cam.transform.position = new Vector3(center.x, center.y, p.z);
            cam.orthographicSize = size;
            Capture(name);
            cam.transform.position = p;
            cam.orthographicSize = s;
        }

        /// <summary>
        /// The articulated Guardián del Umbral (Codex's production pieces): built without errors, the mask and the core keep
        /// their places, the wings move on their own (never mirror images), arms and legs articulate, feet planted, the five
        /// patterns with their anticipation/strike/recovery, the guard and riposte, a hurt reaction, the transformation on
        /// the same rig, phase II, the defeat — with Game View captures of each moment and the rig's cost per frame.
        /// </summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Act3_ThresholdGuardian_ArticulatedRig()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssGuardianRig_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadCity(true);
            foreach (var f in new[] { "A3_ClinicVisited", "A3_LabEntranceOpen", "act3.gate.sample_sphincter", "A3_ArchiveFragmentsRead",
                                      "ability.triple_jump", "act3.gate.threshold", "A3_ThreeSealsOpen", "A3_PreBossTalkSeen" })
                GameSession.SetFlag(f);
            const float FT = 39.8f;
            var cero = director.Cero;
            var kael = director.Kael;
            cero.GetComponent<CombatHealth2D>().GrantInvulnerability(300f);
            kael.GetComponent<CombatHealth2D>().GrantInvulnerability(300f);
            var boss = ThresholdGuardianBoss2D.Instance;
            Assert.NotNull(boss);
            Assert.IsTrue(boss.UsesArticulatedRig, "the Guardian is built from the production pieces");
            var rig = boss.Rig;
            Assert.GreaterOrEqual(rig.Pieces, 26, "pelvis, torso, head, visor, core, cracks, 2 plates, 2×3 arm, 2×3 leg, 2×3 wing segments and variants");
            var health = boss.GetComponent<CombatHealth2D>();
            Assert.AreEqual(26, health.MaximumHealth, "26 points of life, unchanged");
            cero.TryWarpTo(new Vector2(525.0f, FT + .1f));
            kael.TryWarpTo(new Vector2(523.6f, FT + .1f));
            yield return WaitFor(() => boss.State != GuardianState2D.Dormant, 2f);
            boss.AutoAttacks = false;
            kael.GetComponent<CompanionFollower2D>().enabled = false;
            yield return WaitFor(() => boss.State == GuardianState2D.Stalk, 5f);
            yield return Wait(.8f);
            Vector2 Frame() => (Vector2)boss.transform.position + Vector2.up * 1.9f;

            // 1. idle: the wings on their own rhythms, the mask and the core in place, the feet planted
            float diffMax = 0f, visorMove = 0f, coreMove = 0f, footDrift = 0f;
            Vector2 visor0 = rig.VisorPosition - (Vector2)boss.transform.position, core0 = rig.CorePosition - (Vector2)boss.transform.position;
            float r0 = rig.WingAngle(true, 1), l0 = rig.WingAngle(false, 1);
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                diffMax = Mathf.Max(diffMax, Mathf.Abs((rig.WingAngle(true, 1) - r0) - (rig.WingAngle(false, 1) - l0)));
                if (boss.State == GuardianState2D.Stalk && Mathf.Abs(boss.transform.position.x - (cero.transform.position.x)) > 1.7f)
                {
                    visorMove = Mathf.Max(visorMove, Vector2.Distance(visor0, rig.VisorPosition - (Vector2)boss.transform.position));
                    coreMove = Mathf.Max(coreMove, Vector2.Distance(core0, rig.CorePosition - (Vector2)boss.transform.position));
                }
                footDrift = Mathf.Max(footDrift, Mathf.Abs(rig.FootPosition(true).y - FT), Mathf.Abs(rig.FootPosition(false).y - FT));
                yield return null;
            }
            Assert.Greater(diffMax, 1.5f, "the two wings never move as mirror images");
            Assert.Less(visorMove, .35f, "the mask keeps its place");
            Assert.Less(coreMove, .3f, "the core stays aligned with the torso");
            Assert.Less(footDrift, .35f, "the feet stay on the floor");
            Assert.LessOrEqual(Mathf.Abs(core0.x), .55f, "the core inside the 1.1 u hurtbox");
            CaptureView("guardian_v2_01_idle_p1", Frame(), 3.4f);

            // 2. corte de avance: drawn back (anticipation), then the lunge with the front blade-wing and arm
            float freeSide = boss.transform.position.x - 4.5f > boss.ArenaMinX + .8f ? -1f : 1f;
            cero.TryWarpTo(new Vector2(boss.transform.position.x + freeSide * 4.5f, FT + .1f));
            yield return Wait(.3f);
            float armIdle = rig.ArmAngle(true, 0), wingIdle = rig.WingAngle(true, 0);
            boss.ForceAttack(GuardianAttack2D.DashCut);
            yield return Wait(.4f);
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(wingIdle, rig.WingAngle(true, 0))), 15f, "the front blade-wing is drawn back for the cut");
            CaptureView("guardian_v2_02_dash_anticipation", Frame(), 3.6f);
            yield return WaitFor(() => boss.State == GuardianState2D.Active, 2f);
            yield return Wait(.07f);
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(armIdle, rig.ArmAngle(true, 0))), 40f, "the arm thrusts forward in the lunge");
            CaptureView("guardian_v2_03_dash_cut", Frame(), 3.8f);
            yield return WaitFor(() => boss.State == GuardianState2D.Stalk, 4f);

            // 3. caída perforante: rises with its legs tucked and wings up, drops, the red impact on the real landing
            float legIdle = rig.LegAngle(true, 1);
            boss.ForceAttack(GuardianAttack2D.PiercingFall);
            yield return Wait(.75f);
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(legIdle, rig.LegAngle(true, 1))), 10f, "the legs tuck while it hovers");
            CaptureView("guardian_v2_04_fall_rise", Frame() + Vector2.up * 2.4f, 4.2f);
            yield return WaitFor(() => boss.State == GuardianState2D.Recover, 3f);
            yield return null;
            CaptureView("guardian_v2_05_fall_impact", Frame(), 3.6f);
            yield return WaitFor(() => boss.State == GuardianState2D.Stalk, 4f);

            // 4. cortes cruzados: the front wing low and forward, then the back wing high over the shoulder
            cero.TryWarpTo(new Vector2(boss.transform.position.x + freeSide * 2.0f, FT + .1f));
            yield return Wait(.3f);
            boss.ForceAttack(GuardianAttack2D.CrossCuts);
            yield return WaitFor(() => boss.State == GuardianState2D.Active, 2f);
            yield return Wait(.08f);
            float frontLow = rig.WingAngle(true, 0), backFirst = rig.WingAngle(false, 0);
            CaptureView("guardian_v2_06_cross_low", Frame(), 3.6f);
            yield return WaitFor(() => boss.SecondCut, 2f);
            yield return Wait(.1f);
            Assert.Greater(rig.WingAngle(false, 0) - backFirst, 10f, "the second cut is the other wing, high");
            Assert.Less(frontLow, 0f, "the first cut swept the front wing low");
            CaptureView("guardian_v2_07_cross_high", Frame(), 3.6f);
            yield return WaitFor(() => boss.State == GuardianState2D.Stalk, 4f);

            // 5. guard and counter: the struck guard answers with the riposte
            boss.ForceAttack(GuardianAttack2D.Guard);
            yield return Wait(.45f);
            Assert.AreEqual(GuardianState2D.Guard, boss.State);
            CaptureView("guardian_v2_08_guard", Frame(), 3.4f);
            health.ClearInvulnerability();
            health.ApplyDamage(1, CombatTeam2D.Protagonists, Vector2.zero, cero.GetComponent<MeleeAttack2D>());
            Assert.AreEqual(GuardianState2D.Riposte, boss.State, "striking the guard triggers the riposte");
            Assert.AreEqual(26, health.CurrentHealth, "the guard took no damage");
            yield return Wait(.26f);
            CaptureView("guardian_v2_09_riposte", Frame(), 3.6f);

            // 6. a hurt reaction in the opening (a flinch and the cracks flash; no change to the real windows)
            yield return WaitFor(() => boss.State == GuardianState2D.Recover, 2f);
            cero.TryWarpTo(new Vector2(boss.transform.position.x + freeSide * 3.2f, FT + .1f));
            int before = health.CurrentHealth;
            health.ClearInvulnerability();
            health.ApplyDamage(1, CombatTeam2D.Protagonists, Vector2.zero, cero.GetComponent<MeleeAttack2D>());
            Assert.Less(health.CurrentHealth, before, "the opening takes damage as before");
            // (the health component's own .09 s hit flash restores the colours it saw: sample a short window)
            float cracksPeak = 0f;
            for (float w = 0f; w < .25f; w += Time.deltaTime)
            {
                cracksPeak = Mathf.Max(cracksPeak, rig.CracksAlpha);
                if (w > .1f && w - Time.deltaTime <= .1f) CaptureView("guardian_v2_10_hurt", Frame(), 3.4f);
                yield return null;
            }
            Assert.Greater(cracksPeak, .2f, "the cracks flash with the hit");
            yield return WaitFor(() => boss.State == GuardianState2D.Stalk, 4f);

            // 7. the transformation on the same rig, progressive
            Assert.Less(rig.PhaseBlend, .05f, "phase I look");
            int pieces = rig.Pieces;
            Vector2 visorBefore = rig.VisorPosition - (Vector2)boss.transform.position;
            boss.EnterPhaseTwo();
            yield return Wait(.55f);
            CaptureView("guardian_v2_11_transform_fold", Frame(), 3.4f);
            yield return Wait(.5f);
            Assert.Greater(rig.PhaseBlend, .1f, "the change is under way");
            Assert.Less(rig.PhaseBlend, .95f, "progressive, not a swap");
            CaptureView("guardian_v2_12_transform_mid", Frame(), 3.4f);
            yield return WaitFor(() => boss.State == GuardianState2D.Stalk, 3f);
            yield return Wait(.9f);
            Assert.AreSame(rig, boss.Rig, "the same rig");
            Assert.AreEqual(pieces, rig.Pieces, "no piece replaced by another body");
            Assert.Greater(rig.PhaseBlend, .9f, "visor, core, torn tips and cracks in place");
            Assert.Less(Vector2.Distance(visorBefore, rig.VisorPosition - (Vector2)boss.transform.position), .5f, "the same mask, in its place");
            CaptureView("guardian_v2_13_phase2_idle", Frame(), 3.4f);

            // 8. Ejecución del Umbral: the long tell (wings close the corridor, the core swells), then the crossing
            cero.TryWarpTo(new Vector2(boss.transform.position.x + (boss.Facing > 0 ? 5f : -5f), FT + .1f));
            yield return Wait(.2f);
            boss.ForceAttack(GuardianAttack2D.Execution);
            yield return Wait(.9f);
            CaptureView("guardian_v2_14_execution_tell", Frame(), 3.8f);
            yield return WaitFor(() => boss.State == GuardianState2D.Active, 2f);
            yield return Wait(.12f);
            CaptureView("guardian_v2_15_execution_cut", Frame(), 4.2f);
            yield return WaitFor(() => boss.State == GuardianState2D.Recover, 3f);
            yield return Wait(.3f);
            CaptureView("guardian_v2_16_execution_recover", Frame(), 3.4f);

            // 9. the cost of the rig per frame
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 400; i++) rig.Tick(1f / 60f);
            sw.Stop();
            float perTick = (float)sw.Elapsed.TotalMilliseconds / 400f;
            Debug.Log($"[GuardianRig] {rig.Pieces} pieces, Tick {perTick:0.000} ms");
            Assert.Less(perTick, .5f, "well under a millisecond per frame");

            // 10. the defeat: the last desperate Execution, then the final hit; the collapse; the records open
            for (int guard = 0; guard < 12 && !health.IsDead; guard++)
            {
                yield return WaitFor(() => boss.Vulnerable || health.IsDead, 6f);
                if (health.IsDead) break;
                health.ClearInvulnerability();
                health.ApplyDamage(30, CombatTeam2D.Protagonists, Vector2.zero, cero.GetComponent<MeleeAttack2D>());
                yield return Wait(.2f);
                if (!health.IsDead && !boss.Vulnerable && boss.State == GuardianState2D.Stalk) boss.ForceAttack(GuardianAttack2D.DashCut);
            }
            Assert.IsTrue(health.IsDead, "the Guardian falls | " + boss.History);
            Assert.IsTrue(boss.DesperateDone, "after its last Execution, as designed");
            // the protagonists step aside so the captures show the fall
            float away = boss.transform.position.x > (boss.ArenaMinX + boss.ArenaMaxX) * .5f ? -5f : 5f;
            cero.TryWarpTo(new Vector2(boss.transform.position.x + away, FT + .1f));
            kael.TryWarpTo(new Vector2(boss.transform.position.x + away * 1.3f, FT + .1f));
            yield return Wait(.95f);
            Assert.AreEqual(GuardianState2D.Dying, boss.State);
            CaptureView("guardian_v2_17_defeat_stand", Frame(), 3.4f);
            yield return Wait(.95f);
            CaptureView("guardian_v2_18_defeat_collapse", Frame(), 3.4f);
            yield return WaitFor(() => GameSession.HasFlag("A3_GuardianDefeated"), 3f);
            Assert.IsTrue(GameSession.HasFlag("A3_GuardianDefeated"), "the way to the Registros del Origen opens");
            yield return new ExitPlayMode();
        }
    }
}
