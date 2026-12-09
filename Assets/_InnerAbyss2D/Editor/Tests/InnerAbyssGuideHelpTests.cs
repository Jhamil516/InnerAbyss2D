using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using InnerAbyss2D.Core;
using InnerAbyss2D.Gameplay;
using InnerAbyss2D.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace InnerAbyss2D.Tests
{
    /// <summary>
    /// Guidance and help (2026-12-09): the guide arrow's route reaches every story objective from the previous one
    /// through real openings (compared with the former rule), the cyan arrow leads to a followed map mark (mouse and
    /// gamepad), the pause «GUÍA» explains what to do and every mechanic, and the first-time tips show once and are kept
    /// apart from the story flags. Report "[GUIDE]" lines also go to Logs/InnerAbyss_GuideHelp.txt; captures with
    /// INNER_ABYSS_CAPTURE_DIR.
    /// </summary>
    public sealed class InnerAbyssGuideHelpTests
    {
        private const string LogFile = "Logs/InnerAbyss_GuideHelp.txt";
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

        private static void Log(string line)
        {
            Debug.Log("[GUIDE] " + line);
            File.AppendAllText(LogFile, line + "\n");
        }

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        private static IEnumerator Press(Gamepad pad, GamepadButton button)
        {
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button));
            InputSystem.Update();
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState());
            InputSystem.Update();
            yield return null;
            yield return null;
        }

        /// <summary>Main camera plus the overlay canvases (batchmode has no Game View to grab).</summary>
        private static IEnumerator Capture(string name)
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
            var rt = new RenderTexture(1920, 1080, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            for (int i = 0; i < canvases.Length; i++) { canvases[i].renderMode = modes[i]; canvases[i].worldCamera = cams[i]; }
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Object.Destroy(rt);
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
            foreach (var f in flags) GameSession.SetFlag(f);
            GameplayDirector2D.Instance.ApplyWeaponState();
            deadline = Time.realtimeSinceStartup + 8f;
            while (GameplayDirector2D.Instance.IsLocked && Time.realtimeSinceStartup < deadline)
            {
                if (Ui.Dialogue.IsOpen) Ui.Dialogue.Skip();
                yield return null;
            }
        }

        private static readonly Collider2D[] hits = new Collider2D[8];

        /// <summary>Rock of the level (not a body, a trigger or a story gate / door that will open).</summary>
        private static bool RockAt(Vector2 p)
        {
            var filter = new ContactFilter2D();
            filter.NoFilter();
            filter.useTriggers = false;
            int n = Physics2D.OverlapPoint(p, filter, hits);
            for (int i = 0; i < n; i++)
            {
                var c = hits[i];
                if (c == null || c.isTrigger) continue;
                if (c.attachedRigidbody != null && c.attachedRigidbody.bodyType == RigidbodyType2D.Dynamic) continue;
                if (c.GetComponentInParent<AbilityGate2D>() != null || c.GetComponentInParent<FlowDoor2D>() != null) continue;   // story gates and doors open
                return true;
            }
            return false;
        }

        private static string RockNames(Vector2 p)
        {
            var names = new List<string>();
            foreach (var c in Physics2D.OverlapPointAll(p)) if (!c.isTrigger) names.Add(c.name + (c.attachedRigidbody != null ? "/" + c.attachedRigidbody.bodyType : ""));
            return string.Join(", ", names);
        }

        /// <summary>The former rule (until 2026-12-09), kept here to measure what changed.</summary>
        private static Vector2 FormerWaypoint(LevelLayout2D layout, Vector2 from, Vector2 goal)
        {
            var here = StoryObjectives2D.RoomAt(layout, from);
            var there = StoryObjectives2D.RoomAt(layout, goal);
            if (here == null || there == null || here == there) return goal;
            var next = StoryObjectives2D.NextRoom(layout, here, there) ?? StoryObjectives2D.NextRoom(layout, here, there, true);
            if (next == null) return goal;
            Rect a = here.Rect, b = next.Rect;
            float x0 = Mathf.Max(a.xMin, b.xMin - .5f), x1 = Mathf.Min(a.xMax, b.xMax + .5f);
            float y0 = Mathf.Max(a.yMin, b.yMin - .5f), y1 = Mathf.Min(a.yMax, b.yMax + .5f);
            if (x0 <= x1 && y0 <= y1) return new Vector2(Mathf.Clamp(from.x, x0, x1), Mathf.Clamp(from.y, y0, y1));
            return new Vector2(Mathf.Clamp(from.x, b.xMin, b.xMax), Mathf.Clamp(from.y, b.yMin, b.yMax));
        }

        /// <summary>The arrow points into a wall: rock 1.5 u or 2.5 u along it, though the destination is farther.</summary>
        private static bool PointsIntoRock(Vector2 from, Vector2 waypoint)
        {
            var d = waypoint - from;
            if (d.magnitude < 2.6f) return false;
            var n = d.normalized;
            return RockAt(from + n * 1.5f) || RockAt(from + n * 2.5f);
        }

        // ───────────────────────────── 1. the route to every story objective ─────────────────────────────

        [UnityTest, Timeout(600000)]
        public IEnumerator Guide_RouteReachesEveryObjectiveThroughOpenings()
        {
            File.WriteAllText(LogFile, "");
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssGuide1_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadGameplay();
            var director = GameplayDirector2D.Instance;
            var layout = director.Layout;
            var objectives = layout.objectives;
            Vector2 from = new Vector2(layout.spawn.x, layout.spawn.y);
            int unreached = 0, doorInRock = 0, newIntoRock = 0, oldIntoRock = 0, oldStraight = 0, newStraight = 0, probes = 0;
            var report = new StringBuilder();
            for (int k = 0; k < objectives.Length; k++)
            {
                var o = objectives[k];
                if (!string.IsNullOrEmpty(o.requires)) GameSession.SetFlag(o.requires);
                var goal = new Vector2(o.x, o.y);
                var goalRoom = StoryObjectives2D.RoomNear(layout, goal);
                Assert.NotNull(goalRoom, o.id + ": the objective lies in a chamber");
                Vector2 pos = from;
                bool reached = false;
                int steps = 0;
                LayoutRoom2D remembered = null;   // as the guide: the chamber it came through
                var path = new List<string>();
                for (int walk = 0; walk < 160 && steps < 40; walk++)
                {
                    Vector2 w = StoryObjectives2D.Waypoint(layout, pos, goal, ref remembered);
                    var room = remembered;
                    path.Add(room != null ? room.id : "?");
                    if (room == goalRoom || goalRoom.Rect.Contains(pos)) { reached = true; break; }
                    // both rules, read at every point of the walk
                    Vector2 old = FormerWaypoint(layout, pos, goal);
                    probes++;
                    if (PointsIntoRock(pos, w)) newIntoRock++;
                    if (PointsIntoRock(pos, old)) oldIntoRock++;
                    if ((old - goal).sqrMagnitude < .01f) oldStraight++;     // aimed straight at a destination chambers away
                    if ((w - goal).sqrMagnitude < .01f) newStraight++;
                    // a far doorway is walked to, a few units at a time, so the guide's memory of the chamber follows
                    if ((w - pos).magnitude > 5f && StoryObjectives2D.VeinAt(layout, w) == null) { pos = Vector2.MoveTowards(pos, w, 4f); continue; }
                    steps++;
                    // the mouth of a vein is a doorway: the walker rides it to its other end
                    var vein = StoryObjectives2D.VeinAt(layout, w);
                    if (vein != null) { pos = new Vector2(vein.tx, vein.ty) + Vector2.up * .2f; continue; }
                    if (w != goal && RockAt(w)) { doorInRock++; report.AppendLine($"  door in rock {o.id} at {w}: {RockNames(w)}"); }
                    // walk through the doorway: on along the way, into the next chamber
                    var dir = (w - pos).sqrMagnitude > .0001f ? (w - pos).normalized : Vector2.right;
                    Vector2 through = w + dir * 1.4f;
                    var nextRoom = StoryObjectives2D.RoomOnTheWay(layout, through, goalRoom);
                    if (room != null && room.Rect.Contains(through) && !(nextRoom != null && nextRoom != room && nextRoom.Rect.Contains(through))) nextRoom = room;
                    if (nextRoom == null || nextRoom == room)
                    {
                        // a doorway in the corner of the band: step toward the chamber the route continues into
                        var there = StoryObjectives2D.NextRoom(layout, room, goalRoom) ?? StoryObjectives2D.NextRoom(layout, room, goalRoom, true);
                        if (there == null) break;
                        through = w + (there.Rect.center - w).normalized * 1.6f;
                        if (StoryObjectives2D.RoomOnTheWay(layout, through, goalRoom) == room) through = Vector2.MoveTowards(w, there.Rect.center, 3.5f);
                    }
                    pos = through;
                }
                if (!reached) { unreached++; report.AppendLine($"  NOT REACHED {o.id}: {string.Join(">", path)}"); }
                Log($"{k:00} {o.id}: {(reached ? "reached" : "NOT reached")} in {steps} doorways");
                if (!string.IsNullOrEmpty(o.doneFlag)) GameSession.SetFlag(o.doneFlag);
                from = goal;
                if (k % 6 == 5) yield return null;
            }
            Log($"route probes {probes}: the arrow pointed into rock {oldIntoRock} times before, {newIntoRock} now; " +
                $"aimed straight at a destination chambers away {oldStraight} before, {newStraight} now");
            if (report.Length > 0) Log(report.ToString());
            Assert.AreEqual(0, unreached, "the route reaches every objective\n" + report);
            Assert.AreEqual(0, doorInRock, "every doorway the arrow aims at is open space\n" + report);
            Assert.LessOrEqual(newIntoRock, oldIntoRock, "the arrow points into a wall less often than before");
            Assert.LessOrEqual(newStraight, oldStraight);
            yield return new ExitPlayMode();
        }

        // ───────────────────────────── 2. following a map mark (the guide beyond the story) ─────────────────────────────

        [UnityTest, Timeout(300000)]
        public IEnumerator Guide_FollowsAMapMarkWithTheCyanArrow()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssGuide2_" + System.Guid.NewGuid().ToString("N"));
            int guideMode = AccessibilitySettings.GuideMode, signals = AccessibilitySettings.MapSignals;
            AccessibilitySettings.GuideMode = AccessibilitySettings.GuideAuto;
            AccessibilitySettings.MapSignals = AccessibilitySettings.SignalsAll;
            try
            {
                yield return new EnterPlayMode();
                yield return LoadGameplay(GameSession.CeroSwordFlag, SisterSwordCeremony2D.MeetingFlag, "act1.dialogue.village", "act1.npc.daren");
                var director = GameplayDirector2D.Instance;
                var map = director.Map;
                var guide = ObjectiveGuide2D.Ensure();
                var cero = director.Active;
                cero.TryWarpTo(new Vector2(52f, -3.0f));   // the Aldea del Flujo
                yield return Wait(.6f);

                // a mark far from the story objective: the start of the world (the Cámara de la Cápsula)
                Vector2 markAt = new Vector2(-61f, -3.15f);
                Assert.IsTrue(map.AddFollowedMarker(markAt), "a followed mark is placed");
                Assert.NotNull(map.FollowedMarker);
                guide.Pulse(6f);
                yield return Wait(1.2f);
                Assert.IsTrue(guide.FollowingMark, "the guide follows the mark");
                Assert.Greater(guide.MarkArrowAlpha, .5f, "the cyan arrow shows");
                Assert.Greater(Vector2.Distance(guide.MarkWaypoint, markAt), 20f, "far away it aims at the next doorway, not through the rock");
                Assert.Less(guide.MarkWaypoint.x, cero.transform.position.x, "toward the west, where the mark is");
                Assert.Greater(guide.ArrowAlpha, .5f, "the golden story arrow keeps its own destination");
                var hudLine = GameObject.Find("Followed mark");
                Assert.NotNull(hudLine);
                StringAssert.Contains("Sigues tu marca", hudLine.GetComponent<TextMeshProUGUI>().text, "the HUD names the followed mark");
                StringAssert.Contains("al oeste", hudLine.GetComponent<TextMeshProUGUI>().text);
                AccessibilitySettings.GuideMode = AccessibilitySettings.GuideAlways;
                yield return Wait(.8f);
                yield return Capture("guia_01_flechas_dorada_y_cian");

                // the map: the mark in cyan; a click on it stops following it, another follows it again
                Ui.Map.Open();
                yield return Wait(.8f);
                yield return Capture("guia_02_mapa_marca_seguida");
                var mapScreen = Ui.Map;
                mapScreen.MarkOrFollowAt(markAt, 2f);
                Assert.IsNull(map.FollowedMarker, "a click on the followed mark stops following it");
                Assert.AreEqual(1, map.MarkerCount, "the mark stays on the map");
                mapScreen.MarkOrFollowAt(markAt, 2f);
                Assert.NotNull(map.FollowedMarker, "a click again follows it");

                // the gamepad: A under the centre reticle places a new followed mark there
                var pad = InputSystem.AddDevice<Gamepad>();
                try
                {
                    yield return Press(pad, GamepadButton.South);
                    yield return Wait(.3f);
                    Assert.AreEqual(2, map.MarkerCount, "A places a mark at the reticle");
                    var followed = map.FollowedMarker;
                    Assert.NotNull(followed);
                    Assert.Greater(Vector2.Distance(new Vector2(followed.x, followed.y), markAt), 3f, "and the new one is the followed mark");
                    Assert.IsTrue(GameObject.Find("Reticle") != null && GameObject.Find("Reticle").activeInHierarchy, "the gamepad shows its reticle");
                    yield return Capture("guia_03_mapa_mando_reticula");
                    yield return Press(pad, GamepadButton.West);
                    yield return Wait(.3f);
                    Assert.AreEqual(1, map.MarkerCount, "X removes the mark under the reticle");
                }
                finally { InputSystem.RemoveDevice(pad); }
                Ui.Map.Close();
                yield return Wait(.3f);

                // reaching the mark ends the following; the mark stays
                var first = map.MarkerNear(markAt, 1f);
                Assert.NotNull(first);
                map.Follow(first);
                bool reachedEvent = false;
                guide.MarkReached += () => reachedEvent = true;
                cero.TryWarpTo(markAt + new Vector2(.8f, .2f));
                yield return Wait(1.2f);
                Assert.IsTrue(reachedEvent, "arriving announces it");
                Assert.IsNull(map.FollowedMarker, "the guide stops leading there");
                Assert.AreEqual(1, map.MarkerCount, "the mark stays on the map");
            }
            finally
            {
                AccessibilitySettings.GuideMode = guideMode;
                AccessibilitySettings.MapSignals = signals;
            }
            yield return new ExitPlayMode();
        }

        // ───────────────────────────── 3. the pause «GUÍA» ─────────────────────────────

        [UnityTest, Timeout(300000)]
        public IEnumerator Guide_PausePanelExplainsWhatToDoAndEveryMechanic()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssGuide3_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadGameplay(GameSession.CeroSwordFlag, SisterSwordCeremony2D.MeetingFlag);
            var director = GameplayDirector2D.Instance;

            // the pages read the game: powers not yet awakened stay unexplained
            Assert.IsFalse(GameSession.IsPowerUnlocked(PowerIds.CeroRupture));
            string powers = AbyssGuidePanel.Page(5);
            StringAssert.Contains("aún no despertado", powers, "a sleeping power is only named");
            StringAssert.Contains("una onda alrededor de Cero", powers, "an awakened one is explained");
            StringAssert.Contains(director.CurrentObjective, AbyssGuidePanel.Page(0), "«QUÉ HACER AHORA» is the current objective");
            StringAssert.Contains("Tab", AbyssGuidePanel.Page(1));
            StringAssert.Contains("RB", AbyssGuidePanel.Page(1), "the controls show keyboard and gamepad");

            Ui.Pause.Open();
            yield return Wait(.4f);
            Assert.NotNull(GameObject.Find("GUÍA"), "the pause has a «GUÍA» button");
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                Ui.Pause.OpenGuide();
                yield return Wait(.4f);
                var panel = Ui.Pause.GuidePanel;
                Assert.NotNull(panel);
                Assert.AreEqual(0, panel.Shown, "it opens on «QUÉ HACER AHORA»");
                yield return Capture("guia_04_pausa_que_hacer");
                // every page fits its box
                for (int i = 0; i < AbyssGuidePanel.Topics.Length; i++)
                {
                    panel.Show(i);
                    yield return null;
                    var body = panel.BodyLabel;
                    body.ForceMeshUpdate();
                    Assert.IsFalse(body.isTextOverflowing, AbyssGuidePanel.Topics[i] + ": the page fits");
                    Assert.GreaterOrEqual(body.fontSize, 16.5f, AbyssGuidePanel.Topics[i] + $": readable size ({body.fontSize:0.0})");
                    Log($"page {AbyssGuidePanel.Topics[i]}: {body.text.Length} chars at {body.fontSize:0.0} pt");
                    if (i == 1 || i == 5 || i == 6) yield return Capture("guia_05_pagina_" + (i + 1).ToString("00"));
                }
                panel.Show(0);
                EventSystem.current.SetSelectedGameObject(panel.FirstSelectable);
                yield return null;
                yield return Press(pad, GamepadButton.DpadDown);
                yield return Wait(.2f);
                Assert.AreEqual(1, panel.Shown, "the d-pad moves through the topics and the page follows");
                yield return Press(pad, GamepadButton.East);
                yield return Wait(.3f);
                Assert.IsNull(Ui.Pause.GuidePanel, "B leaves the guide");
                Assert.IsTrue(Ui.Pause.IsOpen, "back to the pause, not out of it");
                Assert.AreEqual("GUÍA", EventSystem.current.currentSelectedGameObject != null ? EventSystem.current.currentSelectedGameObject.name : null);
                yield return Press(pad, GamepadButton.East);
                yield return Wait(.3f);
                Assert.IsFalse(Ui.Pause.IsOpen, "B again closes the pause");
            }
            finally { InputSystem.RemoveDevice(pad); }
            yield return new ExitPlayMode();
        }

        // ───────────────────────────── 4. first-time tips ─────────────────────────────

        [UnityTest, Timeout(300000)]
        public IEnumerator Tips_ShowOnceAndStayOutOfTheStory()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssGuide4_" + System.Guid.NewGuid().ToString("N"));
            // an older save file without the field loads with an empty list
            var older = JsonUtility.FromJson<GameSaveData>("{\"version\":2,\"act\":1,\"flags\":[\"a\"]}");
            older.Sanitize();
            Assert.NotNull(older.tipsSeen, "older files gain an empty list");
            Assert.AreEqual(0, older.tipsSeen.Count);

            yield return new EnterPlayMode();
            yield return LoadGameplay(GameSession.CeroSwordFlag, SisterSwordCeremony2D.MeetingFlag);
            var tips = Object.FindAnyObjectByType<GuideTips2D>();
            Assert.NotNull(tips, "the director brings the tips");
            var flagsBefore = new List<string>(GameSession.Data.flags);
            float deadline = Time.realtimeSinceStartup + 50f;
            while (Time.realtimeSinceStartup < deadline && !GuideTips2D.Seen("guide")) yield return null;
            Assert.IsTrue(GuideTips2D.Seen("guide"), "after a few free seconds the first tip points to the pause «GUÍA»");
            yield return Capture("guia_06_consejo");
            CollectionAssert.AreEquivalent(flagsBefore, GameSession.Data.flags, "tips never touch the story flags");
            int seen = GameSession.Data.tipsSeen.Count;
            Assert.AreEqual(seen, new HashSet<string>(GameSession.Data.tipsSeen).Count, "each tip once");
            // kept with the game
            Assert.IsTrue(GameSession.Save("test.tips"));
            var read = SaveSystem.Read(SaveSystem.DebugSlot);
            Assert.IsNotNull(read);
            CollectionAssert.Contains(read.tipsSeen, "guide", "the tips seen are saved with the game");
            Log("tips seen: " + string.Join(", ", GameSession.Data.tipsSeen));
            yield return new ExitPlayMode();
        }
    }
}
