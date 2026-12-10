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

        private static void VisitRooms(GameplayDirector2D director, float x0, float x1)
        {
            foreach (var r in director.Layout.rooms)
                if (r != null && !r.secret && r.Rect.center.x >= x0 && r.Rect.center.x <= x1)
                    GameSession.MarkCellVisited($"room|{director.SceneName}|{r.id}");
        }

        // ================================================================== D/E. orientation help
        [UnityTest, Timeout(300000)]
        public IEnumerator Qa_Orientation_ExplainHintsAndGuide()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssQaD_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadGameplay(CityFlags);
            foreach (var f in new[] { "A3_ClinicVisited", "A3_LabEntranceOpen", "act3.gate.sample_sphincter", "A3_ArchiveFragmentsRead",
                                      "ability.triple_jump", "CeroTripleJumpUnlocked", "act3.gate.threshold", "A3_ThreeSealsOpen", "A3_PreBossTalkSeen" })
                GameSession.SetFlag(f);
            var director = GameplayDirector2D.Instance;
            director.ApplyWeaponState();
            var cero = director.Cero;
            cero.TryWarpTo(new Vector2(510.0f, 39.9f));
            director.Kael.TryWarpTo(new Vector2(509.0f, 39.9f));
            yield return Wait(1f);
            var layout = director.Layout;
            // the first tutorial tip (controls) shows by itself in the first seconds of play, without stopping it
            var firstTips = Object.FindAnyObjectByType<GuideTips2D>();
            yield return WaitFor(() => firstTips != null && firstTips.LastShown != null, 15f);
            Log("D first tip: " + firstTips?.LastShown);
            Assert.IsNotNull(firstTips.LastShown, "a first tip shows by itself");
            Assert.IsFalse(director.IsLocked);
            yield return Capture("qa_tutorial_1_first_tip");

            // level 1: the objective of the moment, and what the guide says about it
            var current = StoryObjectives2D.Current(layout);
            Assert.NotNull(current);
            Assert.AreEqual("act3.obj.guardian", current.id);
            string text = StoryObjectives2D.Explain(layout, cero.transform.position, current, false, director.Map.IsRoomVisited);
            Log("D explain guardian:\n" + text);
            StringAssert.Contains("Dónde:", text);
            StringAssert.Contains("Hacia dónde: al este", text);

            // a destination behind a passage still closed by the story: say what is missing, never pretend it is open
            var behind = new LayoutObjective2D { id = "qa.behind", text = "Lee los Registros del Origen", x = 566.4f, y = 31.8f };
            string closed = StoryObjectives2D.Explain(layout, cero.transform.position, behind, true, director.Map.IsRoomVisited);
            Log("D explain behind the Guardian:\n" + closed);
            StringAssert.Contains("Camino cerrado:", closed);
            StringAssert.Contains("una cámara sin explorar", closed, "unvisited chambers are not named");
            var rooms = StoryObjectives2D.RouteRooms(layout, cero.transform.position, new Vector2(566.4f, 31.8f), out var locked);
            Assert.NotNull(locked, "the first closed passage on the way is known");
            Assert.IsTrue(locked.requiresFlag == "act3.boss.threshold_guardian" || locked.requiresFlag == "act3.valve.records",
                "the closed passage is the Guardian's door or the tunnel's gate | " + locked.requiresFlag);
            // the ability an objective asks for
            Assert.AreEqual("Ruptura (tecla 3)", StoryObjectives2D.AbilityOf(new LayoutObjective2D { text = "Con Cero, revienta la membrana frágil (Ruptura · 3)" }));

            // after the objective is done the guide moves on to the next one (no completed marker kept)
            GameSession.SetFlag("A3_GuardianDefeated");
            GameSession.SetFlag("act3.boss.threshold_guardian");
            var next = StoryObjectives2D.Current(layout);
            Assert.AreEqual("act3.obj.records", next.id, "the next step after the Guardian");
            var rooms2 = StoryObjectives2D.RouteRooms(layout, cero.transform.position, new Vector2(next.x, next.y), out var locked2);
            Assert.IsNull(locked2, "with the Guardian beaten the way to the Registros is open");
            Assert.Greater(rooms2.Count, 0);

            // level 2: stuck on the same objective for a while → one passing clue
            yield return Wait(1f);   // the tips notice the new objective first (its clock starts from zero)
            var tips = Object.FindAnyObjectByType<GuideTips2D>();
            Assert.NotNull(tips);
            tips.AddStuckSeconds(GuideTips2D.HintAfter + 1f);
            yield return WaitFor(() => tips.HintsShown > 0, 30f);
            Log("D hint: " + tips.LastHint);
            Assert.Greater(tips.HintsShown, 0, "a clue after a long time on the same objective");
            StringAssert.StartsWith("PISTA", tips.LastHint);
            Assert.IsFalse(director.IsLocked, "the clue never stops the game");
            yield return Capture("qa_orientation_1_hint");

            // level 3: the pause «GUÍA» gives the detailed route
            string page = AbyssGuidePanel.Page(0);
            Log("D guide page 0:\n" + page);
            StringAssert.Contains("Dónde:", page);
            StringAssert.Contains("Ruta:", page);
            yield return new ExitPlayMode();
        }

        // ================================================================== E. tutorial at the start of a new game
        [UnityTest, Timeout(180000)]
        public IEnumerator Qa_Tutorial_NewGameExplainsControlsFirst()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssQaT_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadGameplay();
            var director = GameplayDirector2D.Instance;
            var tips = Object.FindAnyObjectByType<GuideTips2D>();
            Assert.NotNull(tips);
            yield return WaitFor(() => tips.LastShown != null, 15f);
            Log("T first tip of a new game: " + tips.LastShown);
            Assert.AreEqual("move", tips.LastShown, "a new game explains moving and jumping first");
            Assert.IsFalse(director.IsLocked, "without stopping the game");
            yield return Capture("qa_tutorial_1_controls");
            yield return new ExitPlayMode();
        }

        // ================================================================== D. the arrow at the very start (playtest 2026-12-10)
        /// <summary>
        /// «Al inicio la flecha solo se va hacia arriba»: the first objective was the optional climb of the Pozo de Ascenso
        /// (GDD P2: an optional secret), so the arrow pointed straight up from the capsule. The first step is now the way to
        /// the Pliegue del Encuentro, through the Cueva Inferior to the east.
        /// </summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator Qa_StartArrow_PointsAlongTheCaveToTheMeeting()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssQaS_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadGameplay();
            var director = GameplayDirector2D.Instance;
            yield return WaitFor(() => !director.IsLocked, 20f);
            var objective = StoryObjectives2D.Current(director.Layout);
            Assert.NotNull(objective, "a new game has an objective");
            Vector2 at = BodyPos(director.Cero);
            Vector2 wp = StoryObjectives2D.Waypoint(director.Layout, at, objective);
            Vector2 dir = wp - at;
            Log($"S start at {at}: objective {objective.id} '{objective.text}', waypoint {wp} (dir {dir.normalized})");
            yield return Wait(1.5f);
            yield return Capture("qa_flecha_inicio");
            Assert.AreEqual("act1.obj.fold", objective.id, "the first step is the way to the meeting, not the optional Pozo");
            Assert.Greater(dir.x, 0f, "the arrow points east, toward the Cueva Inferior");
            Assert.Less(dir.y, Mathf.Abs(dir.x), "and not straight up");
            yield return new ExitPlayMode();
        }

        // ================================================================== onboarding: who Kael is (lines approved 2026-12-10)
        /// <summary>
        /// The meeting scene (P3–P5) plays every line in order, and the three lines approved by the user on 2026-12-10 —
        /// who Kael is, Cero's doubt, Kael judging by actions — are spoken standing, before the sister sword changes hands.
        /// </summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator Qa_Meeting_KaelSaysWhoHeIsBeforeTheSword()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssQaM_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadGameplay();
            var director = GameplayDirector2D.Instance;
            var shown = new System.Collections.Generic.List<string>();
            var armedAt = new System.Collections.Generic.List<bool>();
            System.Action<DialogueLine2D> onLine = l => { shown.Add(l.speaker + ": " + l.text); armedAt.Add(GameSession.CeroHasSisterSword); };
            yield return WaitFor(() => Ui != null && Ui.Dialogue != null, 5f);
            Ui.Dialogue.LineShown += onLine;
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                // the solo awakening monologue first
                for (float end = Time.realtimeSinceStartup + 20f; Time.realtimeSinceStartup < end && Ui.Dialogue.IsOpen;)
                {
                    yield return Wait(.2f);
                    if (Ui.Dialogue.IsOpen) Ui.Dialogue.Skip();
                }
                shown.Clear(); armedAt.Clear();
                director.Cero.TryWarpTo(new Vector2(-3.6f, -3.0f));
                yield return WaitFor(() => SisterSwordCeremony2D.IsRunning, 8f);
                Assert.IsTrue(SisterSwordCeremony2D.IsRunning, "the meeting begins");
                int captured = 0;
                for (float end = Time.realtimeSinceStartup + 90f; Time.realtimeSinceStartup < end && SisterSwordCeremony2D.IsRunning;)
                {
                    if (Ui.Dialogue.IsOpen)
                    {
                        // each line is read to the end (the typing lasts at most 2.5 s), then A advances it, as a player does
                        // (a plain wait: the Wait helper of this class skips open dialogues)
                        for (float read = Time.realtimeSinceStartup + 2.7f; Time.realtimeSinceStartup < read;) yield return null;
                        string last = shown.Count > 0 ? shown[shown.Count - 1] : string.Empty;
                        if (captured < shown.Count && (last.Contains("Defiendo") || last.Contains("una de esas cosas") || last.Contains("Te juzgaré") || last.Contains("hermana de la mía")))
                        {
                            captured = shown.Count;
                            yield return Capture("qa_encuentro_" + shown.Count.ToString("00"));
                        }
                        if (Ui.Dialogue.IsOpen) yield return Press(pad, GamepadButton.South);
                    }
                    yield return null;
                }
            }
            finally
            {
                if (Ui != null && Ui.Dialogue != null) Ui.Dialogue.LineShown -= onLine;
                InputSystem.RemoveDevice(pad);
            }
            for (int i = 0; i < shown.Count; i++) Log($"M line {i}: {shown[i]} (armed {armedAt[i]})");
            var expected = new[]
            {
                "Cero: ¿Quién eres?",
                "Kael: Primero dime tú qué haces aquí.",
                "Kael: Tranquilo. Ya pasó.",
                "Cero: No sé cómo llegué aquí. Creo que me llamo Cero… no recuerdo nada más.",
                "Kael: Yo soy Kael. Entonces será mejor que no sigas solo.",
                "Kael: Defiendo este organismo. Recorro sus conductos para que nada lo dañe.",
                "Cero: ¿Y si yo fuera una de esas cosas?",
                "Kael: Te juzgaré por lo que hagas, no por lo que seas.",
                "Cero: ¿Por qué me la das?",
                "Kael: Porque quizá la necesites. Es la hermana de la mía: juntas se protegen.",
                "Cero: No quiero fallarte.",
                "Kael: Entonces aprende a usarla. Yo estaré aquí."
            };
            Assert.AreEqual(expected.Length, shown.Count, "every line of the meeting is shown once | " + string.Join(" / ", shown));
            for (int i = 0; i < expected.Length; i++) Assert.AreEqual(expected[i], shown[i], "line " + i);
            for (int i = 0; i <= 9; i++) Assert.IsFalse(armedAt[i], "who Kael is, and why the sword, come before the hand-over | line " + i);
            Assert.IsTrue(armedAt[10], "«No quiero fallarte» is said with the sword in hand");
            Assert.IsTrue(GameSession.CeroHasSisterSword, "Cero is armed at the end");
            yield return new ExitPlayMode();
        }

        // ================================================================== E/F. Tab and the incapacitation rule
        [UnityTest, Timeout(300000)]
        public IEnumerator Qa_Switch_FeedbackAndKneelingOnlyInBossFights()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssQaE_" + System.Guid.NewGuid().ToString("N"));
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
                var hud = Object.FindAnyObjectByType<AbyssHud>();
                Assert.NotNull(hud);
                const float F = 27.2f;
                cero.TryWarpTo(new Vector2(240.0f, F + .1f));
                kael.TryWarpTo(new Vector2(239.0f, F + .1f));
                yield return Wait(1f);

                // outside a boss fight: the companion takes the blow on its own health but stays standing (1 point)
                var kh = kael.GetComponent<CombatHealth2D>();
                kh.ClearInvulnerability();
                int before = kh.CurrentHealth;
                kh.ApplyDamage(2, CombatTeam2D.Hostile);
                Assert.AreEqual(before - 2, kh.CurrentHealth, "the companion is hurt like anyone");
                kh.ClearInvulnerability();
                kh.ApplyDamage(99, CombatTeam2D.Hostile);
                Log($"E common encounter: kael hp {before} -> {kh.CurrentHealth} dead={kh.IsDead}");
                Assert.AreEqual(1, kh.CurrentHealth, "outside a boss fight a lethal blow leaves the companion at 1");
                Assert.IsFalse(kh.IsDead, "no kneeling in common encounters");
                Assert.AreEqual(1, kael.GetComponent<CompanionGrit2D>().HeldOn);
                // the active protagonist keeps its own rule: a lethal blow is a defeat (checked in Qa_Mother_*), and Cero
                // here is not protected by the companion rule
                Assert.IsFalse(cero.GetComponent<CompanionGrit2D>().Applies, "the active body never gets the companion rule");

                // Tab with the gamepad's RB: it switches, and says so
                yield return Press(pad, GamepadButton.RightShoulder);
                yield return Wait(.3f);
                Assert.AreSame(kael, director.Active, "RB switches to Kael");
                yield return Capture("qa_tab_1_switched");
                yield return Press(pad, GamepadButton.RightShoulder);
                yield return Wait(.3f);
                Assert.AreSame(cero, director.Active);
                kh.RestoreFull(0f);

                // in a boss fight the companion can kneel, and a refused Tab explains why
                var boss = SporeMotherBoss2D.Instance;
                cero.GetComponent<CombatHealth2D>().GrantInvulnerability(40f);
                yield return Walk(pad, 1f, () => boss.State != MotherState2D.Dormant, 20f);
                Assert.AreNotEqual(MotherState2D.Dormant, boss.State);
                yield return Wait(1f);
                Assert.IsTrue(director.ActiveBoss != null);
                kh.ClearInvulnerability();
                kh.ApplyDamage(99, CombatTeam2D.Hostile);
                yield return Wait(.6f);
                Assert.IsTrue(kh.IsDead, "against a boss the companion can be knocked to its knees");
                yield return Press(pad, GamepadButton.RightShoulder);
                yield return Wait(.3f);
                Log($"E refused: active={director.Active.name} message='{hud.LastSwitchRefusal}'");
                Assert.AreSame(cero, director.Active, "Tab refuses the kneeling body");
                StringAssert.Contains("incapacitado", hud.LastSwitchRefusal);
                StringAssert.Contains("jefe", hud.LastSwitchRefusal);
                yield return Capture("qa_tab_2_refused_downed");

                // the retry ends the incapacitation; Tab works again
                yield return DieAndRetry(pad, director, "switch");
                Assert.IsFalse(kh.IsDead, "the retry stands the companion up");
                yield return Press(pad, GamepadButton.RightShoulder);
                yield return Wait(.3f);
                Assert.AreSame(kael, director.Active, "Tab works after the retry");

                // saving and loading keep each one's health
                kh.ClearInvulnerability();
                cero.GetComponent<CombatHealth2D>().ClearInvulnerability();
                cero.GetComponent<CombatHealth2D>().ApplyDamage(1, CombatTeam2D.Hostile);
                director.SnapshotHealthToSave();
                Assert.IsTrue(GameSession.Save("qa.switch"));
                var read = SaveSystem.Read(SaveSystem.DebugSlot);
                Assert.AreEqual(cero.GetComponent<CombatHealth2D>().CurrentHealth, read.ceroHealth, "Cero's own health is saved");
                Assert.AreEqual(kh.CurrentHealth, read.kaelHealth, "Kael's own health is saved");
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
            }
            yield return new ExitPlayMode();
        }

        // ================================================================== G. map zoom and labels
        [UnityTest, Timeout(300000)]
        public IEnumerator Qa_Map_ZoomLabelsAndCentering()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssQaG_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadGameplay(CityFlags);
            foreach (var f in new[] { "A3_ClinicVisited", "A3_LabEntranceOpen", "act3.gate.sample_sphincter", "A3_ArchiveFragmentsRead" })
                GameSession.SetFlag(f);
            var director = GameplayDirector2D.Instance;
            VisitRooms(director, -80f, 560f);   // Acts I–III explored, as in a late game
            foreach (var (place, label) in new[] { (new Vector2(240.0f, 27.3f), "act2"), (new Vector2(485.0f, 39.9f), "act3") })
            {
                director.Cero.TryWarpTo(place);
                director.Kael.TryWarpTo(place + Vector2.left);
                yield return Wait(1.2f);
                var map = Ui.Map;
                map.Open();
                yield return Wait(.8f);
                foreach (var (z, name) in new[] { (0f, "min"), (2.5f, "mid"), (4f, "max_anterior_4x"), (AbyssMapScreen.MaxZoom, "max") })
                {
                    map.Zoom = z <= 0f ? map.MinZoom : z;
                    map.CenterOnPlayer();
                    yield return Wait(.3f);
                    var names = map.VisibleChamberLabels();
                    var areas = map.VisibleAreaLabels();
                    int overlaps = 0;
                    var all = new System.Collections.Generic.List<Rect>();
                    foreach (var n in names) all.Add(n.screen);
                    foreach (var a in areas) all.Add(a.screen);
                    for (int i = 0; i < all.Count; i++) for (int j = i + 1; j < all.Count; j++) if (all[i].Overlaps(all[j])) overlaps++;
                    Log($"G {label} zoom {name}={map.Zoom:0.00}: chamber names {names.Count}, region names {areas.Count}, overlaps {overlaps}");
                    Assert.AreEqual(0, overlaps, "no name over another at zoom " + name);
                    yield return Capture($"qa_map_{label}_{name}");
                }
                Assert.AreEqual(AbyssMapScreen.MaxZoom, map.Zoom, 1e-3f);
                Assert.GreaterOrEqual(AbyssMapScreen.MaxZoom, 7f, "closer than the former 4x");
                // centring on the objective moves the view to it (and back on the protagonist)
                Vector2 onPlayer = map.Pan;
                map.CenterOnObjective();
                yield return Wait(.3f);
                Log($"G {label} centre on objective: pan {onPlayer} -> {map.Pan}");
                yield return Capture($"qa_map_{label}_objective");
                Vector2 onObjective = map.Pan;
                map.CenterOnPlayer();
                yield return null;
                Log($"G {label} back on the protagonist: pan {map.Pan} (first centring {onPlayer}; the body may have shifted meanwhile)");
                Assert.Greater((map.Pan - onObjective).magnitude, 30f, "C / L3 leaves the objective and returns to the protagonist");
                Assert.Less((map.Pan - onPlayer).magnitude, 60f, "… near where the view was centred on the protagonist");
                map.Close();
                yield return Wait(.3f);
            }
            yield return new ExitPlayMode();
        }

        private static Vector2 BodyPos(Component motor) =>
            motor.TryGetComponent(out Rigidbody2D rb) ? rb.position : (Vector2)motor.transform.position;

        /// <summary>
        /// A player's hop with the gamepad: jump, steer towards <paramref name="approachX"/> while still below the target
        /// surface, then towards <paramref name="tx"/>; air jumps (double / triple) only once the rise is spent. Succeeds
        /// when the body stands on the surface at <paramref name="top"/> near tx. Returns through <paramref name="result"/>.
        /// </summary>
        private static IEnumerator Hop(Gamepad pad, CharacterMotor2D m, float approachX, float tx, float top, bool[] result, float timeout = 5f, float sag = .4f,
                                       int maxPresses = 3)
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
                else wantJump = m.Velocity.y < .6f && p.y < top + .4f && presses < maxPresses;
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
                // playtest 2026-12-10: the one 6.6 u climb needed three perfectly held jumps and players fell short. A step at
                // 49.3 halves it: each climb now takes at most a jump and one air jump (the bot is limited to two presses)
                yield return Hop(pad, cero, 490.6f, 493.0f, 49.3f, ok, 5f, .4f, 2);
                Log($"C hop to the step 49.3 (two presses at most): ok={ok[0]} at {BodyPos(cero)}");
                Assert.IsTrue(ok[0], "the step halfway up is reached with a double jump | at " + BodyPos(cero));
                yield return Wait(.25f);
                yield return Hop(pad, cero, 491.2f, 487.6f, 52.6f, ok, 5f, .4f, 2);
                Log($"C hop from the step to the seal ledge (two presses at most): ok={ok[0]} at {BodyPos(cero)}");
                yield return Capture("qa_act3_3_seal_ledge");
                Assert.IsTrue(ok[0], "the high seal's ledge is reached from the step with a double jump | at " + BodyPos(cero));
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
