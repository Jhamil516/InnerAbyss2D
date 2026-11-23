using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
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
    /// Act III polish checks: the pause map draws every city room in its place (the raster no longer squashes the east
    /// of the world), the Guardian's own sound cues exist (exported to WAV for listening), the regional enemies play
    /// their tells and attacks (frame captures), and frame times are measured in several rooms (batchmode numbers:
    /// indicative only, the real figures come from a build on the player's machine).
    /// </summary>
    public sealed class InnerAbyssAct3PolishTests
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

        private static void WriteWav(string path, AudioClip clip)
        {
            var data = new float[clip.samples * clip.channels];
            clip.GetData(data, 0);
            using var fs = new FileStream(path, FileMode.Create);
            using var w = new BinaryWriter(fs);
            int bytes = data.Length * 2;
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(Encoding.ASCII.GetBytes("WAVE"));
            w.Write(Encoding.ASCII.GetBytes("fmt ")); w.Write(16); w.Write((short)1); w.Write((short)clip.channels);
            w.Write(clip.frequency); w.Write(clip.frequency * clip.channels * 2); w.Write((short)(clip.channels * 2)); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(bytes);
            foreach (var s in data) w.Write((short)Mathf.Clamp(s * 32767f, -32768f, 32767f));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Act3_Polish_MapSoundEnemiesPerformance()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct3P_" + System.Guid.NewGuid().ToString("N"));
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
                                      "act2.entered", "ability.double_jump", "ability.triple_jump", "act2.boss.spore_mother", "act2.complete",
                                      "A3_ArrivalSeen", "A3_CityEntryAuthorized", "A3_CityHubVisited", "A3_FirstSickCitizenSeen", "A3_ClinicVisited",
                                      "A3_LabEntranceOpen", "A3_ArchiveFragmentsRead", "A3_PreBossTalkSeen", "A3_ThreeSealsOpen" })
                GameSession.SetFlag(f);
            var director = GameplayDirector2D.Instance;
            director.ApplyWeaponState();
            var cero = director.Cero;
            var kael = director.Kael;
            string dir = CaptureDir;

            // 1. the map: every Act III room inside the map bounds, the raster wide enough for the whole world
            var map = director.Map;
            Assert.NotNull(map);
            var act3 = System.Array.FindAll(director.Layout.rooms, r => r.area == "city");
            Assert.GreaterOrEqual(act3.Length, 21, "Act III rooms in the layout");
            foreach (var r in act3)
            {
                GameSession.MarkCellVisited($"room|{director.SceneName}|{r.id}");
                var n = map.WorldToNormalized(r.Rect.center);
                Assert.IsTrue(n.x > 0f && n.x < 1f && n.y > 0f && n.y < 1f, r.id + " lies inside the map bounds | n=" + n);
            }
            map.MarkDirty();
            var raster = map.GetTexture();
            Assert.LessOrEqual(map.WorldBounds.width * map.RasterPixelsPerUnit, raster.width + 1.01f, "the raster covers the whole width (nothing squashed)");
            var b = map.WorldBounds;
            int texH = Mathf.Clamp(Mathf.RoundToInt(1600 * b.height / Mathf.Max(1f, b.width)), 64, 1200);
            var geo = OrganicMapRenderer.BuildGeographic(director, 1600, texH, out var chambers);
            int visibleAct3 = 0;
            foreach (var c in chambers)
                if (c.Room.area == "city" && c.Visited && c.Center.x > 0 && c.Center.x < 1600 && c.Center.y > 0 && c.Center.y < texH) visibleAct3++;
            Assert.AreEqual(act3.Length, visibleAct3, "every visited Act III chamber is drawn on the map");
            if (!string.IsNullOrEmpty(dir)) { Directory.CreateDirectory(dir); File.WriteAllBytes(Path.Combine(dir, "act3_map_geographic.png"), geo.EncodeToPNG()); }

            // 2. the Guardian's own voice: cues exist and are exported for listening
            foreach (var cue in new[] { BossCue2D.BladeShing, BossCue2D.BladeWhoosh, BossCue2D.GuardianVoice, BossCue2D.GuardianCry,
                                        BossCue2D.GuardRing, BossCue2D.GuardianDeath, BossCue2D.Roar })
            {
                var clip = BossAudio2D.Cue(cue);
                Assert.NotNull(clip, "cue " + cue);
                Assert.Greater(clip.length, .1f, "cue " + cue + " has sound");
                if (!string.IsNullOrEmpty(dir)) WriteWav(Path.Combine(dir, "sound_" + cue + ".wav"), clip);
            }

            // 3. the regional enemies tell, then attack (frame captures of the sequence)
            var seenProfiles = new HashSet<string>();
            var report = new StringBuilder();
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
            {
                if (e == null || string.IsNullOrEmpty(e.AnimationProfile) || !e.AnimationProfile.StartsWith("a3_") || seenProfiles.Contains(e.AnimationProfile)) continue;
                // exercise an isolated one (no other enemy joining in and interrupting its tell)
                bool crowded = false;
                foreach (var o in Object.FindObjectsByType<WaveEnemy2D>())
                    if (o != e && Vector2.Distance(o.transform.position, e.transform.position) < 12f) crowded = true;
                if (crowded) continue;
                seenProfiles.Add(e.AnimationProfile);
                var anim = e.GetComponentInChildren<EnemyAnimator2D>();
                Assert.NotNull(anim);
                Vector2 at = e.transform.position;
                var ceroHealth = cero.GetComponent<CombatHealth2D>();
                ceroHealth.GrantInvulnerability(30f);
                cero.TryWarpTo(at + new Vector2(-2.2f, .1f));
                kael.TryWarpTo(at + new Vector2(-7.5f, .1f));
                kael.GetComponent<CompanionFollower2D>().enabled = false;
                cero.FaceDirection(1);
                var clipsSeen = new List<string>();
                int frame = 0;
                float end = Time.realtimeSinceStartup + 8f;
                bool telegraphed = false;
                string last = null;
                while (Time.realtimeSinceStartup < end && e != null)
                {
                    ceroHealth.GrantInvulnerability(5f);
                    if (e.IsTelegraphing) telegraphed = true;
                    if (telegraphed && Time.realtimeSinceStartup < end - 2f) end = Mathf.Min(end, Time.realtimeSinceStartup + 1.5f);
                    if (Mathf.Abs(cero.transform.position.x - e.transform.position.x) > 3.5f || Mathf.Abs(cero.transform.position.y - e.transform.position.y) > 1.5f)
                        cero.TryWarpTo((Vector2)e.transform.position + new Vector2(-2.2f, .1f));
                    string c = anim.CurrentClipName ?? "-";
                    if (c != last) { clipsSeen.Add(c); last = c; if (frame < 10 && (c.Contains("windup") || c.Contains("attack") || c.Contains("detect"))) Capture($"act3_tell_{e.AnimationProfile}_{frame++:00}_{c.Replace('.', '_')}"); }
                    yield return null;
                }
                report.AppendLine(e.AnimationProfile + ": " + string.Join(" > ", clipsSeen));
                Assert.IsTrue(telegraphed || clipsSeen.Exists(c => c.Contains("windup")), e.AnimationProfile + " announces its attack | " + string.Join(" > ", clipsSeen));
                kael.GetComponent<CompanionFollower2D>().enabled = true;
            }
            Assert.GreaterOrEqual(seenProfiles.Count, 3, "the three Act III enemy profiles were exercised");

            // 4. frame times in several rooms (indicative: batchmode, editor player)
            var perf = new StringBuilder("Act III frame times (batchmode, indicative)\n");
            foreach (var (name, p) in new[] { ("(comparación) Acto I · Aldea", new Vector2(52f, -3.0f)), ("(comparación) Acto II · A01", new Vector2(96f, -3.0f)),
                                              ("(comparación) Acto II · Trono", new Vector2(262f, 27.3f)), ("C01 Membrana de Ingreso", new Vector2(312f, 27.3f)), ("C06 Plaza", new Vector2(360f, 29.5f)),
                                              ("C09 Viviendas", new Vector2(390f, 50f)), ("C13 Foso", new Vector2(444f, 21.7f)),
                                              ("C18 Conducto", new Vector2(495f, 11.7f)), ("C21 Registros", new Vector2(562f, 31.9f)) })
            {
                cero.TryWarpTo(p);
                kael.TryWarpTo(p + new Vector2(-1.1f, 0f));
                yield return Wait(.8f);
                int frames = 0;
                float worst = 0f, start = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - start < 2.5f)
                {
                    worst = Mathf.Max(worst, Time.unscaledDeltaTime);
                    frames++;
                    yield return null;
                }
                float avg = (Time.realtimeSinceStartup - start) / Mathf.Max(1, frames);
                perf.AppendLine($"{name}: {1f / avg:0} fps media, peor fotograma {worst * 1000f:0} ms");
            }
            perf.Append(report);
            File.WriteAllText("Logs/InnerAbyss_Act3Polish.txt", perf.ToString());
            Debug.Log("[Act3Polish]\n" + perf);
            yield return new ExitPlayMode();
        }
        /// <summary>Ground under x inside the room: the highest solid (non-trigger, non-actor) surface below the vault.</summary>
        private static bool GroundIn(LayoutRoom2D room, float x, out Vector2 ground)
        {
            ground = default;
            var r = room.Rect;
            var hits = Physics2D.RaycastAll(new Vector2(x, r.yMax - .3f), Vector2.down, r.height + .5f);
            foreach (var h in hits)
            {
                if (h.collider == null || h.collider.isTrigger || h.collider.GetComponentInParent<CharacterMotor2D>() != null
                    || h.collider.GetComponentInParent<WaveEnemy2D>() != null) continue;
                if (h.point.y < r.yMin - .2f) break;
                // standing room above it (not inside a wall)
                if (Physics2D.OverlapBox(h.point + new Vector2(0f, .9f), new Vector2(.5f, 1.2f), 0f) is Collider2D c && !c.isTrigger
                    && c.GetComponentInParent<CharacterMotor2D>() == null) continue;
                ground = h.point;
                return true;
            }
            return false;
        }

        private static float CaptureLum(string name)
        {
            string dir = CaptureDir;
            var cam = Camera.main;
            if (cam == null) return -1f;
            var rt = new RenderTexture(640, 360, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(640, 360, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 640, 360), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            float sum = 0f;
            var px = tex.GetPixels32();
            for (int i = 0; i < px.Length; i += 7) sum += (.299f * px[i].r + .587f * px[i].g + .114f * px[i].b) / 255f;
            if (!string.IsNullOrEmpty(dir)) { Directory.CreateDirectory(dir); File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG()); }
            Object.Destroy(tex);
            rt.Release();
            Object.Destroy(rt);
            return sum / (px.Length / 7f);
        }

        /// <summary>
        /// Review pass of the whole city: every room C01–C25 has standing ground, is captured at three points, and a report
        /// lists its enemies, pickups, people, checkpoints and how bright it reads (Logs/InnerAbyss_Act3Review.txt).
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator Act3_Review_EveryRoom()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct3R_" + System.Guid.NewGuid().ToString("N"));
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
                                      "act2.entered", "ability.double_jump", "ability.triple_jump", "act2.boss.spore_mother", "act2.complete", "act2.choice.regenerate",
                                      "A3_ArrivalSeen", "A3_CityEntryAuthorized", "A3_CityHubVisited", "A3_FirstSickCitizenSeen", "A3_ClinicVisited",
                                      "A3_LabEntranceOpen", "A3_ArchiveFragmentsRead", "A3_PreBossTalkSeen", "A3_ThreeSealsOpen", "A3_GuardianDefeated",
                                      "act3.boss.threshold_guardian", "A3_WitheredGardensSeen" })   // not the truth: the healing attempt would start in C24
                GameSession.SetFlag(f);
            var director = GameplayDirector2D.Instance;
            director.ApplyWeaponState();
            var cero = director.Cero;
            var kael = director.Kael;
            foreach (var m in new[] { cero, kael }) m.GetComponent<CombatHealth2D>().GrantInvulnerability(9999f);
            kael.GetComponent<CompanionFollower2D>().enabled = false;
            var report = new StringBuilder("Act III review (room · ground points · enemies · pickups · people · checkpoints · brightness)\n");
            var rooms = System.Array.FindAll(director.Layout.rooms, r => r.area == "city");
            System.Array.Sort(rooms, (a, b) => string.CompareOrdinal(a.id, b.id));
            foreach (var room in rooms)
            {
                var r = room.Rect;
                int grounds = 0;
                float lum = 0f;
                int shots = 0;
                foreach (float u in new[] { .2f, .5f, .8f })
                {
                    if (!GroundIn(room, Mathf.Lerp(r.xMin, r.xMax, u), out var g)) continue;
                    grounds++;
                    cero.TryWarpTo(g + Vector2.up * .1f);
                    kael.TryWarpTo(room.id == "a3c01" ? new Vector2(362f, 29.5f) : new Vector2(312f, 27.3f));   // out of the frame: the room alone
                    float settle = Time.realtimeSinceStartup + 1.6f;
                    while (Time.realtimeSinceStartup < settle)
                    {
                        var ui = Ui;
                        if (ui != null && ui.Dialogue.IsOpen) ui.Dialogue.Skip();
                        cero.TryWarpTo(g + Vector2.up * .1f);
                        yield return null;
                    }
                    lum += CaptureLum($"review_{room.id}_{(int)(u * 10)}");
                    shots++;
                }
                int enemies = 0, pickups = 0, people = 0, checkpoints = 0;
                foreach (var e in Object.FindObjectsByType<WaveEnemy2D>()) if (e != null && r.Contains(e.transform.position)) enemies++;
                foreach (var p in Object.FindObjectsByType<CollectiblePickup2D>()) if (r.Contains(p.transform.position)) pickups++;
                foreach (var n in Object.FindObjectsByType<NpcSpeaker2D>()) if (r.Contains(n.transform.position)) people++;
                foreach (var c in Object.FindObjectsByType<Checkpoint2D>()) if (r.Contains(c.transform.position)) checkpoints++;
                report.AppendLine($"{room.id} {room.name}: suelo {grounds}/3 · enemigos {enemies} · recogibles {pickups} · personas {people} · control {checkpoints} · brillo {(shots > 0 ? lum / shots : -1f):0.000}");
                Assert.Greater(grounds, 0, room.id + " has standing ground");
            }
            File.WriteAllText("Logs/InnerAbyss_Act3Review.txt", report.ToString());
            Debug.Log("[Act3Review]\n" + report);
            yield return new ExitPlayMode();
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

        /// <summary>
        /// E34 Nexo Infeccioso and E35 Autómata de Contención: the nexus tells, bursts and leaves a contagious pool, and a hit
        /// during its tell breaks the burst; the automaton alternates its bash with a stomp that sends a floor wave both ways.
        /// </summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Act3_Polish_NexusAndAutomaton()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct3E_" + System.Guid.NewGuid().ToString("N"));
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
                                      "act2.entered", "ability.double_jump", "act2.complete", "A3_ArrivalSeen", "A3_CityEntryAuthorized", "A3_CityHubVisited" })
                GameSession.SetFlag(f);
            var director = GameplayDirector2D.Instance;
            director.ApplyWeaponState();
            var cero = director.Cero;
            var kael = director.Kael;
            var ceroHealth = cero.GetComponent<CombatHealth2D>();
            kael.GetComponent<CompanionFollower2D>().enabled = false;
            kael.TryWarpTo(new Vector2(312f, 27.3f));
            WaveEnemy2D nexus = null, warden = null;
            int nexusCount = 0, wardenCount = 0;
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
            {
                if (e.IsNexus) { nexusCount++; if (nexus == null || Mathf.Abs(e.transform.position.x - 370f) < 1f) nexus = e; }
                if (e.IsWarden) { wardenCount++; if (warden == null || Mathf.Abs(e.transform.position.x - 346f) < 1f) warden = e; }
            }
            Assert.AreEqual(4, nexusCount, "four Nexos in the city");
            Assert.AreEqual(2, wardenCount, "two Autómatas in the city");
            Assert.AreEqual("a3_nexus", nexus.AnimationProfile);
            Assert.AreEqual("a3_automaton", warden.AnimationProfile);

            // E34: a hit during the tell breaks the burst
            Vector2 n = nexus.transform.position;
            ceroHealth.GrantInvulnerability(120f);
            cero.TryWarpTo(n + new Vector2(-5.5f, .1f));
            cero.FaceDirection(1);
            yield return WaitFor(() => nexus.IsTelegraphing, 8f);
            Assert.IsTrue(nexus.IsTelegraphing, "the nexus announces its burst");
            Capture("act3_nexus_tell");
            nexus.GetComponent<CombatHealth2D>().ApplyDamage(1, CombatTeam2D.Protagonists, Vector2.zero, cero.GetComponent<MeleeAttack2D>());
            yield return Wait(.2f);
            Assert.AreEqual(1, nexus.InterruptedBursts, "a hit during the tell breaks the burst");
            Assert.IsFalse(nexus.IsTelegraphing);
            Capture("act3_nexus_interrupted");
            // … left alone it bursts and infects the floor where the target stood
            bool contagion = false;
            float end = Time.realtimeSinceStartup + 12f;
            int shot = 0;
            while (Time.realtimeSinceStartup < end && !contagion)
            {
                ceroHealth.GrantInvulnerability(5f);
                foreach (var p in Object.FindObjectsByType<AcidPuddle2D>()) if (p.name == "Green contagion") contagion = true;
                if (nexus.State == EnemyState2D.Attack && shot < 3) Capture($"act3_nexus_burst_{shot++}");
                yield return null;
            }
            Assert.IsTrue(contagion, "the burst leaves a contagious pool");
            Assert.AreEqual(1, nexus.InterruptedBursts);
            Capture("act3_nexus_contagion");

            // E35: bash, then the stomp (a floor wave both ways)
            Vector2 w = warden.transform.position;
            cero.TryWarpTo(w + new Vector2(warden.Facing * 1.2f, .1f));
            cero.FaceDirection(-warden.Facing);
            bool wave = false;
            end = Time.realtimeSinceStartup + 16f;
            shot = 0;
            while (Time.realtimeSinceStartup < end && warden.Stomps == 0)
            {
                ceroHealth.GrantInvulnerability(5f);
                // stay in front of it, at bash range then at stomp range
                float want = warden.State == EnemyState2D.Recover || warden.State == EnemyState2D.Exposed ? 2.6f : 1.2f;
                if (Mathf.Abs(cero.transform.position.x - warden.transform.position.x) > 3.4f || Mathf.Abs(cero.transform.position.y - warden.transform.position.y) > 1.5f)
                    cero.TryWarpTo((Vector2)warden.transform.position + new Vector2(warden.Facing * want, .1f));
                if (warden.IsTelegraphing && shot < 2) Capture($"act3_automaton_tell_{shot++}");
                yield return null;
            }
            foreach (var g in Object.FindObjectsByType<GroundWave2D>()) wave = true;
            Assert.GreaterOrEqual(warden.Stomps, 1, "the automaton stomps");
            Assert.IsTrue(wave, "… raising a floor wave");
            Capture("act3_automaton_stomp");
            yield return new ExitPlayMode();
        }
    }
}
