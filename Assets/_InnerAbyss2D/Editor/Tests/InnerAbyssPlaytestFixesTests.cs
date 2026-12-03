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
            map.Zoom = 3f;
            yield return null;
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
    }
}
