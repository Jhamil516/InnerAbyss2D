using System.Collections;
using System.Collections.Generic;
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
    /// The articulated inhabitants (Codex's NPC_Redesign pieces, NpcRig2D): the four villagers with their own poses,
    /// expressions and states, and the 23 people of the Ciudad de Carne dressed by role — with Game View captures.
    /// </summary>
    public sealed class InnerAbyssNpcRigTests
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

        /// <summary>Waits real time; conversations stay open unless <paramref name="skipDialogue"/>.</summary>
        private static IEnumerator Hold(float seconds, bool skipDialogue = false)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                var ui = Ui;
                if (skipDialogue && ui != null && ui.Dialogue.IsOpen) ui.Dialogue.Skip();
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

        private static void CaptureWithUi(string name)
        {
            var cam = Camera.main;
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

        private static readonly string[] StoryFlags =
        {
            GameSession.CeroSwordFlag, SisterSwordCeremony2D.MeetingFlag, "act1.boss.crimson_sentinel", "act1.complete", "act2.entered", "act2.mirador",
            "ability.double_jump", "act2.synchrony_solved", Synchrony2D.UnlockFlag, "act2.boss.spore_mother", "act2.boss_defeated",
            "act2.choice.regenerate", "act2.complete", "A3_ArrivalSeen", "A3_CityEntryAuthorized", "A3_CityHubVisited"
        };

        private static IEnumerator LoadGame(bool newSession, params string[] extra)
        {
            if (newSession) GameSession.StartNew(SaveSystem.DebugSlot);
            var previous = GameplayDirector2D.Instance;
            var load = SceneManager.LoadSceneAsync("SC_Act1_Prototype");
            while (!load.isDone) yield return null;
            float deadline = Time.realtimeSinceStartup + 15f;
            while (Time.realtimeSinceStartup < deadline && (GameplayDirector2D.Instance == null || GameplayDirector2D.Instance == previous || Ui == null))
                yield return null;
            yield return null;
            PrologueCinematic2D.Skip();
            yield return Hold(.4f, true);
            if (newSession)
            {
                foreach (var f in StoryFlags) GameSession.SetFlag(f);
                foreach (var f in extra) GameSession.SetFlag(f);
                GameSession.UnlockPower(PowerIds.CeroInfiltration);
                GameSession.UnlockPower(PowerIds.KaelPurifyingCut);
                GameplayDirector2D.Instance.ApplyWeaponState();
            }
        }

        private static NpcSpeaker2D Npc(string name)
        {
            foreach (var n in Object.FindObjectsByType<NpcSpeaker2D>()) if (n.NpcName == name) return n;
            return null;
        }

        private static NpcSpeaker2D NpcAt(string name, float x)
        {
            NpcSpeaker2D best = null;
            foreach (var n in Object.FindObjectsByType<NpcSpeaker2D>(FindObjectsInactive.Include))
                if (n.NpcName == name && (best == null || Mathf.Abs(n.transform.position.x - x) < Mathf.Abs(best.transform.position.x - x))) best = n;
            return best;
        }

        private static Bounds BoundsOf(NpcSpeaker2D npc)
        {
            var b = new Bounds(npc.transform.position, Vector3.zero);
            bool first = true;
            foreach (var r in npc.Rig.GetComponentsInChildren<SpriteRenderer>())
            {
                if (r.color.a < .5f || r.name == "glow_soft") continue;
                if (first) { b = r.bounds; first = false; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        private static IEnumerator Say(string speaker, string text)
        {
            var ui = Ui;
            if (ui.Dialogue.IsOpen) ui.Dialogue.Skip();
            GameplayDirector2D.Instance.PlayDialogue(new[] { new DialogueLine2D { speaker = speaker, text = text } });
            yield return Hold(1.3f);
        }

        private static float TickCost(IList<NpcRig2D> rigs)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 400; i++)
                foreach (var r in rigs) r.Tick(1f / 60f);
            sw.Stop();
            return (float)sw.Elapsed.TotalMilliseconds / 400f;
        }

        // ================================================================== Stage 1: the Aldea del Flujo
        [UnityTest, Timeout(300000)]
        public IEnumerator Npc_VillageArticulatedRigs()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssNpcVillage_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadGame(true);
            var director = GameplayDirector2D.Instance;
            var cero = director.Cero;
            cero.GetComponent<CombatHealth2D>().GrantInvulnerability(300f);
            const float Floor = -3.15f;

            // 1. the four are articulated rigs (not the warped illustration), every piece has its art
            var expected = new Dictionary<string, int> { { "Luma", 16 }, { "Daren", 14 }, { "Sira", 12 }, { "Orven", 13 } };
            var rigs = new List<NpcRig2D>();
            foreach (var kv in expected)
            {
                var npc = Npc(kv.Key);
                Assert.NotNull(npc, kv.Key);
                Assert.IsTrue(npc.IsArticulated, kv.Key + " articulated");
                Assert.NotNull(npc.Rig, kv.Key + " uses the Codex rig (not the warp fallback)");
                Assert.AreEqual(kv.Value, npc.Rig.PieceCount, kv.Key + " pieces");
                foreach (var r in npc.Rig.GetComponentsInChildren<SpriteRenderer>(true))
                    if (r.name != "glow_soft") Assert.NotNull(r.sprite, kv.Key + "/" + r.name + " has its sprite");
                Assert.NotNull(AbyssDialogueBox.NpcPortrait(kv.Key), kv.Key + " keeps a portrait");
                rigs.Add(npc.Rig);
            }
            var luma = Npc("Luma");
            var daren = Npc("Daren");
            var sira = Npc("Sira");
            var orven = Npc("Orven");
            // 2. the illness of Luma and Daren's shielding exist but are off in the story as it is (Act I untouched)
            Assert.IsFalse(luma.Rig.Ill, "Luma is healthy: the illness is never turned on by the Act I");
            Assert.IsFalse(daren.Rig.Protective);
            Assert.IsFalse(luma.Rig.HoldsFlower, "no flower before Cero brings it");

            // 3. near the village: idle life, standing on the floor
            cero.TryWarpTo(new Vector2(54.6f, Floor + .1f));
            yield return Hold(2f, true);
            foreach (var npc in new[] { daren, orven })
            {
                var b = BoundsOf(npc);
                Assert.Less(Mathf.Abs(b.min.y - npc.transform.position.y), .14f, npc.NpcName + " stands on the floor | " + b.min.y + " vs " + npc.transform.position.y);
            }
            // 4. the pieces move on their own (antennae, cape, veils, cloak)
            var watch = new[] { (luma, "Antenna_L"), (luma, "Front_Petal"), (orven, "Cloak_L"), (orven, "Antenna_R"), (sira, "Veil_L"), (sira, "Veil_R") };
            var a0 = new float[watch.Length];
            for (int i = 0; i < watch.Length; i++) a0[i] = watch[i].Item1.Rig.BoneAngle(watch[i].Item2);
            yield return Hold(.7f, true);
            for (int i = 0; i < watch.Length; i++)
                Assert.Greater(Mathf.Abs(watch[i].Item1.Rig.BoneAngle(watch[i].Item2) - a0[i]), .05f, watch[i].Item1.NpcName + " " + watch[i].Item2 + " moves");

            // 5. Sira floats; her three veils never move in step
            float lift0 = sira.Rig.transform.localPosition.y;
            var veilL = new List<float>();
            var veilR = new List<float>();
            var veilM = new List<float>();
            float lo = 9f, hi = -9f;
            for (int i = 0; i < 40; i++)
            {
                lo = Mathf.Min(lo, sira.Rig.transform.localPosition.y);
                hi = Mathf.Max(hi, sira.Rig.transform.localPosition.y);
                veilL.Add(sira.Rig.BoneAngle("Veil_L"));
                veilM.Add(sira.Rig.BoneAngle("Veil_Mid"));
                veilR.Add(sira.Rig.BoneAngle("Veil_R"));
                yield return Hold(.05f, true);
            }
            Assert.Greater(lo, .05f, "Sira floats above her post");
            Assert.Greater(hi - lo, .03f, "her float rises and falls");
            float same = 0f;
            for (int i = 0; i < veilL.Count; i++) same += Mathf.Abs(veilL[i] - veilR[i]) + Mathf.Abs(veilL[i] - veilM[i]);
            Assert.Greater(same / veilL.Count, 1f, "the veils lag each other (asymmetric)");

            // captures: each one and the four together (in the light of the village)
            CaptureView("npc_village_four", new Vector2(54.0f, -.4f), 4.4f);
            CaptureView("npc_luma", (Vector2)luma.transform.position + new Vector2(0f, .55f), 1.0f);
            CaptureView("npc_orven", (Vector2)orven.transform.position + new Vector2(0f, .8f), 1.25f);
            CaptureView("npc_sira_floating", (Vector2)sira.transform.position + new Vector2(0f, .95f), 1.35f);

            // 6. a conversation: Luma's own lines bring her expression to the portrait and her body (neutral by default)
            luma.Interact(cero);
            yield return Hold(1.2f);
            Assert.IsTrue(Ui.Dialogue.IsOpen);
            Assert.AreEqual("Npcs/Luma/expressions/Joy", Ui.Dialogue.CurrentPortrait != null ? Ui.Dialogue.CurrentPortrait.name : null, "joy on her first line");
            Assert.AreEqual(NpcRig2D.Emotion.Joy, luma.Rig.CurrentEmotion);
            Assert.IsTrue(luma.Rig.Speaking, "she talks (head and hands)");
            Assert.AreSame(luma, NpcSpeaker2D.Speaking);
            CaptureView("npc_luma_talking", (Vector2)luma.transform.position + new Vector2(.6f, .1f), 1.7f, true);
            Ui.Dialogue.Skip();
            yield return Hold(.3f);
            Assert.IsNull(NpcSpeaker2D.Speaking, "the conversation is over");
            Assert.IsTrue(GameSession.HasFlag("act1.npc.luma"), "the talk sets its flag as before");
            yield return Say("Luma", "…");
            Assert.AreEqual("Npcs/Luma/expressions/Neutral", Ui.Dialogue.CurrentPortrait.name, "a line outside the table: neutral face");
            yield return Say("Luma", "En el Puente de Venas crece una flor lumen que nunca he podido alcanzar.");
            Assert.AreEqual("Npcs/Luma/expressions/Sadness", Ui.Dialogue.CurrentPortrait.name);
            Assert.Less(luma.Rig.BonePosture("Head"), -5f, "sadness lowers her head | " + luma.Rig.BonePosture("Head"));
            yield return Say("Luma", "¡Qué nombre tan raro!");
            Assert.AreEqual(NpcRig2D.Emotion.Curious, luma.Rig.CurrentEmotion);

            // 7. Daren gives directions (points) on his lines about the Conductos Profundos
            cero.TryWarpTo(new Vector2(55.4f, Floor + .1f));
            yield return Hold(.8f, true);
            yield return Say("Daren", "El esfínter de la barrera no se abrirá sin flujo. Los Conductos Profundos empiezan bajo la Cueva Inferior: abriré su compuerta.");
            Assert.AreEqual("Npcs/Daren/expressions/Determined", Ui.Dialogue.CurrentPortrait.name);
            Assert.AreEqual(NpcRig2D.Gesture.Point, daren.Rig.CurrentGesture);
            Assert.Greater(daren.Rig.BonePosture("Arm_R_Upper"), 45f, "he points the way | " + daren.Rig.BonePosture("Arm_R_Upper"));
            CaptureView("npc_daren_directions", (Vector2)daren.transform.position + new Vector2(0f, .85f), 1.3f);
            CaptureView("npc_daren_directions_ui", (Vector2)daren.transform.position + new Vector2(-.4f, .3f), 1.8f, true);
            yield return Say("Daren", "Kael. Tenemos problemas en los conductos.");
            Assert.AreEqual(NpcRig2D.Emotion.Worry, daren.Rig.CurrentEmotion, "danger: worried");
            yield return Hold(.6f);
            CaptureView("npc_daren_danger", (Vector2)daren.transform.position + new Vector2(0f, .85f), 1.3f);
            Ui.Dialogue.Skip();

            // 8. Sira's memory: hands lift, veils open, motes of light
            cero.TryWarpTo(new Vector2(52.4f, Floor + .1f));
            yield return Hold(1f, true);
            yield return Say("Sira", "Recuerdos que el propio organismo conserva. Los Núcleos de Memoria guardan el contorno de cada sector: con dos Fragmentos, el de la aldea despertará.");
            Assert.AreEqual("Npcs/Sira/expressions/Nostalgic", Ui.Dialogue.CurrentPortrait.name);
            Assert.AreEqual(NpcRig2D.Gesture.Memory, sira.Rig.CurrentGesture);
            Assert.Greater(sira.Rig.BonePosture("Arm_R"), 20f);
            CaptureView("npc_sira_memory", (Vector2)sira.transform.position + new Vector2(0f, .95f), 1.35f);
            Ui.Dialogue.Skip();

            // 9. Orven explains (mutagen, rest); never a shop
            cero.TryWarpTo(new Vector2(54.8f, Floor + .1f));
            yield return Hold(.8f, true);
            yield return Say("Orven", "Descansa en el santuario cuando lo necesites. El Mutágeno que encuentres te ayudará a adaptarte.");
            Assert.AreEqual("Npcs/Orven/expressions/Explaining", Ui.Dialogue.CurrentPortrait.name);
            Assert.AreEqual(NpcRig2D.Emotion.Explain, orven.Rig.CurrentEmotion);
            Assert.Greater(orven.Rig.BonePosture("Arm_R"), 20f, "his hand explains | " + orven.Rig.BonePosture("Arm_R"));
            CaptureView("npc_orven_explaining", (Vector2)orven.transform.position + new Vector2(0f, .8f), 1.25f);
            Ui.Dialogue.Skip();
            yield return Hold(2.2f, true);
            Assert.AreEqual(NpcRig2D.Emotion.Neutral, orven.Rig.CurrentEmotion, "after the talk the pose eases back");

            // 10. the lumen flower: once Cero has brought it, Luma holds it and looks after it
            GameSession.SetFlag(NpcSpeaker2D.LumaFlowerDelivered);
            yield return Hold(2f, true);
            Assert.IsTrue(luma.Rig.HoldsFlower, "she keeps the flower");
            Assert.IsTrue(luma.Rig.IsShown("Lumen_Flower"));
            float f0 = luma.Rig.BoneAngle("Lumen_Flower");
            yield return Hold(.5f, true);
            Assert.AreNotEqual(f0, luma.Rig.BoneAngle("Lumen_Flower"), "the flower sways on its own");
            CaptureView("npc_luma_flower", (Vector2)luma.transform.position + new Vector2(0f, .55f), 1.0f);

            // 11. the illness (for the Act III return; only by code): wilted pieces, slow and still
            luma.Rig.SetIll(true);
            yield return Hold(2.2f, true);
            Assert.IsTrue(luma.Rig.IsShown("Head_Ill") && luma.Rig.IsShown("Mantle_Wilted") && luma.Rig.IsShown("Antenna_L_Droop"));
            Assert.IsFalse(luma.Rig.IsShown("Head"), "the healthy head fades out");
            CaptureView("npc_luma_ill", (Vector2)luma.transform.position + new Vector2(0f, .55f), 1.0f);
            luma.Rig.SetIll(false);
            yield return Hold(2f, true);
            Assert.IsTrue(luma.Rig.IsShown("Head") && !luma.Rig.IsShown("Head_Ill"), "and back");

            // 12. Daren's protective stance (Act III return; only by code)
            daren.Rig.SetProtective(true);
            yield return Hold(1.2f, true);
            Assert.Greater(daren.Rig.BonePosture("Cape"), 12f, "the cape opens across the others");
            CaptureView("npc_daren_protective", (Vector2)daren.transform.position + new Vector2(0f, .85f), 1.3f);
            daren.Rig.SetProtective(false);

            // 13. Daren paces his post when nobody is near: legs and cape follow the walk
            cero.TryWarpTo(new Vector2(50.2f, Floor + .1f));
            yield return Hold(1.5f, true);
            float x0 = daren.transform.position.x;
            float legMin = 99f, legMax = -99f;
            for (int i = 0; i < 40; i++)
            {
                float a = daren.Rig.BoneAngle("Leg_L_Upper");
                legMin = Mathf.Min(legMin, a);
                legMax = Mathf.Max(legMax, a);
                yield return Hold(.05f, true);
            }
            Assert.Greater(Mathf.Abs(daren.transform.position.x - x0), .05f, "he paces");
            Assert.Greater(legMax - legMin, 4f, "his legs walk | " + (legMax - legMin));
            CaptureView("npc_daren_walk", (Vector2)daren.transform.position + new Vector2(0f, .85f), 1.3f);

            // 14. cost: the four rigs per frame, and their renderers
            int renderers = 0;
            foreach (var r in rigs) renderers += r.PieceCount;
            float ms = TickCost(rigs);
            Debug.Log($"[NpcRig] village: 4 rigs, {renderers} pieces, tick {ms:F4} ms for the four");
            Assert.Less(ms, .5f, "four rigs cost well under a frame budget");
            yield return new ExitPlayMode();
        }

        // ================================================================== Stage 2: the Ciudad de Carne
        private static readonly (string name, float x, string rig, string accessory, string face)[] City =
        {
            ("Guardián del Pórtico", 333.4f, "Guard", "Guard_Shoulder_Heavy", ""), ("Vigía", 335.6f, "Guard", "Guard_Waist_Crest", ""),
            ("Portadora", 352f, "Citizen", "Porter_Harness", "Face_Alert"), ("Portador", 368f, "Citizen", "Porter_Harness", "Face_Alert"),
            ("Tejedora de Filamentos", 362.6f, "Citizen", "Weaver_Coil", ""), ("Portador del Barrio", 368f, "Citizen", "Porter_Harness", "Face_Alert"),
            ("Habitante", 385f, "Citizen", "Family_Wrap", ""), ("Habitante debilitado", 387f, "Citizen", "Exhausted_Veil", "Face_Ill"),
            ("Mercader de Nódulos", 386.6f, "Citizen", "Merchant_Satchel", ""), ("Sanadora", 404f, "Healer", "Healer_Tending", ""),
            ("Paciente", 399.4f, "Citizen", "Patient_Patch", "Face_Ill"), ("Paciente dormido", 408.6f, "Citizen", "Patient_Patch", "Face_Ill"),
            ("Vecina del Eco", 594f, "Citizen", "Citizen_Scarf", ""), ("Habitante de los Jardines", 603.2f, "Citizen", "Family_Wrap", ""),
            ("Pequeño habitante", 604.6f, "Citizen", "Child_Bonnet", ""), ("Paciente", 606.4f, "Citizen", "Patient_Patch", "Face_Ill"),
            ("Paciente", 609.6f, "Citizen", "Exhausted_Veil", "Face_Ill"), ("Paciente dormido", 612.8f, "Citizen", "Exhausted_Veil", "Face_Ill"),
            ("Cuidadora", 615.2f, "Healer", "Caregiver_Shelter", ""),
        };

        private static readonly (string name, float x, string rig, string accessory, string face)[] Refugees =
        {
            ("Cuidadora", 590.4f, "Healer", "Caregiver_Shelter", ""), ("Paciente", 592.4f, "Citizen", "Refugee_Shawl", "Face_Ill"),
            ("Habitante de los Jardines", 585.2f, "Citizen", "Refugee_Shawl", "Face_Ill"), ("Pequeño habitante", 586.4f, "Citizen", "Child_Bonnet", "Face_Alert"),
        };

        private static void CheckDressed((string name, float x, string rig, string accessory, string face) e, bool shown)
        {
            var npc = NpcAt(e.name, e.x);
            Assert.NotNull(npc, e.name + " @" + e.x);
            Assert.Less(Mathf.Abs(npc.transform.position.x - e.x), 4.5f, e.name + " near its place");
            Assert.AreEqual(shown, npc.isActiveAndEnabled, e.name + " @" + e.x + (shown ? " present" : " absent"));
            Assert.NotNull(npc.Rig, e.name + " articulated (rig)");
            Assert.IsTrue(npc.IsArticulated);
            Assert.AreEqual(e.rig, npc.Look.rig, e.name + " anatomy");
            Assert.IsTrue(System.Array.IndexOf(npc.Look.accessories, e.accessory) >= 0, e.name + " wears " + e.accessory);
            Assert.IsNotNull(npc.Rig.BoneTransform(e.accessory), e.name + " accessory built");
            if (!string.IsNullOrEmpty(e.face)) Assert.AreEqual(e.face, npc.Rig.Face, e.name + " face");
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator Npc_CityArticulatedRoles()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssNpcCity_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadGame(true, "A3_FirstSickCitizenSeen", "A3_ClinicVisited");
            var director = GameplayDirector2D.Instance;
            var cero = director.Cero;
            cero.GetComponent<CombatHealth2D>().GrantInvulnerability(300f);

            // 15. the 23 inhabitants keep their ids and places; each wears the anatomy, face and accessory of its role
            int cityNpcs = 0;
            foreach (var n in Object.FindObjectsByType<NpcSpeaker2D>(FindObjectsInactive.Include)) if (n.transform.position.x > 300f) cityNpcs++;
            Assert.AreEqual(23, cityNpcs, "23 people in the Ciudad de Carne");
            foreach (var e in City) CheckDressed(e, true);
            foreach (var e in Refugees)
            {
                var npc = NpcAt(e.name, e.x);
                Assert.IsFalse(npc.isActiveAndEnabled, e.name + " @" + e.x + ": refugees only after the disaster");
            }
            // 16. nine roles read apart: anatomy + behaviour + accessory set
            var signatures = new HashSet<string>();
            var roles = new HashSet<string>();
            foreach (var n in Object.FindObjectsByType<NpcSpeaker2D>(FindObjectsInactive.Include))
                if (n.Look != null)
                {
                    roles.Add(n.Look.portrait);
                    signatures.Add(n.Look.rig + "|" + n.Look.behaviour + "|" + string.Join(",", n.Look.accessories) + "|" + n.Look.face);
                }
            Assert.AreEqual(9, roles.Count, "nine roles: " + string.Join(", ", roles));
            Assert.GreaterOrEqual(signatures.Count, 9);

            // 17. porters walk their routes (fins paddle, a turn at each end) when nobody is near
            var porter = NpcAt("Portadora", 352f);
            cero.TryWarpTo(new Vector2(porter.transform.position.x - 5f, porter.transform.position.y + .1f));
            yield return Hold(1.2f, true);
            float px0 = porter.transform.position.x;
            float finMin = 99f, finMax = -99f;
            for (int i = 0; i < 80; i++)
            {
                if (!ViewCull2D.InView(porter.transform.position, 2f)) { yield return Hold(.05f, true); continue; }
                float a = porter.Rig.BoneAngle("Fin_L");
                finMin = Mathf.Min(finMin, a);
                finMax = Mathf.Max(finMax, a);
                yield return Hold(.05f, true);
            }
            Debug.Log($"[NpcRig] camera {Camera.main.transform.position} size {Camera.main.orthographicSize} porter {porter.transform.position.x:F2} fins {finMin:F1}..{finMax:F1}");
            Assert.Greater(Mathf.Abs(porter.transform.position.x - px0), .2f, "the porter walks its route");
            Assert.Greater(finMax - finMin, 8f, "its fins paddle");
            CaptureView("npc_city_citizen_porter", (Vector2)porter.transform.position + new Vector2(2f, .7f), 2.2f);

            // 18. the guards: planted, alert, straighten up as someone comes
            var guard = NpcAt("Vigía", 335.6f);
            cero.TryWarpTo(new Vector2(337.4f, guard.transform.position.y + .1f));
            yield return Hold(1.4f, true);
            var gb = BoundsOf(guard);
            Assert.Less(Mathf.Abs(gb.min.y - guard.transform.position.y), .16f, "the guard stands on the floor | " + gb.min.y);
            CaptureView("npc_city_guard", (Vector2)guard.transform.position + new Vector2(-1f, 1.05f), 1.7f);

            // 19. the merchant and the healer talk with their role portraits (dialogues unchanged)
            foreach (var (name, x, portrait, shot) in new[] { ("Mercader de Nódulos", 386.6f, "Merchant", "npc_city_merchant"), ("Sanadora", 404f, "Healer", "npc_city_healer") })
            {
                var npc = NpcAt(name, x);
                cero.TryWarpTo((Vector2)npc.transform.position + new Vector2(-1.3f, .1f));
                yield return Hold(1f, true);
                npc.Interact(cero);
                yield return Hold(1.1f);
                Assert.IsTrue(Ui.Dialogue.IsOpen, name);
                Assert.AreEqual(name.ToUpperInvariant(), Ui.Dialogue.CurrentSpeaker);
                Assert.AreEqual(NpcRig2D.ArtPath + "City/portraits/" + portrait, Ui.Dialogue.CurrentPortrait != null ? Ui.Dialogue.CurrentPortrait.name : null, name + " role portrait");
                Assert.IsTrue(npc.Rig.Speaking, name + " talks");
                CaptureView(shot, (Vector2)npc.transform.position + new Vector2(-.3f, .5f), 1.6f, true);
                Ui.Dialogue.Skip();
                yield return Hold(.4f);
            }
            // 20. the sick: ill face, resting on the floor, slow; the family beside them
            var patient = NpcAt("Paciente", 399.4f);
            var sleeper = NpcAt("Paciente dormido", 408.6f);
            cero.TryWarpTo(new Vector2(396f, patient.transform.position.y + .1f));
            yield return Hold(1.2f, true);
            Assert.Less(patient.Rig.transform.localPosition.y, .03f, "the patient rests on the floor");
            Assert.IsTrue(patient.Rig.IsShown("Face_Ill"));
            var family = NpcAt("Habitante", 385f);
            CaptureView("npc_city_family_patient", new Vector2(386.2f, family.transform.position.y + .7f), 1.8f);
            CaptureView("npc_city_patients", new Vector2(404f, patient.transform.position.y + .8f), 2.6f);

            // 21. the disaster: seven leave the gardens and the infirmary, four refugees appear (FlagPresence, untouched)
            cero.TryWarpTo(new Vector2(588f, 31.9f));
            yield return Hold(1.2f, true);
            GameSession.SetFlag(HealingAttempt2D.DisasterFlag);
            yield return Hold(1.5f, true);
            int gone = 0;
            foreach (var e in City) if (e.x > 590f && !NpcAt(e.name, e.x).isActiveAndEnabled) gone++;
            Assert.AreEqual(7, gone, "seven inhabitants left");
            foreach (var e in Refugees) CheckDressed(e, true);
            CaptureView("npc_city_refugees", new Vector2(588f, NpcAt("Cuidadora", 590.4f).transform.position.y + .8f), 2.4f);

            // 22. after loading the save the stricken city is the same
            Assert.IsTrue(GameSession.Save("npc_rigs"));
            Assert.IsTrue(GameSession.Load(SaveSystem.DebugSlot), "slot loads");
            yield return LoadGame(false);
            foreach (var e in Refugees) CheckDressed(e, true);
            foreach (var e in City) if (e.x > 590f) Assert.IsFalse(NpcAt(e.name, e.x).isActiveAndEnabled, e.name + " stays gone after loading");

            // 23–24. cost of all the city rigs, and their pieces
            var rigs = new List<NpcRig2D>();
            int pieces = 0;
            foreach (var n in Object.FindObjectsByType<NpcSpeaker2D>(FindObjectsInactive.Include))
                if (n.Rig != null && n.transform.position.x > 300f)
                {
                    rigs.Add(n.Rig);
                    pieces += n.Rig.PieceCount;
                }
            float ms = TickCost(rigs);
            Debug.Log($"[NpcRig] city: {rigs.Count} rigs, {pieces} pieces, tick {ms:F4} ms for all (only those on screen tick in play)");
            Assert.AreEqual(23, rigs.Count);
            Assert.Less(ms, 1.5f);
            yield return new ExitPlayMode();
        }
    }
}
