using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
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
    /// Behaviour audit of every layout-placed enemy in Act I: it must be visible, stay on its
    /// ground / inside its territory, never fall out of the level, and must not jitter (rapid facing
    /// flips) when the protagonist stands beside it or on a ledge above it. Writes a per-enemy report
    /// to Logs/InnerAbyss_EnemyDiagnostics.txt. Scenes on disk are not modified.
    /// </summary>
    public sealed class InnerAbyssEnemyBehaviourTests
    {
        private sealed class Track
        {
            public WaveEnemy2D Enemy;
            public string Name;
            public Vector2 Home;
            public float MinY = float.MaxValue, MaxHomeDistance;
            public int Flips, LastFacing;
            public readonly HashSet<string> States = new HashSet<string>();
            public bool Visible, Destroyed, SpawnedInRock;
            public float StuckTime;   // longest continuous stall while chasing (awake)
            public float StuckStreak, StuckTotal;
            public Vector2 LastPos;
        }

        private static IEnumerator WaitRealtime(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        /// <summary>Optional in-engine capture (env INNER_ABYSS_CAPTURE_DIR or Library/InnerAbyss_CaptureDir.txt).</summary>
        private static void Capture(string name, Vector2? focus = null, float orthoSize = 0f)
        {
            var dir = System.Environment.GetEnvironmentVariable("INNER_ABYSS_CAPTURE_DIR");
            if (string.IsNullOrEmpty(dir) && File.Exists("Library/InnerAbyss_CaptureDir.txt")) dir = File.ReadAllText("Library/InnerAbyss_CaptureDir.txt").Trim();
            var cam = Camera.main;
            if (string.IsNullOrEmpty(dir) || cam == null) return;
            Directory.CreateDirectory(dir);
            var rt = new RenderTexture(1280, 720, 24);
            var previous = cam.targetTexture;
            Vector3 previousPosition = cam.transform.position;
            float previousSize = cam.orthographicSize;
            if (focus.HasValue) cam.transform.position = new Vector3(focus.Value.x, focus.Value.y, previousPosition.z);
            if (orthoSize > 0f) cam.orthographicSize = orthoSize;
            cam.targetTexture = rt;
            cam.Render();
            cam.transform.position = previousPosition;
            cam.orthographicSize = previousSize;
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            cam.targetTexture = previous;
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
        }

        private static bool IsVisible(WaveEnemy2D e)
        {
            if (e.TryGetComponent(out EnemyAnimator2D a) && a.Warp != null && a.Warp.Renderer.enabled) return true;
            var visual = e.transform.Find("Visual");
            if (visual == null) return false;
            foreach (var r in visual.GetComponentsInChildren<SpriteRenderer>())
                if (r.enabled && r.sprite != null && r.color.a > .1f) return true;
            return false;
        }

        private static Vector2 protagonist;

        private static void Sample(List<Track> tracks)
        {
            var director = GameplayDirector2D.Instance;
            if (director != null && director.Active != null) protagonist = director.Active.transform.position;
            foreach (var t in tracks)
            {
                if (t.Enemy == null) { t.Destroyed = true; continue; }
                Vector2 p = t.Enemy.transform.position;
                // stuck: chasing but not moving while the target is not within reach
                bool chasing = t.Enemy.State == EnemyState2D.Chase;
                // an enemy asleep off-screen (WaveEnemy2D.Dormant, the 60 fps optimisation) keeps its last state by design;
                // only a continuous stall while awake is a bug (the AI itself gives up after 1.2-1.4 s at a ledge or wall)
                if (chasing && !t.Enemy.Dormant && (p - t.LastPos).sqrMagnitude < 1e-5f && Vector2.Distance(p, protagonist) > 2.2f)
                {
                    t.StuckStreak += Time.fixedDeltaTime;
                    t.StuckTotal += Time.fixedDeltaTime;
                    t.StuckTime = Mathf.Max(t.StuckTime, t.StuckStreak);
                }
                else t.StuckStreak = 0f;
                t.LastPos = p;
                t.MinY = Mathf.Min(t.MinY, p.y);
                t.MaxHomeDistance = Mathf.Max(t.MaxHomeDistance, Vector2.Distance(p, t.Home));
                if (t.LastFacing != 0 && t.Enemy.Facing != t.LastFacing) t.Flips++;
                t.LastFacing = t.Enemy.Facing;
                t.States.Add(t.Enemy.AnimationState);
            }
        }

        private static IEnumerator Observe(List<Track> tracks, float seconds, CombatHealth2D keepAlive)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                if (keepAlive != null) { keepAlive.RestoreFull(); keepAlive.GrantInvulnerability(5f); }
                Sample(tracks);
                yield return new WaitForFixedUpdate();
            }
        }

        [UnityTest, Timeout(360000)]   // walks every placed enemy of the whole map (Acts I–III): ~3 min in batchmode
        public IEnumerator Act1_PlacedEnemiesAreVisibleGroundedAndStable()
        {
            string tempRoot = Path.Combine(Path.GetTempPath(), "InnerAbyssEnemies_" + System.Guid.NewGuid().ToString("N"));
            SaveSystem.RootOverride = tempRoot;
            yield return new EnterPlayMode();
            GameSession.StartNew(SaveSystem.DebugSlot);
            GameSession.SetFlag(GameSession.CeroSwordFlag);   // every placed enemy spawns at load
            var previous = GameplayDirector2D.Instance;
            var load = SceneManager.LoadSceneAsync("SC_Act1_Prototype");
            while (!load.isDone) yield return null;
            float deadline = Time.realtimeSinceStartup + 15f;
            while (Time.realtimeSinceStartup < deadline &&
                   (GameplayDirector2D.Instance == null || GameplayDirector2D.Instance == previous || Object.FindAnyObjectByType<AbyssUiRoot>() == null))
                yield return null;
            yield return null;
            PrologueCinematic2D.Skip();
            yield return WaitRealtime(.5f);
            var director = GameplayDirector2D.Instance;
            var ui = Object.FindAnyObjectByType<AbyssUiRoot>();
            if (ui != null && ui.Dialogue.IsOpen) ui.Dialogue.Skip();
            var cero = director.Active;
            var ceroHealth = cero.GetComponent<CombatHealth2D>();

            var tracks = new List<Track>();
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
            {
                if (e.GetComponentInParent<EnemyWaveSpawner2D>() != null) continue;   // wave prefabs have their own test
                tracks.Add(new Track { Enemy = e, Name = $"{e.Kind}{(string.IsNullOrEmpty(e.Variant) ? "" : "/" + e.Variant)} @({e.Home.x:0.#},{e.Home.y:0.#})", Home = e.Home, Visible = IsVisible(e),
                    SpawnedInRock = CaveTerrain2D.IsRock((Vector2)e.transform.position + Vector2.up * .6f), LastPos = e.transform.position });
            }
            Assert.GreaterOrEqual(tracks.Count, 10, "all Act I layout enemies spawned");

            // 0) depth presentation: normal-mapped actors, grazing key light, contact shadows
            var depth = Object.FindAnyObjectByType<DepthLighting2D>();
            Assert.NotNull(depth, "depth lighting installed by the director");
            Assert.NotNull(depth.Key, "grazing key light created");
            Assert.Greater(depth.NormalMappedLights, 1, "local lights shade normal maps");
            foreach (var motor in new[] { director.Cero, director.Kael })
            {
                Assert.IsTrue(motor.TryGetComponent(out Characters.CutoutRig2D rig) && rig.NormalMappedParts >= 20, $"{motor.name} parts carry normal maps");
                Assert.IsTrue(motor.TryGetComponent(out ContactShadow2D _), $"{motor.name} has a contact shadow");
            }
            foreach (var t in tracks)
            {
                Assert.IsTrue(t.Enemy.TryGetComponent(out EnemyAnimator2D anim) && (anim.Warp != null && anim.Warp.HasNormalMap || anim.Rig != null && anim.Rig.NormalMappedPieces == anim.Rig.PieceCount), $"{t.Name} is normal-mapped (warped art or articulated pieces)");
                Assert.IsTrue(t.Enemy.TryGetComponent(out ContactShadow2D _), $"{t.Name} has a contact shadow");
            }
            yield return WaitRealtime(.6f);
            Capture("protagonists_closeup", (Vector2)cero.transform.position + new Vector2(.6f, 1.1f), 2.4f);

            // carved caves: report and wide overview captures of the whole Act I
            var caveInfo = Object.FindAnyObjectByType<CaveTerrainInfo2D>();
            int rockSamples = 0, samples = 0;
            for (float x = -66f; x <= 90f; x += 2f)
                for (float y = -14f; y <= 14f; y += 2f) { samples++; if (CaveTerrain2D.IsRock(new Vector2(x, y))) rockSamples++; }
            Debug.Log($"[EnemyDiagnostics] cave={(caveInfo != null)} shapes={caveInfo?.Shapes} loops={caveInfo?.Loops} wall={caveInfo?.Length:0} rock={rockSamples}/{samples}");
            Assert.NotNull(caveInfo, "Act I is carved as living-rock caves");
            for (float x = -54f; x <= 84f; x += 23f) Capture($"cave_overview_{x:+00;-00}", new Vector2(x, 0f), 11f);
            for (float x = 32f; x <= 92f; x += 20f) Capture($"deep_conduits_{x:00}", new Vector2(x, -23f), 10f);
            // the village's painted distant views follow the real camera (parallax): be there for its captures
            var ceroWas = (Vector2)cero.transform.position;
            cero.TryWarpTo(new Vector2(53.8f, -3.1f));
            yield return WaitRealtime(1.5f);
            Capture("village_life", new Vector2(53.8f, .6f), 5.2f);
            Capture("village_npcs_close", new Vector2(53.6f, -2.0f), 2.6f);
            cero.TryWarpTo(ceroWas);
            yield return WaitRealtime(.3f);
            // the inhabitants are articulated, normal-mapped creatures and the village has living homes
            var npcs = Object.FindObjectsByType<NpcSpeaker2D>();
            Assert.GreaterOrEqual(npcs.Length, 4, "village inhabitants exist");
            foreach (var npc in npcs)
                if (npc.NpcName == "Luma" || npc.NpcName == "Daren" || npc.NpcName == "Sira" || npc.NpcName == "Orven")
                {
                    Assert.IsTrue(npc.IsArticulated, $"{npc.NpcName} uses the articulated layered body");
                    Assert.IsNotNull(AbyssDialogueBox.NpcPortrait(npc.NpcName), $"{npc.NpcName} has a dialogue portrait (no empty black frame)");
                }
            // the Aldea del Flujo is composed from the illustrated village pieces (user concept art)
            int homes = 0, pieces = 0;
            foreach (var piece in Object.FindObjectsByType<VillagePiece2D>())
            {
                pieces++;
                if (piece.GetComponentInChildren<SpriteRenderer>().sprite.name.Contains("home_")) homes++;
            }
            Assert.GreaterOrEqual(homes, 4, "illustrated homes for Luma, Orven, Daren and Sira");
            Assert.GreaterOrEqual(pieces, 9, "homes, heart tree, banners and lumen mushrooms");
            bool shrine = false;
            foreach (var s in Object.FindObjectsByType<Sanctuary2D>())
                if (s.Id == "act1.sanctuary.village") foreach (var r in s.GetComponentsInChildren<SpriteRenderer>()) if (r.sprite != null && r.sprite.name.Contains("shrine_petals")) shrine = true;
            Assert.IsTrue(shrine, "the village sanctuary is the illustrated petal shrine");

            var report = new StringBuilder();
            var failures = new List<string>();
            // 0b) scene-authored enemy waves: trigger them all, none may spawn inside rock or fall across the map
            var known = new HashSet<WaveEnemy2D>(Object.FindObjectsByType<WaveEnemy2D>());
            var ceroBody = cero.GetComponent<Rigidbody2D>();
            Vector2 back = ceroBody.position;
            ceroBody.position = new Vector2(200f, back.y);   // past every trigger for one frame
            cero.transform.position = ceroBody.position;
            yield return null;
            yield return null;
            ceroBody.position = back;
            cero.transform.position = back;
            ceroBody.linearVelocity = Vector2.zero;
            var waveStart = new Dictionary<WaveEnemy2D, Vector2>();
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>()) if (!known.Contains(e)) waveStart[e] = e.transform.position;
            yield return WaitRealtime(2.5f);
            report.AppendLine($"waves spawned: {waveStart.Count}");
            foreach (var kv in waveStart)
            {
                if (kv.Key == null) continue;
                Vector2 p = kv.Key.transform.position;
                float fall = kv.Value.y - p.y;
                bool inRock = CaveTerrain2D.IsRock(p + Vector2.up * .6f);
                report.AppendLine($"  wave {kv.Key.Kind} spawn=({kv.Value.x:0.0},{kv.Value.y:0.0}) now=({p.x:0.0},{p.y:0.0}) fall={fall:0.0} inRock={inRock}");
                if (inRock) failures.Add($"wave {kv.Key.Kind} at {p} is inside living rock (stuck)");
                if (!kv.Key.IsAerial && fall > 3f) failures.Add($"wave {kv.Key.Kind} spawned in the air and fell {fall:0.0} units");
            }
            // the Aldea del Flujo, the strip after it and the Sentinel's arena are quiet: no scene wave appears there
            foreach (var kv in waveStart)
                Assert.IsFalse(EnemyWaveSpawner2D.InQuietZone(kv.Value), $"wave {kv.Key.Kind} spawned at {kv.Value}, inside the quiet zone of the village");

            // 0c) camera regression: standing in the Heart of the Conduit, right under the Sentinel's arena,
            // must not wake the boss nor pull the camera up toward it (bug reported 2026-11-15)
            {
                var encounter = System.Array.Find(Object.FindObjectsByType<BossEncounter2D>(), b => b.GetComponent<CrimsonSentinelBoss2D>() != null);
                var camTarget = Object.FindAnyObjectByType<Characters.CharacterCameraTarget2D>();
                var body = cero.GetComponent<Rigidbody2D>();
                Vector2 under = EnemyWaveSpawner2D.SafeSpawnPoint(new Vector2(83f, -31f), false);
                body.position = under; cero.transform.position = under; body.linearVelocity = Vector2.zero;
                float until = Time.realtimeSinceStartup + 2.5f;
                while (Time.realtimeSinceStartup < until) { ceroHealth.RestoreFull(); ceroHealth.GrantInvulnerability(5f); yield return null; }
                Assert.Less(cero.transform.position.y, -20f, $"Cero really stands in the Deep Conduits under the arena (at {cero.transform.position})");
                Assert.IsTrue(encounter == null || !encounter.Engaged, "the Sentinel does not engage from the conduits below its arena");
                Assert.IsTrue(camTarget == null || !camTarget.FocusPoint.HasValue, "no boss framing while below the arena");
                var cam = Camera.main;
                Assert.Less(Mathf.Abs(cam.transform.position.y - cero.transform.position.y), 3.5f, $"the camera keeps the protagonist framed (cam y {cam.transform.position.y:0.0}, Cero y {cero.transform.position.y:0.0})");
                Capture("camera_under_arena", cam.transform.position, cam.orthographicSize);
            }

            // 1) idle / patrol for a while with nobody around
            yield return Observe(tracks, 3f, ceroHealth);

            // 2) the protagonist beside each enemy, then on a ledge above it (the classic jitter case)
            var engaged = new Dictionary<Track, (int flipsBeside, int flipsAbove, float minY)>();
            foreach (var t in tracks)
            {
                if (t.Enemy == null) continue;
                Vector2 h = t.Enemy.transform.position;
                int f0 = t.Flips;
                if (!cero.TryWarpTo(h + new Vector2(2.6f, .3f))) cero.TryWarpTo(h + new Vector2(-2.6f, .3f));
                yield return Observe(tracks, 2.2f, ceroHealth);
                if (t.Enemy != null)
                    Capture($"enemy_{tracks.IndexOf(t):00}_{t.Name.Split(' ')[0].Replace('/', '_')}", (Vector2)t.Enemy.transform.position + new Vector2(1.2f, .8f), 2.6f);
                int beside = t.Flips - f0;
                f0 = t.Flips;
                var body = cero.GetComponent<Rigidbody2D>();
                float holdEnd = Time.realtimeSinceStartup + 2.2f;
                // hover the protagonist 2 units above and slightly ahead (standing on a shelf over it)
                while (Time.realtimeSinceStartup < holdEnd)
                {
                    if (t.Enemy == null) break;
                    Vector2 over = (Vector2)t.Enemy.transform.position + new Vector2(.35f, 2.1f);
                    body.position = over;
                    body.linearVelocity = Vector2.zero;
                    ceroHealth.RestoreFull(); ceroHealth.GrantInvulnerability(5f);
                    Sample(tracks);
                    yield return new WaitForFixedUpdate();
                }
                engaged[t] = (beside, t.Flips - f0, t.MinY);
                cero.TryWarpTo(director.Layout.spawn != null ? new Vector2(director.Layout.spawn.x, director.Layout.spawn.y) : (Vector2)cero.transform.position);
                yield return WaitRealtime(.2f);
            }


            foreach (var t in tracks)
            {
                bool ground = t.Enemy != null ? !t.Enemy.IsAerial : t.Name.StartsWith("CorruptedFragment") || t.Name.StartsWith("ImmuneSentinel");
                engaged.TryGetValue(t, out var eng);
                float fall = t.Home.y - t.MinY;
                report.AppendLine($"{t.Name,-44} visible={t.Visible} stuck={t.StuckTime:0.0}s (total {t.StuckTotal:0.0}s) fall={fall:0.00} maxHome={t.MaxHomeDistance:0.00} flipsBeside={eng.flipsBeside} flipsAbove={eng.flipsAbove} states=[{string.Join(",", t.States)}]{(t.Destroyed ? " DESTROYED" : "")}");
                if (!t.Visible) failures.Add($"{t.Name}: invisible (no sprite / warp mesh)");
                if (t.SpawnedInRock) failures.Add($"{t.Name}: spawned inside living rock");
                if (t.StuckTime > 2.5f) failures.Add($"{t.Name}: stuck chasing without moving for {t.StuckTime:0.0}s");
                if (ground && fall > 2.5f) failures.Add($"{t.Name}: fell {fall:0.0} units below its spawn (left its ground)");
                if (t.Destroyed) failures.Add($"{t.Name}: destroyed without being attacked");
                if (eng.flipsBeside > 4 || eng.flipsAbove > 4) failures.Add($"{t.Name}: jitter (facing flips beside {eng.flipsBeside}, above {eng.flipsAbove})");
                if (t.Enemy != null && t.Enemy.IsAerial && t.MaxHomeDistance > t.Enemy.ZoneRadius + 2f) failures.Add($"{t.Name}: left its territory ({t.MaxHomeDistance:0.0} > {t.Enemy.ZoneRadius + 2f:0.0})");
            }
            string text = report + (failures.Count == 0 ? "OK\n" : "FAILURES:\n  " + string.Join("\n  ", failures) + "\n");
            File.WriteAllText(Path.Combine(Application.dataPath, "..", "Logs", "InnerAbyss_EnemyDiagnostics.txt"), text);
            Debug.Log("[EnemyDiagnostics]\n" + text);

            yield return new ExitPlayMode();
            SaveSystem.RootOverride = null;
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
            Assert.IsEmpty(failures, text);
        }
    }
}
