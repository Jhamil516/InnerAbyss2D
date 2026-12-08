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
    /// The common enemies' AI after the 2026-12-08 improvement (audit 09_docs/AUDITORIA_IA_ENEMIGOS_2026-12-08.md): sight
    /// blocked by terrain, a short memory of a lost target, nothing given away by a switch, the spores reaching a target
    /// that stays put and missing one that moves, stopping at walls, the Nexo's burst never left suspended, the variants'
    /// recoveries, at most two melee wind-ups together, a lunge committed to its direction, and what it all costs.
    /// Real scene, real physics, staged on the open floor of IV03 with blocks built for the test.
    /// </summary>
    public sealed class InnerAbyssEnemyAITests
    {
        private static AbyssUiRoot Ui => Object.FindAnyObjectByType<AbyssUiRoot>();
        private const float Floor = 25.8f;
        private const float X0 = 712f;
        private static GameplayDirector2D director;
        private static readonly List<GameObject> props = new List<GameObject>();
        private static bool keepBystander;

        private static IEnumerator Hold(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                var ui = Ui;
                if (ui != null && ui.Dialogue.IsOpen) ui.Dialogue.Skip();
                Sideline();
                yield return null;
            }
        }

        private static void Sideline()
        {
            if (director == null || keepBystander) return;
            var other = director.Active == director.Cero ? director.Kael : director.Cero;
            if (other == null) return;
            var follower = other.GetComponent<CompanionFollower2D>();
            if (follower != null && follower.enabled) follower.enabled = false;
            if (Mathf.Abs(other.transform.position.x - X0) < 30f) other.TryWarpTo(new Vector2(X0 - 22f, Floor + .1f));
        }

        private static IEnumerator Load()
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
            yield return Hold(.5f);
            foreach (var f in new[] { GameSession.CeroSwordFlag, SisterSwordCeremony2D.MeetingFlag, "act1.boss.crimson_sentinel", "act1.complete",
                                      "act2.entered", "ability.double_jump", "ability.triple_jump", "act2.synchrony_solved", Synchrony2D.UnlockFlag,
                                      "act2.boss.spore_mother", "act2.complete", "A3_ArrivalSeen", "A3_CityEntryAuthorized", "A3_CityHubVisited",
                                      "A3_GuardianDefeated", "act3.boss.threshold_guardian", "A3_OriginRevealed", "A3_HealingAttemptDisasterComplete",
                                      "A3_CityAftermathSeen", "A3_VillageReturnSeen", "A3_ExitConversationSeen", "Act3Completed", "Act4Entered" })
                GameSession.SetFlag(f);
            director = GameplayDirector2D.Instance;
            director.ApplyWeaponState();
            director.Switcher.SetActiveCharacter(director.Cero);
            keepBystander = false;
            Clear();
            yield return Hold(.4f);
        }

        private static void Clear()
        {
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
                if (Vector2.Distance(e.transform.position, new Vector2(X0 + 8f, Floor)) < 30f) Object.Destroy(e.gameObject);
            foreach (var p in Object.FindObjectsByType<EnemyProjectile2D>()) Object.Destroy(p.gameObject);
            foreach (var p in props) if (p != null) Object.Destroy(p);
            props.Clear();
        }

        private static GameObject Block(Vector2 centre, Vector2 size)
        {
            var go = new GameObject("AI test block");
            go.layer = LevelGeometry2D.GroundLayer;
            go.transform.position = centre;
            go.AddComponent<BoxCollider2D>().size = size;
            props.Add(go);
            return go;
        }

        private static WaveEnemy2D Spawn(WaveEnemyKind2D kind, string profile, string variant, Vector2 at, float zone = 3f, int hp = 60)
        {
            var e = EnemyFactory2D.Spawn(kind, at, zone, hp);
            e.AnimationProfile = profile;
            if (variant != null) e.SetVariant(variant);
            return e;
        }

        private static void Place(CharacterMotor2D who, float x, float y = Floor)
        {
            who.TryWarpTo(new Vector2(x, y + .1f));
            who.GetComponent<CombatHealth2D>().RestoreFull(0f);
        }

        private static CharacterMotor2D Cero => director.Cero;
        private static CombatHealth2D CeroHealth => director.Cero.GetComponent<CombatHealth2D>();

        // ================================================================== sight, memory, the switch
        [UnityTest, Timeout(480000)]
        public IEnumerator AI_SightMemoryAndSwitch()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAI1_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return Load();
            var log = new System.Text.StringBuilder("[AI] sight/memory:");

            // a wall between a Fragmento and the player: it does not see through it, never winds up
            Place(Cero, X0 - 10f);
            var fra = Spawn(WaveEnemyKind2D.CorruptedFragment, "fragment", null, new Vector2(X0, Floor));
            var wall = Block(new Vector2(X0 + 2.5f, Floor + 2f), new Vector2(.6f, 4f));
            yield return Hold(.6f);
            Place(Cero, X0 + 5f);
            var states = new HashSet<EnemyState2D>();
            for (float end = Time.realtimeSinceStartup + 2.5f; Time.realtimeSinceStartup < end;) { states.Add(fra.State); Sideline(); yield return null; }
            log.Append($" behind a wall [{string.Join(",", states)}]");
            Assert.IsFalse(fra.SeesTarget, "no sight through a wall");
            Assert.IsFalse(states.Contains(EnemyState2D.Windup) || states.Contains(EnemyState2D.Detect), "no alert or attack through a wall");
            // the wall goes: it sees and engages
            Object.Destroy(wall);
            float t0 = Time.realtimeSinceStartup;
            while (!fra.SeesTarget && Time.realtimeSinceStartup < t0 + 1.5f) yield return null;
            Assert.IsTrue(fra.SeesTarget, "in sight once the wall is gone");
            yield return Hold(1.5f);

            // a one-way platform between them does not hide the player
            Clear();
            Place(Cero, X0 - 10f);
            var fra2 = Spawn(WaveEnemyKind2D.CorruptedFragment, "fragment", null, new Vector2(X0, Floor));
            var shelf = Block(new Vector2(X0 + 2.5f, Floor + 1.2f), new Vector2(1.6f, .3f));
            shelf.GetComponent<BoxCollider2D>().usedByEffector = true;
            shelf.AddComponent<PlatformEffector2D>();
            yield return Hold(.6f);
            Place(Cero, X0 + 5f);
            t0 = Time.realtimeSinceStartup;
            while (!fra2.SeesTarget && Time.realtimeSinceStartup < t0 + 1.5f) yield return null;
            Assert.IsTrue(fra2.SeesTarget, "a one-way platform does not block sight");

            // the player slips behind cover: it goes to the last known spot (within its reach), looks, then gives up
            Clear();
            Place(Cero, X0 - 10f);
            var hunter = Spawn(WaveEnemyKind2D.CorruptedFragment, "fragment", null, new Vector2(X0, Floor), 2.2f);
            yield return Hold(.6f);
            Place(Cero, X0 + 4f);
            t0 = Time.realtimeSinceStartup;
            while (hunter.State != EnemyState2D.Chase && hunter.State != EnemyState2D.Windup && Time.realtimeSinceStartup < t0 + 3f) yield return null;
            Vector2 known = Cero.transform.position;
            Block(new Vector2(X0 + 6.5f, Floor + 2f), new Vector2(.6f, 4f));
            Place(Cero, X0 + 8f);   // hidden behind the new wall
            bool investigated = false;
            float closest = 99f, farthestFromHome = 0f;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup < t0 + 5f)
            {
                if (hunter.Investigating) investigated = true;
                closest = Mathf.Min(closest, Mathf.Abs(hunter.transform.position.x - known.x));
                farthestFromHome = Mathf.Max(farthestFromHome, Mathf.Abs(hunter.transform.position.x - hunter.Home.x));
                Sideline(); yield return null;
            }
            log.Append($"; lost: investigated {investigated}, came within {closest:F2} u of the last spot, {farthestFromHome:F1} u from home, now {hunter.State}");
            Assert.IsTrue(investigated, "it searches the last known spot");
            Assert.Less(closest, 1.2f, "it goes there");
            Assert.LessOrEqual(farthestFromHome, Mathf.Max(2.2f + 4f, 6f) + .5f, "never beyond its reach from home");
            Assert.IsFalse(hunter.Investigating, "and gives up after its memory runs out");
            Assert.IsTrue(hunter.State == EnemyState2D.Patrol || hunter.State == EnemyState2D.Idle, "back to its beat | " + hunter.State);

            // a rooted shooter remembers too, but never walks
            Clear();
            Place(Cero, X0 - 10f);
            var spore = Spawn(WaveEnemyKind2D.SporeWisp, "spore", null, new Vector2(X0, Floor));
            yield return Hold(.6f);
            Vector2 rooted = spore.transform.position;
            Place(Cero, X0 + 5f);
            yield return Hold(1f);
            Block(new Vector2(X0 + 3f, Floor + 2f), new Vector2(.6f, 4f));
            yield return Hold(.6f);
            Assert.IsTrue(spore.Investigating || spore.MemoryRemaining <= 0f, "it watches the last spot");
            yield return Hold(1.5f);
            Assert.Less(Vector2.Distance(rooted, spore.transform.position), .05f, "a rooted shooter never walks");

            // a switch to the other protagonist hidden behind a wall gives nothing away
            Clear();
            Place(Cero, X0 - 10f);
            var watcher = Spawn(WaveEnemyKind2D.CorruptedFragment, "fragment", null, new Vector2(X0, Floor), 2.2f);
            yield return Hold(.6f);
            Place(Cero, X0 + 3.5f);
            yield return Hold(1.2f);
            keepBystander = true;
            var kael = director.Kael;
            float wallX = Mathf.Max(X0 + 6f, watcher.transform.position.x + 2f, Cero.transform.position.x + 1.5f);
            Block(new Vector2(wallX, Floor + 2f), new Vector2(.6f, 4f));
            kael.TryWarpTo(new Vector2(wallX + 1.8f, Floor + .1f));
            Vector2 ceroWas = Cero.transform.position;
            Place(Cero, X0 - 16f);
            yield return null;
            Assert.Less(watcher.transform.position.x, wallX, "the watcher is on this side of the wall");
            director.Switcher.SetActiveCharacter(kael);
            bool engagedKael = false, searched = false;
            for (float end = Time.realtimeSinceStartup + 2f; Time.realtimeSinceStartup < end;)
            {
                if (watcher.SeesTarget && watcher.EngagedTarget == kael.transform) engagedKael = true;
                if (watcher.Investigating && Mathf.Abs(watcher.LastKnownPosition.x - ceroWas.x) < .6f) searched = true;
                yield return null;
            }
            log.Append($"; switch to a hidden Kael: engaged him {engagedKael}, searched Cero's last spot {searched}");
            Assert.IsFalse(engagedKael, "the hidden protagonist is not known after a switch");
            Assert.IsTrue(searched, "it searches where it last saw Cero");
            director.Switcher.SetActiveCharacter(Cero);
            keepBystander = false;
            Debug.Log(log.ToString());
            yield return new ExitPlayMode();
        }

        // ================================================================== the spores
        private sealed class Shot { public Vector2 from, last; public float born, lastT; public bool hit, crossed; }

        private static IEnumerator Track(float seconds, List<Shot> shots, System.Func<int> stopAfter = null, System.Action<EnemyProjectile2D> onNew = null, float wallX = float.NaN)
        {
            var live = new Dictionary<EnemyProjectile2D, Shot>();
            int hits = 0;
            void OnHit(CombatHealth2D h, int amount, DamageContext2D c) { if (c.Source is EnemyProjectile2D) hits++; }
            CeroHealth.Damaged += OnHit;
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end && (stopAfter == null || shots.Count < stopAfter()))
            {
                foreach (var p in Object.FindObjectsByType<EnemyProjectile2D>())
                    if (!live.ContainsKey(p))
                    {
                        live[p] = new Shot { from = p.LaunchedFrom, last = p.transform.position, born = p.LaunchedAt, lastT = Time.time };
                        onNew?.Invoke(p);
                    }
                var gone = new List<EnemyProjectile2D>();
                foreach (var kv in live)
                {
                    if (kv.Key == null) { gone.Add(kv.Key); continue; }
                    kv.Value.last = kv.Key.transform.position;
                    kv.Value.lastT = Time.time;
                    if (!float.IsNaN(wallX) && Mathf.Abs(kv.Value.last.x - kv.Value.from.x) > Mathf.Abs(wallX - kv.Value.from.x) + .4f) kv.Value.crossed = true;
                }
                foreach (var g in gone)
                {
                    var s = live[g];
                    live.Remove(g);
                    if (hits > 0) { s.hit = true; hits--; }
                    shots.Add(s);
                }
                if (CeroHealth.CurrentHealth < CeroHealth.MaximumHealth) CeroHealth.RestoreFull(0f);
                Sideline();
                yield return null;
            }
            CeroHealth.Damaged -= OnHit;
        }

        private static string Describe(List<Shot> shots)
        {
            var sb = new System.Text.StringBuilder();
            int h = 0;
            foreach (var s in shots) { if (s.hit) h++; sb.Append($"[{(s.last - s.from).magnitude:F1}u {s.lastT - s.born:F2}s{(s.hit ? " HIT" : "")}]"); }
            return $"{h}/{shots.Count} {sb}";
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator AI_SporesReachStopAndCanBeDodged()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAI2_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return Load();
            var log = new System.Text.StringBuilder("[AI] spores:");

            // a target that stays put within the shot range is reached: level, far, and on a ledge above
            foreach (var (profile, variant, d, dy) in new[] { ("spore", (string)null, 4f, 0f), ("spore", null, 6f, 0f), ("spore", null, 8f, 0f),
                                                             ("spore", null, 6f, 2f), ("a4_sprout", null, 7f, 0f), ("a2_burst", null, 7f, 0f) })
            {
                Clear();
                Place(Cero, X0 - 10f);
                var e = Spawn(WaveEnemyKind2D.SporeWisp, profile, variant, new Vector2(X0, Floor));
                if (dy > 0f) Block(new Vector2(X0 + d, Floor + dy - .25f), new Vector2(2.4f, .5f));
                yield return Hold(.6f);
                Place(Cero, X0 + d, Floor + dy);
                var shots = new List<Shot>();
                yield return Track(9f, shots, () => 3);
                log.Append($"\n {profile} at {d} u{(dy > 0f ? $" +{dy} u" : "")}: {Describe(shots)}");
                int hits = 0;
                foreach (var s in shots) if (s.hit) hits++;
                Assert.GreaterOrEqual(shots.Count, 2, $"{profile} fires at {d} u");
                Assert.GreaterOrEqual(hits, shots.Count - 1, $"{profile}: a still target at {d} u is reached | {Describe(shots)}");
            }

            // a wall in between: it holds its fire; nothing crosses a wall
            Clear();
            Place(Cero, X0 - 10f);
            var walled = Spawn(WaveEnemyKind2D.SporeWisp, "spore", null, new Vector2(X0, Floor));
            Block(new Vector2(X0 + 3f, Floor + 2f), new Vector2(.6f, 4f));
            yield return Hold(.6f);
            Place(Cero, X0 + 6f);
            var blocked = new List<Shot>();
            yield return Track(5f, blocked, null, null, X0 + 3f);
            log.Append($"\n behind a wall: {blocked.Count} shots, held {walled.ShotsHeld}");
            Assert.AreEqual(0, blocked.Count, "no shot at a target behind a wall");
            // a wall raised during the flight stops the spore
            Clear();
            Place(Cero, X0 - 10f);
            Spawn(WaveEnemyKind2D.SporeWisp, "spore", null, new Vector2(X0, Floor));
            yield return Hold(.6f);
            Place(Cero, X0 + 7f);
            int stopped0 = EnemyProjectile2D.StoppedByTerrain;
            var raised = new List<Shot>();
            yield return Track(8f, raised, () => 1, p => Block(new Vector2(X0 + 3.5f, Floor + 2f), new Vector2(.6f, 4f)), X0 + 3.5f);
            log.Append($"\n wall raised in flight: {Describe(raised)}, stopped by terrain {EnemyProjectile2D.StoppedByTerrain - stopped0}");
            Assert.AreEqual(1, raised.Count, "one shot");
            Assert.IsFalse(raised[0].crossed || raised[0].hit, "it stops at the wall");
            Assert.Greater(EnemyProjectile2D.StoppedByTerrain, stopped0, "stopped by the terrain");

            // a target that rises out of the spore's line once it is on its way is missed (never steered after the launch)
            log.Append($"\n dodge by a jump: ");
            Clear();
            Place(Cero, X0 - 10f);
            var jumper = Spawn(WaveEnemyKind2D.SporeWisp, "spore", null, new Vector2(X0, Floor));
            yield return Hold(.6f);
            Place(Cero, X0 + 7f);
            var jumps = new List<Shot>();
            int launched = 0;
            var ledge = Block(new Vector2(X0 + 7f, Floor + 2.1f), new Vector2(1.4f, .3f));
            ledge.SetActive(false);
            yield return Track(9f, jumps, () => 1, p =>
            {
                launched++;
                ledge.SetActive(true);
                Place(Cero, X0 + 7f, Floor + 2.25f);   // up out of its line
            });
            log.Append(Describe(jumps));
            int jumpHits = 0;
            foreach (var s in jumps) if (s.hit) jumpHits++;
            Assert.AreEqual(0, jumpHits, "a spore launched at the floor misses a target that rose out of its line | " + Describe(jumps));

            // the Brote leads a moving target a little, capped; the Entidad aims at where it is
            Clear();
            var sprout = Spawn(WaveEnemyKind2D.SporeWisp, "a4_sprout", null, new Vector2(X0, Floor));
            var plain = Spawn(WaveEnemyKind2D.SporeWisp, "spore", null, new Vector2(X0, Floor + 8f));
            yield return Hold(.3f);
            Vector2 at = new Vector2(X0 + 6f, Floor + .6f), muzzle = new Vector2(X0 + .45f, Floor + 1.25f);
            Vector2 leadAim = sprout.AimPointFor(at, new Vector2(4f, 0f), muzzle);
            Vector2 plainAim = plain.AimPointFor(at, new Vector2(4f, 0f), muzzle);
            Vector2 fastAim = sprout.AimPointFor(at, new Vector2(40f, 0f), muzzle);
            log.Append($"\n lead: Brote aims {leadAim.x - at.x:F2} u ahead of a target at 4 u/s (cap {fastAim.x - at.x:F2}), Entidad {plainAim.x - at.x:F2}");
            Assert.Greater(leadAim.x - at.x, .3f, "the Brote leads a moving target");
            Assert.Less(fastAim.x - at.x, 1.61f, "its lead is capped (never a perfect prediction)");
            Assert.AreEqual(0f, plainAim.x - at.x, .001f, "the Entidad aims at where the target is");
            Debug.Log(log.ToString());
            yield return new ExitPlayMode();
        }

        // ================================================================== each regional profile's own character
        [UnityTest, Timeout(600000)]
        public IEnumerator AI_SpeciesCharacter()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAI4_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return Load();
            var log = new System.Text.StringBuilder("[AI] species:");

            // the shooters: launch speed and tell
            foreach (var (profile, variant, speed, tell) in new[] { ("spore", (string)null, 5f, .4f), ("a2_burst", null, 5.6f, .5f),
                                                                   ("a3_nexus", "nexus", 5.4f, .8f), ("a4_sprout", null, 5.6f, .4f) })
            {
                Clear();
                Place(Cero, X0 - 10f);
                var e = Spawn(WaveEnemyKind2D.SporeWisp, profile, variant, new Vector2(X0, Floor));
                yield return Hold(.6f);
                Place(Cero, X0 + 6f);
                float t0 = Time.realtimeSinceStartup, tellStart = -1f, tellLength = -1f;
                while (Time.realtimeSinceStartup < t0 + 8f && tellLength < 0f)
                {
                    if (e.IsTelegraphing && tellStart < 0f) tellStart = Time.time;
                    if (!e.IsTelegraphing && tellStart >= 0f) tellLength = Time.time - tellStart;
                    CeroHealth.RestoreFull(0f);
                    yield return null;
                }
                log.Append($"\n {profile}: shot {e.ShotSpeed:F1} u/s, tell {tellLength:F2} s");
                Assert.AreEqual(speed, e.ShotSpeed, .01f, profile + " launch speed");
                Assert.AreEqual(tell, tellLength, .08f, profile + " tell");
            }

            // the Act IV crawler lunges from farther than the Act I macrophage
            foreach (var (profile, from) in new[] { ("macrophage", 2.4f), ("a4_crawler", 2.8f) })
            {
                Clear();
                Place(Cero, X0 - 10f);
                var e = Spawn(WaveEnemyKind2D.MacrophageTracker, profile, null, new Vector2(X0 + 2f, Floor));
                yield return Hold(.6f);
                Place(Cero, X0 + 8f);
                float at = -1f, t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup < t0 + 8f && at < 0f)
                {
                    if (e.State == EnemyState2D.Windup) at = Mathf.Abs(Cero.transform.position.x - e.transform.position.x);
                    CeroHealth.RestoreFull(0f);
                    yield return null;
                }
                log.Append($"\n {profile}: lunge wound up at {at:F2} u");
                Assert.Greater(at, 0f, profile + " lunges");
                Assert.LessOrEqual(at, from + .15f, profile + " within its lunge range");
                if (profile == "a4_crawler") Assert.Greater(at, 2.45f, "the crawler commits from farther");
            }

            // the Act IV Eco turns its shield faster than the Act I Centinela
            foreach (var (profile, turn) in new[] { ("immune", .7f), ("a4_echo", .5f) })
            {
                Clear();
                Place(Cero, X0 - 10f);
                var e = Spawn(WaveEnemyKind2D.ImmuneSentinel, profile, null, new Vector2(X0 + 4f, Floor));
                yield return Hold(.6f);
                Place(Cero, e.transform.position.x + e.Facing * 3f);
                yield return Hold(1.2f);
                Place(Cero, e.transform.position.x - e.Facing * 2.5f);   // behind it
                float start = -1f, length = -1f, t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup < t0 + 3f && length < 0f)
                {
                    if (e.State == EnemyState2D.Turn && start < 0f) start = Time.time;
                    if (e.State != EnemyState2D.Turn && start >= 0f) length = Time.time - start;
                    CeroHealth.RestoreFull(0f);
                    yield return null;
                }
                log.Append($"\n {profile}: turned in {length:F2} s");
                Assert.AreEqual(turn, length, .08f, profile + " turn");
            }

            // the Act IV Errante dives only from above its target
            Clear();
            Place(Cero, X0 - 10f);
            var dri = Spawn(WaveEnemyKind2D.FloatingParasite, "a4_drifter", null, new Vector2(X0 + 4f, Floor + 1.8f), 2.4f);
            yield return Hold(.6f);
            Place(Cero, dri.Home.x - 1.2f);
            float rise = -99f;
            float tt = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup < tt + 10f && rise < -90f)
            {
                if (dri.State == EnemyState2D.Windup) rise = dri.transform.position.y - Cero.transform.position.y;
                CeroHealth.RestoreFull(0f);
                yield return null;
            }
            log.Append($"\n a4_drifter: wound up its dive {rise:F2} u above the target");
            Assert.Greater(rise, .8f, "the Errante dives from above");

            // the Act IV Defensor holds its leap while the target is in the air; the Act III fragment does not
            foreach (var (profile, variant, waits) in new[] { ("a3_fragment", (string)null, false), ("a4_defender", "agile", true) })
            {
                Clear();
                Place(Cero, X0 - 10f);
                var e = Spawn(WaveEnemyKind2D.CorruptedFragment, profile, variant, new Vector2(X0 + 4f, Floor));
                yield return Hold(1f);
                int windups = 0;
                bool was = false;
                float hop = 0f, t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup < t0 + 4f)
                {
                    hop -= Time.deltaTime;
                    if (hop <= 0f) { hop = .15f; Cero.TryWarpTo(new Vector2(e.transform.position.x + e.Facing * 1.2f, Floor + 1.1f)); }
                    bool w = e.State == EnemyState2D.Windup;
                    if (w && !was && !Cero.IsGrounded) windups++;   // a leap wound up at a target in the air
                    was = w;
                    CeroHealth.RestoreFull(0f);
                    yield return null;
                }
                log.Append($"\n {profile}: {windups} leaps wound up at a target in the air");
                if (waits) Assert.AreEqual(0, windups, "the Defensor waits for the landing");
                else Assert.Greater(windups, 0, "the fragment does not wait");
            }
            Debug.Log(log.ToString());
            yield return new ExitPlayMode();
        }

        // ================================================================== Nexo burst, recoveries, lunge, coordination, cost
        [UnityTest, Timeout(720000)]
        public IEnumerator AI_BurstRecoveriesLungeCoordinationCost()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAI3_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return Load();
            var log = new System.Text.StringBuilder("[AI] fights:");

            // the Nexo: the target leaves mid-burst → the burst ends; on its return a new tell comes before any spore
            Place(Cero, X0 - 10f);
            var nex = Spawn(WaveEnemyKind2D.SporeWisp, "a3_nexus", "nexus", new Vector2(X0, Floor));
            yield return Hold(.6f);
            Place(Cero, X0 + 5f);
            float t0 = Time.realtimeSinceStartup;
            while (nex.NexusShotsLeft <= 0 && Time.realtimeSinceStartup < t0 + 8f) yield return null;
            Assert.Greater(nex.NexusShotsLeft, 0, "a burst started");
            Place(Cero, X0 + 14f);
            yield return Hold(1.5f);
            Assert.AreEqual(0, nex.NexusShotsLeft, "the burst ends when the target is lost");
            int before = Object.FindObjectsByType<EnemyProjectile2D>().Length;
            foreach (var p in Object.FindObjectsByType<EnemyProjectile2D>()) Object.Destroy(p.gameObject);
            yield return null;
            Place(Cero, X0 + 5f);
            bool tell = false, fired = false;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup < t0 + 4f && !fired)
            {
                if (nex.IsTelegraphing) tell = true;
                if (Object.FindObjectsByType<EnemyProjectile2D>().Length > 0) fired = true;
                yield return null;
            }
            log.Append($" nexus: resumed with a tell first {tell} (fired {fired})");
            Assert.IsTrue(!fired || tell, "no spore without a new tell");
            // the interruption by a hit still cancels a burst
            int interrupted = nex.InterruptedBursts;
            t0 = Time.realtimeSinceStartup;
            while (!nex.IsTelegraphing && Time.realtimeSinceStartup < t0 + 8f) { CeroHealth.RestoreFull(0f); yield return null; }
            Debug.Log($"[AI] nexus before the hit: state {nex.State} tell {nex.IsTelegraphing} sees {nex.SeesTarget} next {nex.NextAttackIn:F2} " +
                      $"held {nex.ShotsHeld} cero {(Vector2)Cero.transform.position} nexus {(Vector2)nex.transform.position}");
            nex.GetComponent<CombatHealth2D>().ClearInvulnerability();
            nex.GetComponent<CombatHealth2D>().ApplyDamage(1, CombatTeam2D.Protagonists, Vector2.zero, Cero.GetComponent<MeleeAttack2D>());
            yield return Hold(.2f);
            Assert.AreEqual(interrupted + 1, nex.InterruptedBursts, "a hit during the tell breaks the burst");
            Clear();

            // the recoveries the variants promise (time in Recover / Exposed after the attack)
            foreach (var (kind, profile, variant, aerial, expected) in new[]
                     {
                         (WaveEnemyKind2D.FloatingParasite, "parasite", (string)null, true, .55f),
                         (WaveEnemyKind2D.FloatingParasite, "a2_volatile", "hunter", true, .55f * 1.25f),
                         (WaveEnemyKind2D.ImmuneSentinel, "immune", null, false, 1.05f),
                         (WaveEnemyKind2D.ImmuneSentinel, "a2_guardian", "armored", false, 1.05f * 1.3f),
                         (WaveEnemyKind2D.ImmuneSentinel, "a3_automaton", "warden", false, 1.05f * 1.35f),
                     })
            {
                Clear();
                Place(Cero, X0 - 10f);
                var e = Spawn(kind, profile, variant, new Vector2(X0 + 6f, aerial ? Floor + 2f : Floor), aerial ? 2.4f : 3f);
                yield return Hold(.6f);
                Place(Cero, X0 + (aerial ? 4.9f : 4.8f));
                float start = -1f, got = -1f;
                bool afterAttack = false;
                for (float end = Time.realtimeSinceStartup + 12f; Time.realtimeSinceStartup < end && got < 0f;)
                {
                    if (e.State == EnemyState2D.Attack) afterAttack = true;
                    bool rec = e.State == EnemyState2D.Recover || e.State == EnemyState2D.Exposed;
                    if (rec && afterAttack && start < 0f) start = Time.time;
                    if (!rec && start >= 0f) got = Time.time - start;
                    if (!aerial && Mathf.Abs(Cero.transform.position.x - e.transform.position.x) > 3.4f) Place(Cero, e.transform.position.x + e.Facing * 1.2f);
                    CeroHealth.RestoreFull(0f);
                    Sideline();
                    yield return null;
                }
                log.Append($"\n {profile}{(variant != null ? "/" + variant : "")}: recovery {got:F2} s (expected {expected:F2})");
                Assert.AreEqual(expected, got, .08f, $"{profile} {variant}: recovery after its attack");
            }

            // a lunge keeps the direction it was wound up in: the target jumping behind it during the tell is not followed
            Clear();
            Place(Cero, X0 - 10f);
            var mac = Spawn(WaveEnemyKind2D.MacrophageTracker, "macrophage", null, new Vector2(X0 + 4f, Floor));
            yield return Hold(.6f);
            Place(Cero, X0 + 6f);
            t0 = Time.realtimeSinceStartup;
            while (mac.State != EnemyState2D.Windup && Time.realtimeSinceStartup < t0 + 6f) { CeroHealth.RestoreFull(0f); yield return null; }
            Assert.AreEqual(EnemyState2D.Windup, mac.State, "it winds up");
            int wound = mac.Facing;
            Place(Cero, mac.transform.position.x - 2f * wound);   // over to its back during the tell
            bool turned = false;
            float lungeVx = 0f;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup < t0 + 1.5f)
            {
                if (mac.State == EnemyState2D.Windup && mac.Facing != wound) turned = true;
                if (mac.State == EnemyState2D.Attack && Mathf.Abs(lungeVx) < .01f) lungeVx = mac.GetComponent<Rigidbody2D>().linearVelocity.x;
                yield return null;
            }
            log.Append($"\n lunge: wound facing {wound}, turned during the tell {turned}, lunge vx {lungeVx:F1}");
            Assert.IsFalse(turned, "it never turns during its tell");
            Assert.IsTrue(Mathf.Approximately(lungeVx, 0f) || Mathf.Sign(lungeVx) == wound, "the lunge keeps the wound-up direction");

            // four Fragmentos around the player: never more than two wind-ups at once, and none starves
            Clear();
            Place(Cero, X0 + 6f);
            var group = new List<WaveEnemy2D>();
            foreach (float x in new[] { 2.5f, 4f, 8f, 9.5f }) group.Add(Spawn(WaveEnemyKind2D.CorruptedFragment, "fragment", null, new Vector2(X0 + x, Floor)));
            yield return Hold(.8f);
            int max = 0;
            for (float end = Time.realtimeSinceStartup + 14f; Time.realtimeSinceStartup < end;)
            {
                int n = 0;
                foreach (var e in group) if (e != null && e.State == EnemyState2D.Windup) n++;
                max = Mathf.Max(max, n);
                CeroHealth.RestoreFull(0f);
                if (Mathf.Abs(Cero.transform.position.x - (X0 + 6f)) > .5f) Place(Cero, X0 + 6f);
                Sideline();
                yield return null;
            }
            int deferred = 0, started = 0, idle = 0;
            foreach (var e in group) { deferred += e.AttacksDeferred; started += e.AttacksStarted; if (e.AttacksStarted == 0) idle++; }
            log.Append($"\n four fragments: at most {max} wind-ups together, {started} attacks, {deferred} held back, {idle} never attacked");
            Assert.LessOrEqual(max, WaveEnemy2D.MaxMeleeTogether, "never more than two wind-ups together");
            Assert.AreEqual(0, idle, "every one of them attacks (no starvation)");

            // the cost: twelve awake enemies thinking, no garbage from the AI
            Clear();
            Place(Cero, X0 + 6f);
            var crowd = new List<WaveEnemy2D>();
            for (int i = 0; i < 12; i++)
            {
                var kind = (WaveEnemyKind2D)(i % 5);
                crowd.Add(Spawn(kind, null, null, new Vector2(X0 + 1f + i * .9f, kind == WaveEnemyKind2D.FloatingParasite ? Floor + 2f : Floor), 3f, 200));
            }
            yield return Hold(1f);
            long gc0 = System.GC.GetAllocatedBytesForCurrentThread();
            int frames = 0;
            float sum = 0f;
            for (float end = Time.realtimeSinceStartup + 3f; Time.realtimeSinceStartup < end;)
            {
                CeroHealth.RestoreFull(0f);
                yield return null;
                frames++; sum += Time.unscaledDeltaTime;
            }
            long gc1 = System.GC.GetAllocatedBytesForCurrentThread();
            log.Append($"\n twelve enemies fighting: {sum / Mathf.Max(1, frames) * 1000f:F1} ms per frame (editor, batch), {(gc1 - gc0) / Mathf.Max(1, frames):F0} B allocated per frame by everything");
            Debug.Log(log.ToString());
            yield return new ExitPlayMode();
        }
    }
}
