using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    /// Reproducible measurements of the bosses' AI (2026-12-08), run the same way before and after a change. A scripted
    /// player (a bot, not a human) fights with the real sword (<see cref="MeleeAttack2D.TryAttack"/>) from plausible spots,
    /// with a reaction delay, and never dodges: what it measures is how the boss spends the fight (attack mix, repeats,
    /// idle and vulnerable time, windows, combos), how much pressure it puts on a player who stands still, and how long a
    /// fight lasts for a player who punishes every opening. It logs ("[BOSSM]") and only asserts what must hold whatever
    /// the tuning: the fight can be finished. Difficulty itself needs a human playtest.
    /// </summary>
    public sealed class InnerAbyssBossAIMetricsTests
    {
        private static AbyssUiRoot Ui => Object.FindAnyObjectByType<AbyssUiRoot>();
        private static GameplayDirector2D director;
        private static Vector2 parkAt;

        private static CharacterMotor2D Bystander => director.Active == director.Cero ? director.Kael : director.Cero;

        /// <summary>The protagonist that is not measured stays out of the way (its assists would change the numbers).</summary>
        private static void Sideline()
        {
            if (director == null) return;
            var other = Bystander;
            if (other == null) return;
            var follower = other.GetComponent<CompanionFollower2D>();
            if (follower != null && follower.enabled) follower.enabled = false;
            if (Vector2.Distance(other.transform.position, parkAt) > .6f) other.TryWarpTo(parkAt);
            var h = other.GetComponent<CombatHealth2D>();
            if (h != null && !h.IsInvulnerable) h.GrantInvulnerability(600f);
        }

        private static void SkipDialogue()
        {
            var ui = Ui;
            if (ui != null && ui.Dialogue.IsOpen) ui.Dialogue.Skip();
        }

        private static IEnumerator Hold(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) { SkipDialogue(); Sideline(); yield return null; }
        }

        private static IEnumerator HoldUntil(System.Func<bool> condition, float timeout)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (Time.realtimeSinceStartup < end && !condition()) { SkipDialogue(); Sideline(); yield return null; }
        }

        private static IEnumerator Load(string[] flags)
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
            float end = Time.realtimeSinceStartup + .5f;
            while (Time.realtimeSinceStartup < end) { SkipDialogue(); yield return null; }
            foreach (var f in flags) GameSession.SetFlag(f);
            director = GameplayDirector2D.Instance;
            director.ApplyWeaponState();
        }

        // ------------------------------------------------------------------ bookkeeping shared by every boss
        private sealed class Tally
        {
            public readonly string Label;
            public readonly List<string> Attacks = new List<string>();
            public readonly Dictionary<string, int> HitsBy = new Dictionary<string, int>();
            public readonly Dictionary<string, float> TimeIn = new Dictionary<string, float>();
            public readonly List<float> Gaps = new List<float>();   // from the end of one attack's active part to the next telegraph
            public int HitsTaken, Swings, HitsLanded, Windows, Combos, PlayerMaxHealth;
            public float Duration, PhaseTwoAt = -1f;
            public string Current = "-";
            public Tally(string label) { Label = label; }

            public void AddTime(string state, float dt) { TimeIn.TryGetValue(state, out float t); TimeIn[state] = t + dt; }
            public void Hit() { HitsTaken++; HitsBy.TryGetValue(Current, out int n); HitsBy[Current] = n + 1; }

            public void Log(string extra)
            {
                var sb = new StringBuilder();
                sb.Append($"[BOSSM] {Label} | duration {Duration:0.0}s, phase II at {PhaseTwoAt:0.0}s | attacks {Attacks.Count}: ");
                foreach (var g in Attacks.GroupBy(a => a).OrderByDescending(g => g.Count())) sb.Append($"{g.Key}×{g.Count()} ");
                int same = 0, aba = 0;
                for (int i = 1; i < Attacks.Count; i++) if (Attacks[i] == Attacks[i - 1]) same++;
                for (int i = 2; i < Attacks.Count; i++) if (Attacks[i] == Attacks[i - 2] && Attacks[i] != Attacks[i - 1]) aba++;
                sb.Append($"| repeat AA {Pct(same, Attacks.Count - 1)}, ABA {Pct(aba, Attacks.Count - 2)}");
                sb.Append($" | gap mean {(Gaps.Count > 0 ? Gaps.Average() : 0f):0.00}s max {(Gaps.Count > 0 ? Gaps.Max() : 0f):0.00}s");
                sb.Append(" | time in: ");
                foreach (var kv in TimeIn.OrderByDescending(k => k.Value)) sb.Append($"{kv.Key} {kv.Value:0.0}s ({Pct(kv.Value, Duration)}) ");
                sb.Append($"| hits taken {HitsTaken} (player max health {PlayerMaxHealth}): ");
                foreach (var kv in HitsBy.OrderByDescending(k => k.Value)) sb.Append($"{kv.Key}×{kv.Value} ");
                sb.Append($"| swings {Swings}, landed {HitsLanded} | windows {Windows}, combos {Combos} | {extra}");
                Debug.Log(sb.ToString());
                Debug.Log($"[BOSSM] {Label} sequence: {string.Join(" ", Attacks)}");
                runLabel = Label;
                runs.Add(new Run { Duration = Duration, Hits = HitsTaken, Windows = Windows, Attacks = Attacks.Count,
                                   RepeatPct = Attacks.Count > 1 ? 100f * same / (Attacks.Count - 1) : 0f, Combos = Combos, Won = extra.Contains("dead True") || extra.Contains("defeated True") });
            }

            private static string Pct(float a, float b) => b <= 0f ? "0%" : $"{100f * a / b:0}%";
        }

        private sealed class Run { public float Duration, Hits, Windows, Attacks, RepeatPct, Combos; public bool Won; }
        private static readonly List<Run> runs = new List<Run>();
        private static string runLabel;

        /// <summary>The same scenario three times with different seeds (one fight is too noisy to compare); logs each
        /// fight and then the mean and the range ("[BOSSM] MEAN").</summary>
        private static IEnumerator Repeat(System.Func<int, IEnumerator> fight, int seed)
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssBossM_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            runs.Clear();
            for (int i = 0; i < 3; i++) yield return fight(seed + 100 * i);
            string R(System.Func<Run, float> f) => $"{runs.Average(f):0.0} ({runs.Min(f):0.0}–{runs.Max(f):0.0})";
            Debug.Log($"[BOSSM] MEAN {runLabel} n={runs.Count} | duration {R(r => r.Duration)}s | hits taken {R(r => r.Hits)} | windows {R(r => r.Windows)} | " +
                      $"attacks {R(r => r.Attacks)} | repeat AA {R(r => r.RepeatPct)}% | combos {R(r => r.Combos)} | won {runs.Count(r => r.Won)}/{runs.Count}");
        }

        /// <summary>A counter the boss may or may not expose (the same file measures the code before and after the change).</summary>
        private static string P(object o, string name)
        {
            var prop = o.GetType().GetProperty(name);
            return prop != null ? prop.GetValue(o).ToString() : "n/a";
        }

        private static int PI(object o, string name)
        {
            var prop = o.GetType().GetProperty(name);
            return prop != null ? (int)prop.GetValue(o) : 0;
        }

        private static void KeepAlive(CombatHealth2D h)
        {
            if (h.CurrentHealth <= 2 && !h.IsDead) h.RestoreFull(0f);
        }

        // ------------------------------------------------------------------ Madre de las Esporas
        private const float MotherFloor = 27.2f;
        private static readonly string[] MotherFlags =
        {
            GameSession.CeroSwordFlag, SisterSwordCeremony2D.MeetingFlag, "act1.boss.crimson_sentinel", "act1.complete",
            "act2.entered", "act2.mirador", "ability.double_jump", "act2.synchrony_solved", Synchrony2D.UnlockFlag
        };

        [UnityTest, Timeout(1500000)]
        public IEnumerator BossMetrics_Mother_Cero_Floor() => Repeat(seed => MotherFight(true, false, seed), 11);

        [UnityTest, Timeout(1500000)]
        public IEnumerator BossMetrics_Mother_Kael_Floor() => Repeat(seed => MotherFight(false, false, seed), 12);

        [UnityTest, Timeout(1500000)]
        public IEnumerator BossMetrics_Mother_Cero_High() => Repeat(seed => MotherFight(true, true, seed), 13);

        /// <summary>
        /// A full fight against the Madre with the boss's own AI. The bot waits on the floor west of her (or on the
        /// west lift when <paramref name="high"/>) and, when buds open, reaches an open nodule after a reaction delay and
        /// cuts it with the real sword (the lower one from the floor, the upper ones from a jump/lift height).
        /// </summary>
        private IEnumerator MotherFight(bool cero, bool high, int seed)
        {
            yield return Load(MotherFlags);
            GameSession.UnlockPower(PowerIds.CeroInfiltration);
            GameSession.UnlockPower(PowerIds.KaelPurifyingCut);
            var me = cero ? director.Cero : director.Kael;
            director.Switcher.SetActiveCharacter(me);
            parkAt = new Vector2(259.6f, MotherFloor + .1f);
            yield return Hold(.3f);
            var boss = SporeMotherBoss2D.Instance;
            Assert.NotNull(boss);
            var health = boss.GetComponent<CombatHealth2D>();
            var myHealth = me.GetComponent<CombatHealth2D>();
            var melee = me.GetComponent<MeleeAttack2D>();
            me.TryWarpTo(new Vector2(262.4f, MotherFloor + .1f));
            yield return HoldUntil(() => boss.State == MotherState2D.Observe, 8f);
            Assert.AreEqual(MotherState2D.Observe, boss.State, boss.History);
            Random.InitState(seed);

            var t = new Tally($"Mother {(cero ? "Cero" : "Kael")} {(high ? "high" : "floor")}");
            System.Action<CombatHealth2D, int, DamageContext2D> onHurt = (h, n, c) => t.Hit();
            myHealth.Damaged += onHurt;
            t.PlayerMaxHealth = myHealth.MaximumHealth;
            int hpBefore = health.CurrentHealth;
            var windowOpen = new List<int>();          // nodules open per window
            var windowLanded = new List<int>();        // nodule damage per window
            var openedBy = new Dictionary<string, string>();
            Vector2 home = high ? new Vector2(266.4f, 30.6f) : new Vector2(264.0f, MotherFloor + .1f);
            float start = Time.time, lastActiveEnd = -1f, react = 0f;
            MotherState2D prev = boss.State;
            string lastAttack = "-";
            int windowHp = 0;
            SporeNodule2D aim = null;
            while (!health.IsDead && Time.time - start < 240f)
            {
                SkipDialogue();
                Sideline();
                KeepAlive(myHealth);
                float dt = Time.deltaTime;
                var s = boss.State;
                t.AddTime(s.ToString(), dt);
                if (s != prev)
                {
                    if (s == MotherState2D.Telegraph)
                    {
                        lastAttack = boss.Attack.ToString();
                        t.Attacks.Add(lastAttack);
                        t.Current = lastAttack;
                        if (lastActiveEnd >= 0f) t.Gaps.Add(Time.time - lastActiveEnd);
                    }
                    if (prev == MotherState2D.Active) lastActiveEnd = Time.time;
                    if (s == MotherState2D.Vulnerable)
                    {
                        t.Windows++;
                        int open = 0; string which = "";
                        foreach (var n in boss.Nodules) if (n.IsOpen && !n.Broken) { open++; which += n.Index; }
                        windowOpen.Add(open);
                        openedBy[lastAttack] = openedBy.TryGetValue(lastAttack, out string w) ? w + "," + which : which;
                        windowHp = health.CurrentHealth;
                        react = .45f;
                        aim = null;
                    }
                    if (prev == MotherState2D.Vulnerable) windowLanded.Add(windowHp - health.CurrentHealth);
                    if (s == MotherState2D.PhaseShift && t.PhaseTwoAt < 0f) t.PhaseTwoAt = Time.time - start;
                    prev = s;
                }
                if (s == MotherState2D.Vulnerable)
                {
                    react -= dt;
                    if (react <= 0f && !melee.IsSwinging)
                    {
                        // the open nodule nearest the bot; a different one costs a little travel
                        SporeNodule2D pick = null;
                        float best = float.MaxValue;
                        foreach (var n in boss.Nodules)
                        {
                            if (!n.IsOpen || n.Broken) continue;
                            float d = Vector2.Distance(n.transform.position, me.transform.position);
                            if (d < best) { best = d; pick = n; }
                        }
                        if (pick != null && pick != aim && aim != null) { aim = pick; react = .35f; }
                        else if (pick != null)
                        {
                            aim = pick;
                            Vector2 np = pick.transform.position;
                            int side = pick.Index == 1 ? -1 : 1;       // the east bud is cut from its east side
                            me.TryWarpTo(new Vector2(np.x - side * .9f, np.y - .85f));
                            me.FaceDirection(side);
                            if (melee.TryAttack()) t.Swings++;
                        }
                    }
                }
                else if (s == MotherState2D.Observe && Mathf.Abs(me.transform.position.x - home.x) > 1.2f)
                {
                    me.TryWarpTo(home);
                }
                yield return null;
            }
            myHealth.Damaged -= onHurt;
            t.Duration = Time.time - start;
            t.HitsLanded = hpBefore - health.CurrentHealth;
            t.Combos = PI(boss, "Combos");
            string opened = string.Join(" ", openedBy.Select(kv => $"{kv.Key}:[{kv.Value}]"));
            t.Log($"dead {health.IsDead} hp {health.CurrentHealth}/{health.MaximumHealth} broken {boss.BrokenNodules} | open per window " +
                  $"{(windowOpen.Count > 0 ? windowOpen.Average() : 0f):0.00} | damage per window {(windowLanded.Count > 0 ? windowLanded.Average() : 0f):0.00} " +
                  $"(max {(windowLanded.Count > 0 ? windowLanded.Max() : 0)}) | opened by attack {opened}");
            Debug.Log($"[BOSSM] Mother history: {boss.History}");
            Assert.IsTrue(health.IsDead, "the fight can be finished with the sword | " + boss.History);
        }

        // ------------------------------------------------------------------ Centinela Carmesí
        private const float SentinelFloor = -3.15f;

        [UnityTest, Timeout(1500000)]
        public IEnumerator BossMetrics_Sentinel_Cero_Spam() => Repeat(seed => SentinelFight(true, "spam", seed), 21);

        [UnityTest, Timeout(1500000)]
        public IEnumerator BossMetrics_Sentinel_Cero_Reader() => Repeat(seed => SentinelFight(true, "reader", seed), 22);

        [UnityTest, Timeout(1500000)]
        public IEnumerator BossMetrics_Sentinel_Cero_High() => Repeat(seed => SentinelFight(true, "high", seed), 23);

        [UnityTest, Timeout(1500000)]
        public IEnumerator BossMetrics_Sentinel_Kael_Spam() => Repeat(seed => SentinelFight(false, "spam", seed), 24);

        /// <summary>
        /// A full fight against the Centinela with its own AI. "spam": the bot stays at sword reach and swings without
        /// pause, walking back (after a delay) when it is knocked away. "reader": it reads the telegraphs — steps out of
        /// the slam and the burst, hops over the charge and the shockwaves, sidesteps the jump's mark and the orbs — and
        /// only strikes in recoveries and stuns. "high": it stands on the arena's ledge and only strikes what comes to it.
        /// </summary>
        private IEnumerator SentinelFight(bool cero, string mode, int seed)
        {
            yield return Load(new[] { GameSession.CeroSwordFlag, SisterSwordCeremony2D.MeetingFlag });
            var me = cero ? director.Cero : director.Kael;
            director.Switcher.SetActiveCharacter(me);
            parkAt = new Vector2(68.8f, SentinelFloor + .05f);
            yield return Hold(.3f);
            BossEncounter2D encounter = null;
            foreach (var be in Object.FindObjectsByType<BossEncounter2D>()) if (be.GetComponent<CrimsonSentinelBoss2D>() != null) encounter = be;
            Assert.NotNull(encounter);
            var boss = encounter.GetComponent<CrimsonSentinelBoss2D>();
            var health = encounter.Health;
            var myHealth = me.GetComponent<CombatHealth2D>();
            var melee = me.GetComponent<MeleeAttack2D>();
            me.TryWarpTo(new Vector2(79.6f, SentinelFloor + .05f));
            yield return HoldUntil(() => boss.IntroDone && !director.IsLocked, 10f);
            Assert.IsTrue(boss.IntroDone, boss.History);
            Random.InitState(seed);

            var t = new Tally($"Sentinel {(cero ? "Cero" : "Kael")} {mode}");
            System.Action<CombatHealth2D, int, DamageContext2D> onHurt = (h, n, c) => t.Hit();
            myHealth.Damaged += onHurt;
            t.PlayerMaxHealth = myHealth.MaximumHealth;
            int walls = 0, parries = 0;
            System.Action<SentinelAttack2D, string> onMoment = (a, m) => { if (m == "wall") walls++; if (m == "parry") parries++; };
            boss.AttackMoment += onMoment;
            var dealtIn = new Dictionary<string, int>();
            int hpBefore = health.CurrentHealth, hpPrev = health.CurrentHealth;
            float start = Time.time, lastRecoveryEnd = -1f, react = 0f, gone = 0f;
            BossState2D prev = boss.State;
            bool dodged = false;
            Vector2 high = new Vector2(80.2f, -1.3f);
            if (mode == "high") me.TryWarpTo(high);
            while (!health.IsDead && Time.time - start < 150f)
            {
                SkipDialogue();
                Sideline();
                KeepAlive(myHealth);
                float dt = Time.deltaTime;
                var s = boss.State;
                t.AddTime(s.ToString(), dt);
                if (health.CurrentHealth < hpPrev)
                {
                    string k = s == BossState2D.Telegraph || s == BossState2D.Attack ? s + ":" + boss.Attack : s.ToString();
                    dealtIn.TryGetValue(k, out int d);
                    dealtIn[k] = d + hpPrev - health.CurrentHealth;
                }
                hpPrev = health.CurrentHealth;
                if (s != prev)
                {
                    if (s == BossState2D.Telegraph)
                    {
                        t.Attacks.Add(boss.Attack.ToString());
                        t.Current = boss.Attack.ToString();
                        if (lastRecoveryEnd >= 0f) t.Gaps.Add(Time.time - lastRecoveryEnd);
                        // a phase II chain: the slam's short recovery leads straight into the next telegraph
                        dodged = false;
                        react = .3f;
                    }
                    if (prev == BossState2D.Recovery || prev == BossState2D.Stunned) lastRecoveryEnd = Time.time;
                    if (s == BossState2D.Recovery || s == BossState2D.Stunned) { t.Windows++; react = .25f; }
                    if (s == BossState2D.PhaseTransition && t.PhaseTwoAt < 0f) t.PhaseTwoAt = Time.time - start;
                    prev = s;
                }
                float bx = boss.transform.position.x, mx = me.transform.position.x;
                float dx = mx - bx;
                int sideOf = dx >= 0f ? 1 : -1;
                float Clamp(float x) => Mathf.Clamp(x, 68.8f, 85.0f);
                if (mode == "spam")
                {
                    if (Mathf.Abs(dx) > 2.0f) { gone += dt; if (gone > .35f) { me.TryWarpTo(new Vector2(Clamp(bx + sideOf * 1.3f), SentinelFloor + .05f)); gone = 0f; } }
                    else gone = 0f;
                    me.FaceDirection(-sideOf);
                    if (!melee.IsSwinging && melee.TryAttack()) t.Swings++;
                }
                else if (mode == "reader")
                {
                    react -= dt;
                    // shockwaves: a hop over any wave about to reach the bot
                    foreach (var w in Object.FindObjectsByType<GroundWave2D>())
                        if (Mathf.Abs(w.transform.position.x - mx) < 1.1f && me.IsGrounded) me.TryWarpTo(new Vector2(mx, SentinelFloor + 1.9f));
                    if (s == BossState2D.Telegraph && !dodged && react <= 0f)
                    {
                        dodged = true;
                        switch (boss.Attack)
                        {
                            case SentinelAttack2D.Slam:
                            case SentinelAttack2D.Burst:
                            {
                                float away = Clamp(bx + sideOf * 4.4f);
                                if (Mathf.Abs(away - bx) < 3.4f) away = Clamp(bx - sideOf * 4.4f);
                                me.TryWarpTo(new Vector2(away, SentinelFloor + .05f));
                                break;
                            }
                            case SentinelAttack2D.Jump:
                            {
                                float jx = boss.JumpTarget.x;
                                float away = Clamp(jx + (mx >= jx ? 3.6f : -3.6f));
                                if (Mathf.Abs(away - jx) < 3f) away = Clamp(jx - (mx >= jx ? 3.6f : -3.6f));
                                me.TryWarpTo(new Vector2(away, SentinelFloor + .05f));
                                break;
                            }
                            default: dodged = false; break;   // charge and orbs are answered when they start
                        }
                    }
                    if (s == BossState2D.Attack && boss.Attack == SentinelAttack2D.Charge && Mathf.Abs(dx) < 3.2f && me.IsGrounded)
                        me.TryWarpTo(new Vector2(mx, SentinelFloor + 2.4f));
                    if (s == BossState2D.Attack && boss.Attack == SentinelAttack2D.Orbs && !dodged)
                    {
                        dodged = true;
                        me.TryWarpTo(new Vector2(Clamp(mx + (mx < 76.7f ? 3.2f : -3.2f)), SentinelFloor + .05f));
                    }
                    if ((s == BossState2D.Recovery || s == BossState2D.Stunned) && react <= 0f)
                    {
                        if (Mathf.Abs(dx) > 1.6f) me.TryWarpTo(new Vector2(Clamp(bx + sideOf * 1.3f), SentinelFloor + .05f));
                        me.FaceDirection(-sideOf);
                        if (!melee.IsSwinging && melee.TryAttack()) t.Swings++;
                    }
                }
                else   // high: stay up; strike only a boss right under the ledge's edge
                {
                    if (Vector2.Distance(me.transform.position, high) > .8f && me.IsGrounded) me.TryWarpTo(high);
                    if (Mathf.Abs(dx) < 1.6f && !melee.IsSwinging && melee.TryAttack()) t.Swings++;
                }
                yield return null;
            }
            myHealth.Damaged -= onHurt;
            boss.AttackMoment -= onMoment;
            t.Duration = Time.time - start;
            t.HitsLanded = hpBefore - health.CurrentHealth;
            t.Combos = PI(boss, "Combos");
            t.Log($"dead {health.IsDead} hp {health.CurrentHealth}/{health.MaximumHealth} | wall crashes {walls}, parries {parries} | shell deflections {P(boss, "ShellDeflections")}, retreats {P(boss, "Retreats")} | boss damage taken in: " +
                  string.Join(" ", dealtIn.OrderByDescending(k => k.Value).Select(k => $"{k.Key}={k.Value}")));
            Debug.Log($"[BOSSM] Sentinel history: {boss.History}");
            Assert.Greater(t.Attacks.Count, 0, "the Sentinel fights");
        }

        // ------------------------------------------------------------------ Guardián del Umbral
        private const float GuardianFloor = 39.8f;
        private static readonly string[] CityFlags =
        {
            GameSession.CeroSwordFlag, SisterSwordCeremony2D.MeetingFlag, "act1.boss.crimson_sentinel", "act1.complete",
            "act2.entered", "act2.mirador", "ability.double_jump", "act2.synchrony_solved", Synchrony2D.UnlockFlag,
            "act2.boss.spore_mother", "act2.boss_defeated", "act2.choice.regenerate", "act2.complete",
            "A3_ArrivalSeen", "A3_CityEntryAuthorized", "A3_CityHubVisited", "A3_ClinicVisited", "A3_LabEntranceOpen",
            "act3.gate.sample_sphincter", "A3_ArchiveFragmentsRead", "ability.triple_jump", "act3.gate.threshold", "A3_ThreeSealsOpen", "A3_PreBossTalkSeen"
        };

        [UnityTest, Timeout(1500000)]
        public IEnumerator BossMetrics_Guardian_Cero_Spam() => Repeat(seed => GuardianFight(true, "spam", seed), 31);

        [UnityTest, Timeout(1500000)]
        public IEnumerator BossMetrics_Guardian_Cero_Reader() => Repeat(seed => GuardianFight(true, "reader", seed), 32);

        [UnityTest, Timeout(1500000)]
        public IEnumerator BossMetrics_Guardian_Kael_Spam() => Repeat(seed => GuardianFight(false, "spam", seed), 33);

        [UnityTest, Timeout(1500000)]
        public IEnumerator BossMetrics_Guardian_Cero_High() => Repeat(seed => GuardianFight(true, "high", seed), 34);

        /// <summary>
        /// A full fight against the Guardián with its own AI (the same three bots as the Centinela). The reader steps out
        /// of the dash lane (a hop), of the fall's mark and of the cross cuts, never strikes the guard (it waits for the
        /// opening) and punishes recoveries, openings and stuns. Also logs the guard (hits blocked from the front and the
        /// back), the Executions and the desperate sequence.
        /// </summary>
        private IEnumerator GuardianFight(bool cero, string mode, int seed)
        {
            yield return Load(CityFlags);
            GameSession.UnlockPower(PowerIds.CeroInfiltration);
            GameSession.UnlockPower(PowerIds.KaelPurifyingCut);
            var me = cero ? director.Cero : director.Kael;
            director.Switcher.SetActiveCharacter(me);
            yield return Hold(.3f);
            var boss = ThresholdGuardianBoss2D.Instance;
            Assert.NotNull(boss);
            parkAt = new Vector2(boss.ArenaMinX + .7f, GuardianFloor + .1f);
            var health = boss.GetComponent<CombatHealth2D>();
            var myHealth = me.GetComponent<CombatHealth2D>();
            var melee = me.GetComponent<MeleeAttack2D>();
            me.TryWarpTo(new Vector2(525.0f, GuardianFloor + .1f));
            yield return HoldUntil(() => boss.State == GuardianState2D.Stalk, 10f);
            Assert.AreEqual(GuardianState2D.Stalk, boss.State, boss.History);
            Random.InitState(seed);

            var t = new Tally($"Guardian {(cero ? "Cero" : "Kael")} {mode}");
            System.Action<CombatHealth2D, int, DamageContext2D> onHurt = (h, n, c) => t.Hit();
            myHealth.Damaged += onHurt;
            t.PlayerMaxHealth = myHealth.MaximumHealth;
            var dealtIn = new Dictionary<string, int>();
            int hpBefore = health.CurrentHealth, hpPrev = health.CurrentHealth, guardHitsFront = 0, guardHitsBack = 0, desperateStarts = 0;
            float start = Time.time, lastEnd = -1f, react = 0f, gone = 0f, desperateFrom = -1f, desperateLong = 0f;
            GuardianState2D prev = boss.State;
            bool dodged = false, wasDesperate = false;
            float minX = boss.ArenaMinX + .8f, maxX = boss.ArenaMaxX - .8f;
            Vector2 high = new Vector2(522.9f, 42.9f);
            if (mode == "high") me.TryWarpTo(high);
            while (!health.IsDead && Time.time - start < 180f)
            {
                SkipDialogue();
                Sideline();
                KeepAlive(myHealth);
                float dt = Time.deltaTime;
                var s = boss.State;
                t.AddTime(s.ToString(), dt);
                if (health.CurrentHealth < hpPrev)
                {
                    string k = s == GuardianState2D.Telegraph || s == GuardianState2D.Active ? s + ":" + boss.Attack : s.ToString();
                    dealtIn.TryGetValue(k, out int d);
                    dealtIn[k] = d + hpPrev - health.CurrentHealth;
                }
                hpPrev = health.CurrentHealth;
                if (boss.DesperateActive && !wasDesperate) { desperateStarts++; desperateFrom = Time.time; }
                if (boss.DesperateActive) desperateLong = Time.time - desperateFrom;
                wasDesperate = boss.DesperateActive;
                if (s != prev)
                {
                    if (s == GuardianState2D.Telegraph || s == GuardianState2D.Guard)
                    {
                        t.Attacks.Add(boss.Attack.ToString());
                        t.Current = boss.Attack.ToString();
                        if (lastEnd >= 0f) t.Gaps.Add(Time.time - lastEnd);
                        dodged = false;
                        react = .3f;
                    }
                    if (s == GuardianState2D.Stalk) lastEnd = Time.time;
                    if (s == GuardianState2D.Riposte && prev == GuardianState2D.Guard)
                    {
                        float side = Mathf.Sign(me.transform.position.x - boss.transform.position.x);
                        if (side == boss.Facing) guardHitsFront++; else guardHitsBack++;
                    }
                    if (s == GuardianState2D.Recover || s == GuardianState2D.GuardOpen || s == GuardianState2D.Stunned) { t.Windows++; react = .25f; }
                    if (s == GuardianState2D.PhaseShift && t.PhaseTwoAt < 0f) t.PhaseTwoAt = Time.time - start;
                    prev = s;
                }
                float bx = boss.transform.position.x, mx = me.transform.position.x, dx = mx - bx;
                int sideOf = dx >= 0f ? 1 : -1;
                float Clamp(float x) => Mathf.Clamp(x, minX, maxX);
                if (mode == "spam")
                {
                    if (Mathf.Abs(dx) > 2.0f) { gone += dt; if (gone > .35f) { me.TryWarpTo(new Vector2(Clamp(bx + sideOf * 1.3f), GuardianFloor + .1f)); gone = 0f; } }
                    else gone = 0f;
                    me.FaceDirection(-sideOf);
                    if (!melee.IsSwinging && melee.TryAttack()) t.Swings++;
                }
                else if (mode == "reader")
                {
                    react -= dt;
                    foreach (var w in Object.FindObjectsByType<GroundWave2D>())
                        if (Mathf.Abs(w.transform.position.x - mx) < 1.1f && me.IsGrounded) me.TryWarpTo(new Vector2(mx, GuardianFloor + 1.9f));
                    if (s == GuardianState2D.Telegraph && !dodged && react <= 0f)
                    {
                        switch (boss.Attack)
                        {
                            case GuardianAttack2D.CrossCuts:
                            {
                                dodged = true;
                                float away = Clamp(bx + sideOf * 4.6f);
                                if (Mathf.Abs(away - bx) < 3.6f) away = Clamp(bx - sideOf * 4.6f);
                                me.TryWarpTo(new Vector2(away, GuardianFloor + .1f));
                                break;
                            }
                            case GuardianAttack2D.PiercingFall:
                                if (boss.FallMarkLocked)
                                {
                                    dodged = true;
                                    float away = Clamp(boss.FallMarkX + (mx >= boss.FallMarkX ? 3.4f : -3.4f));
                                    if (Mathf.Abs(away - boss.FallMarkX) < 3f) away = Clamp(boss.FallMarkX - (mx >= boss.FallMarkX ? 3.4f : -3.4f));
                                    me.TryWarpTo(new Vector2(away, GuardianFloor + .1f));
                                }
                                break;
                        }
                    }
                    // the dash and the Execution: a hop over the lane as it comes
                    if (s == GuardianState2D.Active && (boss.Attack == GuardianAttack2D.DashCut || boss.Attack == GuardianAttack2D.Execution)
                        && Mathf.Abs(dx) < 3.4f && Mathf.Sign(dx) == boss.Facing && me.IsGrounded)
                        me.TryWarpTo(new Vector2(mx, GuardianFloor + 3.1f));
                    if ((s == GuardianState2D.Recover || s == GuardianState2D.GuardOpen || s == GuardianState2D.Stunned) && react <= 0f)
                    {
                        if (Mathf.Abs(dx) > 1.6f) me.TryWarpTo(new Vector2(Clamp(bx + sideOf * 1.3f), GuardianFloor + .1f));
                        me.FaceDirection(-sideOf);
                        if (!melee.IsSwinging && melee.TryAttack()) t.Swings++;
                    }
                }
                else
                {
                    if (Vector2.Distance(me.transform.position, high) > .8f && me.IsGrounded) me.TryWarpTo(high);
                    if (Mathf.Abs(dx) < 1.6f && !melee.IsSwinging && melee.TryAttack()) t.Swings++;
                }
                yield return null;
            }
            myHealth.Damaged -= onHurt;
            t.Duration = Time.time - start;
            t.HitsLanded = hpBefore - health.CurrentHealth;
            t.Combos = PI(boss, "Combos");
            t.Log($"dead {health.IsDead} hp {health.CurrentHealth}/{health.MaximumHealth} | executions {boss.ExecutionCount} | guard struck front {guardHitsFront} back {guardHitsBack} | " +
                  $"reflex guards {P(boss, "ReflexGuards")}, blows from behind on the guard {P(boss, "BackHitsOnGuard")}, desperate interrupts {P(boss, "DesperateInterrupts")} | " +
                  $"desperate starts {desperateStarts}, lasted {desperateLong:0.0}s, done {boss.DesperateDone} | boss damage taken in: " +
                  string.Join(" ", dealtIn.OrderByDescending(k => k.Value).Select(k => $"{k.Key}={k.Value}")));
            Debug.Log($"[BOSSM] Guardian history: {boss.History}");
            Assert.Greater(t.Attacks.Count, 0, "the Guardián fights");
        }

        /// <summary>
        /// The audit's hypothesis: the desperate Execution interrupted by a parry (Stagger) every time it starts. Logs how
        /// long the Guardián survives at 1 point and how many Executions it starts while a bot keeps striking it; asserts
        /// only that the fight can end.
        /// </summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator BossProbe_Guardian_DesperateInterrupted()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssBossGP_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return Load(CityFlags);
            var me = director.Cero;
            director.Switcher.SetActiveCharacter(me);
            yield return Hold(.3f);
            var boss = ThresholdGuardianBoss2D.Instance;
            parkAt = new Vector2(boss.ArenaMinX + .7f, GuardianFloor + .1f);
            var health = boss.GetComponent<CombatHealth2D>();
            var myHealth = me.GetComponent<CombatHealth2D>();
            myHealth.GrantInvulnerability(300f);
            me.TryWarpTo(new Vector2(525.0f, GuardianFloor + .1f));
            yield return HoldUntil(() => boss.State == GuardianState2D.Stalk, 10f);
            boss.EnterPhaseTwo();
            yield return HoldUntil(() => boss.State == GuardianState2D.Stalk, 5f);
            // down to its last point: the desperate Execution starts
            health.ApplyDamage(health.CurrentHealth, CombatTeam2D.Protagonists, Vector2.zero, me.GetComponent<MeleeAttack2D>());
            yield return Hold(.1f);
            Assert.AreEqual(1, health.CurrentHealth, "it never falls before its last Execution");
            Assert.IsTrue(boss.DesperateActive);
            int staggers = 0, strikes = 0, telegraphs = 0;
            float start = Time.time;
            var prev = boss.State;
            while (!health.IsDead && Time.time - start < 40f)
            {
                SkipDialogue();
                Sideline();
                var s = boss.State;
                if (s != prev && s == GuardianState2D.Telegraph && boss.Attack == GuardianAttack2D.Execution) telegraphs++;
                prev = s;
                // the parry every time the Execution is announced (the first .3 s of its tell)
                if (s == GuardianState2D.Telegraph && boss.Attack == GuardianAttack2D.Execution && boss.StateTime > .3f) { boss.Stagger(1f); staggers++; }
                else if (s != GuardianState2D.Telegraph || boss.Attack != GuardianAttack2D.Execution)
                {
                    if (health.ApplyDamage(1, CombatTeam2D.Protagonists, Vector2.zero, me.GetComponent<MeleeAttack2D>())) strikes++;
                    health.ClearInvulnerability();
                }
                yield return Hold(.25f);
            }
            Debug.Log($"[BOSSM] Guardian desperate probe | dead {health.IsDead} after {Time.time - start:0.0}s | execution tells {telegraphs}, parried {staggers}, " +
                      $"strikes landed {strikes}, executions finished {boss.ExecutionCount}, done {boss.DesperateDone} | {boss.History}");
            Assert.IsTrue(health.IsDead, "the Guardián falls even when its last Execution is parried");
        }

        // ------------------------------------------------------------------ Duelo final
        private const float DuelFloor = 37.8f;
        private static readonly string[] SanctuaryFlags =
        {
            GameSession.CeroSwordFlag, SisterSwordCeremony2D.MeetingFlag, "act1.reveal.heart", "act1.boss.crimson_sentinel", "act1.complete",
            "act2.entered", "ability.double_jump", "ability.triple_jump", "act2.synchrony_solved", Synchrony2D.UnlockFlag,
            "act2.boss.spore_mother", "act2.complete", "A3_ArrivalSeen", "A3_CityEntryAuthorized", "A3_CityHubVisited",
            "A3_GuardianDefeated", "act3.boss.threshold_guardian", "A3_OriginRevealed", "A3_HealingAttemptDisasterComplete",
            "A3_CityAftermathSeen", "A3_ExitConversationSeen", "Act3Completed",
            "Act4Entered", "A4_VeinsEchoSeen", "SisterBladesEchoSeen", "A4_PulseWaitSeen", "EchoVillageSeen", "EchoForestSeen",
            "EchoInfirmarySeen", "A4_LastSyncTalkSeen", "act4.lift.ventricle", "act4.seal.diastole", "act4.seal.systole",
            "act4.gate.last_sync", "LastSyncGateOpen", "KaelInjectionDiscovered", "KaelInjected", "A4_CannotSaveSameWay",
            "FinalChoiceAvailable", "PreFinalChoiceSnapshot", "A4_TwoThresholdsSeen", "FinalChoiceCommitted", "FinalSeparationDone",
            FinalDuel2D.IntroSeenFlag
        };

        [UnityTest, Timeout(1500000)]
        public IEnumerator BossMetrics_Duel_KaelRival_Spam() => Repeat(seed => DuelFight(true, "spam", seed), 41);

        [UnityTest, Timeout(1500000)]
        public IEnumerator BossMetrics_Duel_KaelRival_Reader() => Repeat(seed => DuelFight(true, "reader", seed), 42);

        [UnityTest, Timeout(1500000)]
        public IEnumerator BossMetrics_Duel_CeroRival_Spam() => Repeat(seed => DuelFight(false, "spam", seed), 43);

        [UnityTest, Timeout(1500000)]
        public IEnumerator BossMetrics_Duel_CeroRival_Reader() => Repeat(seed => DuelFight(false, "reader", seed), 44);

        /// <summary>
        /// The final duel on each route (Cero plays against Kael, Kael against Cero) with the rival's own AI, the same
        /// spam and reader bots. The reader steps out of cuts, pulses and domes, hops dashes, charges, rings and the
        /// rupture, sidesteps pogo and sky dives after their marks lock, never strikes the guard and punishes recoveries,
        /// openings, stuns and the final opening.
        /// </summary>
        private IEnumerator DuelFight(bool ceroRoute, string mode, int seed)
        {
            var flags = new List<string>(SanctuaryFlags);
            flags.AddRange(ceroRoute ? new[] { "FinalRouteCero", "act4.chase.green", "A4C_AnteroomSeen" } : new[] { "FinalRouteKael", "act4.chase.cyan", "A4K_LastBreathSeen" });
            yield return Load(flags.ToArray());
            foreach (var p in new[] { PowerIds.CeroInfiltration, PowerIds.CeroRupture, PowerIds.KaelPurifyingCut, PowerIds.KaelContainmentImpact })
                GameSession.UnlockPower(p);
            yield return Hold(.6f);
            var me = ceroRoute ? director.Cero : director.Kael;
            parkAt = new Vector2(990f, DuelFloor + .1f);   // unused: the other one is the rival
            me.TryWarpTo(new Vector2(1009.0f, DuelFloor + .1f));
            me.FaceDirection(1);
            for (float end = Time.realtimeSinceStartup + 6f; Time.realtimeSinceStartup < end && (FinalDuel2D.Instance == null || !FinalDuel2D.Instance.Running);) yield return null;
            for (float end = Time.realtimeSinceStartup + 60f; Time.realtimeSinceStartup < end;)
            {
                var rv = FinalDuel2D.Instance != null ? FinalDuel2D.Instance.Rival : null;
                if (rv != null && rv.State != DuelState2D.Dormant && rv.State != DuelState2D.Intro && !director.IsLocked) break;
                if (Ui.Cinema != null && Ui.Cinema.Letterboxed) CinematicScript2D.ForceSkip();
                SkipDialogue();
                yield return null;
            }
            var duel = FinalDuel2D.Instance;
            var rival = duel.Rival;
            Assert.NotNull(rival, "the duel begins");
            var health = rival.GetComponent<CombatHealth2D>();
            var myHealth = me.GetComponent<CombatHealth2D>();
            var melee = me.GetComponent<MeleeAttack2D>();
            // the baseline saw no hit at all on Kael: the flags-after-load setup can leave the player invulnerable
            // (logged below); cleared so that the numbers measure the rival, not the test
            bool wasInvulnerable = myHealth.IsInvulnerable;
            myHealth.ClearInvulnerability();
            Random.InitState(seed);

            var t = new Tally($"Duel {(rival.IsKael ? "KaelRival" : "CeroRival")} {mode}");
            System.Action<CombatHealth2D, int, DamageContext2D> onHurt = (h, n, c) => t.Hit();
            myHealth.Damaged += onHurt;
            t.PlayerMaxHealth = myHealth.MaximumHealth;
            var dealtIn = new Dictionary<string, int>();
            int hpBefore = health.CurrentHealth, hpPrev = health.CurrentHealth, ripostes = 0;
            float start = Time.time, lastEnd = -1f, react = 0f, gone = 0f;
            DuelState2D prev = rival.State;
            bool dodged = false;
            float minX = duel.MinX + .8f, maxX = duel.MaxX - .8f;
            while (rival.State != DuelState2D.Defeated && Time.time - start < 200f)
            {
                SkipDialogue();
                if (Ui.Cinema != null && Ui.Cinema.Letterboxed) CinematicScript2D.ForceSkip();
                KeepAlive(myHealth);
                float dt = Time.deltaTime;
                var s = rival.State;
                if (director.IsLocked) { yield return null; continue; }
                t.AddTime(s.ToString(), dt);
                if (health.CurrentHealth < hpPrev)
                {
                    string k = s == DuelState2D.Telegraph || s == DuelState2D.Active ? s + ":" + rival.Attack : s.ToString();
                    dealtIn.TryGetValue(k, out int d);
                    dealtIn[k] = d + hpPrev - health.CurrentHealth;
                }
                hpPrev = health.CurrentHealth;
                if (s != prev)
                {
                    if (s == DuelState2D.Telegraph || s == DuelState2D.Guard)
                    {
                        t.Attacks.Add(rival.Attack.ToString());
                        t.Current = rival.Attack.ToString();
                        if (lastEnd >= 0f && prev == DuelState2D.Stalk) t.Gaps.Add(Time.time - lastEnd);
                        dodged = false;
                        react = .3f;
                    }
                    if (s == DuelState2D.Stalk) lastEnd = Time.time;
                    if (s == DuelState2D.Riposte) ripostes++;
                    if (s == DuelState2D.Recover || s == DuelState2D.GuardOpen || s == DuelState2D.Stunned || s == DuelState2D.FinalOpen) { t.Windows++; react = .25f; }
                    if (s == DuelState2D.PhaseShift && t.PhaseTwoAt < 0f) t.PhaseTwoAt = Time.time - start;
                    prev = s;
                }
                float bx = rival.transform.position.x, mx = me.transform.position.x, dx = mx - bx;
                int sideOf = dx >= 0f ? 1 : -1;
                float Clamp(float x) => Mathf.Clamp(x, minX, maxX);
                bool open = s == DuelState2D.Recover || s == DuelState2D.GuardOpen || s == DuelState2D.Stunned || s == DuelState2D.FinalOpen;
                if (mode == "spam")
                {
                    if (Mathf.Abs(dx) > 2.0f) { gone += dt; if (gone > .35f) { me.TryWarpTo(new Vector2(Clamp(bx + sideOf * 1.3f), DuelFloor + .1f)); gone = 0f; } }
                    else gone = 0f;
                    me.FaceDirection(-sideOf);
                    if (!melee.IsSwinging && melee.TryAttack()) t.Swings++;
                }
                else
                {
                    react -= dt;
                    foreach (var w in Object.FindObjectsByType<GroundWave2D>())
                        if (Mathf.Abs(w.transform.position.x - mx) < 1.1f && me.IsGrounded) me.TryWarpTo(new Vector2(mx, DuelFloor + 1.9f));
                    var a = rival.Attack;
                    if (s == DuelState2D.Telegraph && !dodged && react <= 0f)
                    {
                        switch (a)
                        {
                            case DuelAttack2D.ProtectiveCut:
                            case DuelAttack2D.InfectPulse:
                            case DuelAttack2D.ContainmentDome:
                            {
                                dodged = true;
                                float away = Clamp(bx + sideOf * 5.2f);
                                if (Mathf.Abs(away - bx) < 4.4f) away = Clamp(bx - sideOf * 5.2f);
                                me.TryWarpTo(new Vector2(away, DuelFloor + .1f));
                                break;
                            }
                            case DuelAttack2D.PogoFall:
                            case DuelAttack2D.SkyDash:
                                if (rival.StateTime > rival.TelegraphSeconds * .65f)
                                {
                                    dodged = true;
                                    me.TryWarpTo(new Vector2(Clamp(mx + (mx < (minX + maxX) * .5f ? 3.6f : -3.6f)), DuelFloor + .1f));
                                }
                                break;
                        }
                    }
                    bool lane = a == DuelAttack2D.DashCut || a == DuelAttack2D.ShieldCharge || a == DuelAttack2D.FinalClash || a == DuelAttack2D.RuptureLane;
                    if (s == DuelState2D.Active && lane && Mathf.Abs(dx) < 4.2f && me.IsGrounded) me.TryWarpTo(new Vector2(mx, DuelFloor + 2.6f));
                    if (s == DuelState2D.Active && a == DuelAttack2D.ImpactRing && me.IsGrounded) me.TryWarpTo(new Vector2(mx, DuelFloor + 1.6f));
                    if (open && react <= 0f)
                    {
                        if (Mathf.Abs(dx) > 1.6f) me.TryWarpTo(new Vector2(Clamp(bx + sideOf * 1.3f), DuelFloor + .1f));
                        me.FaceDirection(-sideOf);
                        if (!melee.IsSwinging && melee.TryAttack()) t.Swings++;
                    }
                }
                yield return null;
            }
            myHealth.Damaged -= onHurt;
            t.Duration = Time.time - start;
            t.HitsLanded = hpBefore - health.CurrentHealth;
            t.Combos = PI(rival, "Combos");
            t.Log($"defeated {rival.State == DuelState2D.Defeated} hp {health.CurrentHealth}/{health.MaximumHealth} | ripostes {ripostes}, final clashes {rival.FinalClashes}, answers {P(rival, "Answers")} | player invulnerable at start {wasInvulnerable} | rival damage taken in: " +
                  string.Join(" ", dealtIn.OrderByDescending(k => k.Value).Select(k => $"{k.Key}={k.Value}")));
            Debug.Log($"[BOSSM] Duel history: {rival.History}");
            Assert.Greater(t.Attacks.Count, 0, "the rival fights");
        }
    }
}
