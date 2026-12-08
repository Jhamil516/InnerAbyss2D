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
    /// Acto II, zona D (Corazón de Esporas, D01–D04): antechamber conversation and sanctuary, the three hearts of
    /// the Cámara del Polen, the Madre de las Esporas (sealed throne, telegraphed attacks that hurt, nodules that
    /// only take damage while open, a real sword cut, Kael's purifying cut, phase II at half health, broken nodules
    /// stay broken, farewell and exit door), and the Regenerar/Contener choice that completes Act II.
    /// </summary>
    public sealed class InnerAbyssAct2ZoneDTests
    {
        private const float F = 27.2f;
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

        private static IEnumerator BreakWithCuts(SporeNodule2D nodule, int hits)
        {
            for (int i = 0; i < hits && !nodule.Broken; i++)
            {
                nodule.OnSwordCut(null, Vector2.right);
                yield return Wait(.24f);
            }
        }

        [UnityTest]
        public IEnumerator Act2_ZoneD_SporeMotherAndChoice()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct2D_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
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
                                      "act2.entered", "act2.mirador", "act2.synchrony_solved", Synchrony2D.UnlockFlag })
                GameSession.SetFlag(f);
            GameSession.UnlockPower(PowerIds.CeroInfiltration);
            GameSession.UnlockPower(PowerIds.KaelPurifyingCut);
            var director = GameplayDirector2D.Instance;
            director.ApplyWeaponState();
            var cero = director.Cero;
            var kael = director.Kael;

            // 1. D01: antechamber conversation (escena 15), the region has its own name
            cero.TryWarpTo(new Vector2(233.4f, F + .1f));
            kael.TryWarpTo(new Vector2(232.2f, F + .1f));
            yield return Wait(1.6f);
            Assert.IsTrue(GameSession.HasFlag("act2.dialogue.antechamber"), "escena 15 plays");
            Assert.AreEqual("Corazón de Esporas", director.Layout.AreaNameAt(236f));
            Capture("act2_d01_antechamber");

            // 2. D02: the three hearts and the pre-boss checkpoint (escena 16)
            cero.TryWarpTo(new Vector2(254.4f, F + .1f));
            kael.TryWarpTo(new Vector2(253.6f, F + .1f));
            yield return Wait(1.2f);
            Assert.IsTrue(GameSession.HasFlag("act2.boss_intro_seen"), "Act2_BossIntroSeen");
            Capture("act2_d02_pollen");

            // 3. D03: the guardian sleeps until the protagonists enter; then the throne seals and she awakens
            var boss = SporeMotherBoss2D.Instance;
            Assert.NotNull(boss, "the Madre de las Esporas is spawned from the level data");
            Assert.AreEqual(MotherState2D.Dormant, boss.State);
            Assert.AreEqual(3, boss.Nodules.Count);
            var health = boss.GetComponent<CombatHealth2D>();
            Assert.AreEqual(SporeMotherBoss2D.NoduleHealth * 3, health.MaximumHealth);
            var encounter = boss.GetComponent<BossEncounter2D>();
            Assert.NotNull(encounter);
            cero.TryWarpTo(new Vector2(262.4f, F + .1f));
            kael.TryWarpTo(new Vector2(256.0f, F + .1f));   // left behind: must be brought inside on seal
            yield return WaitFor(() => boss.State != MotherState2D.Dormant, 2f);
            Assert.AreEqual(MotherState2D.Intro, boss.State, "the guardian awakens | " + boss.History);
            Assert.IsTrue(boss.Sealed, "the throne seals behind the protagonists");
            Assert.AreSame(encounter, director.ActiveBoss, "boss bar on the HUD");
            yield return WaitFor(() => kael.transform.position.x > boss.ArenaMinX, 1.5f);
            Assert.Greater(kael.transform.position.x, boss.ArenaMinX, "the companion is never left outside the throne");
            boss.AutoAttacks = false;
            yield return WaitFor(() => boss.State == MotherState2D.Observe, 5f);
            Capture("act2_d03_intro");

            // 4. a closed nodule deflects the cut
            boss.Nodules[2].OnSwordCut(null, Vector2.right);
            Assert.AreEqual(health.MaximumHealth, health.CurrentHealth, "closed buds protect the nodules");

            // 5. spore rain: telegraphed channels, then the window opens
            boss.ForceAttack(MotherAttack2D.SporeRain);
            yield return null;
            Assert.GreaterOrEqual(Object.FindObjectsByType<TelegraphMarker2D>().Length, 4, "the spore channels are marked on the floor");
            Capture("act2_d03_spore_telegraph");
            yield return WaitFor(() => boss.State == MotherState2D.Vulnerable, 4f);
            Assert.AreEqual(MotherState2D.Vulnerable, boss.State, boss.History + " | engaged=" + encounter.Engaged + " locked=" + director.IsLocked
                + " death=" + director.IsDeathSequence + " cero=" + cero.transform.position + " hp=" + cero.GetComponent<CombatHealth2D>().CurrentHealth);
            // each attack opens the buds it spent: the rain, the crown's two side buds; the lower one stays shut
            Assert.IsTrue(boss.Nodules[0].IsOpen && boss.Nodules[1].IsOpen, "the rain opens both side buds | " + boss.LastOpening);
            Assert.IsFalse(boss.Nodules[2].IsOpen, "the lower bud stays shut after the rain | " + boss.LastOpening);
            Capture("act2_d03_window");

            // 6. a real sword swing on the shut lower bud is deflected
            var melee = cero.GetComponent<MeleeAttack2D>();
            cero.TryWarpTo(new Vector2(269.1f, F + .1f));
            cero.FaceDirection(1);
            yield return Wait(.15f);
            int before = health.CurrentHealth;
            Assert.IsTrue(melee.TryAttack(), "Cero swings");
            yield return Wait(.45f);
            Assert.AreEqual(SporeMotherBoss2D.NoduleHealth, boss.Nodules[2].Health, "a shut bud protects its nodule even inside the window");

            // 7. break the left nodule: it stays broken. A bud recoils shut after three cuts in one window
            int leftBefore = boss.Nodules[0].Health;
            yield return BreakWithCuts(boss.Nodules[0], 10);
            Assert.AreEqual(leftBefore - SporeMotherBoss2D.CutsPerOpening, boss.Nodules[0].Health, "three cuts, then the bud snaps shut");
            Assert.IsFalse(boss.Nodules[0].IsOpen, "shut for the rest of the window");
            cero.GetComponent<CombatHealth2D>().GrantInvulnerability(20f);
            for (int round = 0; round < 4 && !boss.Nodules[0].Broken; round++)
            {
                yield return WaitFor(() => boss.State == MotherState2D.Observe, 4f);
                boss.ForceAttack(MotherAttack2D.PetalSweep);
                yield return WaitFor(() => boss.State == MotherState2D.Vulnerable, 4f);
                yield return BreakWithCuts(boss.Nodules[0], 10);
            }
            Assert.IsTrue(boss.Nodules[0].Broken, "the left nodule breaks");
            yield return WaitFor(() => boss.State == MotherState2D.Observe, 4f);

            // 8. root eruption under the protagonist hurts (fair: telegraphed first)
            cero.TryWarpTo(new Vector2(264.0f, F + .1f));
            yield return Wait(.3f);
            var ceroHealth = cero.GetComponent<CombatHealth2D>();
            ceroHealth.RestoreFull(0f);
            ceroHealth.ClearInvulnerability();
            int hpBefore = ceroHealth.CurrentHealth;
            boss.ForceAttack(MotherAttack2D.RootEruption);
            Assert.AreEqual(MotherState2D.Telegraph, boss.State);
            Capture("act2_d03_roots_telegraph");
            yield return WaitFor(() => ceroHealth.CurrentHealth < hpBefore, 2.5f);
            Assert.Less(ceroHealth.CurrentHealth, hpBefore, "a root bursting under the protagonist hurts");
            Capture("act2_d03_roots");
            ceroHealth.RestoreFull(2f);

            // 9. the roots open the lower bud (and only it): a real sword swing reaches it; then phase II at half health (once)
            yield return WaitFor(() => boss.State == MotherState2D.Vulnerable, 4f);
            Assert.IsTrue(boss.Nodules[2].IsOpen, "the eruption opens the lower bud | " + boss.LastOpening);
            // (the east side bud may open with it: it has been shut for MaxClosedWindows windows — no bud stays out of reach)
            cero.TryWarpTo(new Vector2(269.1f, F + .1f));
            cero.FaceDirection(1);
            yield return Wait(.15f);
            before = health.CurrentHealth;
            Assert.IsTrue(melee.TryAttack(), "Cero swings");
            yield return Wait(.45f);
            Assert.Less(health.CurrentHealth, before, "the sword reaches the lower nodule | nodule hp=" + boss.Nodules[2].Health
                + " state=" + boss.State + " open=" + boss.Nodules[2].IsOpen + " cero=" + cero.transform.position + " nodule=" + boss.Nodules[2].transform.position
                + " col=" + boss.Nodules[2].GetComponent<Collider2D>().bounds + " hist=" + boss.History);
            yield return BreakWithCuts(boss.Nodules[2], 4);
            ceroHealth.GrantInvulnerability(20f);
            for (int round = 0; round < 3 && !boss.IsPhaseTwo; round++)
            {
                yield return WaitFor(() => boss.State == MotherState2D.Observe, 4f);
                boss.ForceAttack(MotherAttack2D.RootEruption);
                yield return WaitFor(() => boss.State == MotherState2D.Vulnerable, 4f);
                yield return BreakWithCuts(boss.Nodules[2], 4);
            }
            yield return WaitFor(() => boss.IsPhaseTwo, 1f);
            Assert.IsTrue(boss.IsPhaseTwo, "phase II at half health | hp=" + health.CurrentHealth);
            yield return MusicExpect.Context(MusicContext2D.BossMother, "km_the_descent");
            Assert.AreEqual(1, boss.PhaseTransitions);
            Assert.IsTrue(boss.Nodules[0].Broken, "a broken nodule never comes back in phase II");
            yield return Wait(1.6f);
            Capture("act2_d03_phase2");
            yield return WaitFor(() => boss.State == MotherState2D.Observe, 4f);

            // 10. toxic cloud: Kael's purifying cut dispels it and cuts an open nodule
            director.Switcher.SetActiveCharacter(kael);
            yield return Wait(.3f);
            kael.GetComponent<CombatHealth2D>().GrantInvulnerability(30f);
            kael.TryWarpTo(new Vector2(266.0f, F + .1f));
            yield return Wait(.15f);   // the warp lands on the next physics step: the cloud grows at Kael's feet
            int combos = boss.Combos;
            boss.ForceAttack(MotherAttack2D.ToxicCloud);
            yield return Wait(1.6f);
            // up to two clouds can float at once (one may be from an attack the boss chose herself while the test
            // waited): the one checked is the cloud the forced attack grew at Kael's feet, not any cloud
            MotherSporeCloud2D cloud = null;
            foreach (var c in Object.FindObjectsByType<MotherSporeCloud2D>())
                if (cloud == null || Mathf.Abs(c.transform.position.x - 266f) < Mathf.Abs(cloud.transform.position.x - 266f)) cloud = c;
            Assert.NotNull(cloud, "the toxic cloud matures");
            Capture("act2_d03_cloud");
            var loadout = kael.GetComponent<PowerLoadout2D>();
            Assert.IsTrue(loadout.TrySelect(1), "Kael equips the Corte purificador");
            var kaelPower = kael.GetComponent<CharacterPower2D>();
            yield return WaitFor(() => boss.State == MotherState2D.Vulnerable, 6f);
            Assert.AreEqual(combos + 1, boss.Combos, "phase II: the cloud chains into a second attack | " + boss.History);
            Assert.IsTrue(boss.Nodules[2].IsOpen, "a combo opens the lower bud on top of its follow-up's | " + boss.LastOpening);
            kael.TryWarpTo(new Vector2(268.4f, F + .1f));
            kael.FaceDirection(1);
            GameSession.RestoreEnergyFull();
            yield return Wait(.2f);
            int lowerBefore = boss.Nodules[2].Health;
            Assert.IsTrue(kaelPower.TryActivate(), "the purifying cut fires");
            Assert.Less(boss.Nodules[2].Health, lowerBefore, "the purifying cut reaches an open nodule");
            yield return Wait(.5f);
            Assert.IsTrue(cloud == null || cloud.Radius < .5f,
                "the cut dispels the toxic cloud in reach | cloud " + (cloud != null ? cloud.transform.position + " r " + cloud.Radius : "-") + " kael " + kael.transform.position + " | " + boss.History);

            // 11. finish her: farewell, sprout, exit door, autosave
            cero.GetComponent<CombatHealth2D>().GrantInvulnerability(60f);
            kael.GetComponent<CombatHealth2D>().GrantInvulnerability(60f);
            for (int round = 0; round < 10 && !health.IsDead; round++)
            {
                yield return WaitFor(() => boss.State == MotherState2D.Vulnerable || boss.State == MotherState2D.Observe || health.IsDead, 6f);
                if (boss.State == MotherState2D.Observe)
                {
                    boss.ForceAttack(MotherAttack2D.PetalSweep);
                    yield return WaitFor(() => boss.State == MotherState2D.Vulnerable || health.IsDead, 4f);
                }
                foreach (var n in boss.Nodules) if (!n.Broken && n.IsOpen && boss.State == MotherState2D.Vulnerable) yield return BreakWithCuts(n, 10);
                yield return WaitFor(() => boss.State != MotherState2D.Vulnerable || health.IsDead, 4f);   // the window ends before the next round
            }
            Assert.IsTrue(health.IsDead, "the guardian falls | " + boss.History);
            Assert.IsTrue(GameSession.HasFlag(SporeMotherBoss2D.DefaultId), "Boss2_Defeated");
            Capture("act2_d03_dying");
            yield return WaitFor(() => GameSession.HasFlag("act2.boss_defeated"), 10f);
            Assert.IsTrue(GameSession.HasFlag("act2.boss_defeated"), "escena 19 plays and saves");
            Assert.IsNotNull(GameObject.Find("Madre de las Esporas — brote superviviente"), "a sprout survives");
            FlowDoor2D throneDoor = null;
            foreach (var d in Object.FindObjectsByType<FlowDoor2D>()) if (d.Id == "act2.door.throne_roots") throneDoor = d;
            Assert.NotNull(throneDoor);
            yield return WaitFor(() => throneDoor.IsOpen, 2f);
            Assert.IsTrue(throneDoor.IsOpen, "victory opens the way to D04");
            Assert.IsFalse(director.IsLocked, "control returns after the farewell");
            Capture("act2_d03_farewell");

            // 12. D04: pre-choice conversation and save, confirmed choice, Act II complete
            director.Switcher.SetActiveCharacter(cero);
            yield return Wait(.3f);
            cero.TryWarpTo(new Vector2(288.6f, F + .1f));
            kael.TryWarpTo(new Vector2(287.6f, F + .1f));
            var choice = MembraneChoice2D.Instance;
            Assert.NotNull(choice);
            yield return WaitFor(() => GameSession.HasFlag(MembraneChoice2D.IntroFlag), 6f);
            Assert.IsTrue(choice.CanChoose, "the choice is offered after the conversation");
            Capture("act2_d04_choice");
            choice.RegenerateAltar.Interact(cero);
            Assert.IsFalse(MembraneChoice2D.Chosen, "the first interaction only asks for confirmation");
            choice.RegenerateAltar.Interact(cero);
            Assert.IsTrue(GameSession.HasFlag(MembraneChoice2D.RegenerateFlag), "Act2Choice=Regenerate");
            Assert.IsFalse(choice.CanChoose, "the choice happens once");
            Assert.IsFalse(choice.ContainAltar.CanInteract);
            yield return WaitFor(() => GameSession.HasFlag(MembraneChoice2D.CompleteFlag), 12f);
            Assert.IsTrue(GameSession.HasFlag(MembraneChoice2D.CompleteFlag), "Act2_Complete");
            Assert.IsTrue(GameSession.HasFlag(MembraneChoice2D.RegeneratedMembraneFlag));
            Assert.IsFalse(GameSession.HasFlag(MembraneChoice2D.ContainFlag));
            Capture("act2_d04_regenerated");
            FlowDoor2D conduit = null;
            foreach (var d in Object.FindObjectsByType<FlowDoor2D>()) if (d.Id == "act2.door.flesh_conduit") conduit = d;
            yield return WaitFor(() => conduit != null && conduit.IsOpen, 2f);
            Assert.IsTrue(conduit.IsOpen, "the conduit towards the Ciudad de Carne opens");
            yield return new ExitPlayMode();
        }

        /// <summary>Capture of the main camera moved to <paramref name="center"/> (orthographic size <paramref name="size"/>).</summary>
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
        /// The articulated Madre de las Esporas (Production_Assets, 48 pieces): built from the parts, petals moving each
        /// on its own, root tips lagging their bases, the face keeping its place through the expressions, the four
        /// nodule states (a destroyed nodule stays destroyed), the transformation on the same rig, phase II, the collapse
        /// and the sprout — with Game View captures of each moment and the cost of the rig per frame.
        /// </summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Act2_SporeMother_ArticulatedRig()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssMotherRig_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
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
                                      "act2.entered", "act2.mirador", "act2.synchrony_solved", Synchrony2D.UnlockFlag, "act2.dialogue.antechamber",
                                      "act2.boss_intro_seen" })
                GameSession.SetFlag(f);
            var director = GameplayDirector2D.Instance;
            director.ApplyWeaponState();
            var cero = director.Cero;
            var kael = director.Kael;
            cero.GetComponent<CombatHealth2D>().GrantInvulnerability(200f);
            kael.GetComponent<CombatHealth2D>().GrantInvulnerability(200f);
            var boss = SporeMotherBoss2D.Instance;
            Assert.NotNull(boss);
            Assert.IsTrue(boss.UsesArticulatedRig, "the guardian is built from the production pieces");
            var rig = boss.Rig;
            Assert.GreaterOrEqual(rig.Pieces, 40, "base, six petals and their variants, body, core, crown, eight faces, six chains");
            Assert.AreEqual(6, rig.ChainCount, "two root branches and four tentacles");
            Vector2 centre = (Vector2)boss.transform.position + Vector2.up * 4.2f;

            cero.TryWarpTo(new Vector2(263.4f, F + .1f));
            kael.TryWarpTo(new Vector2(262.2f, F + .1f));
            yield return WaitFor(() => boss.State != MotherState2D.Dormant, 2f);
            boss.AutoAttacks = false;
            yield return WaitFor(() => boss.State == MotherState2D.Observe, 6f);
            yield return Wait(1.2f);

            // 1. idle: six petals each with its own motion, root tips swinging wider and later than their bases
            var a0 = new float[6];
            for (int i = 0; i < 6; i++) a0[i] = rig.PetalAngle(i);
            float baseMin = 999f, baseMax = -999f, tipMin = 999f, tipMax = -999f;
            for (float t = 0f; t < 2.2f; t += Time.deltaTime)
            {
                float b = rig.SegmentAngle(2, 0), tip = rig.SegmentAngle(2, 2);
                baseMin = Mathf.Min(baseMin, b); baseMax = Mathf.Max(baseMax, b);
                tipMin = Mathf.Min(tipMin, tip); tipMax = Mathf.Max(tipMax, tip);
                yield return null;
            }
            float dMin = 999f, dMax = -999f;
            for (int i = 0; i < 6; i++)
            {
                float d = Mathf.DeltaAngle(a0[i], rig.PetalAngle(i)) * (i % 2 == 0 ? 1f : -1f);
                dMin = Mathf.Min(dMin, d); dMax = Mathf.Max(dMax, d);
            }
            Assert.Greater(dMax - dMin, .8f, "the petals do not turn together by the same angle");
            Assert.Greater(baseMax - baseMin, .5f, "the tentacle base moves");
            Assert.Greater(tipMax - tipMin, (baseMax - baseMin) * 1.4f, "and its tip swings wider (segmented, lagging)");
            Assert.AreEqual(MotherFace2D.Neutral, rig.Face, "calm phase I face");
            CaptureView("mother_v2_01_idle_p1", centre, 5.4f);
            CaptureView("mother_v2_02_closeup_face", centre + Vector2.up * 1.2f, 2.6f);

            // 2. root eruption: the side's roots curl before the strike, then lash; the face prepares and attacks
            float rest = rig.SegmentAngle(0, 1);
            boss.ForceAttack(MotherAttack2D.RootEruption);
            yield return Wait(.55f);
            Assert.AreEqual(MotherState2D.Telegraph, boss.State);
            Assert.AreEqual(MotherFace2D.Preparacion, rig.Face, "the anticipation shows on the face");
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(rest, rig.SegmentAngle(0, 1))), 4f, "the roots on the protagonist's side contract");
            CaptureView("mother_v2_03_roots_telegraph", centre, 5.4f);
            yield return WaitFor(() => boss.State == MotherState2D.Active, 2f);
            yield return Wait(.14f);
            Assert.AreEqual(MotherFace2D.Ataque, rig.Face);
            CaptureView("mother_v2_04_roots_attack", centre, 5.4f);

            // 3. the window: the buds open; a hit leaves a damaged nodule; a broken one stays destroyed
            yield return WaitFor(() => boss.State == MotherState2D.Vulnerable, 4f);
            yield return Wait(.3f);
            Assert.AreEqual(1, boss.Nodules[2].VisualState, "the roots open the lower bud: open, vulnerable");
            Assert.AreEqual(0, boss.Nodules[0].VisualState, "the side buds stay shut and look shut");
            Assert.AreEqual(0, boss.Nodules[1].VisualState);
            CaptureView("mother_v2_05b_roots_window", centre, 5.4f);
            yield return WaitFor(() => boss.State == MotherState2D.Observe, 4f);
            boss.ForceAttack(MotherAttack2D.SporeVolley);
            yield return WaitFor(() => boss.State == MotherState2D.Vulnerable, 5f);
            yield return Wait(.3f);
            Assert.AreEqual(1, boss.Nodules[0].VisualState, "the volley opens the side buds");
            Assert.AreEqual(1, boss.Nodules[1].VisualState);
            var left = boss.Nodules[0];
            Vector2 leftAt = left.transform.position;
            CaptureView("mother_v2_05_nodule_open", leftAt, 1.6f);
            left.OnSwordCut(null, Vector2.right);
            yield return Wait(.12f);
            Assert.AreEqual(2, left.VisualState, "a hurt nodule shows its damage");
            Assert.AreEqual(MotherFace2D.Dolor, rig.Face, "and she winces");
            yield return Wait(.15f);
            CaptureView("mother_v2_06_nodule_damaged", leftAt, 1.6f);
            yield return BreakWithCuts(left, 10);
            for (int round = 0; round < 4 && !left.Broken; round++)
            {
                yield return WaitFor(() => boss.State == MotherState2D.Observe, 4f);
                boss.ForceAttack(MotherAttack2D.SporeVolley);
                yield return WaitFor(() => boss.State == MotherState2D.Vulnerable, 5f);
                yield return BreakWithCuts(left, 10);
            }
            Assert.IsTrue(left.Broken);
            yield return Wait(.3f);
            Assert.AreEqual(3, left.VisualState, "destroyed");
            yield return WaitFor(() => boss.State == MotherState2D.Observe, 4f);
            yield return Wait(.3f);
            Assert.AreEqual(3, left.VisualState, "it never looks whole again after the window closes");
            Assert.AreEqual(0, boss.Nodules[1].VisualState, "the others close their buds");
            CaptureView("mother_v2_07_nodule_destroyed", (Vector2)left.transform.position + Vector2.right * 1.2f, 2.2f);

            // 4. the transformation on the same rig: same pieces, same places, gradual
            Assert.Less(rig.PhaseBlend, .01f);
            Vector2 faceBefore = rig.FacePosition - (Vector2)boss.transform.position;
            int pieces = rig.Pieces;
            Vector3 rightLocal = boss.Nodules[1].transform.localPosition;
            boss.EnterPhaseTwo();
            yield return Wait(.5f);
            Assert.AreEqual(MotherFace2D.Dolor, rig.Face, "pain as it begins");
            CaptureView("mother_v2_08a_transform_start", centre, 5.4f);
            yield return Wait(.85f);
            Assert.Greater(rig.PhaseBlend, .05f, "withering under way");
            Assert.Less(rig.PhaseBlend, .95f, "gradually, not a swap");
            CaptureView("mother_v2_08b_transform_mid", centre, 5.4f);
            yield return WaitFor(() => boss.State == MotherState2D.Observe, 4f);
            yield return Wait(1.2f);
            Assert.AreSame(rig, boss.Rig, "the same rig");
            Assert.AreEqual(pieces, rig.Pieces, "no piece added or replaced by another body");
            Assert.Greater(rig.PhaseBlend, .95f, "phase II pieces in place");
            Assert.Less(Vector2.Distance(faceBefore, rig.FacePosition - (Vector2)boss.transform.position), .45f, "the face keeps its place");
            Assert.AreEqual(rightLocal, boss.Nodules[1].transform.localPosition, "the nodules keep their anchors (hitboxes)");
            Assert.AreEqual(3, left.VisualState, "the destroyed nodule stays destroyed in phase II");
            Assert.IsTrue(rig.Face == MotherFace2D.Furia || rig.Face == MotherFace2D.Infeccion, "phase II face: " + rig.Face);
            CaptureView("mother_v2_09_idle_p2", centre, 5.4f);
            boss.ForceAttack(MotherAttack2D.PetalSweep);
            yield return WaitFor(() => boss.State == MotherState2D.Active, 2f);
            yield return Wait(.2f);
            CaptureView("mother_v2_10_sweep_p2", centre, 5.4f);

            // 5. the cost of the rig per frame (pieces, waves, cross-fades)
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 400; i++) rig.Tick(1f / 60f);
            sw.Stop();
            float perTick = (float)sw.Elapsed.TotalMilliseconds / 400f;
            Debug.Log($"[MotherRig] {rig.Pieces} pieces, Tick {perTick:0.000} ms");
            Assert.Less(perTick, .5f, "the rig costs well under a millisecond per frame");

            // 6. defeat: collapse, the core dims, the sprout
            var health = boss.GetComponent<CombatHealth2D>();
            for (int round = 0; round < 10 && !health.IsDead; round++)
            {
                yield return WaitFor(() => boss.State == MotherState2D.Vulnerable || boss.State == MotherState2D.Observe || health.IsDead, 6f);
                if (boss.State == MotherState2D.Observe)
                {
                    boss.ForceAttack(MotherAttack2D.SporeVolley);
                    yield return WaitFor(() => boss.State == MotherState2D.Vulnerable || health.IsDead, 4f);
                }
                foreach (var n in boss.Nodules) if (!n.Broken && n.IsOpen && boss.State == MotherState2D.Vulnerable) yield return BreakWithCuts(n, 10);
                yield return WaitFor(() => boss.State != MotherState2D.Vulnerable || health.IsDead, 4f);   // the window ends before the next round
            }
            Assert.IsTrue(health.IsDead, boss.History);
            float glowAlive = .2f;
            yield return Wait(1.1f);
            Assert.AreEqual(MotherState2D.Dying, boss.State);
            Assert.AreEqual(MotherFace2D.Agotamiento, rig.Face);
            CaptureView("mother_v2_11_defeat_weakening", centre, 5.4f);
            yield return Wait(1.4f);
            Assert.AreEqual(MotherFace2D.Derrota, rig.Face);
            Assert.Less(rig.CoreGlow, glowAlive, "the core goes out");
            CaptureView("mother_v2_12_defeat_collapse", centre, 5.4f);
            yield return WaitFor(() => GameObject.Find("Madre de las Esporas — brote superviviente") != null, 3f);
            yield return Wait(.6f);
            Assert.IsNotNull(GameObject.Find("Madre de las Esporas — brote superviviente"), "the sprout appears");
            CaptureView("mother_v2_13_sprout", centre + Vector2.down * 1.5f, 4.2f);
            yield return WaitFor(() => GameSession.HasFlag("act2.boss_defeated"), 10f);
            Assert.IsTrue(GameSession.HasFlag("act2.boss_defeated"));
            yield return new ExitPlayMode();
        }
    }
}
