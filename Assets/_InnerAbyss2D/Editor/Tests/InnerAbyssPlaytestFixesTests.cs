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
    /// Regressions of the playtest report (2026-11-23): one AudioListener in the menu and in gameplay (the console filled
    /// with «no audio listeners» in the menu), the portrait of the Acts II–III inhabitants in the themed dialogue box (only
    /// four village NPCs had one), region names on the map that no longer overlap at any zoom, and living enemies put back
    /// on their beat when the player respawns at a checkpoint.
    /// </summary>
    public sealed class InnerAbyssPlaytestFixesTests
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

        /// <summary>Capture of the main camera plus the overlay canvas (batchmode has no Game View to grab).</summary>
        private static IEnumerator CaptureScreen(string name)
        {
            yield return null;
            string dir = CaptureDir;
            var cam = Camera.main;
            if (string.IsNullOrEmpty(dir) || cam == null) yield break;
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

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        private static int ActiveListeners()
        {
            int n = 0;
            foreach (var l in Object.FindObjectsByType<AudioListener>()) if (l.isActiveAndEnabled) n++;
            return n;
        }

        private static IEnumerator LoadGameplay(params string[] flags)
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
                                      "act2.entered", "ability.double_jump", "act2.complete", "A3_ArrivalSeen", "A3_CityEntryAuthorized", "A3_CityHubVisited" })
                GameSession.SetFlag(f);
            foreach (var f in flags) GameSession.SetFlag(f);
            GameplayDirector2D.Instance.ApplyWeaponState();
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator AudioListener_ExactlyOneInMenuAndGameplay()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssFix1_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            int warnings = 0;
            void Count(string message, string stack, LogType type) { if (message.Contains("no audio listeners")) warnings++; }
            Application.logMessageReceived += Count;
            var load = SceneManager.LoadSceneAsync("SC_MainMenu");
            while (!load.isDone) yield return null;
            yield return Wait(1.5f);
            Assert.AreEqual(1, ActiveListeners(), "the main menu has exactly one active listener");
            Assert.IsTrue(AudioListenerGuard2D.Instance != null && AudioListenerGuard2D.Instance.UsingFallback, "the menu scene brings none: the guard's own listener is the one");
            yield return LoadGameplay();
            yield return Wait(1.0f);
            Assert.AreEqual(1, ActiveListeners(), "gameplay has exactly one active listener");
            Assert.IsFalse(AudioListenerGuard2D.Instance.UsingFallback, "gameplay keeps the listener on its camera");
            Application.logMessageReceived -= Count;
            Assert.AreEqual(0, warnings, "no «There are no audio listeners in the scene» warnings");
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator Dialogue_CityInhabitantsShowTheirPortrait()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssFix2_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadGameplay("A3_FirstSickCitizenSeen", "A3_ClinicVisited");
            var director = GameplayDirector2D.Instance;
            var cero = director.Cero;
            foreach (var (name, art) in new[] { ("Portador del Barrio", "Citizen"), ("Mercader de Nódulos", "Citizen"), ("Sanadora", "Healer") })
            {
                NpcSpeaker2D npc = null;
                foreach (var n in Object.FindObjectsByType<NpcSpeaker2D>()) if (n.NpcName == name) npc = n;
                Assert.NotNull(npc, name);
                Assert.AreEqual(art, NpcSpeaker2D.ArtFolderOf(name), "art folder of " + name);
                cero.TryWarpTo((Vector2)npc.transform.position + new Vector2(-1.2f, .1f));
                yield return Wait(.5f);
                npc.Interact(cero);
                yield return Wait(.6f);
                Assert.IsTrue(Ui.Dialogue.IsOpen, "the themed dialogue box opens for " + name);
                Assert.AreEqual(name.ToUpperInvariant(), Ui.Dialogue.CurrentSpeaker, "the speaker's name");
                Assert.NotNull(Ui.Dialogue.CurrentPortrait, "the portrait of " + name + " (drawn with " + art + ")");
                yield return CaptureScreen("fix_dialogue_" + art);
                Ui.Dialogue.Skip();
                yield return Wait(.4f);
            }
            // the protagonists keep their own portraits
            director.PlayDialogue(new[] { new DialogueLine2D { speaker = "Kael", text = "…" } });
            yield return Wait(.3f);
            Assert.AreEqual("portrait_kael", Ui.Dialogue.CurrentPortrait != null ? Ui.Dialogue.CurrentPortrait.name : null);
            Ui.Dialogue.Skip();
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(480000)]
        public IEnumerator Map_RegionNamesNeverOverlap()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssFix3_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadGameplay();
            var director = GameplayDirector2D.Instance;
            foreach (var r in director.Layout.rooms) GameSession.MarkCellVisited($"room|{director.SceneName}|{r.id}");
            director.Cero.TryWarpTo(new Vector2(538f, 39.9f));   // the east of the world (the screenshot of the report)
            yield return Wait(.5f);
            var map = Ui.Map;
            map.Open();
            yield return Wait(.6f);
            Assert.GreaterOrEqual(map.AreaLabelCount, 10, "every explored region has a name");
            int previous = -1;
            foreach (float zoom in new[] { .7f, 1.25f, 2.2f, 4f })
            {
                map.Zoom = zoom;
                yield return null;
                var shown = map.VisibleAreaLabels();
                for (int i = 0; i < shown.Count; i++)
                    for (int j = i + 1; j < shown.Count; j++)
                        Assert.IsFalse(shown[i].screen.Overlaps(shown[j].screen), $"zoom {zoom}: {shown[i].id} overlaps {shown[j].id}");
                Assert.IsTrue(shown.Exists(s => s.id == director.Layout.AreaAt(director.Cero.transform.position.x).id), $"zoom {zoom}: the current region is named");
                var all = new System.Collections.Generic.List<(string id, Rect screen)>(shown);
                all.AddRange(map.VisibleChamberLabels());
                for (int i = 0; i < all.Count; i++)
                    for (int j = i + 1; j < all.Count; j++)
                        Assert.IsFalse(all[i].screen.Overlaps(all[j].screen), $"zoom {zoom}: name {all[i].id} overlaps {all[j].id}");
                if (zoom >= 2.2f) Assert.Greater(map.VisibleChamberLabels().Count, 0, $"zoom {zoom}: chamber names readable when looking closer");
                Assert.GreaterOrEqual(shown.Count, previous, "zooming in never hides names");
                previous = shown.Count;
                yield return CaptureScreen($"fix_map_zoom_{zoom:0.00}".Replace(',', '_').Replace('.', '_'));
            }
            map.Close();
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator Map_ZoomStopsAtTheWholeMap_DragPans_MarkersCapped_BarsOverBodies()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssFix7_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadGameplay();
            var director = GameplayDirector2D.Instance;
            var map = Ui.Map;
            map.Open();
            yield return Wait(.6f);

            // the farthest zoom frames what has been explored, never a speck in a dark strip (the reports: 0.7x, then
            // the whole organism at the start of Act I)
            map.Zoom = .1f;
            yield return null;
            Assert.AreEqual(map.MinZoom, map.Zoom, 1e-4f, "zooming out stops at the explored map");
            Vector2 shown = map.Explored.size * map.Zoom, view = map.ViewSize;
            Assert.Greater(map.Zoom, map.ViewSize.x / map.MapSize.x + .05f, "early on, closer than the whole organism");
            Assert.LessOrEqual(shown.x, view.x + .5f, "the explored part fits the width");
            Assert.LessOrEqual(shown.y, view.y + .5f, "and the height");
            int builds = map.TextureBuilds;
            map.Close();
            yield return null;
            map.Open();
            yield return null;
            Assert.AreEqual(builds, map.TextureBuilds, "reopening without exploring reuses the painted map");
            yield return CaptureScreen("fix_map_whole");
            map.Zoom = 99f;
            Assert.AreEqual(AbyssMapScreen.MaxZoom, map.Zoom, 1e-4f);

            // a drag moves the paper with the pointer, and never past its edges
            // (QA 2026-12-09) dragged at the closest zoom: early in Act I the explored caves fit the view whole at 3x, so
            // there was nothing to drag and the old check only saw a stale pan being clamped. From the western side.
            map.Zoom = AbyssMapScreen.MaxZoom;
            yield return null;
            for (int i = 0; i < 40; i++) map.DragBy(new Vector2(400f, 0f));
            Vector2 before = map.Pan;
            map.DragBy(new Vector2(-240f, 0f));
            Assert.Less(map.Pan.x, before.x - 50f, "dragging left moves the map left");
            for (int i = 0; i < 200; i++) map.DragBy(new Vector2(-400f, 0f));
            float edge = map.Pan.x;
            map.DragBy(new Vector2(-400f, 0f));
            Assert.AreEqual(edge, map.Pan.x, .01f, "the map stops at its edge");
            Assert.GreaterOrEqual(-map.Pan.x / map.Zoom, map.Explored.xMin - 81f / map.Zoom, "the view stays inside the explored map");

            // a handful of reminders, not a carpet of pins
            var system = director.Map;
            int placed = 0;
            for (int i = 0; i < MapSystem2D.MaxMarkers + 5; i++)
                if (system.AddMarker(new Vector2(-40f + i * 6f, 0f), 0)) placed++;
            Assert.AreEqual(MapSystem2D.MaxMarkers, placed, "12 markers at most");
            Assert.AreEqual(MapSystem2D.MaxMarkers, system.MarkerCount);
            Assert.IsTrue(system.RemoveMarkerNear(new Vector2(-40f, 0f), 1f));
            Assert.IsTrue(system.AddMarker(new Vector2(100f, 0f), 0), "removing one frees a place");
            map.Close();

            // the vitality bar rides just above the body (the wave Macrófago's floated a metre over it)
            var e = EnemyFactory2D.Spawn(WaveEnemyKind2D.MacrophageTracker, (Vector2)director.Active.transform.position + new Vector2(5f, 1f), 3f, 9);
            yield return Wait(.6f);
            var bar = e.GetComponent<WorldHealthBar2D>();
            float top = e.GetComponent<Collider2D>().bounds.max.y;
            Assert.AreEqual(top + WorldHealthBar2D.GapAboveBody, bar.BarPosition.y, .05f, "the bar sits just above the body");
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator Enemies_ResetOnTheirBeatAfterRespawn()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssFix4_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadGameplay();
            var director = GameplayDirector2D.Instance;
            WaveEnemy2D hurt = null, killed = null;
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
            {
                if (e.AnimationProfile == "a3_fragment" && Mathf.Abs(e.Home.x - 322f) < 1f) hurt = e;
                if (e.AnimationProfile == "a3_fragment" && Mathf.Abs(e.Home.x - 366f) < 1f) killed = e;
            }
            Assert.NotNull(hurt); Assert.NotNull(killed);
            var hurtHealth = hurt.GetComponent<CombatHealth2D>();
            // a fight: wounded, dragged away from its beat
            director.Cero.TryWarpTo(new Vector2(318f, 15.7f));
            yield return Wait(.6f);
            hurtHealth.ApplyDamage(2, CombatTeam2D.Protagonists, Vector2.zero, director.Cero.GetComponent<MeleeAttack2D>());
            hurt.GetComponent<Rigidbody2D>().position = hurt.Home + new Vector2(-3f, 0f);
            killed.GetComponent<CombatHealth2D>().ApplyDamage(99, CombatTeam2D.Protagonists);
            yield return Wait(.6f);
            Assert.Less(hurtHealth.CurrentHealth, hurtHealth.MaximumHealth);
            director.RespawnAtCheckpoint();
            yield return Wait(.3f);
            Assert.GreaterOrEqual(hurt.RespawnResets, 1, "the living enemy is reset");
            Assert.AreEqual(hurtHealth.MaximumHealth, hurtHealth.CurrentHealth, "whole again");
            Assert.Less(Vector2.Distance(hurt.transform.position, hurt.Home), .6f, "back on its beat");
            Assert.IsFalse(hurt.IsTelegraphing, "nothing wound up");
            Assert.IsTrue(killed == null || killed.GetComponent<CombatHealth2D>().IsDead, "the fallen stay fallen (no farming)");
            yield return new ExitPlayMode();
        }

        /// <summary>
        /// Playtest 2026-12-03: an enemy in a hollow with the protagonist watching from the rim above leaps out (it stayed
        /// there forever: watching counted as fighting, and a hollow it was placed in was never a trap); a scripted enemy
        /// looks where it goes (the Fragmento of the meeting with Kael advanced tail first); the map never shows the black
        /// band beyond the west end of the organism and its marks can all be cleared at once; the guide skips steps the
        /// story already passed (the optional Pozo stayed on the HUD after Kael), follows the chambers instead of a
        /// straight line through rock, can be turned off, and the story route has no step without an objective.
        /// </summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Guide_FollowsTheStory_MapStartsAtItsEdge_EnemiesLeaveHollows()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssFix9_" + System.Guid.NewGuid().ToString("N"));
            int guideMode = AccessibilitySettings.GuideMode, signals = AccessibilitySettings.MapSignals;
            AccessibilitySettings.GuideMode = AccessibilitySettings.GuideAuto;
            AccessibilitySettings.MapSignals = AccessibilitySettings.SignalsAll;
            try
            {
                yield return new EnterPlayMode();
                yield return LoadGameplay();
                var director = GameplayDirector2D.Instance;
                var layout = director.Layout;

                // 1) where to go now: past steps are not offered again, and the arrow follows the caves
                var objective = StoryObjectives2D.Current(layout);
                Assert.NotNull(objective);
                Assert.AreEqual("act3.obj.clinic", objective.id, "a step the story already left behind (the Pozo) is not the objective");
                Vector2 from = new Vector2(-61f, -3.15f), goal = new Vector2(objective.x, objective.y);
                var here = StoryObjectives2D.RoomAt(layout, from);
                var there = StoryObjectives2D.RoomAt(layout, goal);
                Assert.NotNull(here); Assert.NotNull(there);
                var next = StoryObjectives2D.NextRoom(layout, here, there) ?? StoryObjectives2D.NextRoom(layout, here, there, true);
                Assert.NotNull(next, "a route through the chambers reaches the objective (open, or past a story lock)");
                Vector2 waypoint = StoryObjectives2D.Waypoint(layout, from, objective);
                Assert.Greater(Vector2.Distance(waypoint, goal), 50f, "far away, the arrow aims at the next chamber, not through the rock");
                Rect gate = next.Rect;
                gate.min -= Vector2.one * .6f; gate.max += Vector2.one * .6f;
                Assert.IsTrue(gate.Contains(waypoint) || here.Rect.Contains(waypoint), $"the waypoint {waypoint} is the doorway to {next.id}");

                float deadline = Time.realtimeSinceStartup + 8f;
                while (director.IsLocked && Time.realtimeSinceStartup < deadline)
                {
                    if (Ui.Dialogue.IsOpen) Ui.Dialogue.Skip();   // the opening words wait for a press; the arrow hides during scenes
                    yield return null;
                }
                var guide = ObjectiveGuide2D.Ensure();
                guide.Pulse(6f);
                yield return Wait(1f);
                Assert.Greater(guide.ArrowAlpha, .5f, $"the arrow shows when asked (locked {director.IsLocked}, death {director.IsDeathSequence}, "
                    + $"timeScale {Time.timeScale}, active {director.Active}, objective {StoryObjectives2D.Current(layout)?.id}, mode {AccessibilitySettings.GuideMode}, "
                    + $"guides {Object.FindObjectsByType<ObjectiveGuide2D>().Length}, at {director.Active?.transform.position})");
                AccessibilitySettings.GuideMode = AccessibilitySettings.GuideOff;
                yield return Wait(1f);
                Assert.Less(guide.ArrowAlpha, .05f, "and the option turns it off");
                AccessibilitySettings.GuideMode = AccessibilitySettings.GuideAuto;

                // 2) the map starts at the edge of the organism (no black band at the western end) and its marks clear at once
                director.Cero.TryWarpTo(from);
                yield return Wait(.4f);
                var map = Ui.Map;
                map.Open();
                yield return Wait(.5f);
                map.Zoom = .1f;
                yield return null;
                Vector2 centre = -map.Pan / map.Zoom, half = map.ViewSize * .5f / map.Zoom;
                Assert.GreaterOrEqual(centre.x - half.x, -map.MapSize.x * .5f - 1f, "the view never shows beyond the west edge of the map");
                Assert.LessOrEqual(centre.x + half.x, map.MapSize.x * .5f + 1f, "nor beyond the east edge");
                yield return CaptureScreen("guide_map_west_edge");
                var system = director.Map;
                system.ClearMarkers();
                for (int i = 0; i < 3; i++) Assert.IsTrue(system.AddMarker(new Vector2(-50f + i * 5f, 0f), 0));
                Assert.AreEqual(3, map.ClearAllMarkers(), "Supr / Y clears every mark");
                Assert.AreEqual(0, system.MarkerCount);
                map.Close();
                yield return null;

                // 3) a hollow with the protagonist watching from the rim: the enemy leaps out instead of staying forever
                Vector2 o = new Vector2(-300f, -300f);
                var blocks = new System.Collections.Generic.List<GameObject>();
                void Block(Vector2 centreAt, Vector2 size)
                {
                    var go = new GameObject("Test hollow");
                    go.transform.position = centreAt;
                    go.AddComponent<BoxCollider2D>().size = size;
                    blocks.Add(go);
                }
                Block(o + new Vector2(0f, -.25f), new Vector2(2.6f, .5f));       // floor of the hollow
                Block(o + new Vector2(-4.15f, .65f), new Vector2(5.7f, 2.3f));    // west rim (top 1.8 above the floor)
                Block(o + new Vector2(4.15f, .65f), new Vector2(5.7f, 2.3f));     // east rim
                Physics2D.SyncTransforms();
                director.Cero.GetComponent<CombatHealth2D>()?.GrantInvulnerability(60f);
                director.Cero.TryWarpTo(o + new Vector2(4.6f, 2.6f));
                var enemy = EnemyFactory2D.Spawn(WaveEnemyKind2D.CorruptedFragment, o + new Vector2(0f, .7f), 4f, 9);
                float until = Time.realtimeSinceStartup + 12f;
                while (Time.realtimeSinceStartup < until && (enemy.TrapLeaps == 0 || enemy.transform.position.y < o.y + 1.6f || enemy.GetComponent<Rigidbody2D>().linearVelocity.sqrMagnitude > .05f))
                {
                    director.Cero.TryWarpTo(o + new Vector2(4.6f, 2.4f));   // stays on the rim, watching
                    yield return null;
                }
                Assert.GreaterOrEqual(enemy.TrapLeaps, 1, "it leaps out of the hollow");
                Assert.Greater(enemy.transform.position.y, o.y + 1.6f, "and stands on the rim");
                Assert.Greater(enemy.Home.y, o.y + 1.4f, "the rim is its beat now, not the hollow");

                // 4) a scripted enemy looks where it goes (and where the scene tells it to)
                var scripted = EnemyFactory2D.Spawn(WaveEnemyKind2D.CorruptedFragment, o + new Vector2(-4f, 2.4f), 4f, 9);
                scripted.ScriptedState = EnemyState2D.Chase;
                yield return null;
                scripted.FaceTowardX(scripted.transform.position.x - 5f);
                Assert.AreEqual(-1, scripted.Facing, "it turns toward its prey");
                var scriptedBody = scripted.GetComponent<Rigidbody2D>();
                float turnBy = Time.realtimeSinceStartup + .5f;   // it turns on its own tick: give it a few frames
                do
                {
                    scriptedBody.linearVelocity = new Vector2(2.5f, 0f);
                    yield return new WaitForFixedUpdate();
                    yield return null;
                } while (scripted.Facing != 1 && Time.realtimeSinceStartup < turnBy);
                Assert.AreEqual(1, scripted.Facing, "moving right, it faces right (never advances tail first)");
                foreach (var b in blocks) Object.Destroy(b);
                yield return new ExitPlayMode();

                // 5) the whole story has a "where to go" at every step (gaps after the double jump and after the Torre)
                GameSession.StartNew(SaveSystem.DebugSlot);
                var data = LevelLayout2D.Load("SC_Act1_Prototype");
                var visited = new System.Collections.Generic.List<string>();
                for (int guard = 0; guard < 200; guard++)
                {
                    var step = StoryObjectives2D.Current(data);
                    if (step == null) break;
                    visited.Add(step.id);
                    GameSession.SetFlag(step.doneFlag);
                }
                foreach (var step in data.objectives)
                    if (step.id != "act4.obj.kael_route" && step.id != "act4.obj.cero_route")
                        Assert.Contains(step.id, visited, "the story route reaches " + step.id + " without a gap");

                // 6. the preparations of a shared door are guided one by one and in any order (the report: «una puerta
                // que se abre con Kael y Cero juntos, no sé cómo»): the valve first leaves the veil as the next step
                GameSession.StartNew(SaveSystem.DebugSlot);
                for (int guard = 0; guard < 200; guard++)
                {
                    var step = StoryObjectives2D.Current(data);
                    if (step == null || step.id == "act3.obj.samples_veil") break;
                    GameSession.SetFlag(step.doneFlag);
                }
                Assert.AreEqual("act3.obj.samples_veil", StoryObjectives2D.Current(data)?.id, "first preparation of the Foso's sphincter");
                GameSession.SetFlag("act3.valve.pressure");
                Assert.AreEqual("act3.obj.samples_veil", StoryObjectives2D.Current(data)?.id, "the valve done first: the veil is still to do");
                GameSession.SetFlag("act3.gate.sample_veil");
                var together = StoryObjectives2D.Current(data);
                Assert.AreEqual("act3.obj.samples", together?.id, "both done: now together");
                StringAssert.Contains("F / LB", together.text, "the shared step says how");
            }
            finally
            {
                AccessibilitySettings.GuideMode = guideMode;
                AccessibilitySettings.MapSignals = signals;
            }
        }
    }
}
