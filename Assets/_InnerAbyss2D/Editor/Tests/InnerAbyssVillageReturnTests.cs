using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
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
    /// Acto III · the return to the Aldea del Flujo (GDD v4 §2.4 and §6, 2026-12-07). After the healing disaster (C24) and
    /// the aftermath walk (scene 22), the green flow runs down a vein of the Calle del Eco to the village: Luma is ill,
    /// Daren stands guard over the others, the east of the village has gone dim. The same two inhabitants of the Act I
    /// (no second Luma or Daren), one scene that never repeats and survives save / load, the way back by the same vein,
    /// and the exit conversation of scene 23 waits for it. The decision D2 stays in the Act IV.
    /// </summary>
    public sealed class InnerAbyssVillageReturnTests
    {
        private const float FV = -3.15f, F22 = 31.8f, F24 = 25.8f, F25 = 37.8f;
        private const string Disaster = "A3_HealingAttemptDisasterComplete";
        private const string SceneFlag = "A3_VillageReturnSeen";
        private static AbyssUiRoot Ui => Object.FindAnyObjectByType<AbyssUiRoot>();
        private static GameplayDirector2D director;

        // ------------------------------------------------------------------ captures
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

        /// <summary>The Game View as the player sees it: the overlay canvases (dialogue box, HUD) rendered into the shot.</summary>
        private static void CaptureWithUi(string name)
        {
            var cam = Camera.main;
            if (cam == null) return;
            var changed = new List<Canvas>();
            foreach (var c in Object.FindObjectsByType<Canvas>())
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay && c.gameObject.activeInHierarchy)
                {
                    c.renderMode = RenderMode.ScreenSpaceCamera;
                    c.worldCamera = cam;
                    c.planeDistance = 1f;
                    c.sortingLayerName = "UI";
                    changed.Add(c);
                }
            Canvas.ForceUpdateCanvases();
            Capture(name);
            foreach (var c in changed) c.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        private static void CaptureView(string name, Vector2 center, float size, bool withUi = false)
        {
            var cam = Camera.main;
            if (cam == null) return;
            var p = cam.transform.position;
            float s = cam.orthographicSize;
            cam.transform.position = new Vector3(center.x, center.y, p.z);
            cam.orthographicSize = size;
            if (withUi) CaptureWithUi(name);
            else Capture(name);
            cam.transform.position = p;
            cam.orthographicSize = s;
        }

        // ------------------------------------------------------------------ time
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

        /// <summary>Waits without touching an open conversation.</summary>
        private static IEnumerator Hold(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        private static IEnumerator WaitFor(System.Func<bool> condition, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end && !condition())
            {
                var ui = Ui;
                if (ui != null && ui.Dialogue.IsOpen) ui.Dialogue.Skip();
                yield return null;
            }
        }

        private static IEnumerator Visit(Vector2 at, string capture, float settle = 1.2f)
        {
            director.Active.TryWarpTo(at);
            (director.Active == director.Cero ? director.Kael : director.Cero).TryWarpTo(at + new Vector2(-1.1f, 0f));
            yield return Wait(settle);
            if (capture != null) Capture(capture);
        }

        // ------------------------------------------------------------------ the conversation, line by line (as E would)
        private static readonly FieldInfo LinesField = typeof(AbyssDialogueBox).GetField("lines", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo IndexField = typeof(AbyssDialogueBox).GetField("index", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly MethodInfo ShowLineMethod = typeof(AbyssDialogueBox).GetMethod("ShowLine", BindingFlags.NonPublic | BindingFlags.Instance);

        private static DialogueLine2D CurrentLine()
        {
            var box = Ui.Dialogue;
            if (!box.IsOpen) return null;
            var lines = LinesField.GetValue(box) as DialogueLine2D[];
            int index = (int)IndexField.GetValue(box);
            return lines != null && index < lines.Length ? lines[index] : null;
        }

        private static void NextLine()
        {
            var box = Ui.Dialogue;
            var lines = LinesField.GetValue(box) as DialogueLine2D[];
            int index = (int)IndexField.GetValue(box) + 1;
            if (lines == null || index >= lines.Length) { box.Skip(); return; }
            IndexField.SetValue(box, index);
            ShowLineMethod.Invoke(box, null);
        }

        // ------------------------------------------------------------------ the world
        private static void Flags()
        {
            foreach (var f in new[] { GameSession.CeroSwordFlag, SisterSwordCeremony2D.MeetingFlag, "act1.boss.crimson_sentinel", "act1.complete",
                                      "act1.npc.luma", "act1.npc.daren", "act1.npc.orven", "act1.conduits.flow_restored",
                                      "act2.entered", "act2.mirador", "ability.double_jump", "act2.synchrony_solved", Synchrony2D.UnlockFlag,
                                      "act2.boss.spore_mother", "act2.boss_defeated", "act2.choice.regenerate", "act2.complete",
                                      "A3_ArrivalSeen", "A3_CityEntryAuthorized", "A3_CityHubVisited",
                                      "A3_ClinicVisited", "A3_LabEntranceOpen", "A3_ArchiveFragmentsRead", "ability.triple_jump", "CeroTripleJumpUnlocked",
                                      "act3.gate.threshold", "A3_ThreeSealsOpen", "A3_PreBossTalkSeen", ThresholdGuardianBoss2D.DefaultId,
                                      "A3_GuardianDefeated", "A3_OriginRevealed", "A3_AfterTruthDialogue" })
                GameSession.SetFlag(f);
            GameSession.UnlockPower(PowerIds.CeroInfiltration);
            GameSession.UnlockPower(PowerIds.KaelPurifyingCut);
        }

        private static IEnumerator LoadScene(bool newSession, params string[] extra)
        {
            if (newSession)
            {
                GameSession.StartNew(SaveSystem.DebugSlot);
                Flags();
                foreach (var f in extra) GameSession.SetFlag(f);
            }
            var previous = GameplayDirector2D.Instance;
            var load = SceneManager.LoadSceneAsync("SC_Act1_Prototype");
            while (!load.isDone) yield return null;
            float deadline = Time.realtimeSinceStartup + 15f;
            while (Time.realtimeSinceStartup < deadline && (GameplayDirector2D.Instance == null || GameplayDirector2D.Instance == previous || Ui == null))
                yield return null;
            yield return null;
            PrologueCinematic2D.Skip();
            yield return Wait(.5f);
            director = GameplayDirector2D.Instance;
            director.ApplyWeaponState();
            director.Cero.GetComponent<CombatHealth2D>().GrantInvulnerability(900f);
            director.Kael.GetComponent<CombatHealth2D>().GrantInvulnerability(900f);
            director.Switcher.SetActiveCharacter(director.Cero);
            yield return Wait(.4f);
        }

        private static List<NpcSpeaker2D> Villagers(string name)
        {
            var list = new List<NpcSpeaker2D>();
            foreach (var npc in Object.FindObjectsByType<NpcSpeaker2D>())
                if (npc.NpcName == name) list.Add(npc);
            return list;
        }

        private static NpcSpeaker2D Single(string name)
        {
            var list = Villagers(name);
            Assert.AreEqual(1, list.Count, $"exactly one {name} in the world");
            return list[0];
        }

        private static VeinConduit2D Vein(string flag)
        {
            foreach (var v in Object.FindObjectsByType<VeinConduit2D>()) if (v.Flag == flag) return v;
            return null;   // only active (shown) mouths are found
        }

        /// <summary>Village decor of the disaster flag: (stricken pieces on screen, clean pieces on screen).</summary>
        private static (int stricken, int clean) VillageDecor()
        {
            int stricken = 0, clean = 0;
            foreach (var p in Object.FindObjectsByType<FlagPresence2D>())
            {
                if (p.transform.childCount == 0) continue;
                var c = p.transform.GetChild(0);
                Vector2 at = c.position;
                if (at.x < 45f || at.x > 62f || at.y < -6f || at.y > 9f || !c.gameObject.activeInHierarchy) continue;
                if (p.RequiresFlag == Disaster) stricken++;
                else if (p.HideFlag == Disaster) clean++;
            }
            return (stricken, clean);
        }

        private static string Objective() => StoryObjectives2D.Current(director.Layout)?.id;

        private static void AssertNoD2()
        {
            Assert.IsFalse(FinalRoute2D.Committed, "the decision D2 belongs to the Act IV");
            Assert.IsFalse(GameSession.HasFlag("act4.snapshot.d2"));
            Assert.IsFalse(GameSession.HasFlag("Act4Entered"));
        }

        // ================================================================== the whole return, before and after
        [UnityTest, Timeout(720000)]
        public IEnumerator Village_ReturnAfterTheHealingDisaster()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssVillage_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadScene(true);

            // 1–2 · the village before the disaster: the Act I village, Luma healthy, Daren at his post, no vein, no scene
            var luma = Single("Luma");
            var daren = Single("Daren");
            var lumaBefore = luma;
            var darenBefore = daren;
            Assert.NotNull(luma.Rig, "Luma articulated");
            Assert.NotNull(daren.Rig, "Daren articulated");
            Assert.IsFalse(luma.InStoryState || luma.Rig.Ill, "Luma healthy before the disaster");
            Assert.IsFalse(daren.InStoryState || daren.Rig.Protective, "Daren at his usual post");
            yield return Visit(new Vector2(54.4f, FV + .1f), "aldea_antes", 1.4f);
            var decor = VillageDecor();
            Debug.Log($"[Village] decor before: stricken {decor.stricken}, clean {decor.clean}");
            Assert.AreEqual(0, decor.stricken, "no deterioration before the disaster");
            Assert.Greater(decor.clean, 5, "the warm village");
            Assert.IsNull(Vein("act3.conduit.village"), "no vein to the village before the aftermath");
            Assert.IsNull(Vein("act3.conduit.village_back"), "no vein mouth in the village");
            yield return Visit(new Vector2(58.4f, FV + .1f), null, 1.6f);
            Assert.IsFalse(GameSession.HasFlag(SceneFlag), "7 · the scene never plays before the disaster");
            Assert.IsFalse(director.IsLocked);
            CaptureView("aldea_antes_luma_daren", new Vector2(54.6f, -1.6f), 3.2f);

            // 3 · the disaster (the real scene of C24, as in the C23 test)
            yield return Visit(new Vector2(600.4f, 47.9f), null, .3f);
            yield return WaitFor(() => GameSession.HasFlag("A3_WitheredGardensSeen"), 4f);
            yield return WaitFor(() => !director.IsLocked, 5f);
            var attempt = Object.FindAnyObjectByType<HealingAttempt2D>();
            director.Cero.TryWarpTo(new Vector2(607.0f, F24 + .1f));
            director.Kael.TryWarpTo(new Vector2(605.6f, F24 + .1f));
            yield return WaitFor(() => attempt.Playing, 3f);
            Assert.IsTrue(attempt.Playing, "the healing attempt starts");
            for (float end = Time.realtimeSinceStartup + 60f; attempt.Playing && Time.realtimeSinceStartup < end;)
            {
                var ui = Ui;
                if (ui != null && ui.Dialogue.IsOpen) ui.Dialogue.Skip();
                yield return null;
            }
            Assert.IsTrue(GameSession.HasFlag(Disaster), "the disaster happened");
            yield return WaitFor(() => !director.IsLocked, 6f);
            Assert.AreEqual("act3.obj.aftermath", Objective(), "first the evacuees (scene 22)");

            // 4 · scene 22 in the Calle del Eco; then the objective points to the vein
            yield return Visit(new Vector2(588.2f, F22 + .1f), null, .3f);
            yield return WaitFor(() => GameSession.HasFlag("A3_CityAftermathSeen") && !director.IsLocked, 12f);
            Assert.IsTrue(GameSession.HasFlag("A3_CityAftermathSeen"));
            Assert.AreEqual("act3.obj.village_vein", Objective(), "5 · the objective of the return");
            VeinConduit2D vein = null;
            yield return WaitFor(() => (vein = Vein("act3.conduit.village")) != null, 2f);
            Assert.NotNull(vein, "6 · the vein of the Calle del Eco");
            // the exit talk of scene 23 waits for the village (no skipping the consequence)
            yield return Visit(new Vector2(631.6f, F25 + .1f), "c25_espera_la_aldea", 2.0f);
            Assert.IsFalse(GameSession.HasFlag("A3_ExitConversationSeen"), "scene 23 waits for the village");
            Assert.IsFalse(director.IsLocked);
            Assert.AreEqual("act3.obj.village_vein", Objective());
            yield return Visit(new Vector2(593.0f, F22 + .1f), "c22_vena_aldea", 1.0f);

            // 6 · the route: both arrive together by the vein
            vein.Interact(director.Active);
            yield return WaitFor(() => GameSession.HasFlag("act3.conduit.village") && !director.IsLocked, 4f);
            yield return Hold(.4f);
            Vector2 c = director.Cero.transform.position, k = director.Kael.transform.position;
            Debug.Log($"[Village] arrival cero {c} kael {k}");
            Assert.Less(Vector2.Distance(c, new Vector2(59.7f, FV)), 2.5f, "Cero in the village");
            Assert.Less(Vector2.Distance(k, new Vector2(59.7f, FV)), 2.5f, "Kael in the village");
            Assert.AreEqual("act3.obj.village", Objective());
            Assert.IsFalse(GameSession.HasFlag(SceneFlag), "the scene waits for a step into the village");

            // 3 (after) · the same Luma and Daren, now ill and on guard
            Assert.AreSame(lumaBefore, Single("Luma"), "the same Luma");
            Assert.AreSame(darenBefore, Single("Daren"), "the same Daren");
            Assert.IsTrue(luma.InStoryState && luma.Rig.Ill, "8 · Luma ill");
            Assert.IsTrue(daren.InStoryState && daren.Rig.Protective && daren.HoldsPost, "9 · Daren protecting");
            decor = VillageDecor();
            Debug.Log($"[Village] decor after: stricken {decor.stricken}, clean {decor.clean}");
            Assert.Greater(decor.stricken, 5, "the stricken east of the village");
            Assert.AreEqual(0, decor.clean, "the clean versions of the stricken pieces are gone");
            Capture("aldea_despues_llegada");

            // 7 · the scene: the camera frames the village, then the conversation (captured line by line)
            director.Active.TryWarpTo(new Vector2(58.4f, FV + .1f));
            yield return Hold(2.6f);
            Assert.IsTrue(GameSession.HasFlag(SceneFlag), "the scene starts on the step into the village");
            Assert.IsTrue(director.IsLocked, "a scene, control locked");
            Capture("aldea_escena_encuadre");
            float open = Time.realtimeSinceStartup + 6f;
            while (!Ui.Dialogue.IsOpen && Time.realtimeSinceStartup < open) yield return null;
            Assert.IsTrue(Ui.Dialogue.IsOpen, "10 · the conversation");
            var speakers = new List<string>();
            var texts = new List<string>();
            bool lumaShot = false, darenShot = false, ceroShot = false;
            for (int guard = 0; guard < 40 && Ui.Dialogue.IsOpen; guard++)
            {
                var line = CurrentLine();
                if (line == null) break;
                speakers.Add(line.speaker);
                texts.Add(line.text);
                yield return Hold(.9f);
                if (guard == 0) CaptureWithUi("aldea_conversacion_cero_kael");
                if (!lumaShot && line.speaker == "Luma")
                {
                    lumaShot = true;
                    CaptureView("aldea_luma_enferma", (Vector2)luma.transform.position + new Vector2(0f, .55f), 1.1f);
                    CaptureView("aldea_luma_enferma_dialogo", (Vector2)luma.transform.position + new Vector2(.8f, .2f), 2.0f, true);
                }
                if (!darenShot && line.text.StartsWith("Me quedo"))
                {
                    darenShot = true;
                    CaptureView("aldea_daren_protege", (Vector2)daren.transform.position + new Vector2(-.6f, .8f), 1.7f);
                }
                if (!ceroShot && line.speaker == "Cero" && line.text.StartsWith("Lo siento"))
                {
                    ceroShot = true;
                    CaptureWithUi("aldea_cero_culpa");
                }
                NextLine();
                yield return null;
            }
            yield return WaitFor(() => !director.IsLocked, 8f);
            Debug.Log("[Village] scene: " + string.Join(" | ", texts));
            Assert.IsTrue(lumaShot && darenShot && ceroShot, "every key line was shown");
            foreach (var who in new[] { "Luma", "Daren", "Cero", "Kael" }) Assert.Contains(who, speakers, who + " speaks in the scene");
            Assert.IsFalse(texts.Contains("Hay un lugar donde todavía podríamos detenerlo: el Santuario del Pulso."), "scene 23 is not repeated here");
            Assert.IsTrue(texts.Exists(t => t.Contains("Santuario del Pulso")), "the need to go on to the Santuario del Pulso");
            AssertNoD2();
            yield return Hold(.6f);
            Capture("aldea_despues_escena");

            // 8 · Luma ill: the wilted pieces, no hops (the slow breath of the rig)
            Assert.IsTrue(luma.Rig.IsShown("Head_Ill") && luma.Rig.IsShown("Mantle_Wilted") && luma.Rig.IsShown("Antenna_L_Droop"), "the wilted Luma");
            // 9 · Daren holds his post facing the east vein even with nobody beside him
            yield return Visit(new Vector2(48.8f, FV + .1f), null, .5f);
            var lumaBody = luma.transform.Find("Body");
            float x0 = daren.transform.position.x, xMin = x0, xMax = x0, yMin = 9f, yMax = -9f;
            for (float end = Time.realtimeSinceStartup + 2.5f; Time.realtimeSinceStartup < end;)
            {
                float x = daren.transform.position.x;
                xMin = Mathf.Min(xMin, x); xMax = Mathf.Max(xMax, x);
                if (lumaBody != null) { yMin = Mathf.Min(yMin, lumaBody.localPosition.y); yMax = Mathf.Max(yMax, lumaBody.localPosition.y); }
                yield return null;
            }
            Debug.Log($"[Village] Daren x {xMin:0.00}..{xMax:0.00}, Luma body y {yMin:0.000}..{yMax:0.000}");
            Assert.Less(xMax - xMin, .05f, "Daren stands guard (no pacing)");
            Assert.AreEqual(56.8f, x0, .05f, "at his post between the vein and the others");
            Assert.Greater(daren.transform.Find("Body").localScale.x, 0f, "facing the east vein");
            if (lumaBody != null) Assert.Less(yMax - yMin, .02f, "Luma does not hop");

            // 11 · no repeat: through the trigger again
            yield return Visit(new Vector2(58.4f, FV + .1f), null, 2.0f);
            Assert.IsFalse(director.IsLocked || Ui.Dialogue.IsOpen, "the scene never repeats");

            // 10 · their own words afterwards (once), then the short line
            luma.Interact(director.Active);
            yield return Hold(.8f);
            Assert.IsTrue(Ui.Dialogue.IsOpen);
            Assert.AreEqual("Luma", CurrentLine().speaker);
            StringAssert.StartsWith("Daren no me deja", CurrentLine().text);
            CaptureView("aldea_luma_habla", (Vector2)luma.transform.position + new Vector2(.8f, .2f), 2.0f, true);
            yield return WaitFor(() => !director.IsLocked, 4f);
            Assert.IsTrue(GameSession.HasFlag("act1.npc.luma.after"));
            yield return Hold(.3f);
            luma.Interact(director.Active);
            yield return Hold(.4f);
            StringAssert.StartsWith("Estoy bien", CurrentLine().text);
            yield return WaitFor(() => !director.IsLocked, 4f);
            yield return Visit(new Vector2(55.4f, FV + .1f), null, .4f);
            daren.Interact(director.Active);
            yield return Hold(.8f);
            StringAssert.StartsWith("Vigilo la vena", CurrentLine().text);
            CaptureView("aldea_daren_habla", (Vector2)daren.transform.position + new Vector2(-.6f, .4f), 2.0f, true);
            yield return WaitFor(() => !director.IsLocked, 4f);
            Assert.IsTrue(GameSession.HasFlag("act1.npc.daren.after"));

            // 15 · cooperation: switching still works in the village
            director.Switcher.SetActiveCharacter(director.Kael);
            yield return Hold(.3f);
            Assert.AreEqual(director.Kael, director.Active, "Kael can be played in the village");
            director.Switcher.SetActiveCharacter(director.Cero);
            yield return Hold(.3f);

            // 13 · save and load: the autosave of the scene (written when it ended) brings the same state back
            Assert.IsTrue(GameSession.Load(SaveSystem.DebugSlot), "the autosave of the scene loads");
            Assert.IsTrue(GameSession.HasFlag(SceneFlag) && GameSession.HasFlag("act3.conduit.village"), "the scene and the vein are saved");
            yield return LoadScene(false);
            luma = Single("Luma");
            daren = Single("Daren");
            Assert.IsTrue(luma.Rig.Ill, "13 · Luma still ill after loading");
            Assert.IsTrue(daren.Rig.Protective, "13 · Daren still on guard after loading");
            Assert.AreEqual(1, Villagers("Orven").Count);
            decor = VillageDecor();
            Assert.Greater(decor.stricken, 5, "the stricken village is saved");
            yield return Visit(new Vector2(58.4f, FV + .1f), "aldea_despues_carga", 2.0f);
            Assert.IsFalse(director.IsLocked || Ui.Dialogue.IsOpen, "11 · the scene never replays after loading");
            Assert.AreEqual("act3.obj.village_back", Objective());

            // 16 · the way back, then the end of the act: the path to the Act IV is the usual one
            var back = Vein("act3.conduit.village_back");
            Assert.NotNull(back, "the vein mouth in the village");
            yield return Visit(new Vector2(60.6f, FV + .1f), "aldea_vena_regreso", .8f);
            back.Interact(director.Active);
            yield return WaitFor(() => GameSession.HasFlag("act3.conduit.village_back") && !director.IsLocked, 4f);
            yield return Hold(.4f);
            Assert.Greater(director.Cero.transform.position.x, 585f, "back in the Calle del Eco");
            Assert.Greater(director.Kael.transform.position.x, 585f, "both of them");
            Assert.AreEqual("act3.obj.exit", Objective());
            yield return Visit(new Vector2(631.6f, F25 + .1f), null, .3f);
            yield return WaitFor(() => GameSession.HasFlag("A3_ExitConversationSeen") && !director.IsLocked, 12f);
            Assert.IsTrue(GameSession.HasFlag("A3_ExitConversationSeen"), "scene 23 after the village");
            director.Cero.TryWarpTo(new Vector2(645.0f, F25 + .1f));
            director.Kael.TryWarpTo(new Vector2(643.8f, F25 + .1f));
            yield return WaitFor(() => GameSession.HasFlag("Act3Completed") && !director.IsLocked, 14f);
            Assert.IsTrue(GameSession.HasFlag("Act3Completed"), "scene 24 · the act closes");
            FlowDoor2D pulse = null;
            foreach (var d in Object.FindObjectsByType<FlowDoor2D>()) if (d.Id == "act4.door.pulse") pulse = d;
            yield return WaitFor(() => pulse != null && pulse.IsOpen, 3f);
            Assert.IsTrue(pulse.IsOpen, "the door to the Santuario del Pulso");
            Assert.AreEqual("act4.obj.sanctuary", Objective());
            Assert.IsFalse(FinalRoute2D.Committed, "17 · no D2 yet");
            Assert.IsFalse(GameSession.HasFlag("act4.snapshot.d2"));
            yield return new ExitPlayMode();
        }

        // ================================================================== saves from before this correction
        [UnityTest, Timeout(300000)]
        public IEnumerator Village_OldSavesAreNeverBlocked()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssVillageOld_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();

            // a save between scene 22 and scene 23 (the exit talk never heard): the vein and the village are next
            yield return LoadScene(true, Disaster, "A3_WitheredGardensSeen", "A3_CityAftermathSeen");
            Assert.AreEqual("act3.obj.village_vein", Objective(), "the return is the next step");
            Assert.NotNull(Vein("act3.conduit.village"), "the vein is there");
            Assert.IsTrue(Single("Luma").Rig.Ill && Single("Daren").Rig.Protective);
            yield return Visit(new Vector2(631.6f, F25 + .1f), null, 1.5f);
            Assert.IsFalse(GameSession.HasFlag("A3_ExitConversationSeen"));
            AssertNoD2();

            // a save already past the end of the act: no objective sends the player back, the act IV goes on
            yield return LoadScene(true, Disaster, "A3_WitheredGardensSeen", "A3_CityAftermathSeen", "A3_ExitConversationSeen", "Act3Completed");
            string objective = Objective();
            Assert.IsFalse(objective != null && objective.StartsWith("act3.obj.village"), "an old save past the act is not sent back: " + objective);
            Assert.AreEqual("act4.obj.sanctuary", objective);
            FlowDoor2D pulse = null;
            foreach (var d in Object.FindObjectsByType<FlowDoor2D>()) if (d.Id == "act4.door.pulse") pulse = d;
            yield return WaitFor(() => pulse != null && pulse.IsOpen, 3f);
            Assert.IsTrue(pulse.IsOpen, "the way to the Act IV stays open");
            Assert.NotNull(Vein("act3.conduit.village"), "the village can still be visited before the Act IV");
            Assert.IsTrue(Single("Luma").Rig.Ill, "and Luma is ill there");
            // once inside the Act IV the vein closes behind (no way back to the village scene during the final act)
            GameSession.SetFlag("Act4Entered");
            yield return Hold(.6f);
            Assert.IsNull(Vein("act3.conduit.village"), "the vein closes with the Act IV");
            yield return new ExitPlayMode();
        }
    }
}
