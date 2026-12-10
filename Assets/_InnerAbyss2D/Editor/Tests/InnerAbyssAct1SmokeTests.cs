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
            yield return null;
            PrologueCinematic2D.Skip();   // the opening cinematic has its own capture/visual test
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
            int act1Sanctuaries = 0;
            foreach (var s in Object.FindObjectsByType<Sanctuary2D>()) if (s.transform.position.x < 86f) act1Sanctuaries++;
            Assert.AreEqual(3, act1Sanctuaries, "Act I sanctuaries: awakening, village, deep conduits");
            int act1Checkpoints = 0;
            foreach (var cp in Object.FindObjectsByType<Checkpoint2D>()) if (cp.transform.position.x < 86f) act1Checkpoints++;
            Assert.AreEqual(12, act1Checkpoints, "Act I checkpoints (incl. the two of the Deep Conduits)");
            Assert.GreaterOrEqual(Object.FindObjectsByType<CollectiblePickup2D>().Length, 10, "collectibles");
            Assert.AreEqual(4, System.Array.FindAll(Object.FindObjectsByType<NpcSpeaker2D>(), n => n.transform.position.x < 87f).Length, "Act I NPCs (the village)");
            Assert.NotNull(Object.FindAnyObjectByType<CoopBarrierPuzzle2D>(), "coop puzzle");
            var boss = System.Array.Find(Object.FindObjectsByType<BossEncounter2D>(), b => b.GetComponent<CrimsonSentinelBoss2D>() != null);
            Assert.NotNull(boss, "Centinela Carmesí wrapped as boss");
            Assert.AreEqual(82.6f, boss.transform.position.x, .6f, "boss relocated to its arena");
            Assert.AreEqual(22, boss.Health.MaximumHealth, "Centinela: 22 (raised from 18 on 2026-11-21, it hunts the protagonist now)");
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
            Assert.IsTrue(Ui.Dialogue.IsOpen, "Cero's solo awakening monologue plays at start");
            Assert.IsTrue(director.CompanionHeld, "Kael waits until the first meeting");
            Assert.Less(director.Cero.transform.position.x, -50f, "Cero awakens alone in the west wing");
            SkipDialogue();
            yield return null;
            Assert.IsFalse(director.Switcher.SwitchingAllowed, "no switching before meeting Kael");

            // Cero awakens unarmed: no sword drawn and no attack possible (movement stays available)
            var ceroMelee = director.Cero.GetComponent<MeleeAttack2D>();
            var ceroRig = director.Cero.GetComponent<InnerAbyss2D.Characters.CutoutRig2D>();
            Assert.IsFalse(GameSession.CeroHasSisterSword, "new game: no sister sword yet");
            Assert.IsFalse(ceroMelee.WeaponAvailable, "attacks disabled before the hand-off");
            Assert.IsFalse(ceroRig.IsBoneVisible("sword"), "sword part hidden before the hand-off");
            Assert.IsFalse(ceroMelee.TryAttack(), "attack refused while unarmed");
            Assert.IsFalse(ceroMelee.IsSwinging, "no hitbox while unarmed");

            // meeting + hand-off ceremony
            director.Cero.TryWarpTo(new Vector2(-3.6f, -3.0f));
            bool sawDialogue = false;
            float ceremonyDeadline = Time.realtimeSinceStartup + 25f;
            yield return WaitRealtime(.3f);
            Assert.IsTrue(SisterSwordCeremony2D.IsRunning, "the meeting starts the sister-sword scene");
            while (Time.realtimeSinceStartup < ceremonyDeadline && (SisterSwordCeremony2D.IsRunning || !GameSession.HasFlag(SisterSwordCeremony2D.MeetingFlag)))
            {
                if (Ui.Dialogue.IsOpen) { sawDialogue = true; SkipDialogue(); }
                yield return null;
            }
            Assert.IsTrue(sawDialogue, "Kael and Cero talk during the meeting");
            Assert.IsTrue(GameSession.CeroHasSisterSword, "Kael handed over the sister sword");
            Assert.IsTrue(ceroMelee.WeaponAvailable, "attacks unlocked after the hand-off");
            Assert.IsTrue(ceroRig.IsBoneVisible("sword"), "sword visible in Cero's hand");
            Assert.IsNull(GameObject.Find("Sister sword (hand-off)"), "the transferred prop is gone (no duplicate sword)");
            yield return WaitRealtime(.2f);
            Assert.IsFalse(director.CompanionHeld, "companion released after the meeting");
            Assert.IsTrue(director.Switcher.SwitchingAllowed, "switching enabled after the meeting");

            // 1b. Animation states ---------------------------------------------------------
            Debug.Log("[Smoke] step 1b");
            var ceroAnim = director.Cero.GetComponent<CutoutAnimator2D>();
            yield return WaitRealtime(.3f);
            Assert.IsTrue(ceroAnim.CurrentClipName == "idle" || ceroAnim.CurrentClipName == "idle_alert", "idle (calm or alert) while standing | " + ceroAnim.DebugState);
            Assert.Greater(ceroAnim.UpdateCount, 0, "animator updates | " + ceroAnim.DebugState);
            // Hold a running speed for several frames (a single impulse decays at 60 u/s² before LateUpdate).
            string seen = null;
            for (int i = 0; i < 40 && seen != "run"; i++)   // a short run_start transition plays first
            {
                // full running speed: with slow batchmode frames a lower push decays under the run threshold
                director.Cero.ApplyImpulseVelocity(new Vector2(6.5f, 0f));
                yield return new WaitForFixedUpdate();
                director.Cero.ApplyImpulseVelocity(new Vector2(6.5f, 0f));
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
            // (QA 2026-12-09, the user's rule) outside a boss fight a lethal blow leaves the companion standing at 1
            companion.ApplyDamage(99, CombatTeam2D.Hostile);
            yield return WaitRealtime(.3f);
            Assert.IsFalse(companion.IsDead, "no kneeling outside a boss fight");
            Assert.AreEqual(1, companion.CurrentHealth);
            companion.RestoreFull(0f);
            companion.ClearInvulnerability();
            // in a boss fight it can be knocked to its knees
            CompanionGrit2D.TreatAsBossFight = true;
            companion.ApplyDamage(99, CombatTeam2D.Hostile);
            yield return WaitRealtime(.3f);
            CompanionGrit2D.TreatAsBossFight = false;
            Assert.IsTrue(companion.IsDead);
            Assert.IsFalse(director.IsDeathSequence, "companion must not trigger Game Over");
            Assert.IsFalse(Ui.Death.IsOpen);
            var activeBefore = director.Active;
            Assert.IsFalse(director.Switcher.TrySwitchCharacter(), "cannot switch to a downed companion");
            Assert.AreSame(activeBefore, director.Active);
            // 2026-12-08: the incapacitated companion kneels (its own rig) instead of the death fall
            Assert.AreEqual("kneel_pain", director.Companion.GetComponent<CutoutAnimator2D>().CurrentClipName, "downed pose");
            yield return WaitRealtime(BalanceConfig.CompanionRecoverySeconds + .6f);
            Assert.IsFalse(companion.IsDead, "companion recovers");
            Assert.IsTrue(director.Switcher.SwitchingAllowed, "Tab was never disabled for good");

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
            float holdDeadline = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < holdDeadline && !puzzle.IsOpen) yield return null;
            Assert.IsTrue(puzzle.IsOpen, "membrane opens once the companion reaches and holds the plate");
            director.Active.TryWarpTo(new Vector2(79.5f, -2.9f));
            yield return WaitRealtime(.6f);
            SkipDialogue();
            Assert.AreEqual(boss, director.ActiveBoss, "boss engaged in its arena");
            var sentinelAi = boss.GetComponent<CrimsonSentinelBoss2D>();
            float introDeadline = Time.realtimeSinceStartup + 6f;
            while (Time.realtimeSinceStartup < introDeadline && !sentinelAi.IntroDone) { SkipDialogue(); yield return null; }
            Assert.IsTrue(sentinelAi.IntroDone, "the awakening roar finishes");
            yield return WaitRealtime(.2f);
            boss.Health.ApplyDamage(boss.Health.MaximumHealth / 2 + 1, CombatTeam2D.Protagonists);
            yield return WaitRealtime(.2f);
            Assert.IsTrue(boss.PhaseTwo, "phase two at half health");

            yield return new ExitPlayMode();
            SaveSystem.RootOverride = null;
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        }
            [UnityTest]
        public IEnumerator Act1_EnemiesWorldAndMenus()
        {
            tempRoot = Path.Combine(Path.GetTempPath(), "InnerAbyssPlay2_" + System.Guid.NewGuid().ToString("N"));
            SaveSystem.RootOverride = tempRoot;
            yield return new EnterPlayMode();
            yield return FreshAct1();
            var director = GameplayDirector2D.Instance;
            SkipDialogue();

            // world geometry, rooms and shortcut
            int blocks = 0;
            foreach (var go in Object.FindObjectsByType<BoxCollider2D>())
                if (go.name.StartsWith("Tissue block")) blocks++;
            Assert.GreaterOrEqual(blocks, 7, "expanded tissue geometry built");
            Assert.IsTrue(director.Map.IsRoomVisited(director.Layout.rooms[0]), "starting room registered on the map");
            var bridge = Object.FindAnyObjectByType<ShortcutBridge2D>();
            Assert.NotNull(bridge);
            Assert.IsFalse(bridge.IsOpen);
            bridge.Interact(director.Cero);
            Assert.IsTrue(bridge.IsOpen && GameSession.HasFlag("act1.shortcut.cavebridge"), "shortcut unlocked and persisted");

            // enemies: animated, zone-bound, shielded
            var animators = Object.FindObjectsByType<EnemyAnimator2D>();
            Assert.GreaterOrEqual(animators.Length, 6, "placed enemies use mesh-deformation animators");
            WaveEnemy2D parasite = null, immune = null;
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
            {
                if (e.Kind == WaveEnemyKind2D.FloatingParasite && parasite == null) parasite = e;
                if (e.Kind == WaveEnemyKind2D.ImmuneSentinel && immune == null) immune = e;
            }
            Assert.NotNull(parasite); Assert.NotNull(immune);
            yield return WaitRealtime(1f);
            Assert.LessOrEqual(Vector2.Distance(parasite.transform.position, parasite.Home), parasite.ZoneRadius + 1.5f, "flyer stays in its zone");
            Assert.IsFalse(string.IsNullOrEmpty(parasite.AnimationState));
            var melee = director.Cero.GetComponent<MeleeAttack2D>();
            Vector2 ip = immune.transform.position;
            director.Cero.TryWarpTo(ip + new Vector2(immune.Facing * 1.0f, 0f));
            director.Cero.transform.position = ip + new Vector2(immune.Facing * 1.0f, 0f); // transform syncs on the next physics step
            int front = immune.ModifyIncomingDamage(2, new DamageContext2D(CombatTeam2D.Protagonists, Vector2.zero, melee));
            director.Cero.TryWarpTo(ip + new Vector2(-immune.Facing * 1.0f, 0f));
            director.Cero.transform.position = ip + new Vector2(-immune.Facing * 1.0f, 0f);
            int back = immune.ModifyIncomingDamage(2, new DamageContext2D(CombatTeam2D.Protagonists, Vector2.zero, melee));
            Assert.AreEqual(0, front, "membrane shield blocks frontal sword hits");
            Assert.AreEqual(2, back, "flanking from behind works");

            // boss animator
            var boss = Object.FindAnyObjectByType<CrimsonSentinelBoss2D>();
            Assert.NotNull(boss, "Crimson Sentinel boss AI installed");
            Assert.IsTrue(boss.TryGetComponent(out BossRigAnimator2D bossAnim), "boss animator installed");
            Assert.IsTrue(bossAnim.IsBuilt, "boss visuals built");
            if (!bossAnim.UsesConceptArt) Assert.IsTrue(bossAnim.Rig.Renderers.Count >= 12, "rebuilt boss parts (legacy rig)");
            Assert.IsNotNull(bossAnim.CurrentClipName);
            Assert.IsTrue(bossAnim.CurrentClipName.StartsWith("sentinel."), "boss clip playing");

            // main menu
            var load = SceneManager.LoadSceneAsync("SC_MainMenu");
            while (!load.isDone) yield return null;
            yield return WaitRealtime(1f);
            Assert.NotNull(Object.FindAnyObjectByType<AbyssMainMenu>(), "themed main menu created");
            Assert.AreEqual(-1, AbyssMainMenu.LatestSlot(out _), "no saves in the temp folder → Continue disabled");

            yield return new ExitPlayMode();
            SaveSystem.RootOverride = null;
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        }
    }
}
