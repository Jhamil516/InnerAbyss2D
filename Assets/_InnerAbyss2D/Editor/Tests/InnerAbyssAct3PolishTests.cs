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
                if (e == null || string.IsNullOrEmpty(e.AnimationProfile) || !e.AnimationProfile.StartsWith("a3_") || !seenProfiles.Add(e.AnimationProfile)) continue;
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
                    if (Mathf.Abs(cero.transform.position.x - e.transform.position.x) > 3.5f) cero.TryWarpTo((Vector2)e.transform.position + new Vector2(-2.2f, .1f));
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
    }
}
