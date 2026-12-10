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
    /// Regressions reported by the user (2026-11-21): sealed doors and gates could be jumped over, the protagonists could
    /// leave the world, a downed protagonist could still be driven around in its death pose, and the bosses hit fixed
    /// spots instead of hunting the protagonist. Close-up captures for review.
    /// </summary>
    public sealed class InnerAbyssBugfixTests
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

        /// <summary>The wall's top is buried in a ceiling (solid or a thin edge): a short ray from just under the top meets it.</summary>
        private static bool SealedToCeiling(BoxCollider2D box)
        {
            if (box.bounds.size.y >= PassageSeal2D.MaxReach) return true;
            var b = box.bounds;
            foreach (float u in new[] { -.4f, 0f, .4f })
            {
                bool found = false;
                foreach (var hit in Physics2D.RaycastAll(new Vector2(b.center.x + b.size.x * u, b.max.y - .4f), Vector2.up, .7f, 1 << LevelGeometry2D.GroundLayer))
                {
                    var c = hit.collider;
                    if (c == null || c == box || c.isTrigger || c.usedByEffector) continue;
                    found = true;
                    break;
                }
                if (found) return true;
            }
            return false;
        }

        [UnityTest]
        public IEnumerator Bugfix_DoorsBoundsDeathAndBossAim()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssBugfix_" + System.Guid.NewGuid().ToString("N"));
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
                                      "act2.entered", "act2.mirador", "act2.synchrony_solved", Synchrony2D.UnlockFlag, "ability.double_jump" })
                GameSession.SetFlag(f);
            GameSession.UnlockPower(PowerIds.CeroInfiltration);
            GameSession.UnlockPower(PowerIds.KaelPurifyingCut);
            var director = GameplayDirector2D.Instance;
            director.ApplyWeaponState();
            var cero = director.Cero;
            var kael = director.Kael;
            var ceroHealth = cero.GetComponent<CombatHealth2D>();
            var kaelHealth = kael.GetComponent<CombatHealth2D>();

            // 1. every sealed passage reaches the ceiling: nothing to jump over ---------------------------------
            Physics2D.SyncTransforms();
            int checkedPassages = 0;
            foreach (var door in Object.FindObjectsByType<FlowDoor2D>())
            {
                var box = door.GetComponent<BoxCollider2D>();
                if (door.IsOpen || box == null || !box.enabled || box.size.x > box.size.y) continue;   // open, or a floor hatch
                Assert.IsTrue(SealedToCeiling(box), "door " + door.Id + " is sealed up to the ceiling | top=" + box.bounds.max.y + " gap=" + PassageSeal2D.CeilingGap(box));
                checkedPassages++;
            }
            foreach (var gate in Object.FindObjectsByType<AbilityGate2D>())
            {
                var box = gate.GetComponent<BoxCollider2D>();
                if (box == null || !box.enabled || gate.Kind == "fracture" || gate.Kind == "anchor") continue;   // floor plates / anchors are not wall passages
                Assert.IsTrue(SealedToCeiling(box), "gate " + gate.Id + " is sealed up to the ceiling | top=" + box.bounds.max.y + " gap=" + PassageSeal2D.CeilingGap(box));
                checkedPassages++;
            }
            Assert.GreaterOrEqual(checkedPassages, 6, "closed doors and gates found");
            cero.TryWarpTo(new Vector2(296.0f, F + .1f));
            kael.TryWarpTo(new Vector2(294.8f, F + .1f));
            yield return Wait(1.2f);
            Capture("bugfix_door_sealed");
            cero.TryWarpTo(new Vector2(198.2f, F + .1f));
            kael.TryWarpTo(new Vector2(197.0f, F + .1f));
            yield return Wait(1.2f);
            Capture("bugfix_gate_sealed");

            // 2. nobody leaves the world: edges exist and a body outside every room is brought back -------------
            Assert.NotNull(GameObject.Find("World edge (east)"), "east world edge");
            Assert.NotNull(GameObject.Find("World edge (west)"), "west world edge");
            Vector2 beyond = new Vector2(director.WorldBounds.xMax + 4f, 30f);
            Assert.IsFalse(director.InsideAnyRoom(beyond), "past the east edge is outside the world");
            cero.TryWarpTo(beyond);
            yield return WaitFor(() => director.InsideAnyRoom(cero.transform.position), 2.5f);
            Assert.IsTrue(director.InsideAnyRoom(cero.transform.position), "the protagonist is returned inside the world | at " + cero.transform.position);
            Assert.IsFalse(ceroHealth.IsDead);

            // 3. a downed protagonist can never be driven -----------------------------------------------------
            var switcher = director.Switcher;
            cero.TryWarpTo(new Vector2(100f, -3.1f));
            kael.TryWarpTo(new Vector2(98.8f, -3.1f));
            yield return Wait(.6f);
            // downed companion: no switching to its body, even after a dialogue lock re-allows switching.
            // Since the 2026-12-09 QA pass a companion can only be incapacitated in a boss fight (CompanionGrit2D);
            // outside one a lethal blow leaves it at 1 HP, so this step stands in for a boss fight.
            CompanionGrit2D.TreatAsBossFight = true;
            kaelHealth.ClearInvulnerability();
            kaelHealth.ApplyDamage(99, CombatTeam2D.Hostile);
            yield return Wait(.2f);
            Assert.IsTrue(kael.IsDowned && kael.ControlLocked, "the downed companion is locked");
            director.Lock("bugfix_test");
            director.Unlock("bugfix_test");
            switcher.SetSwitchingAllowed(true);
            Assert.IsFalse(switcher.TrySwitchCharacter(), "control is never handed to a downed body");
            Assert.AreSame(cero, switcher.ActiveCharacter);
            kaelHealth.Revive(2, 0f);
            CompanionGrit2D.TreatAsBossFight = false;
            yield return Wait(.2f);
            Assert.IsFalse(kael.ControlLocked, "a revived companion can be controlled again");
            // downed active protagonist: the death sequence starts and nothing moves it
            ceroHealth.ClearInvulnerability();
            ceroHealth.ApplyDamage(99, CombatTeam2D.Hostile);
            yield return Wait(.4f);
            Assert.IsTrue(director.IsDeathSequence, "death sequence");
            Assert.IsTrue(cero.IsDowned && cero.ControlLocked, "the downed protagonist ignores input");
            Assert.IsFalse(switcher.TrySwitchCharacter(), "no switching while downed");
            Assert.IsFalse(cero.GetComponent<MeleeAttack2D>().TryAttack(), "no attacks while downed");
            Vector2 downedAt = cero.transform.position;
            yield return Wait(.6f);
            Assert.Less(Mathf.Abs(cero.transform.position.x - downedAt.x), .35f, "the body stays where it fell");
            Capture("bugfix_downed");
            if (Ui != null && Ui.Death.IsOpen) Ui.Death.Close();
            director.RespawnAtCheckpoint();
            yield return Wait(.4f);
            Assert.IsFalse(director.IsDeathSequence);
            Assert.IsFalse(cero.ControlLocked, "control returns after respawning");

            // 4. the Madre de las Esporas hunts the protagonist --------------------------------------------------
            var boss = SporeMotherBoss2D.Instance;
            Assert.NotNull(boss);
            cero.TryWarpTo(new Vector2(262.4f, F + .1f));
            kael.TryWarpTo(new Vector2(261.2f, F + .1f));
            yield return WaitFor(() => boss.State != MotherState2D.Dormant, 2f);
            boss.AutoAttacks = false;
            yield return WaitFor(() => boss.State == MotherState2D.Observe, 5f);
            Assert.AreEqual(MotherState2D.Observe, boss.State, boss.History);
            kael.GetComponent<CompanionFollower2D>().enabled = false;   // its assists would change the boss's state mid-check

            // aimed spores reach a protagonist standing far from her
            ceroHealth.RestoreFull(0f);
            cero.TryWarpTo(new Vector2(277.5f, F + .1f));
            yield return Wait(.2f);
            int hp = ceroHealth.CurrentHealth;
            boss.ForceAttack(MotherAttack2D.SporeVolley);
            yield return WaitFor(() => Object.FindAnyObjectByType<MotherSporeShot2D>() != null, 2f);
            Assert.NotNull(Object.FindAnyObjectByType<MotherSporeShot2D>(), "the crown fires aimed spores");
            Capture("bugfix_mother_volley");
            yield return WaitFor(() => ceroHealth.CurrentHealth < hp, 2.5f);
            Assert.Less(ceroHealth.CurrentHealth, hp, "an aimed spore reaches the protagonist far from the body");
            yield return WaitFor(() => boss.State == MotherState2D.Vulnerable, 4f);
            yield return WaitFor(() => boss.State == MotherState2D.Observe, 4f);

            // follow-up roots chase a protagonist who moved after the first eruption
            ceroHealth.RestoreFull(0f);
            cero.TryWarpTo(new Vector2(263.6f, F + .1f));
            yield return Wait(.2f);
            boss.ForceAttack(MotherAttack2D.RootEruption);
            yield return WaitFor(() => boss.State == MotherState2D.Active, 2f);
            ceroHealth.RestoreFull(0f);
            cero.TryWarpTo(new Vector2(276.4f, F + .1f));
            hp = ceroHealth.CurrentHealth;
            yield return WaitFor(() => ceroHealth.CurrentHealth < hp, 2.4f);
            Assert.Less(ceroHealth.CurrentHealth, hp, "a follow-up root erupts where the protagonist went | " + boss.History);
            Capture("bugfix_mother_chaser");
            yield return WaitFor(() => boss.State == MotherState2D.Observe, 6f);

            // free run: varied attacks chosen from the protagonist's position, never the same twice in a row
            boss.AutoAttacks = true;
            float runEnd = Time.realtimeSinceStartup + 24f;
            while (Time.realtimeSinceStartup < runEnd)
            {
                ceroHealth.GrantInvulnerability(5f);
                kaelHealth.GrantInvulnerability(5f);
                float phase = Mathf.Repeat(Time.realtimeSinceStartup, 4f);
                if (phase < .02f) cero.TryWarpTo(new Vector2(Random.Range(boss.ArenaMinX + 1f, boss.ArenaMaxX - 1f), F + .1f));
                var ui = Ui;
                if (ui != null && ui.Dialogue.IsOpen) ui.Dialogue.Skip();
                yield return null;
            }
            var attacks = new List<string>();
            foreach (var part in boss.History.Split('>'))
            {
                string p = part.Trim();
                if (p.StartsWith("Telegraph:")) attacks.Add(p.Substring(10));
            }
            var autoRun = attacks.GetRange(Mathf.Max(0, attacks.Count - 5), Mathf.Min(5, attacks.Count));
            Assert.GreaterOrEqual(autoRun.Count, 3, "keeps attacking | " + boss.History);
            for (int i = 1; i < autoRun.Count; i++)
                Assert.AreNotEqual(autoRun[i - 1], autoRun[i], "never the same attack twice in a row | " + boss.History);
            Assert.GreaterOrEqual(new HashSet<string>(autoRun).Count, 3, "varied attacks | " + boss.History);
            yield return new ExitPlayMode();
        }
    }
}
