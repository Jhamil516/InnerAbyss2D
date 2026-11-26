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
    /// Increment 5 integration checks in Play Mode (scene loaded from Build Settings, nothing saved
    /// to the project): sister-sword persistence, persistent shortcuts/lift/gates, companion AI,
    /// and a reachability analysis of the real colliders with the characters' real jump arcs.
    /// </summary>
    public sealed class InnerAbyssAct1IntegrationTests
    {
        /// <summary>The Act I map ends at the arena's eastern door; beyond it lies the Bosque Respirante.</summary>
        private const float Act1EastEdge = 86f;
        private static string tempRoot;
        private static AbyssUiRoot Ui => Object.FindAnyObjectByType<AbyssUiRoot>();

        private static IEnumerator WaitRealtime(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        private static IEnumerator LoadAct1()
        {
            var previous = GameplayDirector2D.Instance;
            var load = SceneManager.LoadSceneAsync("SC_Act1_Prototype");
            while (!load.isDone) yield return null;
            float deadline = Time.realtimeSinceStartup + 15f;
            while (Time.realtimeSinceStartup < deadline && (GameplayDirector2D.Instance == null || GameplayDirector2D.Instance == previous || Ui == null))
                yield return null;
            yield return null;
            PrologueCinematic2D.Skip();
            yield return WaitRealtime(.5f);
            if (Ui != null && Ui.Dialogue.IsOpen) Ui.Dialogue.Skip();
            yield return null;
        }

        private static void Armed()
        {
            GameSession.SetFlag(GameSession.CeroSwordFlag);
            GameSession.SetFlag(SisterSwordCeremony2D.MeetingFlag);
            GameSession.SetFlag(SisterSwordCeremony2D.HandoffFlag);
            GameplayDirector2D.Instance.ApplyWeaponState();
        }

        private static Sanctuary2D FirstSanctuary()
        {
            Sanctuary2D first = null;
            foreach (var s in Object.FindObjectsByType<Sanctuary2D>())
                if (first == null || s.transform.position.x < first.transform.position.x) first = s;
            return first;
        }

        private static T Find<T>(System.Predicate<T> match) where T : Object
        {
            foreach (var o in Object.FindObjectsByType<T>()) if (match(o)) return o;
            return null;
        }

        [UnityTest]
        public IEnumerator Act1_SwordShortcutsAndGatesPersistAcrossSaveAndLoad()
        {
            tempRoot = Path.Combine(Path.GetTempPath(), "InnerAbyssPlay3_" + System.Guid.NewGuid().ToString("N"));
            SaveSystem.RootOverride = tempRoot;
            yield return new EnterPlayMode();
            GameSession.StartNew(SaveSystem.DebugSlot);
            yield return LoadAct1();
            var director = GameplayDirector2D.Instance;
            Armed();
            yield return WaitRealtime(.3f);
            Assert.IsFalse(director.CompanionHeld);

            // open persistent shortcuts: sword veil, lift valve; future-ability gate stays shut
            var melee = director.Cero.GetComponent<MeleeAttack2D>();
            var veil = Find<AbilityGate2D>(g => g.Id == "act1.gate.veins_veil");
            var dense = Find<AbilityGate2D>(g => g.Id == "act1.gate.pocket_dense");
            Assert.NotNull(veil); Assert.NotNull(dense);
            Assert.IsTrue(veil.GetComponent<Collider2D>().enabled, "veil blocks before the cut");
            veil.OnSwordCut(melee, Vector2.right);
            Assert.IsTrue(veil.IsOpen && !veil.GetComponent<Collider2D>().enabled, "a sword cut opens the veil");
            dense.OnSwordCut(melee, Vector2.right);
            Assert.IsTrue(dense.GetComponent<Collider2D>().enabled, "a sword cannot open the Infiltración membrane");
            var lift = Find<MovingPlatform2D>(m => m.Id == "act1.mover.lowerlift");
            Assert.NotNull(lift);
            Assert.IsFalse(lift.IsAwake, "the lift sleeps until its valve is used");
            Find<MoverValve2D>(v => v.transform.position.x < Act1EastEdge).Interact(director.Cero);   // the Act I lift lever
            Assert.IsTrue(lift.IsAwake);

            // save at a sanctuary, reload the slot into a fresh scene
            FirstSanctuary().Interact(director.Active);
            yield return null;
            if (Ui.Upgrades.IsOpen) Ui.Upgrades.Close();
            yield return null;
            Assert.IsTrue(GameSession.Load(SaveSystem.DebugSlot), "slot loads");
            yield return LoadAct1();
            director = GameplayDirector2D.Instance;
            yield return WaitRealtime(.3f);
            Assert.IsTrue(GameSession.CeroHasSisterSword, "flag restored from the save");
            Assert.IsTrue(director.Cero.GetComponent<MeleeAttack2D>().WeaponAvailable, "Cero is still armed after loading");
            Assert.IsTrue(director.Cero.GetComponent<CutoutRig2D>().IsBoneVisible("sword"), "the sword is drawn after loading");
            Assert.AreEqual(0, Object.FindObjectsByType<SisterSwordCeremony2D>().Length, "the hand-off never replays");
            Assert.IsFalse(director.CompanionHeld, "Kael accompanies Cero after loading");
            Assert.IsFalse(Find<AbilityGate2D>(g => g.Id == "act1.gate.veins_veil").GetComponent<Collider2D>().enabled, "veil stays open");
            Assert.IsTrue(Find<AbilityGate2D>(g => g.Id == "act1.gate.pocket_dense").GetComponent<Collider2D>().enabled, "future gate stays shut");
            Assert.IsTrue(Find<MovingPlatform2D>(m => m.Id == "act1.mover.lowerlift").IsAwake, "lift shortcut stays awake");

            yield return new ExitPlayMode();
            SaveSystem.RootOverride = null;
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        }

        [UnityTest]
        public IEnumerator Act1_CompanionFollowsWaitsCooperatesAndRecovers()
        {
            tempRoot = Path.Combine(Path.GetTempPath(), "InnerAbyssPlay4_" + System.Guid.NewGuid().ToString("N"));
            SaveSystem.RootOverride = tempRoot;
            yield return new EnterPlayMode();
            GameSession.StartNew(SaveSystem.DebugSlot);
            yield return LoadAct1();
            var director = GameplayDirector2D.Instance;
            Armed();
            yield return WaitRealtime(.3f);
            var cero = director.Cero;
            var kael = director.Kael;
            var follower = kael.GetComponent<CompanionFollower2D>();
            Assert.IsTrue(follower.enabled, "Kael follows after the meeting");
            director.HealthOf(cero).GrantInvulnerability(60f);

            // follow on flat ground without teleporting
            cero.TryWarpTo(new Vector2(29f, -3.1f));
            kael.TryWarpTo(new Vector2(27f, -3.1f));
            yield return WaitRealtime(.8f);
            cero.TryWarpTo(new Vector2(36f, -3.1f));
            int regroupsBefore = follower.RegroupCount;
            float deadline = Time.realtimeSinceStartup + 5f;
            while (Time.realtimeSinceStartup < deadline && Mathf.Abs(kael.transform.position.x - cero.transform.position.x) > 2.8f) yield return null;
            Assert.LessOrEqual(Mathf.Abs(kael.transform.position.x - cero.transform.position.x), 2.8f, $"Kael walked after Cero (state {follower.State})");
            Assert.AreEqual(regroupsBefore, follower.RegroupCount, "followed on foot, no regroup");
            yield return WaitRealtime(1.2f);
            Assert.GreaterOrEqual(Mathf.Abs(kael.transform.position.x - cero.transform.position.x), .8f, "keeps a natural distance (not glued)");

            // climb onto a ledge the player is standing on (jump decision)
            cero.TryWarpTo(new Vector2(41.5f, -1.3f));
            deadline = Time.realtimeSinceStartup + 6f;
            while (Time.realtimeSinceStartup < deadline && kael.transform.position.y < -1.7f) yield return null;
            Assert.Greater(kael.transform.position.y, -1.7f, $"Kael jumped onto the ledge (state {follower.State})");
            Assert.AreEqual(regroupsBefore, follower.RegroupCount, "the ledge was climbed, not skipped by a regroup");

            // "wait here" command, then follow again
            cero.TryWarpTo(new Vector2(31f, -3.1f));
            kael.TryWarpTo(new Vector2(33f, -3.1f));
            yield return WaitRealtime(.5f);
            var hold = (Vector2)kael.transform.position;
            follower.CommandHold(hold);
            cero.TryWarpTo(new Vector2(28f, -3.1f));
            yield return WaitRealtime(2f);
            Assert.AreEqual(CompanionFollowState.Hold, follower.State, "waits where it was asked");
            Assert.Less(Vector2.Distance(kael.transform.position, hold), .8f, "stays at the commanded spot");
            follower.ReleaseHold();
            deadline = Time.realtimeSinceStartup + 4f;
            while (Time.realtimeSinceStartup < deadline && Mathf.Abs(kael.transform.position.x - cero.transform.position.x) > 2.8f) yield return null;
            Assert.LessOrEqual(Mathf.Abs(kael.transform.position.x - cero.transform.position.x), 2.8f, "back to following after the command");

            // assist: strikes an enemy fighting the player
            var enemy = EnemyFactory2D.Spawn(WaveEnemyKind2D.CorruptedFragment, new Vector2(cero.transform.position.x - 1.4f, -2.9f), 4f, 20);
            var enemyHealth = enemy.GetComponent<CombatHealth2D>();
            bool assisted = false;
            int swings = 0;
            var kaelMelee = kael.GetComponent<MeleeAttack2D>();
            System.Action<MeleeDirection2D> onSwing = _ => swings++;
            kaelMelee.SwingStarted += onSwing;
            deadline = Time.realtimeSinceStartup + 6f;
            while (Time.realtimeSinceStartup < deadline && enemyHealth.CurrentHealth == enemyHealth.MaximumHealth)
            {
                assisted |= follower.State == CompanionFollowState.Assist;
                yield return null;
            }
            Assert.IsTrue(assisted, "Kael switched to Assist");
            kaelMelee.SwingStarted -= onSwing;
            Assert.Less(enemyHealth.CurrentHealth, enemyHealth.MaximumHealth,
                $"Kael's sword landed | swings={swings} state={follower.State} kael={kael.transform.position} enemy={enemy.transform.position} " +
                $"cero={cero.transform.position} facing={kael.FacingDirection} locked={director.IsLocked} weapon={kaelMelee.WeaponAvailable}");
            Object.Destroy(enemy.gameObject);

            // companion falls into the abyss: discreet rejoin, never a Game Over
            // just above the level's safety-net fall zone (it moved down when the Deep Conduits were added)
            float abyssY = director.Layout.geometry.killZones != null && director.Layout.geometry.killZones.Length > 0 ? director.Layout.geometry.killZones[0].y + .6f : -21.6f;
            kael.transform.position = new Vector3(cero.transform.position.x + 1f, abyssY, 0f);
            kael.GetComponent<Rigidbody2D>().position = kael.transform.position;
            yield return WaitRealtime(2.5f);
            Assert.IsFalse(director.IsDeathSequence, "a companion fall never ends the run");
            Assert.Less(Vector2.Distance(kael.transform.position, cero.transform.position), 4.5f, "companion rejoined near Cero");
            Assert.AreEqual(1f, follower.RegroupFade, .01f, "the regroup fade completes (no invisible companion)");

            yield return new ExitPlayMode();
            SaveSystem.RootOverride = null;
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        }

        // ------------------------------------------------------------------ reachability analysis
        private struct Box { public Rect R; public bool OneWay, Ground; public string Name; }

        private sealed class Reach
        {
            private readonly List<Box> solids = new List<Box>();
            private readonly List<Vector2> points = new List<Vector2>();
            private readonly List<int> pointMover = new List<int>();
            private readonly List<List<int>> adjacency = new List<List<int>>();
            private readonly HashSet<int> seen = new HashSet<int>();
            private readonly float g, h, v;
            private const float BW = .72f, BH = 1.4f;

            public Reach(float gravity, float jumpHeight, float speed, List<Box> boxes, List<MovingPlatform2D> movers)
            {
                g = gravity; h = jumpHeight; v = speed;
                foreach (var b in boxes) if (!b.OneWay) solids.Add(b);
                foreach (var b in boxes)
                    if (b.Ground && b.R.width > .4f)
                        for (float x = b.R.xMin - .25f; x <= b.R.xMax + .25f + 1e-4f; x += .3f)
                            if (!Blocked(x, b.R.yMax)) { points.Add(new Vector2(x, b.R.yMax)); pointMover.Add(-1); }
                for (int m = 0; m < movers.Count; m++)
                {
                    var mv = movers[m];
                    for (int i = 0; i <= 6; i++)
                    {
                        Vector2 c = Vector2.Lerp(mv.PointA, mv.PointB, i / 6f);
                        for (int k = -1; k <= 1; k++) { points.Add(new Vector2(c.x + k * (mv.Width * .5f - .3f), c.y + .15f)); pointMover.Add(m); }
                    }
                }
                var buckets = new Dictionary<int, List<int>>();
                for (int i = 0; i < points.Count; i++)
                {
                    int key = Mathf.FloorToInt(points[i].x);
                    if (!buckets.TryGetValue(key, out var list)) buckets[key] = list = new List<int>();
                    list.Add(i);
                    adjacency.Add(new List<int>());
                }
                for (int i = 0; i < points.Count; i++)
                {
                    var a = points[i];
                    int cx = Mathf.FloorToInt(a.x);
                    for (int k = cx - 7; k <= cx + 7; k++)
                    {
                        if (!buckets.TryGetValue(k, out var list)) continue;
                        foreach (int j in list)
                        {
                            if (j == i) continue;
                            var b = points[j];
                            float dx = b.x - a.x, dy = b.y - a.y;
                            bool edge = pointMover[i] >= 0 && pointMover[i] == pointMover[j];
                            edge |= Mathf.Abs(dy) < .25f && Mathf.Abs(dx) < .7f && !Blocked((a.x + b.x) * .5f, Mathf.Max(a.y, b.y));
                            edge |= Mathf.Abs(dx) <= 7f && dy > -16f && dy < h && (Arc(a, b) || Fall(a, b));
                            if (edge) adjacency[i].Add(j);
                        }
                    }
                }
            }

            private bool Blocked(float x, float y)
            {
                foreach (var s in solids)
                    if (s.R.xMin < x + BW / 2 - .02f && s.R.xMax > x - BW / 2 + .02f && s.R.yMin < y + BH && s.R.yMax > y + .05f) return true;
                // carved living-rock caves (EdgeCollider walls): sample the body against the rock field
                if (CaveTerrain2D.HasCave)
                    for (int ix = -1; ix <= 1; ix++)
                        for (int iy = 0; iy <= 2; iy++)
                            if (CaveTerrain2D.IsRock(new Vector2(x + ix * (BW / 2 - .06f), y + .12f + iy * (BH - .2f) / 2f))) return true;
                return false;
            }

            private bool Arc(Vector2 a, Vector2 b)
            {
                float dx = b.x - a.x, dy = b.y - a.y;
                if (dy > h - .25f) return false;
                float v0 = Mathf.Sqrt(2f * g * h);
                float disc = v0 * v0 - 2f * g * dy;
                if (disc < 0f) return false;
                float t = (v0 + Mathf.Sqrt(disc)) / g;
                if (Mathf.Abs(dx) > v * t * .92f) return false;
                float vx = dx / t;
                for (int i = 1; i < 16; i++)
                {
                    float tt = t * i / 16f;
                    if (Blocked(a.x + vx * tt, a.y + v0 * tt - .5f * g * tt * tt)) return false;
                }
                return true;
            }

            private bool Fall(Vector2 a, Vector2 b)
            {
                float drop = a.y - b.y;
                if (drop <= .1f) return false;
                float t = Mathf.Sqrt(2f * drop / g);
                float dx = b.x - a.x;
                if (Mathf.Abs(dx) > v * t + .6f) return false;
                float vx = dx / t;
                for (int i = 1; i < 12; i++)
                {
                    float tt = t * i / 12f;
                    if (Blocked(a.x + vx * tt, a.y - .5f * g * tt * tt)) return false;
                }
                return true;
            }

            public void Flood(Vector2 start)
            {
                int s = Nearest(start);
                Assert.GreaterOrEqual(s, 0, "spawn stands on ground");
                var queue = new Queue<int>();
                seen.Add(s); queue.Enqueue(s);
                while (queue.Count > 0)
                    foreach (int j in adjacency[queue.Dequeue()])
                        if (seen.Add(j)) queue.Enqueue(j);
            }

            private int Nearest(Vector2 p)
            {
                int best = -1;
                for (int i = 0; i < points.Count; i++)
                {
                    var q = points[i];
                    if (Mathf.Abs(q.x - p.x) <= .9f && p.y - q.y >= -.3f && p.y - q.y <= 1.9f && (best < 0 || Mathf.Abs(q.y - p.y) < Mathf.Abs(points[best].y - p.y))) best = i;
                }
                return best;
            }

            public bool Reachable(Vector2 p)
            {
                foreach (int i in seen)
                {
                    var q = points[i];
                    if (Mathf.Abs(q.x - p.x) <= .9f && p.y - q.y >= -.3f && p.y - q.y <= 1.9f) return true;
                }
                return false;
            }

            /// <summary>Reached points (matching where) from which the goal can no longer be reached, grouped by 1 u cells.</summary>
            public List<string> DeadEnds(Vector2 goal, System.Func<Vector2, bool> where)
            {
                var reverse = new List<List<int>>();
                for (int i = 0; i < points.Count; i++) reverse.Add(new List<int>());
                for (int i = 0; i < points.Count; i++) foreach (int j in adjacency[i]) reverse[j].Add(i);
                var back = new HashSet<int>();
                var queue = new Queue<int>();
                for (int i = 0; i < points.Count; i++)
                {
                    var q = points[i];
                    if (Mathf.Abs(q.x - goal.x) <= .9f && goal.y - q.y >= -.3f && goal.y - q.y <= 1.9f && back.Add(i)) queue.Enqueue(i);
                }
                while (queue.Count > 0)
                    foreach (int j in reverse[queue.Dequeue()])
                        if (back.Add(j)) queue.Enqueue(j);
                var cells = new SortedSet<string>();
                foreach (int i in seen)
                    if (!back.Contains(i) && where(points[i]))
                        cells.Add($"({Mathf.Round(points[i].x):0},{points[i].y:0.0})");
                return new List<string>(cells);
            }

            public int CountReached(System.Func<Vector2, bool> where)
            {
                int n = 0;
                foreach (int i in seen) if (where(points[i])) n++;
                return n;
            }
        }

        private static List<Box> CollectBoxes(bool extraCeremonyWall)
        {
            var boxes = new List<Box>();
            foreach (var c in Object.FindObjectsByType<BoxCollider2D>())
            {
                if (c.isTrigger || (!c.enabled && c.GetComponent<PulseMembrane2D>() == null)) continue;   // pulsing membranes count
                if (c.attachedRigidbody != null && c.attachedRigidbody.bodyType != RigidbodyType2D.Static) continue;
                if (c.GetComponentInParent<CombatHealth2D>() != null || c.GetComponentInParent<CharacterMotor2D>() != null) continue;
                if (c.name == "Living membrane gate") continue;   // opened by the cooperative puzzle
                var e = c.GetComponent<PlatformEffector2D>();
                var b = c.bounds;
                boxes.Add(new Box { R = Rect.MinMaxRect(b.min.x, b.min.y, b.max.x, b.max.y), OneWay = c.usedByEffector && e != null && e.useOneWay, Ground = c.gameObject.layer == LevelGeometry2D.GroundLayer, Name = c.name });
            }
            if (extraCeremonyWall)
                boxes.Add(new Box { R = Rect.MinMaxRect(-4.6f, -4f, -2.6f, 1f), Name = "ceremony trigger as wall" });
            return boxes;
        }

        [UnityTest, Timeout(1500000)]   // floods the reachable space of the whole map: several minutes in batchmode (the Act IV escape made the map larger)
        public IEnumerator Act1_NoImpossibleMandatoryJumpsAndSecretsNeedFutureAbilities()
        {
            tempRoot = Path.Combine(Path.GetTempPath(), "InnerAbyssPlay5_" + System.Guid.NewGuid().ToString("N"));
            SaveSystem.RootOverride = tempRoot;
            yield return new EnterPlayMode();
            GameSession.StartNew(SaveSystem.DebugSlot);
            yield return LoadAct1();
            var director = GameplayDirector2D.Instance;
            var movers = new List<MovingPlatform2D>(Object.FindObjectsByType<MovingPlatform2D>());
            Vector2 spawn = new Vector2(director.Layout.spawn.x, director.Layout.spawn.y);

            // before the hand-off: the meeting cannot be bypassed (its trigger treated as a wall)
            {
                var cero = director.Cero;
                var reach = new Reach(Mathf.Abs(Physics2D.gravity.y) * cero.GetComponent<Rigidbody2D>().gravityScale, cero.JumpHeight, cero.MaxSpeed, CollectBoxes(true), new List<MovingPlatform2D>());
                reach.Flood(spawn);
                Assert.AreEqual(0, reach.CountReached(p => p.x > 1f && p.y > -4f), "nothing east of the meeting without the hand-off");
                Assert.AreEqual(0, reach.CountReached(p => p.x > 6.5f && p.y < -4f), "the lower conduits stay sealed by the tendril veil");
            }

            // armed: cut the sword veils (abilities of Act I); future-ability gates stay
            Armed();
            foreach (var gate in Object.FindObjectsByType<AbilityGate2D>()) if (gate.Kind == "veil") gate.Open(false);
            yield return null;

            // story progression through the Deep Conduits (GDD v4.0 / Act I script scenes 12-19):
            // Daren opens the hatch; the Barrier sphincter only opens once the conduit's flow is restored
            {
                var cero = director.Cero;
                float gravity = Mathf.Abs(Physics2D.gravity.y) * cero.GetComponent<Rigidbody2D>().gravityScale;
                Vector2 heartValve = new Vector2(92.6f, -31f);
                Vector2 boss = new Vector2(director.Layout.boss.x, director.Layout.boss.y);
                var sealedReach = new Reach(gravity, cero.JumpHeight, cero.MaxSpeed, CollectBoxes(false), movers);
                sealedReach.Flood(spawn);
                Assert.IsFalse(sealedReach.Reachable(new Vector2(34.5f, -27f)), "the Deep Conduits stay sealed until Daren opens the hatch");
                Assert.IsFalse(sealedReach.Reachable(boss), "the Barrier sphincter seals the way to the Sentinel");
                GameSession.SetFlag("act1.npc.daren");
                yield return new WaitForSeconds(1.3f);   // hatch opening animation
                var conduitReach = new Reach(gravity, cero.JumpHeight, cero.MaxSpeed, CollectBoxes(false), movers);
                conduitReach.Flood(spawn);
                Assert.IsTrue(conduitReach.Reachable(heartValve), "after Daren, the heart of the conduit (cooperative valve) is reachable");
                Assert.IsFalse(conduitReach.Reachable(boss), "the Sentinel still waits behind the sphincter until the flow returns");
                GameSession.SetFlag("act1.conduits.flow_restored");
                yield return new WaitForSeconds(1.3f);   // sphincter opening animation

                // no dead ends: from anywhere in Act I the player can reach (pits, conduits, ledges), the village is reachable
                // again (objective "Vuelve a la aldea"), for both protagonists
                Vector2 village = new Vector2(50f, -3.15f);
                foreach (var who in new[] { director.Kael, director.Cero })
                {
                    string name = who == director.Kael ? "Kael" : "Cero";
                    var everywhere = new Reach(Mathf.Abs(Physics2D.gravity.y) * who.GetComponent<Rigidbody2D>().gravityScale, who.JumpHeight, who.MaxSpeed, CollectBoxes(false), movers);
                    everywhere.Flood(spawn);
                    var stuck = everywhere.DeadEnds(village, p => true);   // the whole Act I: no pit without a way out
                    Assert.IsEmpty(stuck, $"{name}: dead ends (no way back to the village): {string.Join("; ", stuck)}");
                }
            }
            var gated = new HashSet<string> { "act1.mutagen.sealed_pocket", "act1.mutagen.calcified", "act1.mutagen.high_niche" };
            foreach (var who in new[] { director.Kael, director.Cero })
            {
                var reach = new Reach(Mathf.Abs(Physics2D.gravity.y) * who.GetComponent<Rigidbody2D>().gravityScale, who.JumpHeight, who.MaxSpeed, CollectBoxes(false), movers);
                reach.Flood(spawn);
                string name = who == director.Kael ? "Kael" : "Cero";
                // Act I only: the Bosque Respirante (x > 86) opens after the Sentinel and has its own test
                foreach (var cp in Object.FindObjectsByType<Checkpoint2D>())
                    if (cp.transform.position.x < Act1EastEdge)
                        Assert.IsTrue(reach.Reachable(cp.transform.position), $"{name} reaches checkpoint at {cp.transform.position}");
                foreach (var s in Object.FindObjectsByType<Sanctuary2D>())
                    if (s.transform.position.x < Act1EastEdge)
                        Assert.IsTrue(reach.Reachable(s.transform.position), $"{name} reaches sanctuary {s.Id}");
                foreach (var pickup in Object.FindObjectsByType<CollectiblePickup2D>())
                {
                    if (pickup.transform.position.x >= Act1EastEdge) continue;
                    bool expected = !gated.Contains(pickup.PersistentId);
                    Assert.AreEqual(expected, reach.Reachable(pickup.transform.position),
                        $"{name}: {pickup.PersistentId} at {pickup.transform.position} should be {(expected ? "reachable" : "out of reach until a future ability")}");
                }
                Assert.IsTrue(reach.Reachable(new Vector2(director.Layout.boss.x, director.Layout.boss.y)), $"{name} reaches the boss arena");
            }

            yield return new ExitPlayMode();
            SaveSystem.RootOverride = null;
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        }
    }
}
