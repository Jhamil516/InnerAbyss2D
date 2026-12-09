using System.Collections;
using System.Collections.Generic;
using System.IO;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using InnerAbyss2D.Gameplay;
using InnerAbyss2D.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace InnerAbyss2D.EditorTests
{
    /// <summary>
    /// Crimson Sentinel fight in Play Mode: presentation, telegraph-before-damage for every attack,
    /// charge stun on walls and parries, stun immunity, a single phase transition, temporary
    /// hazards, no stuck states, defeat (barrier, flag, save, anomaly) and the companion's safety.
    /// Optional in-engine captures for visual review when INNER_ABYSS_CAPTURE_DIR is set.
    /// </summary>
    public sealed class InnerAbyssBossTests
    {
        private static string tempRoot;
        private static AbyssUiRoot Ui => Object.FindAnyObjectByType<AbyssUiRoot>();
        /// <summary>Env INNER_ABYSS_CAPTURE_DIR, or the path written in Library/InnerAbyss_CaptureDir.txt (Editor runs).</summary>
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

        private static IEnumerator WaitRealtime(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) { SkipDialogue(); yield return null; }
        }

        private static void SkipDialogue()
        {
            var ui = Ui;
            if (ui != null && ui.Dialogue.IsOpen) ui.Dialogue.Skip();
        }

        private static IEnumerator WaitUntil(System.Func<bool> condition, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end && !condition()) { SkipDialogue(); yield return null; }
        }

        private static IEnumerator LoadArmedAct1()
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
            yield return WaitRealtime(.5f);
            GameSession.SetFlag(GameSession.CeroSwordFlag);
            GameSession.SetFlag(SisterSwordCeremony2D.MeetingFlag);
            GameplayDirector2D.Instance.ApplyWeaponState();
            yield return WaitRealtime(.2f);
        }

        private static void Capture(string name)
        {
            string dir = CaptureDir;
            if (string.IsNullOrEmpty(dir)) return;
            var cam = Camera.main;
            if (cam == null) return;
            Directory.CreateDirectory(dir);
            var rt = new RenderTexture(1280, 720, 24);
            var previous = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            cam.targetTexture = previous;
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Object.Destroy(rt);
        }

        /// <summary>Captures including the overlay UI (canvases temporarily rendered by the camera).</summary>
        private static void CaptureWithUi(string name)
        {
            var cam = Camera.main;
            if (cam == null) { Capture(name); return; }
            var changed = new System.Collections.Generic.List<Canvas>();
            foreach (var c in Object.FindObjectsByType<Canvas>())
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay && c.gameObject.activeInHierarchy)
                {
                    c.renderMode = RenderMode.ScreenSpaceCamera;
                    c.worldCamera = cam;
                    c.planeDistance = 1f;
                    c.sortingLayerName = "UI";   // as an overlay: above every world sorting layer
                    changed.Add(c);
                }
            Canvas.ForceUpdateCanvases();
            Capture(name);
            foreach (var c in changed) c.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        [UnityTest]
        public IEnumerator Boss_FullEncounterRules()
        {
            tempRoot = Path.Combine(Path.GetTempPath(), "InnerAbyssBoss_" + System.Guid.NewGuid().ToString("N"));
            SaveSystem.RootOverride = tempRoot;
            yield return new EnterPlayMode();
            yield return LoadArmedAct1();
            var director = GameplayDirector2D.Instance;
            BossEncounter2D encounter = null;   // Act II adds the Madre de las Esporas: pick the Sentinel
            foreach (var be in Object.FindObjectsByType<BossEncounter2D>()) if (be.GetComponent<CrimsonSentinelBoss2D>() != null) encounter = be;
            var boss = encounter.GetComponent<CrimsonSentinelBoss2D>();
            var rigAnim = boss.GetComponent<BossRigAnimator2D>();
            Assert.NotNull(boss); Assert.NotNull(rigAnim);
            var cero = director.Cero;
            var kael = director.Kael;
            var ceroHealth = director.HealthOf(cero);
            var kaelHealth = director.HealthOf(kael);
            // the camera is still with the protagonists far from the arena: frame the dormant Sentinel
            var bossCam = Camera.main;
            if (bossCam != null)
            {
                var camPos = bossCam.transform.position;
                bossCam.transform.position = new Vector3(boss.transform.position.x - 1.5f, boss.transform.position.y + 1.2f, camPos.z);
                Capture("boss_00_idle_before");
                bossCam.transform.position = camPos;
            }

            // 1. presentation -------------------------------------------------------------------
            cero.TryWarpTo(new Vector2(79.6f, -3.1f));
            yield return WaitUntil(() => boss.State == BossState2D.Intro, 2f);
            Assert.AreEqual(BossState2D.Intro, boss.State, "entering the arena wakes the Sentinel");
            Assert.IsTrue(encounter.Arena.Sealed, "the entry membrane seals behind the protagonists");
            Assert.IsTrue(director.IsLocked, "first encounter: short in-engine presentation");
            boss.AutoAttacks = false;   // deterministic rule checks; the free run below re-enables the AI
            var kaelFollower = kael.GetComponent<CompanionFollower2D>();
            int hpBefore = encounter.Health.CurrentHealth;
            encounter.Health.ApplyDamage(3, CombatTeam2D.Protagonists);
            Assert.AreEqual(hpBefore, encounter.Health.CurrentHealth, "no damage during the roar");
            yield return WaitRealtime(.7f);
            Capture("boss_01_roar");
            yield return WaitUntil(() => boss.IntroDone, 5f);
            Assert.IsTrue(boss.IntroDone);
            yield return WaitUntil(() => !director.IsLocked, 2f);
            Assert.IsFalse(director.IsLocked, "control returns after the roar");
            kaelFollower.enabled = false;   // the companion's assists would change the boss's health mid-check
            Assert.AreEqual(1, BossAudio2D.MusicLevel, "combat music phase I");
            Assert.GreaterOrEqual(BossAudio2D.CueCount, 14, "synthesised boss cues");

            // 2. slam: telegraph without damage, damage exactly at impact, recovery -------------
            ceroHealth.RestoreFull(0f);
            cero.TryWarpTo(new Vector2(boss.transform.position.x - 1.6f, -3.1f));
            yield return null;
            boss.ForceAttack(SentinelAttack2D.Slam);
            Assert.AreEqual(BossState2D.Telegraph, boss.State);
            int ceroHp = ceroHealth.CurrentHealth;
            bool captured = false;
            while (boss.State == BossState2D.Telegraph)
            {
                Assert.AreEqual(ceroHp, ceroHealth.CurrentHealth, "no damage before the impact frame");
                if (!captured && boss.StateTime > .4f) { Capture("boss_02_slam_telegraph"); captured = true; }
                yield return null;
            }
            Assert.AreEqual(BossState2D.Attack, boss.State);
            yield return null;
            Capture("boss_03_slam_impact");
            Assert.Less(ceroHealth.CurrentHealth, ceroHp, "the slam hits at impact");
            Assert.Greater(Object.FindObjectsByType<GroundWave2D>().Length, 0, "ground waves travel from the impact");
            yield return WaitUntil(() => boss.State == BossState2D.Recovery, 2f);
            Assert.AreEqual(BossState2D.Recovery, boss.State, "slam ends in a recovery window");
            yield return WaitUntil(() => boss.State != BossState2D.Recovery, 3f);

            // 3. charge: parry stun, stun immunity, wall stun -------------------------------------
            ceroHealth.GrantInvulnerability(60f);
            cero.TryWarpTo(new Vector2(Mathf.Max(encounter.ArenaMinX + .6f, boss.transform.position.x - 4.5f), -3.1f));
            yield return WaitRealtime(.2f);
            boss.ForceAttack(SentinelAttack2D.Charge);
            yield return WaitUntil(() => boss.State == BossState2D.Attack, 2f);
            yield return null;
            Capture("boss_04_charge");
            boss.Stagger(.6f);
            Assert.AreEqual(BossState2D.Stunned, boss.State, "a parry during the charge stuns | " + boss.DebugState);
            yield return null;
            Capture("boss_05_stunned");
            int stunHp = encounter.Health.CurrentHealth;
            encounter.Health.ApplyDamage(2, CombatTeam2D.Protagonists);
            Assert.AreEqual(stunHp - 3, encounter.Health.CurrentHealth, "stunned: punish window takes ×1.5 damage");
            yield return WaitUntil(() => boss.State != BossState2D.Stunned, 3f);
            Assert.AreNotEqual(BossState2D.Stunned, boss.State, "the stun ends");
            yield return WaitUntil(() => boss.State == BossState2D.Idle || boss.State == BossState2D.Evaluate || boss.State == BossState2D.Approach, 3f);
            cero.TryWarpTo(new Vector2(Mathf.Max(encounter.ArenaMinX + .6f, boss.transform.position.x - 4.5f), -3.1f));
            yield return WaitRealtime(.2f);
            boss.ForceAttack(SentinelAttack2D.Charge);
            yield return WaitUntil(() => boss.State == BossState2D.Attack, 2f);
            boss.Stagger(.6f);
            Assert.AreNotEqual(BossState2D.Stunned, boss.State, "stun immunity: parries cannot chain stuns");
            yield return WaitUntil(() => boss.State == BossState2D.Idle || boss.State == BossState2D.Evaluate, 4f);
            // wall: put the boss near the right boundary and charge into it
            boss.SetOrigin(new Vector2(encounter.ArenaMaxX - 4f, -3.15f));
            cero.TryWarpTo(new Vector2(encounter.ArenaMaxX - .8f, -3.1f));
            yield return WaitRealtime(.2f);
            boss.ForceAttack(SentinelAttack2D.Charge);
            yield return WaitUntil(() => boss.State == BossState2D.Stunned, 3f);
            Assert.AreEqual(BossState2D.Stunned, boss.State, "hitting the arena wall stuns the charge | " + boss.DebugState + " x=" + boss.transform.position.x);
            yield return WaitUntil(() => boss.State != BossState2D.Stunned, 3f);

            // 4. heavy jump to the marked spot -----------------------------------------------------
            boss.SetOrigin(new Vector2(encounter.ArenaMinX + 3f, -3.15f));
            cero.TryWarpTo(new Vector2(encounter.ArenaMinX + 8f, -3.1f));
            yield return WaitUntil(() => boss.State == BossState2D.Idle || boss.State == BossState2D.Evaluate || boss.State == BossState2D.Approach, 3f);
            boss.ForceAttack(SentinelAttack2D.Jump);
            float jumpX = boss.JumpTarget.x;
            yield return WaitUntil(() => boss.State == BossState2D.Attack, 2f);
            yield return WaitRealtime(.3f);
            Capture("boss_06_jump");
            yield return WaitUntil(() => boss.State == BossState2D.Recovery, 3f);
            Assert.AreEqual(BossState2D.Recovery, boss.State, "lands and recovers");
            Assert.AreEqual(jumpX, boss.transform.position.x, .8f, "lands on the marked spot");
            yield return WaitUntil(() => boss.State != BossState2D.Recovery, 3f);

            // 4b. the Sentinel hunts: the landing marker follows a protagonist who moves during the wind-up
            yield return WaitUntil(() => boss.State == BossState2D.Idle || boss.State == BossState2D.Evaluate || boss.State == BossState2D.Approach, 3f);
            boss.ForceAttack(SentinelAttack2D.Jump);
            float firstAim = boss.JumpTarget.x;
            float centre = (encounter.ArenaMinX + encounter.ArenaMaxX) * .5f;
            float movedTo = Mathf.Clamp(firstAim > centre ? firstAim - 3f : firstAim + 3f, encounter.ArenaMinX + 1.5f, encounter.ArenaMaxX - 1.5f);
            cero.TryWarpTo(new Vector2(movedTo, -3.1f));
            yield return WaitUntil(() => boss.State == BossState2D.Attack, 2f);
            Assert.Less(Mathf.Abs(boss.JumpTarget.x - movedTo), Mathf.Abs(firstAim - movedTo) - 1f,
                "the jump re-aims at the protagonist during the wind-up | first=" + firstAim + " final=" + boss.JumpTarget.x + " protagonist=" + movedTo);
            yield return WaitUntil(() => boss.State == BossState2D.Recovery, 3f);
            yield return WaitUntil(() => boss.State != BossState2D.Recovery, 3f);

            // 5. defensive burst is announced ----------------------------------------------------
            boss.ForceAttack(SentinelAttack2D.Burst);
            Assert.AreEqual(BossState2D.Telegraph, boss.State, "burst has a wind-up");
            yield return WaitRealtime(.3f);
            Capture("boss_07_burst_telegraph");
            yield return WaitUntil(() => boss.State == BossState2D.Recovery, 2f);

            // 6. phase transition exactly once ---------------------------------------------------
            yield return WaitUntil(() => !boss.Invulnerable && boss.State != BossState2D.Stunned, 3f);
            int toHalf = encounter.Health.CurrentHealth - encounter.Health.MaximumHealth / 2;
            encounter.Health.ApplyDamage(Mathf.Max(1, toHalf), CombatTeam2D.Protagonists);
            yield return null;
            Assert.AreEqual(BossState2D.PhaseTransition, boss.State, "phase II starts at half health");
            int hpTransition = encounter.Health.CurrentHealth;
            encounter.Health.ApplyDamage(2, CombatTeam2D.Protagonists);
            Assert.AreEqual(hpTransition, encounter.Health.CurrentHealth, "invulnerable during the transformation");
            // the redesign (09_docs/Boss_Act1_Redesign): the same Sentinel opens — fissures under the closed shell first,
            // then the shell breaks away from the core outward; never a fade between two creatures
            Assert.IsTrue(rigAnim.UsesRedesign, "the redesigned Sentinel (Resources/Enemies/v3)");
            yield return WaitRealtime(.75f);
            Assert.Greater(rigAnim.CrackProgress, .3f, "fissures spread under the closed shell before it opens");
            Assert.AreEqual(0f, rigAnim.RevealProgress, 1e-3f, "the shell is still closed");
            Capture("boss_08a_cracks_closed");
            yield return WaitUntil(() => rigAnim.RevealProgress > .45f, 2f);
            Assert.Greater(rigAnim.ShardsThrown, 5, "chest plates break away when the shell opens");
            Assert.Less(rigAnim.RevealProgress, 1f, "halfway: the opening travels through the body");
            Capture("boss_08_phase_reveal");
            yield return WaitUntil(() => boss.State != BossState2D.PhaseTransition, 3f);
            Assert.IsTrue(boss.IsPhaseTwo && rigAnim.CoreVisible, "core exposed");
            Assert.AreEqual(1f, rigAnim.RevealProgress, 1e-3f, "fully opened when the transformation ends");
            Capture("boss_08b_opened");
            yield return MusicExpect.Context(MusicContext2D.BossSentinel, "km_five_armies");   // Five Armies through both phases
            Assert.AreEqual(2, BossAudio2D.MusicLevel, "music changes in phase II");
            boss.EnterPhaseTwo();
            Assert.AreEqual(1, boss.PhaseTransitions, "the transition runs only once");
            yield return WaitRealtime(.6f);
            Capture("boss_09_enraged");

            // 7. orbs and temporary puddles ------------------------------------------------------
            cero.TryWarpTo(new Vector2(Mathf.Clamp(boss.transform.position.x + 5f, encounter.ArenaMinX + .6f, encounter.ArenaMaxX - .6f), -3.1f));
            yield return WaitUntil(() => boss.State == BossState2D.Idle || boss.State == BossState2D.Evaluate || boss.State == BossState2D.Approach, 3f);
            boss.ForceAttack(SentinelAttack2D.Orbs);
            yield return WaitUntil(() => Object.FindObjectsByType<BossOrb2D>().Length > 0, 2f);
            Assert.AreEqual(5, boss.OrbCount, "phase II brackets the protagonist with five orbs");
            Assert.AreEqual(boss.OrbCount, Object.FindObjectsByType<BossOrb2D>().Length, "every marked orb is launched | " + boss.DebugState + $" engaged={encounter.Engaged} cero={cero.transform.position} hp={ceroHealth.CurrentHealth} dead={ceroHealth.IsDead} boss={boss.transform.position} death={director.IsDeathSequence} active={director.Active?.name} | {boss.History}");
            yield return WaitRealtime(.3f);
            Capture("boss_10_orbs");
            yield return WaitUntil(() => Object.FindObjectsByType<BossOrb2D>().Length == 0, 4f);
            int puddles = 0;
            foreach (var p in Object.FindObjectsByType<AcidPuddle2D>()) if (!p.Permanent) puddles++;
            Assert.That(puddles, Is.InRange(1, 4), "orbs leave a capped number of puddles");
            yield return WaitRealtime(4.2f);
            puddles = 0;
            foreach (var p in Object.FindObjectsByType<AcidPuddle2D>()) if (!p.Permanent) puddles++;
            Assert.AreEqual(0, puddles, "puddles are temporary");

            // 8. free AI run: no stuck states, VFX budget, companion safety ------------------------
            boss.AutoAttacks = true;
            kaelFollower.enabled = true;
            var follower = kael.GetComponent<CompanionFollower2D>();
            kaelHealth.RestoreFull(0f);
            int kaelHp = kaelHealth.CurrentHealth;
            var seenStates = new HashSet<BossState2D>();
            var seenCompanion = new HashSet<CompanionFollowState>();
            float stateStart = Time.realtimeSinceStartup, longest = 0f;
            string longestState = "";
            var lastState = boss.State;
            int maxParticles = 0;
            float runEnd = Time.realtimeSinceStartup + 14f;
            while (Time.realtimeSinceStartup < runEnd)
            {
                SkipDialogue();
                ceroHealth.GrantInvulnerability(5f);
                // keep the player moving between the arena sides (positions only, no inputs)
                float phase = Mathf.Repeat(Time.realtimeSinceStartup, 6f);
                if (phase < .02f) cero.TryWarpTo(new Vector2(Random.Range(encounter.ArenaMinX + 1f, encounter.ArenaMaxX - 1f), -3.1f));
                if (boss.State != lastState)
                {
                    float dur = Time.realtimeSinceStartup - stateStart;
                    if (dur > longest) { longest = dur; longestState = lastState + " " + boss.History; }
                    stateStart = Time.realtimeSinceStartup; lastState = boss.State;
                }
                seenStates.Add(boss.State);
                seenCompanion.Add(follower.State);
                maxParticles = Mathf.Max(maxParticles, BossVfx2D.AliveParticles);
                yield return null;
            }
            longest = Mathf.Max(longest, Time.realtimeSinceStartup - stateStart);
            Assert.Less(longest, 6f, "the boss never stays stuck in one state | longest=" + longestState + " | " + string.Join(",", seenStates));
            Assert.IsTrue(seenStates.Contains(BossState2D.Telegraph) && seenStates.Contains(BossState2D.Recovery), "keeps attacking with tells and recoveries");
            Assert.LessOrEqual(maxParticles, BossVfx2D.ParticleBudget, "VFX stay inside the particle budget");
            // 2026-12-08 damage rule (ProtagonistBodies2D): the companion is hurt by blows that reach its body (it shelters,
            // backs off and guards/evades, not always successfully). It is never left in a broken state: standing, or
            // kneeling as an incapacitated companion — and never a defeat.
            var companionFlow = Object.FindAnyObjectByType<Act1GameFlow2D>();
            Debug.Log($"[Boss] free run: companion hits {kaelHp - kaelHealth.CurrentHealth}, health {kaelHealth.CurrentHealth}");
            Assert.IsTrue(!kaelHealth.IsDead || (companionFlow != null && companionFlow.IncapacitatedCompanion == kaelHealth), "the companion is standing or properly incapacitated");
            Assert.IsTrue(seenCompanion.Contains(CompanionFollowState.Shelter) || seenCompanion.Contains(CompanionFollowState.Assist), "companion shelters / assists during the boss");
            Assert.IsFalse(director.IsDeathSequence);

            // 9. both protagonists can hurt it; defeat opens the barrier and saves ----------------
            // Two independent gates block damage: the boss state (intro/transition/dying) and the
            // health component's hit i-frames. The AI companion may strike the boss in a safe window
            // just before this check, so wait for BOTH before each blade (the old version only waited
            // for the state and failed intermittently when Kael's assist hit had just landed).
            // (2026-12-08) and a third: blows outside its openings harden its shell for a moment — the scripted blows
            // below come one after another outside any opening, so each waits for the shell too
            System.Func<bool> canTakeHit = () => !boss.Invulnerable && !encounter.Health.IsInvulnerable && !boss.ShellHardened;
            string Diagnose() => $"state={boss.State} healthIFrames={encounter.Health.IsInvulnerable} hp={encounter.Health.CurrentHealth} companion={follower.State}";
            // The companion's assist strikes during the 6 s fight leave the boss with an unpredictable amount
            // of health (sometimes 2): the blade checks below must not kill it before the finishing blow.
            // Start this step from full health (no grace i-frames) so it is deterministic.
            Assert.IsTrue(encounter != null && boss != null && !encounter.Health.IsDead, "the boss survives the free AI run: the companion never wins alone");
            yield return WaitUntil(() => !boss.Invulnerable, 4f);
            encounter.Health.RestoreTo(encounter.Health.MaximumHealth, 0f);
            yield return WaitUntil(canTakeHit, 4f);
            int hpA = encounter.Health.CurrentHealth;
            bool ceroHit = encounter.Health.ApplyDamage(1, CombatTeam2D.Protagonists, Vector2.zero, cero.GetComponent<MeleeAttack2D>());
            Assert.IsTrue(ceroHit, "Cero's blade damages the Sentinel | " + Diagnose());
            yield return WaitUntil(canTakeHit, 4f);
            int hpB = encounter.Health.CurrentHealth;
            bool kaelHit = encounter.Health.ApplyDamage(1, CombatTeam2D.Protagonists, Vector2.zero, kael.GetComponent<MeleeAttack2D>());
            Assert.IsTrue(kaelHit, "Kael's blade damages the Sentinel | " + Diagnose());
            Assert.Less(encounter.Health.CurrentHealth, hpB, "Kael's hit lowered health");
            Assert.Less(hpB, hpA, "Cero's hit lowered health");
            // GDD §11.2: the AI companion never wins the fight on its own
            if (director.Active != kael)
            {
                yield return WaitUntil(canTakeHit, 4f);
                encounter.Health.RestoreTo(1, 0f);
                encounter.Health.ApplyDamage(5, CombatTeam2D.Protagonists, Vector2.zero, kael.GetComponent<MeleeAttack2D>());
                Assert.IsFalse(encounter.Health.IsDead, "the inactive companion cannot land the killing blow | " + Diagnose());
            }
            yield return WaitUntil(canTakeHit, 4f);   // state gate + hit i-frames (same race as above)
            Assert.IsTrue(encounter.Health.ApplyDamage(99, CombatTeam2D.Protagonists), "finishing blow lands | " + Diagnose());
            Assert.AreEqual(BossState2D.Dying, boss.State, "defeat animation | " + boss.History);
            yield return WaitRealtime(1.2f);
            Capture("boss_11_dying");
            yield return WaitUntil(() => encounter == null || boss == null || boss.State == BossState2D.Dead, 4f);
            yield return WaitRealtime(.8f);
            Capture("boss_12_after");
            var arena = Object.FindAnyObjectByType<BossArena2D>();
            Assert.IsTrue(arena.Finished && !arena.Sealed, "the arena opens after the victory");
            Assert.IsTrue(GameSession.HasFlag("act1.boss.crimson_sentinel"), "victory recorded");
            Assert.NotNull(Object.FindAnyObjectByType<GreenAnomaly2D>(), "the green anomaly appears");
            Assert.IsTrue(SaveSystem.Exists(SaveSystem.DebugSlot) && SaveSystem.Read(SaveSystem.DebugSlot).flags.Contains("act1.boss.crimson_sentinel"), "the victory is saved");
            foreach (var puzzle in Object.FindObjectsByType<CoopBarrierPuzzle2D>()) Assert.IsTrue(puzzle.IsOpen, "the vital barrier stays open");
            yield return WaitRealtime(4f);   // reaction dialogue

            // 10. results → "Seguir explorando": dying afterwards still runs the death sequence
            // (regression 2026-11-16: the active protagonist kept moving in the death pose)
            var flow = Object.FindAnyObjectByType<Act1GameFlow2D>();
            var objectives = Object.FindAnyObjectByType<Act1ObjectiveController2D>();
            Assert.NotNull(flow, "Act I game flow present");
            Assert.NotNull(objectives, "Act I objectives present");
            objectives.RegisterSample();
            objectives.RegisterEnemyDefeated();
            flow.CompleteLevel();
            yield return WaitRealtime(.3f);
            // GDD P8: the Act I closes quietly and the way east into the Act II stays open (no blocking screen)
            Assert.IsFalse(director.IsLocked, "completing Act I never locks play");
            Assert.IsTrue(GameSession.HasFlag("act1.complete"), "Act I recorded as complete");
            var activeHealth = director.HealthOf(director.Active);
            activeHealth.ClearInvulnerability();
            activeHealth.ApplyDamage(999, CombatTeam2D.Hostile);
            yield return WaitRealtime(.3f);
            Assert.IsTrue(activeHealth.IsDead);
            Assert.IsTrue(director.IsDeathSequence, "death after the results still starts the death sequence");
            Assert.IsTrue(director.IsLocked, "a dead protagonist cannot be controlled");
            director.RespawnAtCheckpoint();
            yield return WaitRealtime(.3f);
            Assert.IsFalse(activeHealth.IsDead, "respawn revives");

            yield return new ExitPlayMode();
            SaveSystem.RootOverride = null;
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        }

        /// <summary>
        /// The report: "if it kills me it throws me out and there is no way back in". Fight, die inside the arena, wake at
        /// the last pulse and walk back in with a gamepad (the player's own input): the membrane must be open, the
        /// Sentinel must wake again, and the duel must be winnable from there.
        /// </summary>
        [UnityTest]
        public IEnumerator Boss_DeathInTheArena_WalkBackIn()
        {
            tempRoot = Path.Combine(Path.GetTempPath(), "InnerAbyssBossRetry_" + System.Guid.NewGuid().ToString("N"));
            SaveSystem.RootOverride = tempRoot;
            yield return new EnterPlayMode();
            yield return LoadArmedAct1();
            var director = GameplayDirector2D.Instance;
            BossEncounter2D encounter = null;
            foreach (var be in Object.FindObjectsByType<BossEncounter2D>()) if (be.GetComponent<CrimsonSentinelBoss2D>() != null) encounter = be;
            var boss = encounter.GetComponent<CrimsonSentinelBoss2D>();
            var cero = director.Cero;
            var health = director.HealthOf(cero);
            // the way a player arrives: through the pre-boss checkpoint, then into the arena
            cero.TryWarpTo(new Vector2(encounter.ArenaMinX - 2f, -3.1f));
            yield return WaitRealtime(.6f);
            cero.TryWarpTo(new Vector2(encounter.ArenaMinX + 5f, -3.1f));
            yield return WaitUntil(() => boss.State == BossState2D.Intro, 3f);
            yield return WaitUntil(() => boss.IntroDone, 6f);
            Assert.IsTrue(boss.IntroDone, "the fight started");
            // thrown past the sealed membrane (a blow, a charge): never left outside a fight that is still on
            var arena = Object.FindAnyObjectByType<BossArena2D>();
            cero.TryWarpTo(new Vector2(encounter.ArenaMinX - 3f, -3.1f));
            yield return WaitRealtime(.4f);
            Assert.Greater(cero.transform.position.x, encounter.ArenaMinX, "put back inside the sealed arena");
            Assert.Greater(arena.ReturnedInside, 0);
            health.ClearInvulnerability();
            health.ApplyDamage(999, CombatTeam2D.Hostile);
            yield return WaitRealtime(.6f);
            Assert.IsTrue(director.IsDeathSequence, "killed in the arena");
            director.RespawnAtCheckpoint();                     // «Despertar en el último pulso»
            yield return WaitRealtime(1.0f);
            Vector2 woke = cero.transform.position;
            Capture("boss_retry_woke");
            var pad = InputSystem.AddDevice<Gamepad>();
            string blockers = "";
            try
            {
                float target = encounter.ArenaMinX + 3f;
                for (float end = Time.realtimeSinceStartup + 8f; Time.realtimeSinceStartup < end && cero.transform.position.x < target;)
                {
                    InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = new Vector2(cero.transform.position.x < target ? 1f : 0f, 0f) });
                    yield return new WaitForFixedUpdate();
                }
                InputSystem.QueueStateEvent(pad, new GamepadState());
                foreach (var c in Physics2D.OverlapBoxAll(new Vector2(encounter.ArenaMinX - .35f, -1.2f), new Vector2(1.2f, 3.6f), 0f))
                    if (!c.isTrigger) blockers += $" {c.name}";
            }
            finally { InputSystem.RemoveDevice(pad); }
            Assert.Greater(cero.transform.position.x, encounter.ArenaMinX + 1f,
                $"walks back into the arena after dying (woke at {woke}, stopped at {(Vector2)cero.transform.position}; solid at the entry:{blockers})");
            yield return WaitUntil(() => boss.State == BossState2D.Intro || boss.IntroDone, 4f);
            Assert.IsTrue(boss.State == BossState2D.Intro || boss.IntroDone || encounter.Engaged, "the Sentinel wakes again");
            yield return new ExitPlayMode();
            SaveSystem.RootOverride = null;
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        }

        [UnityTest]
        public IEnumerator Capture_SisterSwordCeremony()
        {
            // Visual review aid only: captures the hand-off in Unity when INNER_ABYSS_CAPTURE_DIR is set.
            if (string.IsNullOrEmpty(CaptureDir)) { Assert.Pass("no capture folder requested"); yield break; }
            tempRoot = Path.Combine(Path.GetTempPath(), "InnerAbyssCap_" + System.Guid.NewGuid().ToString("N"));
            SaveSystem.RootOverride = tempRoot;
            yield return new EnterPlayMode();
            GameSession.StartNew(SaveSystem.DebugSlot);
            var load = SceneManager.LoadSceneAsync("SC_Act1_Prototype");
            while (!load.isDone) yield return null;
            yield return WaitRealtime(.3f);
            PrologueCinematic2D.Skip();
            yield return WaitRealtime(1f);
            var director = GameplayDirector2D.Instance;
            Capture("sword_00_awakening_unarmed");
            director.Cero.TryWarpTo(new Vector2(-3.6f, -3.0f));
            float t0 = Time.realtimeSinceStartup;
            var shots = new[] { 1.0f, 2.2f, 3.4f, 4.6f, 5.8f, 7.0f, 8.2f };
            int next = 0;
            while (Time.realtimeSinceStartup - t0 < 12f && next < shots.Length)
            {
                // advance dialogue lines slowly so every pose of the scene is captured
                if (Time.realtimeSinceStartup - t0 >= shots[next])
                {
                    Capture($"sword_{next + 1:00}");
                    next++;
                    if (Ui != null && Ui.Dialogue.IsOpen) Ui.Dialogue.Skip();
                }
                yield return null;
            }
            yield return WaitUntil(() => !SisterSwordCeremony2D.IsRunning, 15f);
            yield return WaitRealtime(.5f);
            Capture("sword_99_armed");
            Assert.IsTrue(GameSession.CeroHasSisterSword);
            yield return new ExitPlayMode();
            SaveSystem.RootOverride = null;
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        }
    
        [UnityTest]
        public IEnumerator Capture_PrologueAndWorld()
        {
            // Plays the real opening cinematic and captures it, then frames key prologue spots.
            if (string.IsNullOrEmpty(CaptureDir)) { Assert.Pass("no capture folder requested"); yield break; }
            tempRoot = Path.Combine(Path.GetTempPath(), "InnerAbyssCap2_" + System.Guid.NewGuid().ToString("N"));
            SaveSystem.RootOverride = tempRoot;
            yield return new EnterPlayMode();
            GameSession.StartNew(SaveSystem.DebugSlot);
            var load = SceneManager.LoadSceneAsync("SC_Act1_Prototype");
            while (!load.isDone) yield return null;
            float t0 = Time.realtimeSinceStartup;
            var shots = new[] { .5f, 3.5f, 6.5f, 9.5f, 12.5f, 15f, 16.6f, 18.5f, 20.5f, 23f };
            for (int i = 0; i < shots.Length; i++)
            {
                while (Time.realtimeSinceStartup - t0 < shots[i]) yield return null;
                Capture($"prologue_{i:00}");
            }
            yield return WaitUntil(() => !PrologueCinematic2D.IsRunning, 10f);
            Assert.IsFalse(PrologueCinematic2D.IsRunning, "the prologue ends and gives control");
            yield return WaitRealtime(1f);
            var director = GameplayDirector2D.Instance;
            Capture("world_00_capsule_gameplay");
            foreach (var spot in new[] { new Vector2(-50.6f, 0.7f), new Vector2(-45f, 6.1f), new Vector2(-37f, -6.9f), new Vector2(-20f, -3.1f), new Vector2(-6f, -11.9f), new Vector2(-14f, 8.3f), new Vector2(15f, -11.9f) })
            {
                director.Cero.TryWarpTo(spot);
                yield return WaitRealtime(1.6f);
                Capture($"world_{spot.x:+00;-00}_{spot.y:+00;-00}");
            }

            // 5. the reveal of the organism (first time the shaft top is reached)
            director.Cero.TryWarpTo(new Vector2(-49.1f, 7.1f));
            yield return WaitRealtime(1.4f);
            Capture("reveal_01");
            yield return WaitRealtime(1.6f);
            Capture("reveal_02");
            yield return WaitUntil(() => !director.IsLocked, 4f);

            // movement sequences on the floor of the meeting fold (animation review)
            var cero = director.Cero;
            cero.TryWarpTo(new Vector2(-26f, -3.1f));
            yield return WaitRealtime(.8f);
            Capture("motion_00_idle");
            for (int f = 0; f < 40; f++)
            {
                cero.ApplyImpulseVelocity(new Vector2(6.2f, cero.Velocity.y));
                yield return new WaitForFixedUpdate();
                if (f == 3) Capture("motion_01_run_start");
                if (f == 20) Capture("motion_02_run");
                if (f == 26) Capture("motion_03_run");
            }
            yield return null;
            Capture("motion_04_brake");
            yield return WaitRealtime(.6f);
            cero.ApplyImpulseVelocity(new Vector2(3f, 11f));
            yield return WaitRealtime(.12f);
            Capture("motion_05_jump");
            yield return WaitUntil(() => cero.Velocity.y < 1f, 2f);
            Capture("motion_06_apex");
            yield return WaitUntil(() => cero.Velocity.y < -4f, 2f);
            Capture("motion_07_fall");
            yield return WaitUntil(() => cero.IsGrounded, 3f);
            yield return null;
            Capture("motion_08_land");

            // the organic map: partial exploration, then the whole region known
            var ui = Ui;
            ui.Map.Open();
            yield return WaitRealtime(.5f);
            CaptureWithUi("map_01_explored_so_far");
            ui.Map.Close();
            foreach (var room in director.Layout.rooms)
                if (!room.secret) GameSession.MarkCellVisited($"room|{director.SceneName}|{room.id}");
            foreach (var flag in new[] { "act1.shortcut.cavebridge", "act1.gate.veins_veil", "act1.gate.roots_veil", "act1.shortcut.lowerlift" }) GameSession.SetFlag(flag);
            yield return null;
            ui.Map.Open();
            yield return WaitRealtime(.5f);
            CaptureWithUi("map_02_region_known");
            ui.Map.Close();
            yield return null;
            yield return new ExitPlayMode();
            SaveSystem.RootOverride = null;
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        }

        private static void CaptureView(string name, Vector2 center, float size)
        {
            var cam = Camera.main;
            if (cam == null) return;
            var p = cam.transform.position;
            float s = cam.orthographicSize;
            cam.transform.position = new Vector3(center.x, center.y, p.z);
            cam.orthographicSize = size;
            Capture(name);
            cam.transform.position = p;
            cam.orthographicSize = s;
        }

        /// <summary>
        /// The articulated Crimson Sentinel (Codex's production pieces, Resources/Enemies/v4): built from the parts, feet
        /// planted, membranes alive, the five patterns with anticipation/strike/recovery, a hurt reaction, the transformation
        /// on the same rig (fissures under the closed shell, then the opening), phase II, the defeat and the green anomaly —
        /// with Game View captures of each moment and the rig's cost per frame.
        /// </summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Boss_Sentinel_ArticulatedRig()
        {
            tempRoot = Path.Combine(Path.GetTempPath(), "InnerAbyssSentinelRig_" + System.Guid.NewGuid().ToString("N"));
            SaveSystem.RootOverride = tempRoot;
            yield return new EnterPlayMode();
            yield return LoadArmedAct1();
            var director = GameplayDirector2D.Instance;
            BossEncounter2D encounter = null;
            foreach (var be in Object.FindObjectsByType<BossEncounter2D>()) if (be.GetComponent<CrimsonSentinelBoss2D>() != null) encounter = be;
            var boss = encounter.GetComponent<CrimsonSentinelBoss2D>();
            var rigAnim = boss.GetComponent<BossRigAnimator2D>();
            var rig = rigAnim.Articulated;
            Assert.NotNull(rig, "the Sentinel is built from the production pieces");
            Assert.GreaterOrEqual(rig.Pieces, 45, "pelvis, thorax, neck, head, six eyes, three cores, shells and variants, plates, fissures, five membranes and variants, four legs");
            Assert.AreEqual(22, encounter.Health.MaximumHealth, "22 points of life, unchanged");
            var cero = director.Cero;
            var kael = director.Kael;
            director.HealthOf(cero).GrantInvulnerability(300f);
            director.HealthOf(kael).GrantInvulnerability(300f);
            cero.TryWarpTo(new Vector2(79.6f, -3.1f));
            yield return WaitUntil(() => boss.State == BossState2D.Intro, 2f);
            boss.AutoAttacks = false;
            yield return WaitRealtime(.7f);
            CaptureView("sentinel_v4_00_roar", (Vector2)boss.transform.position + Vector2.up * 2.1f, 3.4f);
            yield return WaitUntil(() => boss.IntroDone, 5f);
            yield return WaitUntil(() => !director.IsLocked, 2f);
            kael.GetComponent<CompanionFollower2D>().enabled = false;
            float floorY = boss.transform.position.y;
            Vector2 Frame() => (Vector2)boss.transform.position + Vector2.up * 2.1f;
            yield return WaitRealtime(.6f);

            // 1. idle: heavy breath, planted feet, the membranes moving each on its own
            float footDrift = 0f, memMin = 999f, memMax = -999f;
            Vector2 near0 = rig.FootPosition(0) - (Vector2)boss.transform.position, fore0 = rig.FootPosition(1) - (Vector2)boss.transform.position;
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                if (boss.State == BossState2D.Idle)
                {
                    footDrift = Mathf.Max(footDrift, Mathf.Abs((rig.FootPosition(0) - (Vector2)boss.transform.position).y - near0.y),
                        Mathf.Abs((rig.FootPosition(1) - (Vector2)boss.transform.position).y - fore0.y));
                    memMin = Mathf.Min(memMin, rig.MembraneAngle(1)); memMax = Mathf.Max(memMax, rig.MembraneAngle(1));
                }
                yield return null;
            }
            Assert.Less(footDrift, .12f, "the feet stay planted while it breathes");
            Assert.Greater(memMax - memMin, .8f, "the membranes move");
            Assert.AreEqual("alert", rig.Eye);
            CaptureView("sentinel_v4_01_idle_p1", Frame(), 3.4f);
            float side = boss.transform.position.x - 3f > 69f ? -1f : 1f;   // the arena starts at x = 68 (boss.arenaMinX)

            // 2. ground slam: the near foreleg rises, then strikes with the impact
            cero.TryWarpTo(new Vector2(boss.transform.position.x + side * 2.2f, -3.1f));
            yield return WaitRealtime(.2f);
            float foreIdle = rig.LegAngle(1, 0);
            boss.ForceAttack(SentinelAttack2D.Slam);
            yield return WaitRealtime(.45f);
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(foreIdle, rig.LegAngle(1, 0))), 10f, "the foreleg is raised for the slam");
            Assert.AreEqual("attack", rig.Eye);
            CaptureView("sentinel_v4_02_slam_windup", Frame(), 3.4f);
            yield return WaitUntil(() => boss.State == BossState2D.Attack, 2f);
            yield return WaitRealtime(.08f);
            CaptureView("sentinel_v4_03_slam_impact", Frame(), 3.4f);
            yield return WaitUntil(() => boss.State == BossState2D.Idle, 4f);

            // 3. charge: low and loaded, then the gallop
            cero.TryWarpTo(new Vector2(boss.transform.position.x + side * 6f, -3.1f));
            yield return WaitRealtime(.2f);
            boss.ForceAttack(SentinelAttack2D.Charge);
            yield return WaitRealtime(.5f);
            CaptureView("sentinel_v4_04_charge_windup", Frame(), 3.4f);
            yield return WaitUntil(() => boss.State == BossState2D.Attack, 2f);
            yield return WaitRealtime(.2f);
            CaptureView("sentinel_v4_05_charge", Frame(), 3.8f);
            yield return WaitUntil(() => boss.State == BossState2D.Idle, 5f);

            // 4. jump: crouch, take off with the hind legs, tucked in the air, four-foot landing
            boss.ForceAttack(SentinelAttack2D.Jump);
            yield return WaitRealtime(.4f);
            CaptureView("sentinel_v4_06_jump_windup", Frame(), 3.4f);
            yield return WaitUntil(() => boss.AnimationState == "jump", 2f);
            yield return WaitRealtime(.12f);
            float tucked = Mathf.Abs(Mathf.DeltaAngle(foreIdle, rig.LegAngle(1, 0)));
            CaptureView("sentinel_v4_07_jump_air", Frame(), 4.2f);
            yield return WaitUntil(() => boss.AnimationState == "land", 3f);
            yield return WaitRealtime(.05f);
            CaptureView("sentinel_v4_08_jump_land", Frame(), 3.4f);
            Assert.Greater(tucked, 8f, "the legs fold in the air");
            yield return WaitUntil(() => boss.State == BossState2D.Idle, 4f);

            // 5. defensive burst: the shell closes over the core, then flares open with the pulse
            cero.TryWarpTo(new Vector2(boss.transform.position.x + side * 2f, -3.1f));
            yield return WaitRealtime(.2f);
            boss.ForceAttack(SentinelAttack2D.Burst);
            yield return WaitRealtime(.42f);
            CaptureView("sentinel_v4_09_burst_windup", Frame(), 3.4f);
            yield return WaitUntil(() => boss.State == BossState2D.Attack, 2f);
            yield return WaitRealtime(.1f);
            Assert.Greater(rig.ShellOpen, .25f, "the plates flare open with the pulse");
            CaptureView("sentinel_v4_10_burst", Frame(), 3.4f);
            yield return WaitUntil(() => boss.State == BossState2D.Idle, 4f);

            // 6. orbs: the neck draws back, the core charges, the orbs leave
            cero.TryWarpTo(new Vector2(boss.transform.position.x + side * 5f, -3.1f));
            yield return WaitRealtime(.2f);
            boss.ForceAttack(SentinelAttack2D.Orbs);
            yield return WaitRealtime(.45f);
            CaptureView("sentinel_v4_11_orbs_windup", Frame(), 3.4f);
            yield return WaitUntil(() => boss.State == BossState2D.Attack, 2f);
            yield return WaitRealtime(.1f);
            CaptureView("sentinel_v4_12_orbs", Frame() + new Vector2(side * 1.2f, .4f), 3.8f);
            yield return WaitUntil(() => boss.State == BossState2D.Idle, 4f);

            // 7. a hurt reaction
            yield return WaitUntil(() => !boss.Invulnerable && boss.State == BossState2D.Idle, 3f);
            encounter.Health.ApplyDamage(1, CombatTeam2D.Protagonists);
            yield return WaitRealtime(.08f);
            CaptureView("sentinel_v4_13_hurt", Frame(), 3.4f);

            // 8. the transformation on the same rig: fissures under the closed shell, then the shell opens
            int pieces = rig.Pieces;
            Vector2 headBefore = rig.HeadPosition - (Vector2)boss.transform.position;
            yield return WaitUntil(() => !boss.Invulnerable && boss.State != BossState2D.Stunned, 3f);
            yield return WaitRealtime(.6f);   // past the hit's brief invulnerability
            encounter.Health.ClearInvulnerability();
            int toHalf = encounter.Health.CurrentHealth - encounter.Health.MaximumHealth / 2;
            encounter.Health.ApplyDamage(Mathf.Max(1, toHalf), CombatTeam2D.Protagonists);
            yield return null;
            Assert.AreEqual(BossState2D.PhaseTransition, boss.State, boss.State + " hp " + encounter.Health.CurrentHealth);
            yield return WaitRealtime(.75f);
            Assert.Greater(rigAnim.CrackProgress, .3f, "fissures first");
            Assert.AreEqual(0f, rigAnim.RevealProgress, 1e-3f, "the shell still closed");
            Assert.AreEqual("transform", rig.Eye);
            CaptureView("sentinel_v4_14_phase_cracks", Frame(), 3.4f);
            yield return WaitUntil(() => rigAnim.RevealProgress > .45f, 2f);
            Assert.GreaterOrEqual(rigAnim.ShardsThrown, 8, "the eight shell fragments break away");
            CaptureView("sentinel_v4_15_phase_opening", Frame(), 3.4f);
            yield return WaitUntil(() => boss.State != BossState2D.PhaseTransition, 3f);
            yield return WaitRealtime(.8f);
            Assert.AreSame(rig, rigAnim.Articulated, "the same rig");
            Assert.AreEqual(pieces, rig.Pieces, "no piece replaced by another body");
            Assert.AreEqual(1f, rigAnim.RevealProgress, 1e-3f);
            Assert.IsTrue(rigAnim.CoreVisible, "core exposed");
            Assert.AreEqual("fury", rig.Eye);
            Assert.Less(Vector2.Distance(headBefore, rig.HeadPosition - (Vector2)boss.transform.position), .6f, "the same head in its place");
            CaptureView("sentinel_v4_16_idle_p2", Frame(), 3.4f);
            cero.TryWarpTo(new Vector2(boss.transform.position.x + side * 2.2f, -3.1f));
            boss.ForceAttack(SentinelAttack2D.Slam);
            yield return WaitUntil(() => boss.State == BossState2D.Attack, 2f);
            yield return WaitRealtime(.06f);
            CaptureView("sentinel_v4_17_slam_p2", Frame(), 3.4f);

            // 9. cost of the rig
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 400; i++) rig.Tick(1f / 60f);
            sw.Stop();
            float perTick = (float)sw.Elapsed.TotalMilliseconds / 400f;
            Debug.Log($"[SentinelRig] {rig.Pieces} pieces, Tick {perTick:0.000} ms");
            Assert.Less(perTick, .6f, "well under a millisecond per frame");

            // 10. defeat: a support gives, the collapse, the core fades, the anomaly; the arena opens, the victory saved
            yield return WaitUntil(() => !boss.Invulnerable, 4f);
            cero.TryWarpTo(new Vector2(boss.transform.position.x + side * 5f, -3.1f));
            encounter.Health.ClearInvulnerability();
            encounter.Health.ApplyDamage(99, CombatTeam2D.Protagonists);
            yield return WaitUntil(() => boss.State == BossState2D.Dying, 2f);
            yield return WaitRealtime(.9f);
            Assert.AreEqual("exhausted", rig.Eye);
            CaptureView("sentinel_v4_18_defeat_give", Frame(), 3.4f);
            yield return WaitRealtime(.9f);
            CaptureView("sentinel_v4_19_defeat_collapse", Frame(), 3.4f);
            yield return WaitUntil(() => Object.FindAnyObjectByType<GreenAnomaly2D>() != null, 3f);
            var anomaly = Object.FindAnyObjectByType<GreenAnomaly2D>();
            Assert.NotNull(anomaly, "the green anomaly appears");
            yield return WaitRealtime(1.3f);
            CaptureView("sentinel_v4_20_anomaly", (Vector2)anomaly.transform.position + Vector2.up * .6f, 1.8f);
            yield return WaitUntil(() => encounter.Arena.Finished && !encounter.Arena.Sealed, 4f);
            Assert.IsTrue(encounter.Arena.Finished && !encounter.Arena.Sealed, "the arena opens after the victory");
            Assert.IsTrue(GameSession.HasFlag("act1.boss.crimson_sentinel"), "victory recorded");
            yield return new ExitPlayMode();
        }
    }
}
