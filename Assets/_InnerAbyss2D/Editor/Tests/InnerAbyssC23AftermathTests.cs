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
    /// C23 Jardines Marchitos before and after the healing disaster (2026-12-07). The script (Act III, scenes 20–22): the
    /// gardens' accelerated corruption before; after scene 21 the district is destroyed and evacuated, and the aftermath
    /// walk has «ningún enemigo repetitivo para inflar tiempo». Its two placed enemies (a Fragmento Urbano and a Nexo
    /// Infeccioso) are there before, gone after — on the spot (never in front of the player), across leaving and
    /// returning, and across save and load on both sides of the disaster. The refugees and the stricken district persist.
    /// </summary>
    public sealed class InnerAbyssC23AftermathTests
    {
        private const float F22 = 31.8f, F23 = 43.8f, F24 = 25.8f;
        private static AbyssUiRoot Ui => Object.FindAnyObjectByType<AbyssUiRoot>();
        private static GameplayDirector2D director;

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
            director.Cero.TryWarpTo(at);
            director.Kael.TryWarpTo(at + new Vector2(-1.1f, 0f));
            yield return Wait(settle);
            Capture(capture);
        }

        private static void Flags()
        {
            foreach (var f in new[] { GameSession.CeroSwordFlag, SisterSwordCeremony2D.MeetingFlag, "act1.boss.crimson_sentinel", "act1.complete",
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

        /// <summary>Loads the scene (a new session, or the one already loaded from a slot).</summary>
        private static IEnumerator LoadScene(bool newSession)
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
            yield return Wait(.5f);
            if (newSession) Flags();
            director = GameplayDirector2D.Instance;
            director.ApplyWeaponState();
            director.Cero.GetComponent<CombatHealth2D>().GrantInvulnerability(900f);
            director.Kael.GetComponent<CombatHealth2D>().GrantInvulnerability(900f);
            yield return Wait(.3f);
        }

        private static IEnumerator SaveAndReload(string reason)
        {
            Assert.IsTrue(GameSession.Save(reason), "saved: " + reason);
            Assert.IsTrue(GameSession.Load(SaveSystem.DebugSlot), "the slot loads");
            yield return LoadScene(false);
        }

        /// <summary>The C23 placed enemies alive (and not their deferred placeholders): the Fragmento at x 609 and the Nexo at x 589.</summary>
        private static int GardenEnemies(out int fragments, out int nexuses)
        {
            fragments = nexuses = 0;
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
            {
                if (e == null) continue;
                Vector2 h = e.Home;
                if (h.x < 584f || h.x > 618f || h.y < 43f || h.y > 54f) continue;
                if (e.AnimationProfile == "a3_fragment") fragments++;
                if (e.AnimationProfile == "a3_nexus") nexuses++;
            }
            return fragments + nexuses;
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

        // ================================================================== the whole arc, with saves on both sides
        [UnityTest, Timeout(480000)]
        public IEnumerator C23_EnemiesBeforeAndAfterTheDisaster()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssC23_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadScene(true);

            // 1 · before the disaster: both garden enemies are there, with the family
            Assert.AreEqual(2, GardenEnemies(out int fr, out int nx), "C23 before the disaster");
            Assert.AreEqual((1, 1), (fr, nx), "one Fragmento Urbano, one Nexo Infeccioso");
            yield return Visit(new Vector2(596.0f, F23 + .1f), "c23_antes");
            Assert.AreEqual(1, CountNpcs("Habitante de los Jardines", 584f, 618f, F23), "the family in the gardens");

            // 3 (before) · leave and come back: still the same two, never duplicated
            yield return Visit(new Vector2(560.0f, 33.9f), "c23_fuera_antes", .8f);
            yield return Visit(new Vector2(596.0f, F23 + .1f), "c23_regreso_antes", 1f);
            Assert.AreEqual(2, GardenEnemies(out _, out _), "after leaving and returning, before the disaster");

            // 4 · save and load before the disaster
            yield return SaveAndReload("before the disaster");
            Assert.IsFalse(GameSession.HasFlag(HealingAttempt2D.DisasterFlag));
            Assert.AreEqual(2, GardenEnemies(out _, out _), "loading before the disaster: both there, once");
            yield return Visit(new Vector2(596.0f, F23 + .1f), "c23_carga_antes");

            // the scene 20 talk, then the disaster in C24 (the real scene)
            yield return Visit(new Vector2(600.4f, 47.9f), "c23_familia", .3f);
            yield return WaitFor(() => GameSession.HasFlag("A3_WitheredGardensSeen"), 4f);
            yield return WaitFor(() => !director.IsLocked, 5f);
            var attempt = Object.FindAnyObjectByType<HealingAttempt2D>();
            director.Cero.TryWarpTo(new Vector2(607.0f, F24 + .1f));
            director.Kael.TryWarpTo(new Vector2(605.6f, F24 + .1f));
            yield return WaitFor(() => attempt.Playing, 3f);
            Assert.IsTrue(attempt.Playing, "the healing attempt starts");
            int seenAtFlag = -1;
            for (float end = Time.realtimeSinceStartup + 60f; attempt.Playing && Time.realtimeSinceStartup < end;)
            {
                if (seenAtFlag < 0 && GameSession.HasFlag(HealingAttempt2D.DisasterFlag)) seenAtFlag = GardenEnemies(out _, out _);
                var ui = Ui;
                if (ui != null && ui.Dialogue.IsOpen) ui.Dialogue.Skip();
                yield return null;
            }
            Assert.IsTrue(GameSession.HasFlag(HealingAttempt2D.DisasterFlag), "the disaster happened");
            Debug.Log($"[C23] garden enemies when the flag was set: {seenAtFlag}");

            // 2 · after the disaster: gone (they leave out of sight; the gardens are above the infirmary, not on screen)
            yield return Visit(new Vector2(578.0f, F22 + .1f), "c22_despues", 1.2f);
            yield return Visit(new Vector2(596.0f, F23 + .1f), "c23_despues", 1.2f);
            Assert.AreEqual(0, GardenEnemies(out _, out _), "C23 after the disaster: no enemies (scene 22: no filler enemies)");
            Assert.AreEqual(0, CountNpcs("Habitante de los Jardines", 584f, 618f, F23), "the family left");

            // 3 (after) · leave and return
            yield return Visit(new Vector2(560.0f, 33.9f), "c23_fuera_despues", .8f);
            yield return Visit(new Vector2(596.0f, F23 + .1f), "c23_regreso_despues", 1f);
            Assert.AreEqual(0, GardenEnemies(out _, out _), "they do not come back after leaving and returning");

            // 5–7 · save and load after the disaster: no enemies, refugees in C22, the stricken infirmary
            yield return SaveAndReload("after the disaster");
            Assert.IsTrue(GameSession.HasFlag(HealingAttempt2D.DisasterFlag), "the disaster persists");
            Assert.AreEqual(0, GardenEnemies(out _, out _), "loading after the disaster: they are not created");
            Assert.AreEqual(0, CountNpcs("Habitante de los Jardines", 584f, 618f, F23), "the family stays gone");
            Assert.AreEqual(1, CountNpcs("Cuidadora", 574f, 598f, F22), "the refugees: the carer in the Calle del Eco");
            Assert.AreEqual(0, CountNpcs("Vecina del Eco", 574f, 598f, F22), "the street stays emptied");
            attempt = Object.FindAnyObjectByType<HealingAttempt2D>();
            Assert.IsTrue(attempt.AftermathBuilt, "the stricken infirmary persists");
            Assert.IsFalse(attempt.Playing, "the disaster never replays");
            yield return Visit(new Vector2(596.0f, F23 + .1f), "c23_carga_despues");
            yield return Visit(new Vector2(584.0f, F22 + .1f), "c22_refugiados_carga", .8f);
            Assert.AreEqual(0, GardenEnemies(out _, out _));
            yield return new ExitPlayMode();
        }

        // ================================================================== the flag arrives with the player beside them
        [UnityTest, Timeout(240000)]
        public IEnumerator C23_EnemiesNeverVanishInFrontOfThePlayer()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssC23b_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadScene(true);
            director.Kael.GetComponent<CompanionFollower2D>().enabled = false;
            yield return Visit(new Vector2(591.5f, F23 + .1f), "c23_junto_al_nexo", 1.2f);
            Assert.AreEqual(2, GardenEnemies(out _, out _));
            // the story flag appears while the Nexo is on screen
            GameSession.SetFlag(HealingAttempt2D.DisasterFlag);
            yield return Wait(1.6f);
            GardenEnemies(out _, out int nexusesInView);
            Assert.AreEqual(1, nexusesInView, "the Nexo on screen does not vanish in front of the player");
            Capture("c23_bandera_con_nexo_en_pantalla");
            // the player leaves: once nobody sees them they are gone, no death, no reward
            int mutagen = GameSession.Mutagen;
            yield return Visit(new Vector2(560.0f, 33.9f), "c23_jugador_se_aleja", 1.5f);
            Assert.AreEqual(0, GardenEnemies(out _, out _), "retired once out of sight");
            Assert.AreEqual(mutagen, GameSession.Mutagen, "no reward: they were not killed");
            yield return Visit(new Vector2(596.0f, F23 + .1f), "c23_vacio", 1f);
            Assert.AreEqual(0, GardenEnemies(out _, out _), "and they do not come back");
            yield return new ExitPlayMode();
        }
    }
}
