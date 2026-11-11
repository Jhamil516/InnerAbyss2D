using System.Collections;
using System.IO;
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
    /// Act I runtime smoke test. Runs from the EditMode suite but enters Play Mode
    /// (EnterPlayMode/ExitPlayMode) and loads SC_Act1_Prototype from Build Settings. Systems are
    /// driven through public APIs (no simulated keyboard). Unexpected error logs fail the test.
    /// Scenes on disk are not modified.
    /// </summary>
    public sealed class InnerAbyssAct1SmokeTests
    {
        private static string tempRoot;

        private static IEnumerator WaitRealtime(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        private static AbyssUiRoot Ui => Object.FindAnyObjectByType<AbyssUiRoot>();

        private static void SkipDialogue()
        {
            var ui = Ui;
            if (ui != null && ui.Dialogue.IsOpen) ui.Dialogue.Skip();
        }

        private static IEnumerator FreshAct1()
        {
            GameSession.StartNew(SaveSystem.DebugSlot);
            var previousDirector = GameplayDirector2D.Instance;
            var load = SceneManager.LoadSceneAsync("SC_Act1_Prototype");
            while (!load.isDone) yield return null;
            // Wait until the new scene's director has run Start (which builds the themed UI).
            float deadline = Time.realtimeSinceStartup + 15f;
            while (Time.realtimeSinceStartup < deadline &&
                   (GameplayDirector2D.Instance == null || GameplayDirector2D.Instance == previousDirector || Ui == null))
                yield return null;
            yield return WaitRealtime(.5f);
        }

        [UnityTest]
        public IEnumerator Act1_SmokeSuite()
        {
            tempRoot = Path.Combine(Path.GetTempPath(), "InnerAbyssPlay_" + System.Guid.NewGuid().ToString("N"));
            SaveSystem.RootOverride = tempRoot;
            yield return new EnterPlayMode();

            // 1. Bootstrap ---------------------------------------------------------------
            Debug.Log("[Smoke] step 1");
            yield return FreshAct1();
            var director = GameplayDirector2D.Instance;
            Assert.NotNull(director, "director auto-created");
            Assert.NotNull(Ui, "themed UI created");
            Assert.NotNull(director.Cero);
            Assert.NotNull(director.Kael);
            Assert.NotNull(director.Layout, "Act I layout loaded");
            Assert.AreEqual(BalanceConfig.StartingMaxHealth, director.HealthOf(director.Cero).MaximumHealth);
            Assert.AreEqual(2, Object.FindObjectsByType<Sanctuary2D>().Length, "sanctuaries");
            Assert.AreEqual(4, Object.FindObjectsByType<Checkpoint2D>().Length, "checkpoints");
            Assert.GreaterOrEqual(Object.FindObjectsByType<CollectiblePickup2D>().Length, 10, "collectibles");
            Assert.AreEqual(4, Object.FindObjectsByType<NpcSpeaker2D>().Length, "NPCs");
            Assert.NotNull(Object.FindAnyObjectByType<CoopBarrierPuzzle2D>(), "coop puzzle");
            var boss = Object.FindAnyObjectByType<BossEncounter2D>();
            Assert.NotNull(boss, "Centinela Carmesí wrapped as boss");
            Assert.AreEqual(82.6f, boss.transform.position.x, .6f, "boss relocated to its arena");
            Assert.AreEqual(18, boss.Health.MaximumHealth);
            Assert.IsTrue(director.Cero.TryGetComponent(out ProtagonistDefense2D _));
            Assert.IsTrue(director.Kael.TryGetComponent(out PowerLoadout2D _));
            foreach (var m in new[] { director.Cero, director.Kael })
            {
                Assert.IsTrue(m.TryGetComponent(out InnerAbyss2D.Characters.CutoutRig2D rig) && rig.IsBuilt, "articulated rig built");
                Assert.GreaterOrEqual(rig.Renderers.Count, 20, "rig parts");
                Assert.IsTrue(m.TryGetComponent(out CutoutAnimator2D _), "rig animator");
                var legacyRoot = m.transform.Find("VisualRoot");
                if (legacyRoot != null)
                    foreach (var r in legacyRoot.GetComponentsInChildren<SpriteRenderer>(true))
                        Assert.IsFalse(r.enabled, "legacy sprite hidden: " + r.name);
            }
            Assert.IsTrue(Ui.Dialogue.IsOpen, "awakening dialogue plays at start");
            Assert.IsFalse(director.Switcher.SwitchingAllowed, "switching locked during dialogue");
            SkipDialogue();
            yield return null;
            Assert.IsTrue(director.Switcher.SwitchingAllowed, "switching restored after dialogue");

            // 1b. Animation states ---------------------------------------------------------
            Debug.Log("[Smoke] step 1b");
            var ceroAnim = director.Cero.GetComponent<CutoutAnimator2D>();
            yield return WaitRealtime(.3f);
            Assert.AreEqual("idle", ceroAnim.CurrentClipName, "idle while standing | " + ceroAnim.DebugState);
            Assert.Greater(ceroAnim.UpdateCount, 0, "animator updates | " + ceroAnim.DebugState);
            // Hold a running speed for several frames (a single impulse decays at 60 u/s² before LateUpdate).
            string seen = null;
            for (int i = 0; i < 10 && seen != "run"; i++)
            {
                director.Cero.ApplyImpulseVelocity(new Vector2(5f, 0f));
                yield return new WaitForFixedUpdate();
                director.Cero.ApplyImpulseVelocity(new Vector2(5f, 0f));
                yield return null;
                seen = ceroAnim.CurrentClipName;
            }
            Assert.AreEqual("run", seen, "run while moving | " + ceroAnim.DebugState + " | motorV=" + director.Cero.Velocity + " active=" + (director.Active == director.Cero));
            yield return WaitRealtime(.5f);
            Assert.IsTrue(director.Cero.GetComponent<MeleeAttack2D>().TryAttack(), "attack accepted");
            yield return null;
            Assert.AreEqual("attack_fwd", ceroAnim.CurrentClipName, "attack clip plays on swing");
            yield return WaitRealtime(.6f);

            // 2. Mutagen pickup ----------------------------------------------------------
            Debug.Log("[Smoke] step 2");
            director.Active.TryWarpTo(new Vector2(4.5f, -1.3f));
            yield return WaitRealtime(.4f);
            Assert.AreEqual(1, GameSession.Mutagen, "mutagen collected");
            Assert.IsTrue(GameSession.IsCollected("act1.mutagen.rise"));

            // 3. Companion downed never causes defeat --------------------------------------
            Debug.Log("[Smoke] step 3");
            var companion = director.HealthOf(director.Companion);
            companion.ApplyDamage(99, CombatTeam2D.Hostile);
            yield return WaitRealtime(.3f);
            Assert.IsTrue(companion.IsDead);
            Assert.IsFalse(director.IsDeathSequence, "companion must not trigger Game Over");
            Assert.IsFalse(Ui.Death.IsOpen);
            Assert.IsFalse(director.Switcher.SwitchingAllowed, "cannot switch to a downed companion");
            Assert.AreEqual("death", director.Companion.GetComponent<CutoutAnimator2D>().CurrentClipName, "downed pose");
            yield return WaitRealtime(BalanceConfig.CompanionRecoverySeconds + .6f);
            Assert.IsFalse(companion.IsDead, "companion recovers");
            Assert.IsTrue(director.Switcher.SwitchingAllowed);

            // 4. Active death → respawn in place --------------------------------------------
            Debug.Log("[Smoke] step 4");
            var health = director.HealthOf(director.Active);
            var sceneHandle = SceneManager.GetActiveScene().handle;
            int mutagen = GameSession.Mutagen;
            health.ApplyDamage(99, CombatTeam2D.Hostile);
            yield return WaitRealtime(.3f);
            Assert.IsTrue(director.IsDeathSequence, "death sequence");
            Assert.IsTrue(Ui.Death.IsOpen, "death screen shown");
            Ui.Death.Close();
            director.RespawnAtCheckpoint();
            yield return WaitRealtime(.3f);
            Assert.IsFalse(director.IsDeathSequence);
            Assert.AreEqual(health.MaximumHealth, health.CurrentHealth, "health restored");
            Assert.AreEqual(sceneHandle, SceneManager.GetActiveScene().handle, "no scene reload");
            Assert.AreEqual(mutagen, GameSession.Mutagen, "discoveries kept");

            // 5. Pause, map, sanctuary save ---------------------------------------------------
            Debug.Log("[Smoke] step 5");
            var ui = Ui;
            ui.Pause.Open();
            yield return null;
            Assert.AreEqual(0f, Time.timeScale, "pause stops time");
            ui.Pause.Close();
            yield return null;
            Assert.AreEqual(1f, Time.timeScale, "pause resumes time");
            Assert.NotNull(director.Map.GetTexture(), "map texture");
            Assert.Greater(GameSession.Data.visitedCells.Count, 0, "map revealed around the player");
            ui.Map.Open();
            yield return null;
            ui.Map.Close();
            yield return null;
            Sanctuary2D first = null;
            foreach (var s in Object.FindObjectsByType<Sanctuary2D>())
                if (first == null || s.transform.position.x < first.transform.position.x) first = s;
            first.Interact(director.Active);
            yield return null;
            Assert.IsTrue(SaveSystem.Exists(SaveSystem.DebugSlot), "sanctuary writes the save");
            Assert.IsTrue(ui.Upgrades.IsOpen, "sanctuary opens the Mutagen trees");
            ui.Upgrades.Close();
            yield return null;
            Assert.AreEqual(1f, Time.timeScale);
            var saved = SaveSystem.Read(SaveSystem.DebugSlot);
            Assert.IsTrue(saved.hasRespawn);
            Assert.AreEqual(first.Id, saved.respawnId);
            Assert.AreEqual(1, saved.mutagen);

            // 6. Coop puzzle + boss -------------------------------------------------------------
            Debug.Log("[Smoke] step 6");
            var puzzle = Object.FindAnyObjectByType<CoopBarrierPuzzle2D>();
            puzzle.AskCompanionToHold();
            Assert.IsTrue(puzzle.IsOpen, "membrane opens while the companion holds the plate");
            director.Active.TryWarpTo(new Vector2(79.5f, -2.9f));
            yield return WaitRealtime(.6f);
            SkipDialogue();
            Assert.AreEqual(boss, director.ActiveBoss, "boss engaged in its arena");
            boss.Health.ApplyDamage(boss.Health.MaximumHealth / 2 + 1, CombatTeam2D.Protagonists);
            yield return WaitRealtime(.2f);
            Assert.IsTrue(boss.PhaseTwo, "phase two at half health");

            yield return new ExitPlayMode();
            SaveSystem.RootOverride = null;
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        }
    }
}
