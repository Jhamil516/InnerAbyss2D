using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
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
    /// Reproducible measurements of the common enemies' AI (2026-12-08), run the same way before and after a change: the
    /// spores' real flight (distance, time, hits) at several ranges and heights, a wall between shooter and target, a wall
    /// between a Fragmento and the player, the Nexo's burst when the target leaves mid-burst, the recoveries of the
    /// variants, how many melee attacks start together, and what a switch to the other protagonist gives away. It logs
    /// ("[AIM]") and only asserts what must hold whatever the tuning (nothing crashes, the enemies exist).
    /// </summary>
    public sealed class InnerAbyssEnemyAIMetricsTests
    {
        private static AbyssUiRoot Ui => Object.FindAnyObjectByType<AbyssUiRoot>();
        // IV03 Ventrículo Caído: a long open floor (y 25.8) — west of the ventricle lift's lever (x 732–736)
        private const float Floor = 25.8f;
        private const float X0 = 712f;
        private static GameplayDirector2D director;
        private static readonly List<GameObject> props = new List<GameObject>();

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

        private static CharacterMotor2D Bystander => director.Active == director.Cero ? director.Kael : director.Cero;

        /// <summary>The protagonist that is not being measured stays out of the way (its assists would change the fight).</summary>
        private static void Sideline()
        {
            if (director == null) return;
            var other = Bystander;
            if (other == null) return;
            var follower = other.GetComponent<CompanionFollower2D>();
            if (follower != null && follower.enabled) follower.enabled = false;
            if (Mathf.Abs(other.transform.position.x - X0) < 30f && !keepBystander) other.TryWarpTo(new Vector2(X0 - 22f, Floor + .1f));
        }

        private static bool keepBystander;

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
            ClearAround(new Vector2(X0 + 8f, Floor), 30f);
            yield return Hold(.4f);
        }

        private static void ClearAround(Vector2 at, float radius)
        {
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
                if (Vector2.Distance(e.transform.position, at) < radius) Object.Destroy(e.gameObject);
            foreach (var p in Object.FindObjectsByType<EnemyProjectile2D>()) Object.Destroy(p.gameObject);
        }

        private static void ClearProps()
        {
            foreach (var p in props) if (p != null) Object.Destroy(p);
            props.Clear();
        }

        /// <summary>A solid block on the terrain layer (a wall or a ledge) built for the measure, removed after it.</summary>
        private static GameObject Block(Vector2 centre, Vector2 size)
        {
            var go = new GameObject("AIM test block");
            go.layer = LevelGeometry2D.GroundLayer;
            go.transform.position = centre;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = size;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = WorldArt2D.Get("glow_soft");
            r.color = new Color(.2f, .2f, .3f, .9f);
            go.transform.localScale = Vector3.one;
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

        private sealed class Shot { public Vector2 from, last; public float born, lastT; public bool hit; }

        /// <summary>Follows every spore in flight until it disappears: where it went, for how long, whether it struck.</summary>
        private static IEnumerator Watch(float seconds, List<Shot> shots, CombatHealth2D target, System.Func<bool> until = null)
        {
            var live = new Dictionary<EnemyProjectile2D, Shot>();
            int hits = 0;
            void OnHit(CombatHealth2D h, int amount, DamageContext2D c) { if (c.Source is EnemyProjectile2D) hits++; }
            target.Damaged += OnHit;
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end && (until == null || !until()))
            {
                foreach (var p in Object.FindObjectsByType<EnemyProjectile2D>())
                    if (!live.ContainsKey(p)) live[p] = new Shot { from = p.transform.position, last = p.transform.position, born = Time.time, lastT = Time.time };
                var gone = new List<EnemyProjectile2D>();
                foreach (var kv in live)
                {
                    if (kv.Key == null) { gone.Add(kv.Key); continue; }
                    kv.Value.last = kv.Key.transform.position;
                    kv.Value.lastT = Time.time;
                }
                foreach (var g in gone)
                {
                    var s = live[g];
                    live.Remove(g);
                    s.hit = hits > 0;
                    if (s.hit) hits--;
                    shots.Add(s);
                }
                if (target.CurrentHealth < target.MaximumHealth) target.RestoreFull(0f);
                Sideline();
                yield return null;
            }
            foreach (var kv in live) shots.Add(kv.Value);   // still flying at the end
            target.Damaged -= OnHit;
        }

        private static string Describe(List<Shot> shots)
        {
            if (shots.Count == 0) return "no shot";
            var sb = new StringBuilder();
            int hits = 0;
            foreach (var s in shots)
            {
                if (s.hit) hits++;
                sb.Append($"[{(s.last - s.from).magnitude:F1}u dx {s.last.x - s.from.x:F1} dy {s.last.y - s.from.y:F1} in {s.lastT - s.born:F2}s{(s.hit ? " HIT" : "")}]");
            }
            return $"{shots.Count} shots, {hits} hits {sb}";
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator AI_Metrics()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAIM_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return Load();
            var cero = director.Cero;
            var ch = cero.GetComponent<CombatHealth2D>();
            var log = new StringBuilder("[AIM]");

            // 1 · spores at several ranges on the open floor (and on a ledge 2 u higher)
            foreach (var (d, high) in new[] { (4f, false), (6f, false), (8f, false), (6f, true) })
            {
                Place(cero, X0 - 10f);
                yield return Hold(.3f);
                var spore = Spawn(WaveEnemyKind2D.SporeWisp, "spore", null, new Vector2(X0, Floor));
                if (high) Block(new Vector2(X0 + d, Floor + 1.75f), new Vector2(2.4f, .5f));
                yield return Hold(.5f);
                Place(cero, X0 + d, high ? Floor + 2f : Floor);
                cero.FaceDirection(-1);
                var shots = new List<Shot>();
                yield return Watch(9f, shots, ch);
                log.Append($"\n spore d={d}{(high ? " ledge+2" : "")}: {Describe(shots)}");
                Object.Destroy(spore.gameObject);
                ClearProps();
                yield return Hold(.3f);
            }

            // 2 · a wall between the shooter and the target
            {
                Place(cero, X0 - 10f);
                yield return Hold(.3f);
                var spore = Spawn(WaveEnemyKind2D.SporeWisp, "spore", null, new Vector2(X0, Floor));
                Block(new Vector2(X0 + 3f, Floor + 2f), new Vector2(.6f, 4f));
                yield return Hold(.5f);
                Place(cero, X0 + 6f);
                var shots = new List<Shot>();
                yield return Watch(7f, shots, ch);
                int through = 0;
                foreach (var s in shots) if (s.last.x > X0 + 3.4f) through++;
                log.Append($"\n spore behind a wall: {Describe(shots)}; past the wall: {through}");
                Object.Destroy(spore.gameObject);
                ClearProps();
                yield return Hold(.3f);
            }

            // 3 · a wall between a Fragmento and the player 5 u away: does it see, chase, wind up?
            {
                Place(cero, X0 - 10f);
                yield return Hold(.3f);
                var fra = Spawn(WaveEnemyKind2D.CorruptedFragment, "fragment", null, new Vector2(X0, Floor));
                Block(new Vector2(X0 + 2.5f, Floor + 2f), new Vector2(.6f, 4f));
                yield return Hold(.6f);
                Place(cero, X0 + 5f);
                var seen = new HashSet<string>();
                for (float end = Time.realtimeSinceStartup + 3.5f; Time.realtimeSinceStartup < end;) { seen.Add(fra.State.ToString()); Sideline(); yield return null; }
                log.Append($"\n fragment, wall between: states {string.Join(",", seen)}");
                Object.Destroy(fra.gameObject);
                ClearProps();
                yield return Hold(.3f);
            }

            // 4 · detection distance (the player walks in from 12 u, half a unit every .3 s)
            foreach (var (kind, profile, variant) in new[] { (WaveEnemyKind2D.CorruptedFragment, "fragment", (string)null),
                                                             (WaveEnemyKind2D.SporeWisp, "spore", null),
                                                             (WaveEnemyKind2D.ImmuneSentinel, "immune", null) })
            {
                Place(cero, X0 + 14f);
                yield return Hold(.3f);
                var e = Spawn(kind, profile, variant, new Vector2(X0, Floor), 2f);
                yield return Hold(.6f);
                float at = -1f;
                for (float x = X0 + 12f; x > X0 + 1.5f && at < 0f; x -= .5f)
                {
                    Place(cero, x);
                    yield return Hold(.3f);
                    if (e.State == EnemyState2D.Detect || e.State == EnemyState2D.Chase || e.State == EnemyState2D.Windup) at = x - X0;
                }
                log.Append($"\n {profile} detects at {at:F1} u");
                Object.Destroy(e.gameObject);
                yield return Hold(.3f);
            }

            // 5 · the Nexo: the target leaves in the middle of a burst and comes back
            {
                Place(cero, X0 - 10f);
                yield return Hold(.3f);
                var nex = Spawn(WaveEnemyKind2D.SporeWisp, "a3_nexus", "nexus", new Vector2(X0, Floor));
                yield return Hold(.6f);
                Place(cero, X0 + 5f);
                float t0 = Time.realtimeSinceStartup;
                while (nex.NexusShotsLeft <= 0 && Time.realtimeSinceStartup < t0 + 8f) yield return null;
                int left = nex.NexusShotsLeft;
                Place(cero, X0 + 13f);
                yield return Hold(2f);
                int stillLeft = nex.NexusShotsLeft;
                Place(cero, X0 + 5f);
                int spores0 = Object.FindObjectsByType<EnemyProjectile2D>().Length;
                bool tellFirst = false, fired = false;
                float back = Time.realtimeSinceStartup, firedAfter = -1f;
                while (Time.realtimeSinceStartup < back + 3f && !fired)
                {
                    if (nex.IsTelegraphing) tellFirst = true;
                    if (Object.FindObjectsByType<EnemyProjectile2D>().Length > spores0) { fired = true; firedAfter = Time.realtimeSinceStartup - back; }
                    yield return null;
                }
                log.Append($"\n nexus: burst left when the target fled {left}, after 2 s away {stillLeft}; back: fired after {firedAfter:F2}s, tell before it {tellFirst}");
                Object.Destroy(nex.gameObject);
                foreach (var p in Object.FindObjectsByType<EnemyProjectile2D>()) Object.Destroy(p.gameObject);
                yield return Hold(.3f);
            }

            // 6 · recoveries after the attack (time spent in Recover / Exposed), per variant
            foreach (var (kind, profile, variant, aerial) in new[]
                     {
                         (WaveEnemyKind2D.FloatingParasite, "parasite", (string)null, true),
                         (WaveEnemyKind2D.FloatingParasite, "a2_volatile", "hunter", true),
                         (WaveEnemyKind2D.ImmuneSentinel, "immune", null, false),
                         (WaveEnemyKind2D.ImmuneSentinel, "a2_guardian", "armored", false),
                         (WaveEnemyKind2D.ImmuneSentinel, "a3_automaton", "warden", false),
                         (WaveEnemyKind2D.CorruptedFragment, "fragment", "armored", false),
                         (WaveEnemyKind2D.MacrophageTracker, "macrophage", null, false),
                     })
            {
                Place(cero, X0 - 10f);
                yield return Hold(.3f);
                var e = Spawn(kind, profile, variant, new Vector2(X0 + 6f, aerial ? Floor + 2f : Floor), aerial ? 2.4f : 3f);
                yield return Hold(.6f);
                Place(cero, X0 + (aerial ? 4.8f : kind == WaveEnemyKind2D.MacrophageTracker ? 3.8f : 4.8f));
                var durations = new List<float>();
                float start = -1f;
                for (float end = Time.realtimeSinceStartup + 10f; Time.realtimeSinceStartup < end && durations.Count < 2;)
                {
                    bool rec = e.State == EnemyState2D.Recover || e.State == EnemyState2D.Exposed;
                    if (rec && start < 0f) start = Time.time;
                    if (!rec && start >= 0f) { durations.Add(Time.time - start); start = -1f; }
                    if (Mathf.Abs(cero.transform.position.x - e.transform.position.x) > 3.5f && !aerial) Place(cero, e.transform.position.x + e.Facing * 1.2f);
                    ch.RestoreFull(0f);
                    Sideline();
                    yield return null;
                }
                log.Append($"\n {profile}{(variant != null ? "/" + variant : "")}: recoveries {string.Join(", ", durations.ConvertAll(x => x.ToString("F2")))} s");
                Object.Destroy(e.gameObject);
                yield return Hold(.3f);
            }

            // 7 · four Fragmentos around the player: how many wind up or strike at the same time
            {
                Place(cero, X0 + 6f);
                var group = new List<WaveEnemy2D>();
                foreach (float x in new[] { 2.5f, 4f, 8f, 9.5f }) group.Add(Spawn(WaveEnemyKind2D.CorruptedFragment, "fragment", null, new Vector2(X0 + x, Floor)));
                yield return Hold(.8f);
                int frames = 0, max = 0, threePlus = 0, starts = 0;
                var was = new Dictionary<WaveEnemy2D, bool>();
                for (float end = Time.realtimeSinceStartup + 12f; Time.realtimeSinceStartup < end;)
                {
                    int n = 0;
                    foreach (var e in group)
                    {
                        if (e == null) continue;
                        bool on = e.State == EnemyState2D.Windup || e.State == EnemyState2D.Attack;
                        if (on) n++;
                        if (on && !(was.TryGetValue(e, out var w) && w)) starts++;
                        was[e] = on;
                    }
                    frames++; max = Mathf.Max(max, n); if (n >= 3) threePlus++;
                    ch.RestoreFull(0f);
                    if (Mathf.Abs(cero.transform.position.x - (X0 + 6f)) > .5f) Place(cero, X0 + 6f);
                    Sideline();
                    yield return null;
                }
                log.Append($"\n four fragments: attacks started {starts}, at most {max} together, ≥3 together {100f * threePlus / Mathf.Max(1, frames):F1}% of the time");
                foreach (var e in group) if (e != null) Object.Destroy(e.gameObject);
                yield return Hold(.3f);
            }

            // 8 · a switch to the other protagonist, who stands hidden behind a wall
            {
                Place(cero, X0 - 10f);
                yield return Hold(.3f);
                var fra = Spawn(WaveEnemyKind2D.CorruptedFragment, "fragment", null, new Vector2(X0, Floor));
                yield return Hold(.6f);
                Place(cero, X0 + 3.5f);
                yield return Hold(1.2f);
                var kael = director.Kael;
                keepBystander = true;
                Block(new Vector2(X0 + 4.5f, Floor + 2f), new Vector2(.6f, 4f));
                kael.TryWarpTo(new Vector2(X0 + 6f, Floor + .1f));
                Place(cero, X0 - 16f);
                yield return null;
                director.Switcher.SetActiveCharacter(kael);
                var seen = new List<string>();
                for (float end = Time.realtimeSinceStartup + 2.5f; Time.realtimeSinceStartup < end;)
                {
                    string s = fra.State.ToString();
                    if (seen.Count == 0 || seen[seen.Count - 1] != s) seen.Add(s);
                    yield return null;
                }
                log.Append($"\n switch to Kael hidden behind a wall: fragment states {string.Join("→", seen)}");
                director.Switcher.SetActiveCharacter(cero);
                keepBystander = false;
                Object.Destroy(fra.gameObject);
                ClearProps();
                yield return Hold(.3f);
            }
            Debug.Log(log.ToString());
            yield return new ExitPlayMode();
        }
    }
}
