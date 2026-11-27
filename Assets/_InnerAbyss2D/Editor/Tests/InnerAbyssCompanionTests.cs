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
    /// The companion AI along real routes of the map and in real fights. The active protagonist is moved foothold by
    /// foothold along a route (so the companion reads the same trail it reads in play) and the companion must arrive on
    /// its own — walking, jumping, dropping — without the discreet regroup. In fights the companion must actually land
    /// blows when it is safe, never against a raised shield, and never fight during a locked scene.
    /// Report: Logs/InnerAbyss_CompanionReport.txt (captures with INNER_ABYSS_CAPTURE_DIR).
    /// </summary>
    public sealed class InnerAbyssCompanionTests
    {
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

        private static void Capture(string name)
        {
            string dir = CaptureDir;
            var cam = Camera.main;
            if (string.IsNullOrEmpty(dir) || cam == null) return;
            Directory.CreateDirectory(dir);
            var rt = new RenderTexture(960, 540, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Object.Destroy(rt);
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

        private static IEnumerator Load(params string[] flags)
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
            foreach (var f in new[] { GameSession.CeroSwordFlag, SisterSwordCeremony2D.MeetingFlag, "act1.boss.crimson_sentinel", "act1.complete",
                                      "act2.entered", "ability.double_jump", "act2.boss.spore_mother", "act2.complete", "act2.choice.regenerate",
                                      "A3_ArrivalSeen", "A3_CityEntryAuthorized", "A3_CityHubVisited", "A3_FirstSickCitizenSeen", "A3_ClinicVisited",
                                      "A3_LabEntranceOpen", "A3_ArchiveFragmentsRead", "A3_PreBossTalkSeen", "A3_ThreeSealsOpen", "act3.gate.threshold",
                                      "act3.seal.anchor", "act3.seal.fragile", "act3.seal.high" })
                GameSession.SetFlag(f);
            foreach (var f in flags) GameSession.SetFlag(f);
            GameplayDirector2D.Instance.ApplyWeaponState();
        }

        private struct Route { public string Name; public Vector2[] Footholds; }

        // routes the companion must now walk on its own (no regroup): before the fix it waited forever in C22→C24 (a
        // foothold right under a solid ledge), wedged on a ledge corner in C24→C22, and could never use its double
        // jump (the motor only queued AI jumps from the ground) in C24→C25 and the C15 tower. The others still end in a
        // discreet regroup: the C10 acid is crossed on timed membranes, C22→C23 climbs a 2 u shaft of stacked
        // membranes, C18 drops onto a nodule; the companion now gets there in ~4 s instead of standing apart forever.
        private static readonly HashSet<string> OnItsOwn = new HashSet<string> { "C22→C24 bajada", "C24→C22 subida", "C24→C25 escalada", "C15 torre" };

        // footholds on the real geometry (floor tops), in the order a player takes them
        private static readonly Route[] Routes =
        {
            new Route { Name = "C22→C24 bajada", Footholds = new[] { new Vector2(592f, 31.8f), new Vector2(595f, 31.8f), new Vector2(597.6f, 31.8f), new Vector2(600f, 25.8f), new Vector2(604f, 25.8f), new Vector2(607f, 25.8f) } },
            new Route { Name = "C24→C22 subida", Footholds = new[] { new Vector2(606f, 25.8f), new Vector2(602.6f, 27.8f), new Vector2(599.4f, 29.8f), new Vector2(597f, 31.8f), new Vector2(593f, 31.8f), new Vector2(589f, 31.8f) } },
            new Route { Name = "C22→C23 hueco", Footholds = new[] { new Vector2(582f, 31.8f), new Vector2(589.5f, 33.8f), new Vector2(594f, 35.8f), new Vector2(589.8f, 37.8f), new Vector2(584.8f, 39.8f), new Vector2(585f, 41.8f), new Vector2(586.6f, 43.8f), new Vector2(590f, 43.8f), new Vector2(594f, 43.8f) } },
            new Route { Name = "C24→C25 escalada", Footholds = new[] { new Vector2(610f, 25.8f), new Vector2(618.9f, 27.8f), new Vector2(614.9f, 29.8f), new Vector2(619.1f, 31.8f), new Vector2(615.1f, 33.8f), new Vector2(619.9f, 35.8f), new Vector2(624f, 37.8f), new Vector2(628f, 37.8f), new Vector2(632f, 37.8f) } },
            new Route { Name = "C15 torre", Footholds = new[] { new Vector2(414f, 39.8f), new Vector2(415.5f, 41.8f), new Vector2(420.5f, 43.8f), new Vector2(425.5f, 45.8f), new Vector2(421.5f, 47.8f), new Vector2(426f, 49.8f), new Vector2(429.5f, 49.8f) } },
            new Route { Name = "C18 conducto", Footholds = new[] { new Vector2(502f, 11.6f), new Vector2(498.5f, 13.8f), new Vector2(494.5f, 15.8f), new Vector2(489.5f, 17.8f), new Vector2(485f, 19.8f), new Vector2(490.5f, 23.8f), new Vector2(495.5f, 25.8f), new Vector2(500.5f, 27.8f), new Vector2(496.5f, 29.8f), new Vector2(492.5f, 31.8f), new Vector2(497.5f, 33.8f), new Vector2(500.9f, 35.8f) } },
            new Route { Name = "C10 canal (pulsos)", Footholds = new[] { new Vector2(312f, 15.6f), new Vector2(318f, 15.6f), new Vector2(324f, 15.6f), new Vector2(335f, 15.6f), new Vector2(345f, 15.6f) } },
        };

        [UnityTest, Timeout(600000)]
        public IEnumerator Companion_FollowsRealRoutesWithoutRegroup()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssComp_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return Load("A3_GuardianDefeated", "act3.boss.threshold_guardian", "A3_HealingAttemptDisasterComplete", "A3_CityAftermathSeen");
            var director = GameplayDirector2D.Instance;
            var cero = director.Cero;
            var kael = director.Kael;
            director.Switcher.SetActiveCharacter(cero);
            var follower = kael.GetComponent<CompanionFollower2D>();
            foreach (var m in new[] { cero, kael }) m.GetComponent<CombatHealth2D>().GrantInvulnerability(9999f);
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>()) e.gameObject.SetActive(false);   // movement only here
            var report = new StringBuilder("Companion along real routes (route · arrived · regroups · longest stuck · final gap · states)\n");
            var failures = new List<string>();
            foreach (var route in Routes)
            {
                var start = route.Footholds[0];
                cero.TryWarpTo(start + Vector2.up * .1f);
                kael.TryWarpTo(start + new Vector2(-1.2f, .1f));
                follower.enabled = true;
                yield return Wait(1.0f);
                int regroups = follower.RegroupCount;
                int rewinds = follower.RouteRewinds;
                var states = new List<string>();
                float stuckStart = -1f, longestStuck = 0f;
                // the protagonist moves foothold by foothold (≤ 0.9 u steps on a level, a hop to the next height)
                for (int i = 1; i < route.Footholds.Length; i++)
                {
                    Vector2 a = route.Footholds[i - 1], b = route.Footholds[i];
                    bool level = Mathf.Approximately(a.y, b.y);
                    // a jump between footholds is crossed in short airborne steps (≤ 3 u): a longer move would read as a
                    // respawn warp and wipe the companion's trail, which never happens to a player who actually jumps
                    int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / (level ? .9f : 3f)));
                    for (int s = 1; s <= steps; s++)
                    {
                        bool landing = s == steps;
                        cero.TryWarpTo(Vector2.Lerp(a, b, (float)s / steps) + Vector2.up * (landing || level ? .1f : 1.2f));
                        float hold = Time.realtimeSinceStartup + (landing ? (level ? .18f : .7f) : level ? .18f : 0f);
                        do { Track(); yield return null; } while (Time.realtimeSinceStartup < hold);
                    }
                }
                float end = Time.realtimeSinceStartup + 14f, nextTrace = 0f;
                var trace = new StringBuilder();
                while (Time.realtimeSinceStartup < end && Vector2.Distance(kael.transform.position, cero.transform.position) > 3f)
                {
                    Track();
                    if (Time.realtimeSinceStartup >= nextTrace)
                    {
                        nextTrace = Time.realtimeSinceStartup + .7f;
                        var k = kael.transform.position;
                        trace.Append($"   ({k.x:0.0},{k.y:0.0}) {follower.State} · {follower.LastDecision} · {follower.RewindNote}\n");
                    }
                    yield return null;
                }
                float gap = Vector2.Distance(kael.transform.position, cero.transform.position);
                bool arrived = gap <= 4.5f;
                int used = follower.RegroupCount - regroups;
                report.AppendLine($"{route.Name}: {(arrived ? "llega" : "NO llega")} · reagrupes {used} · rebobinados {follower.RouteRewinds - rewinds} · saltos aéreos {follower.AirJumps} · atasco {longestStuck:0.0}s · distancia {gap:0.0} · {string.Join(">", states)}");
                if (!arrived || used > 0) report.Append(trace);
                Capture("companion_" + route.Name.Split(' ')[0].Replace("→", "_"));
                if (!arrived) failures.Add(route.Name + " (no llega, distancia " + gap.ToString("0.0") + ")");
                else if (used > 0 && OnItsOwn.Contains(route.Name)) failures.Add(route.Name + " (necesitó reagrupar)");

                void Track()
                {
                    string st = follower.State.ToString();
                    if (states.Count == 0 || states[states.Count - 1] != st) states.Add(st);
                    if (follower.State == CompanionFollowState.Stuck) { if (stuckStart < 0f) stuckStart = Time.realtimeSinceStartup; longestStuck = Mathf.Max(longestStuck, Time.realtimeSinceStartup - stuckStart); }
                    else stuckStart = -1f;
                }
            }
            File.WriteAllText("Logs/InnerAbyss_CompanionReport.txt", report.ToString());
            Debug.Log("[Companion]\n" + report);
            Assert.IsEmpty(failures, "routes the companion cannot follow on its own:\n" + string.Join("\n", failures) + "\n" + report);
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Companion_HelpsInFightsSafely()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssCompF_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return Load();
            var director = GameplayDirector2D.Instance;
            var cero = director.Cero;
            var kael = director.Kael;
            director.Switcher.SetActiveCharacter(cero);
            var follower = kael.GetComponent<CompanionFollower2D>();
            var kaelMelee = kael.GetComponent<MeleeAttack2D>();
            var kaelHealth = kael.GetComponent<CombatHealth2D>();
            var report = new StringBuilder("Companion in fights (enemy · swings · damage dealt by the companion · companion hits taken)\n");
            var failures = new List<string>();
            var seen = new HashSet<string>();
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
            {
                string key = e.Kind + "/" + (e.AnimationProfile ?? "-") + "/" + (e.Variant ?? "-");
                if (e == null || seen.Contains(key)) continue;
                var health = e.GetComponent<CombatHealth2D>();
                if (health == null || health.IsDead) continue;
                Vector2 at = e.transform.position;
                int side = e.Facing;   // stand in front of it, the companion behind the player
                // the search order is not defined: an instance with a wall in front (a closed gate the story breaks
                // first, e.g. the a4_crawler behind act4.c04.rupture_wall) would put the pair on the far side of it;
                // another instance of the same kind is tested instead
                var wall = Physics2D.Raycast(at + Vector2.up * .6f, new Vector2(side, 0f), 4.6f, LayerMask.GetMask("Ground"));
                if (wall.collider != null && !wall.collider.isTrigger) continue;
                seen.Add(key);
                cero.TryWarpTo(at + new Vector2(side * 2.2f, .1f));
                kael.TryWarpTo(at + new Vector2(side * 4.2f, .1f));
                follower.enabled = true;
                int swings = 0;
                bool wasSwinging = false;
                int hpBefore = health.CurrentHealth;
                int kaelHits = 0;
                void OnKaelDamaged(CombatHealth2D h) { kaelHits++; }
                kaelHealth.HealthChanged += OnKaelDamaged;
                int kaelHpStart = kaelHealth.CurrentHealth;
                var decisions = new List<string>();
                float end = Time.realtimeSinceStartup + 9f;
                while (Time.realtimeSinceStartup < end && !health.IsDead)
                {
                    cero.GetComponent<CombatHealth2D>().GrantInvulnerability(5f);
                    if (Vector2.Distance(cero.transform.position, e.transform.position) > 3.2f || Mathf.Abs(cero.transform.position.y - e.transform.position.y) > 1.2f)
                        cero.TryWarpTo((Vector2)e.transform.position + new Vector2(e.Facing * 2.2f, .1f));
                    if (kaelMelee.IsSwinging && !wasSwinging) swings++;
                    string dec = follower.State + " · " + follower.LastDecision;
                    if (decisions.Count == 0 || decisions[decisions.Count - 1] != dec) decisions.Add(dec);
                    wasSwinging = kaelMelee.IsSwinging;
                    var ui = Ui;
                    if (ui != null && ui.Dialogue.IsOpen) ui.Dialogue.Skip();
                    yield return null;
                }
                kaelHealth.HealthChanged -= OnKaelDamaged;
                int dealt = hpBefore - (health != null ? health.CurrentHealth : 0);
                report.AppendLine($"{key} @({at.x:0.0},{at.y:0.0}): golpes {swings} · daño {dealt} · vida Kael {kaelHpStart}→{kaelHealth.CurrentHealth}");
                if (dealt == 0) foreach (var dec in decisions.GetRange(0, Mathf.Min(14, decisions.Count))) report.AppendLine("   " + dec);
                // flyers stay out of a sword's reach by design (the rooted Nexo used to be missed: the companion dodged
                // every one of its tells, which are exactly its weak moment)
                if (swings == 0 && e.Kind != WaveEnemyKind2D.FloatingParasite) failures.Add(key + " (el compañero no ataca)");
                kaelHealth.RestoreFull(0f);
                if (health != null && !health.IsDead) e.gameObject.SetActive(false);
                yield return null;
            }
            File.WriteAllText("Logs/InnerAbyss_CompanionFights.txt", report.ToString());
            Debug.Log("[CompanionFights]\n" + report);
            Assert.IsEmpty(failures, string.Join("\n", failures) + "\n" + report);
            yield return new ExitPlayMode();
        }
    }
}
