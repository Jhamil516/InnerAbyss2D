using System.Collections;
using System.IO;
using System.Text;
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

namespace InnerAbyss2D.Tests
{
    /// <summary>
    /// Human QA fixes (2026-12-09, playtest by the user and three classmates): retrying the Madre de las Esporas after
    /// dying, the Guardián del Umbral only fighting inside its sealed arena, the Act III high seal reachable by walking
    /// and jumping, the guide arrow, the Tab switch feedback and the companion incapacitation rule. Movement is driven
    /// through a virtual gamepad (the same input path as a player), not teleports, wherever reachability is the claim.
    /// "[QA]" lines go to Logs/InnerAbyss_QaHuman.txt; captures with INNER_ABYSS_CAPTURE_DIR.
    /// </summary>
    public sealed class InnerAbyssQaHumanTests
    {
        private const string LogFile = "Logs/InnerAbyss_QaHuman.txt";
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
            Debug.Log("[QA] " + line);
            Directory.CreateDirectory("Logs");
            File.AppendAllText(LogFile, line + "\n");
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

        private static IEnumerator WaitFor(System.Func<bool> condition, float timeout)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (Time.realtimeSinceStartup < end && !condition())
            {
                var ui = Ui;
                if (ui != null && ui.Dialogue.IsOpen) ui.Dialogue.Skip();
                yield return null;
            }
        }

        private static void SetPad(Gamepad pad, Vector2 stick, bool jump = false)
        {
            var state = new GamepadState { leftStick = stick };
            if (jump) state = state.WithButton(GamepadButton.South);
            InputSystem.QueueStateEvent(pad, state);
            InputSystem.Update();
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

        /// <summary>Holds the stick towards <paramref name="dir"/> until the condition holds (or the time runs out).</summary>
        private static IEnumerator Walk(Gamepad pad, float dir, System.Func<bool> until, float timeout)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (Time.realtimeSinceStartup < end && !until())
            {
                SetPad(pad, new Vector2(dir, 0f));
                var ui = Ui;
                if (ui != null && ui.Dialogue.IsOpen) ui.Dialogue.Skip();
                yield return null;
            }
            SetPad(pad, Vector2.zero);
        }

        /// <summary>Main camera plus the overlay canvases (the HUD and screens are in the picture).</summary>
        public static IEnumerator Capture(string name)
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
        }

        private static readonly string[] Act2DFlags =
        {
            GameSession.CeroSwordFlag, SisterSwordCeremony2D.MeetingFlag, "act1.boss.crimson_sentinel", "act1.complete",
            "act2.entered", "act2.mirador", "act2.synchrony_solved", Synchrony2D.UnlockFlag, "act2.dialogue.antechamber", "act2.boss_intro_seen"
        };

        /// <summary>The death screen's own button (selected on open) pressed with the gamepad's A, as a player would.</summary>
        private static IEnumerator DieAndRetry(Gamepad pad, GameplayDirector2D director, string label)
        {
            var active = director.Active;
            var health = active.GetComponent<CombatHealth2D>();
            health.ClearInvulnerability();
            health.ApplyDamage(999, CombatTeam2D.Hostile);
            yield return WaitFor(() => director.IsDeathSequence && Ui != null && Ui.Death != null && Ui.Death.IsOpen, 6f);
            Assert.IsTrue(director.IsDeathSequence, label + ": the death sequence starts");
            yield return Wait(1.2f);
            yield return Capture("qa_" + label + "_death");
            yield return Press(pad, GamepadButton.South);
            yield return WaitFor(() => !director.IsDeathSequence, 4f);
            Assert.IsFalse(director.IsDeathSequence, label + ": «Despertar en el último pulso» respawns");
            yield return Wait(1f);
        }

        // ================================================================== A. Madre de las Esporas
        [UnityTest]
        public IEnumerator Qa_Mother_DieRetryReenterAndWin()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssQaA_" + System.Guid.NewGuid().ToString("N"));
            File.WriteAllText(LogFile, string.Empty);
            yield return new EnterPlayMode();
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                yield return LoadGameplay(Act2DFlags);
                GameSession.UnlockPower(PowerIds.CeroInfiltration);
                GameSession.UnlockPower(PowerIds.KaelPurifyingCut);
                var director = GameplayDirector2D.Instance;
                director.ApplyWeaponState();
                var cero = director.Cero;
                var kael = director.Kael;
                const float F = 27.2f;
                var boss = SporeMotherBoss2D.Instance;
                Assert.NotNull(boss);
                var health = boss.GetComponent<CombatHealth2D>();
                var encounter = boss.GetComponent<BossEncounter2D>();

                // walk from the Cámara del Polen through the pre-boss pulse into the throne
                cero.TryWarpTo(new Vector2(250.5f, F + .1f));
                kael.TryWarpTo(new Vector2(249.6f, F + .1f));
                yield return Wait(1f);
                yield return Walk(pad, 1f, () => boss.State != MotherState2D.Dormant, 10f);
                Log($"A first entry: state={boss.State} sealed={boss.Sealed} cero={cero.transform.position} cp={GameSession.RetryCheckpoint.id}@{GameSession.RetryCheckpoint.position}");
                Assert.AreEqual("act2.cp.throne", GameSession.RetryCheckpoint.id, "the pre-boss pulse is registered on the way in");
                Assert.AreEqual(MotherState2D.Intro, boss.State, "she awakens when the protagonists walk in");
                Assert.IsTrue(boss.Sealed);
                yield return Wait(3.5f);
                yield return Capture("qa_mother_1_fight");

                for (int attempt = 1; attempt <= 3; attempt++)
                {
                    // attempt 2: Kael is the active one and Cero is already kneeling (the case of the playtest screenshot)
                    if (attempt == 2)
                    {
                        director.Switcher.SetActiveCharacter(kael);
                        yield return Wait(.3f);
                        var ch = cero.GetComponent<CombatHealth2D>();
                        ch.ClearInvulnerability();
                        ch.ApplyDamage(999, CombatTeam2D.Hostile);
                        yield return Wait(.6f);
                        Log($"A attempt 2: cero downed={ch.IsDead}");
                    }
                    // attempt 3: die in phase II with hazards on the floor
                    if (attempt == 3)
                    {
                        boss.EnterPhaseTwo();
                        yield return WaitFor(() => boss.State == MotherState2D.Observe, 5f);
                        boss.ForceAttack(MotherAttack2D.ToxicCloud);
                        yield return Wait(.8f);
                    }
                    yield return DieAndRetry(pad, director, "mother_attempt" + attempt);
                    var active = director.Active;
                    var other = active == cero ? kael : cero;
                    int hazards = Object.FindObjectsByType<MotherHazard2D>().Length + Object.FindObjectsByType<TelegraphMarker2D>().Length;
                    Log($"A attempt {attempt} after retry: active={active.name}@{active.transform.position} other={other.name}@{other.transform.position} "
                        + $"state={boss.State} sealed={boss.Sealed} engaged={encounter.Engaged} hp={health.CurrentHealth}/{health.MaximumHealth} phase2={boss.IsPhaseTwo} "
                        + $"hazards={hazards} locked={director.IsLocked} switch={director.Switcher.SwitchingAllowed} otherDead={other.GetComponent<CombatHealth2D>().IsDead}");
                    yield return Capture("qa_mother_attempt" + attempt + "_checkpoint");
                    Assert.Less(Mathf.Abs(active.transform.position.x - 256.6f), 2f, "back at the pre-boss pulse");
                    Assert.Less(active.transform.position.x, boss.ArenaMinX, "the pulse is outside the throne");
                    Assert.AreEqual(MotherState2D.Dormant, boss.State, "the fight resets");
                    Assert.IsFalse(boss.Sealed, "the root curtain opens again");
                    Assert.AreEqual(health.MaximumHealth, health.CurrentHealth, "she is whole again");
                    Assert.IsFalse(boss.IsPhaseTwo);
                    Assert.AreEqual(0, hazards, "no hazard of the last attempt is left");
                    Assert.IsFalse(director.IsLocked, "control is back");
                    Assert.IsFalse(other.GetComponent<CombatHealth2D>().IsDead, "the companion stands again after the retry");
                    Assert.IsTrue(director.Switcher.SwitchingAllowed, "Tab works after the retry");

                    // walk back in, as a player: the encounter must start again
                    yield return Walk(pad, 1f, () => boss.State != MotherState2D.Dormant, 10f);
                    Log($"A attempt {attempt} re-entry: state={boss.State} sealed={boss.Sealed} active={director.Active.transform.position}");
                    Assert.AreEqual(MotherState2D.Intro, boss.State, "walking back in wakes her again | " + boss.History);
                    Assert.IsTrue(boss.Sealed && encounter.Engaged && director.ActiveBoss == encounter);
                    yield return WaitFor(() => BodyX(other) > boss.ArenaMinX - .1f, 1.5f);
                    Assert.Greater(BodyX(other), boss.ArenaMinX - .1f, "the companion is inside too");
                    yield return Wait(2f);
                    yield return Capture("qa_mother_attempt" + attempt + "_arena");
                }

                // after the retries she can still be beaten and the way east opens
                foreach (var m in new[] { cero, kael }) m.GetComponent<CombatHealth2D>().GrantInvulnerability(120f);
                for (int round = 0; round < 14 && !health.IsDead; round++)
                {
                    yield return WaitFor(() => boss.State == MotherState2D.Vulnerable || boss.State == MotherState2D.Observe || health.IsDead, 6f);
                    if (boss.State == MotherState2D.Observe)
                    {
                        boss.ForceAttack(round % 2 == 0 ? MotherAttack2D.PetalSweep : MotherAttack2D.RootEruption);
                        yield return WaitFor(() => boss.State == MotherState2D.Vulnerable || health.IsDead, 5f);
                    }
                    foreach (var n in boss.Nodules)
                        for (int i = 0; i < 10 && !n.Broken && n.IsOpen && boss.State == MotherState2D.Vulnerable; i++)
                        {
                            n.OnSwordCut(null, Vector2.right);
                            yield return Wait(.24f);
                        }
                    yield return WaitFor(() => boss.State != MotherState2D.Vulnerable || health.IsDead, 4f);
                }
                Assert.IsTrue(health.IsDead, "she can be beaten after the retries | " + boss.History);
                yield return WaitFor(() => GameSession.HasFlag("act2.boss_defeated"), 12f);
                Assert.IsTrue(GameSession.HasFlag("act2.boss_defeated"));
                FlowDoor2D throneDoor = null;
                foreach (var d in Object.FindObjectsByType<FlowDoor2D>()) if (d.Id == "act2.door.throne_roots") throneDoor = d;
                yield return WaitFor(() => throneDoor != null && throneDoor.IsOpen, 3f);
                Assert.IsTrue(throneDoor.IsOpen, "victory opens the way to D04");
                yield return Walk(pad, 1f, () => director.Active.transform.position.x > 284f, 10f);
                Log($"A after victory: active={director.Active.transform.position}");
                Assert.Greater(director.Active.transform.position.x, 284f, "the protagonist walks on to the Membrana de la Elección");
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
            }
            yield return new ExitPlayMode();
        }

        private static readonly string[] CityFlags =
        {
            GameSession.CeroSwordFlag, SisterSwordCeremony2D.MeetingFlag, "act1.boss.crimson_sentinel", "act1.complete",
            "act2.entered", "act2.mirador", "ability.double_jump", "act2.synchrony_solved", Synchrony2D.UnlockFlag,
            "act2.boss.spore_mother", "act2.boss_defeated", "act2.choice.regenerate", "act2.complete",
            "A3_ArrivalSeen", "A3_CityEntryAuthorized", "A3_CityHubVisited"
        };

        // ================================================================== B. Guardián del Umbral
        [UnityTest, Timeout(300000)]
        public IEnumerator Qa_Guardian_OnlyFightsInsideItsArena()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssQaB_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                yield return LoadGameplay(CityFlags);
                foreach (var f in new[] { "A3_ClinicVisited", "A3_LabEntranceOpen", "act3.gate.sample_sphincter", "A3_ArchiveFragmentsRead",
                                          "ability.triple_jump", "CeroTripleJumpUnlocked", "act3.gate.threshold", "A3_ThreeSealsOpen", "A3_PreBossTalkSeen" })
                    GameSession.SetFlag(f);
                GameSession.UnlockPower(PowerIds.CeroInfiltration);
                GameSession.UnlockPower(PowerIds.KaelPurifyingCut);
                var director = GameplayDirector2D.Instance;
                director.ApplyWeaponState();
                var cero = director.Cero;
                var kael = director.Kael;
                const float FT = 39.8f;
                var boss = ThresholdGuardianBoss2D.Instance;
                Assert.NotNull(boss);
                var health = boss.GetComponent<CombatHealth2D>();
                var encounter = boss.GetComponent<BossEncounter2D>();
                var ceroHealth = cero.GetComponent<CombatHealth2D>();

                // 1. before entering: from the antechamber, up to the edge of the arena, nothing engages and nothing hits
                cero.TryWarpTo(new Vector2(511.0f, FT + .1f));
                kael.TryWarpTo(new Vector2(510.0f, FT + .1f));
                yield return Wait(1f);
                yield return Walk(pad, 1f, () => BodyX(cero) > 520.6f, 6f);   // standing in the doorway, past the checkpoint
                int hp0 = ceroHealth.CurrentHealth;
                yield return Wait(3f);
                Log($"B outside: cero={cero.transform.position} state={boss.State} engaged={encounter.Engaged} sealed={boss.Sealed} hp {hp0}->{ceroHealth.CurrentHealth} cp={GameSession.RetryCheckpoint.id}");
                yield return Capture("qa_guardian_1_entrance");
                Assert.AreEqual(GuardianState2D.Dormant, boss.State, "the Guardian sleeps while the protagonists stand at the entrance");
                Assert.IsFalse(encounter.Engaged || boss.Sealed);
                Assert.AreEqual(hp0, ceroHealth.CurrentHealth, "no blow reaches the entrance");

                // 2. inside: the fight starts and the arena seals behind them
                yield return Walk(pad, 1f, () => boss.State != GuardianState2D.Dormant, 6f);
                Log($"B inside: cero={cero.transform.position} state={boss.State} sealed={boss.Sealed}");
                Assert.AreEqual(GuardianState2D.Intro, boss.State);
                Assert.IsTrue(boss.Sealed && encounter.Engaged);
                Assert.Greater(BodyX(cero), boss.ArenaMinX);
                yield return Wait(2.5f);
                yield return Capture("qa_guardian_2_sealed");

                // 3. die and retry: back at the checkpoint, the arena open, the Guardian asleep and whole, nobody hit
                health.ApplyDamage(4, CombatTeam2D.Protagonists);
                yield return DieAndRetry(pad, director, "guardian");
                int hp1 = director.Active.GetComponent<CombatHealth2D>().CurrentHealth;
                yield return Wait(2.5f);
                Log($"B after retry: active={director.Active.transform.position} state={boss.State} sealed={boss.Sealed} engaged={encounter.Engaged} hp={health.CurrentHealth}/{health.MaximumHealth} playerHp {hp1}->{director.Active.GetComponent<CombatHealth2D>().CurrentHealth}");
                yield return Capture("qa_guardian_3_retry");
                Assert.Less(BodyX(director.Active), boss.ArenaMinX, "the checkpoint is outside the arena");
                Assert.AreEqual(GuardianState2D.Dormant, boss.State, "the fight resets and does not restart by itself");
                Assert.IsFalse(boss.Sealed || encounter.Engaged);
                Assert.AreEqual(health.MaximumHealth, health.CurrentHealth);
                Assert.AreEqual(hp1, director.Active.GetComponent<CombatHealth2D>().CurrentHealth, "no blow through the closed barrier");

                // 4. walking back in starts it again
                yield return Walk(pad, 1f, () => boss.State != GuardianState2D.Dormant, 8f);
                Assert.AreEqual(GuardianState2D.Intro, boss.State, "walking in wakes it again | " + boss.History);
                Assert.IsTrue(boss.Sealed);

                // 5. safety net: if the active protagonist ever ends up outside the sealed arena, the fight is released
                cero.GetComponent<CombatHealth2D>().GrantInvulnerability(60f);
                kael.GetComponent<CombatHealth2D>().GrantInvulnerability(60f);
                yield return Wait(1.5f);
                director.Active.TryWarpTo(new Vector2(514.0f, FT + .1f));
                yield return WaitFor(() => !boss.Sealed, 2.5f);
                Log($"B stranded: state={boss.State} sealed={boss.Sealed} releases={encounter.StrandedReleases}");
                Assert.IsFalse(boss.Sealed, "a fight with the player outside the sealed arena is released");
                Assert.AreEqual(GuardianState2D.Dormant, boss.State);
                Assert.AreEqual(1, encounter.StrandedReleases);

                // 6. victory keeps its behaviour: the arena opens and the door of the Registros with it
                yield return Walk(pad, 1f, () => boss.State != GuardianState2D.Dormant, 8f);
                Assert.AreNotEqual(GuardianState2D.Dormant, boss.State);
                yield return WaitFor(() => boss.State == GuardianState2D.Stalk, 6f);
                boss.AutoAttacks = false;
                for (int i = 0; i < 60 && !health.IsDead; i++)
                {
                    if (boss.State == GuardianState2D.Stalk) boss.ForceAttack(GuardianAttack2D.DashCut);
                    yield return WaitFor(() => boss.Vulnerable || health.IsDead, 3f);
                    if (boss.Vulnerable) health.ApplyDamage(3, CombatTeam2D.Protagonists);
                    yield return Wait(.3f);
                }
                Assert.IsTrue(health.IsDead, "the Guardian can be beaten | " + boss.History);
                yield return WaitFor(() => !boss.Sealed && !director.IsLocked, 15f);
                Assert.IsFalse(boss.Sealed, "the arena opens after the victory");
                FlowDoor2D records = null;
                foreach (var d in Object.FindObjectsByType<FlowDoor2D>()) if (d.Id == "act3.door.records") records = d;
                yield return WaitFor(() => records != null && records.IsOpen, 4f);
                Assert.IsTrue(records.IsOpen, "the door of the Registros opens");
                yield return Capture("qa_guardian_4_victory");
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
            }
            yield return new ExitPlayMode();
        }

        private static float BodyX(Component motor) =>
            motor.TryGetComponent(out Rigidbody2D rb) ? rb.position.x : motor.transform.position.x;

        private static Vector2 BodyPos(Component motor) =>
            motor.TryGetComponent(out Rigidbody2D rb) ? rb.position : (Vector2)motor.transform.position;

        /// <summary>
        /// A player's hop with the gamepad: jump, steer towards <paramref name="approachX"/> while still below the target
        /// surface, then towards <paramref name="tx"/>; air jumps (double / triple) only once the rise is spent. Succeeds
        /// when the body stands on the surface at <paramref name="top"/> near tx. Returns through <paramref name="result"/>.
        /// </summary>
        private static IEnumerator Hop(Gamepad pad, CharacterMotor2D m, float approachX, float tx, float top, bool[] result, float timeout = 5f, float sag = .4f)
        {
            result[0] = false;
            float end = Time.realtimeSinceStartup + timeout;
            int presses = 0;
            bool pressed = false;
            float pressFrames = 0;
            bool left = false;   // has left the ground once
            var trace = new StringBuilder();
            int frame = 0;
            while (Time.realtimeSinceStartup < end)
            {
                Vector2 p = BodyPos(m);
                bool grounded = m.IsGrounded;
                if (frame++ % 8 == 0) trace.Append($" [{p.x:0.00},{p.y:0.00} g{(grounded ? 1 : 0)} vy{m.Velocity.y:0.0} j{presses}]");
                if (!grounded) left = true;
                // membranes give under the feet (up to ~1.4 u): standing on one counts as being on it
                if (grounded && left && p.y > top - sag && p.y < top + .4f && Mathf.Abs(p.x - tx) < 1.6f) { result[0] = true; break; }
                bool above = p.y > top + .15f;
                float goal = above ? tx : approachX;
                float dx = goal - p.x;
                float stick = Mathf.Abs(dx) > .15f ? Mathf.Clamp(dx * 1.5f, -1f, 1f) : 0f;
                bool wantJump;
                if (grounded) wantJump = !left || p.y < top - sag;   // first jump, or landed short: jump again
                else wantJump = m.Velocity.y < .6f && p.y < top + .4f && presses < 3;
                if (pressed)
                {
                    // held like a player for the full height (releasing early cuts the jump), released at the top
                    pressFrames++;
                    if ((pressFrames > 3 && !grounded && m.Velocity.y < .4f) || pressFrames > 90) { pressed = false; pressFrames = -2; }
                }
                else if (pressFrames < 0) pressFrames++;   // a couple of frames released before the next press
                else if (wantJump)
                {
                    if (grounded) { presses = 0; left = left && true; }
                    pressed = true;
                    pressFrames = 0;
                    presses++;
                }
                SetPad(pad, new Vector2(stick, 0f), pressed);
                yield return null;
            }
            SetPad(pad, Vector2.zero);
            if (!result[0] || top > 50f) Log("C hop trace (" + (result[0] ? "ok" : "fail") + "):" + trace);
            yield return null;
        }

        // ================================================================== C. Act III, the high seal of the Conducto
        [UnityTest, Timeout(300000)]
        public IEnumerator Qa_Act3_HighSealReachableByJumping()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssQaC_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                yield return LoadGameplay(CityFlags);
                foreach (var f in new[] { "A3_ClinicVisited", "A3_LabEntranceOpen", "act3.gate.sample_sphincter", "A3_ArchiveFragmentsRead",
                                          "ability.triple_jump", "CeroTripleJumpUnlocked" })
                    GameSession.SetFlag(f);
                var director = GameplayDirector2D.Instance;
                director.ApplyWeaponState();
                var cero = director.Cero;
                var kael = director.Kael;
                director.Switcher.SetActiveCharacter(cero);
                foreach (var m in new[] { cero, kael }) m.GetComponent<CombatHealth2D>().GrantInvulnerability(300f);
                Assert.AreEqual(2, cero.ExtraAirJumps, "Cero has the triple jump here");
                Log($"C jump height {cero.JumpHeight:0.00}, air jumps {cero.ExtraAirJumps}");

                // the objective shown is the one of the playtest screenshots
                var objective = StoryObjectives2D.Current(director.Layout);
                FlowValve2D high = null;
                foreach (var v in Object.FindObjectsByType<FlowValve2D>()) if (v.Id == "act3.seal.high") high = v;
                Assert.NotNull(high);

                // the normal way in after the Archivo: the corridor at the Umbral's height, on foot
                cero.TryWarpTo(new Vector2(479.4f, 39.9f));
                kael.TryWarpTo(new Vector2(478.6f, 39.9f));
                yield return Wait(1f);
                yield return Walk(pad, 1f, () => BodyX(cero) > 483.6f, 6f);
                Log($"C at the entrance: {BodyPos(cero)} grounded={cero.IsGrounded} objective='{objective?.text}'");
                yield return Capture("qa_act3_1_entrance");
                var ok = new bool[1];
                // climb: the membrane of the 39.8 level, the membrane at 43.8, the nodule at 46.0, then the high seal's ledge
                (float ax, float tx, float top, string name)[] route =
                {
                    (491.0f, 491.0f, 39.8f, "membrane 39.8"),
                    (494.6f, 494.6f, 43.8f, "membrane 43.8"),
                    (488.6f, 488.6f, 46.0f, "nodule 46.0"),
                };
                foreach (var step in route)
                {
                    yield return Hop(pad, cero, step.ax, step.tx, step.top, ok, 5f, step.name.StartsWith("membrane") ? 1.5f : .4f);
                    Log($"C hop to {step.name}: ok={ok[0]} at {BodyPos(cero)}");
                    Assert.IsTrue(ok[0], "the protagonist reaches the " + step.name + " | at " + BodyPos(cero));
                    yield return Wait(.25f);
                }
                yield return Capture("qa_act3_2_below_ledge");
                // the last step, as a player tries it first: straight up from the nodule under the ledge
                yield return Hop(pad, cero, 488.6f, 487.6f, 52.6f, ok, 4f);
                Log($"C straight up to the seal ledge: ok={ok[0]} at {BodyPos(cero)}");
                bool straight = ok[0];
                if (!straight)
                {
                    // back on the nodule, then around the ledge's open edge
                    yield return Hop(pad, cero, 488.6f, 488.6f, 46.0f, ok);
                    yield return Hop(pad, cero, 491.0f, 487.6f, 52.6f, ok, 5f);
                    Log($"C around the edge to the seal ledge: ok={ok[0]} at {BodyPos(cero)}");
                }
                yield return Capture("qa_act3_3_seal_ledge");
                Assert.IsTrue(straight, "the high seal is reached with a triple jump from the platform below it | at " + BodyPos(cero));
                yield return Wait(.6f);
                Assert.IsTrue(cero.IsGrounded && BodyPos(cero).y > 52.2f, "standing on the seal's ledge | at " + BodyPos(cero));

                // release it with the interact button, as a player
                yield return Walk(pad, Mathf.Sign(high.transform.position.x - BodyX(cero)), () => Mathf.Abs(BodyX(cero) - high.transform.position.x) < .5f, 2f);
                Assert.Greater(BodyPos(cero).y, 52.2f, "still on the ledge beside the valve | at " + BodyPos(cero));
                yield return Press(pad, GamepadButton.East);
                yield return Wait(.5f);
                Log($"C seal released={GameSession.HasFlag("act3.seal.high")} at {BodyPos(cero)}");
                Assert.IsTrue(GameSession.HasFlag("act3.seal.high"), "the high seal is released with the interact button");
                yield return Capture("qa_act3_4_released");
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
            }
            yield return new ExitPlayMode();
        }
    }
}
