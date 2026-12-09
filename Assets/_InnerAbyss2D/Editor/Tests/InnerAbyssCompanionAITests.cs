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
    /// Companion AI improvement (2026-12-08): safe regroup, independent health and energy, incapacitation (kneeling) and
    /// recovery after the encounter, defence/evasion, targets (flyers), boss assistance, plates, switching and saves.
    /// Every test drives the real scene SC_Act1_Prototype; reports go to Logs/InnerAbyss_CompanionAI.txt and the
    /// "[COMPAI]" log lines. Captures with INNER_ABYSS_CAPTURE_DIR.
    /// </summary>
    public sealed class InnerAbyssCompanionAITests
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
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(dir, "compai_" + name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Object.Destroy(rt);
        }

        private static readonly StringBuilder Report = new StringBuilder();

        private static void Log(string line)
        {
            Debug.Log("[COMPAI] " + line);
            Report.AppendLine(line);
            File.AppendAllText("Logs/InnerAbyss_CompanionAI.txt", line + "\n");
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

        private static IEnumerator WaitFixed(int steps = 2)
        {
            for (int i = 0; i < steps; i++) yield return new WaitForFixedUpdate();
        }

        private static readonly string[] StoryFlags =
        {
            GameSession.CeroSwordFlag, SisterSwordCeremony2D.MeetingFlag, "act1.boss.crimson_sentinel", "act1.complete",
            "act2.entered", "ability.double_jump", "act2.boss.spore_mother", "act2.complete", "act2.choice.regenerate",
            "A3_ArrivalSeen", "A3_CityEntryAuthorized", "A3_CityHubVisited", "A3_FirstSickCitizenSeen", "A3_ClinicVisited",
            "A3_LabEntranceOpen", "A3_ArchiveFragmentsRead", "A3_PreBossTalkSeen", "A3_ThreeSealsOpen", "act3.gate.threshold",
            "act3.seal.anchor", "act3.seal.fragile", "act3.seal.high"
        };

        private static IEnumerator Load(bool story, params string[] flags)
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssCompAI_" + System.Guid.NewGuid().ToString("N"));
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
            if (story) foreach (var f in StoryFlags) GameSession.SetFlag(f);
            foreach (var f in flags) GameSession.SetFlag(f);
            GameplayDirector2D.Instance.ApplyWeaponState();
            GameplayDirector2D.Instance.ApplyUpgradeEffects();
            yield return null;
        }

        private static readonly int GroundMask = 1 << 8;

        /// <summary>Penetration of the body into solid terrain (one-way platforms excluded), in units.</summary>
        private static float SolidPenetration(Collider2D body)
        {
            var filter = new ContactFilter2D { useTriggers = false, useLayerMask = true, layerMask = GroundMask };
            var hits = new List<Collider2D>();
            body.Overlap(filter, hits);
            float worst = 0f;
            foreach (var h in hits)
            {
                if (h == null || h.usedByEffector) continue;
                var d = body.Distance(h);
                if (d.isOverlapped) worst = Mathf.Max(worst, -d.distance);
            }
            return worst;
        }

        private static bool LineBlocked(Vector2 a, Vector2 b)
        {
            var hits = Physics2D.LinecastAll(a, b, GroundMask);
            foreach (var h in hits)
                if (h.collider != null && !h.collider.isTrigger && !h.collider.usedByEffector) return true;
            return false;
        }

        // ================================================================== Stage A
        /// <summary>
        /// Every room of the map: the player stands on its floor (left, middle, right) and the companion is regrouped
        /// beside it. A regroup must never end inside terrain, outside a room, or on the far side of a wall from the player.
        /// The previous rule (ground searched from 4 u above the player, no line check) is evaluated on the same anchors
        /// for comparison: it is what put the companion on top of ceilings and behind walls.
        /// </summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator CompanionAI_A_RegroupOnlyOntoSafeGround()
        {
            yield return new EnterPlayMode();
            yield return Load(true);
            var director = GameplayDirector2D.Instance;
            var cero = director.Cero;
            var kael = director.Kael;
            director.Switcher.SetActiveCharacter(cero);
            var follower = kael.GetComponent<CompanionFollower2D>();
            var kaelBody = kael.GetComponent<Collider2D>();
            foreach (var m in new[] { cero, kael }) m.GetComponent<CombatHealth2D>().GrantInvulnerability(99999f);
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>()) e.gameObject.SetActive(false);
            follower.enabled = false;   // placements are tested one by one, not the follow loop

            int anchors = 0, placed = 0, refused = 0, bad = 0, oldBad = 0, oldPlaced = 0;
            var refusals = new Dictionary<string, int>();
            var badList = new List<string>();
            var oldBadList = new List<string>();
            float bottomOffset = kael.transform.position.y - kaelBody.bounds.min.y;
            foreach (var room in director.Layout.rooms)
            {
                var rect = room.Rect;
                foreach (float fx in new[] { .2f, .5f, .8f })
                {
                    float x = Mathf.Lerp(rect.xMin, rect.xMax, fx);
                    // the floor of the room under that x: first solid top below the room's ceiling, inside the room
                    var hit = Physics2D.Raycast(new Vector2(x, rect.yMax - .4f), Vector2.down, rect.height + 1f, GroundMask);
                    if (hit.collider == null || hit.collider.isTrigger || hit.distance <= 0f || hit.point.y < rect.yMin - 1f) continue;
                    Vector2 feet = new Vector2(x, hit.point.y + .05f);
                    if (Physics2D.OverlapBox(feet + Vector2.up * .9f, new Vector2(.5f, 1.5f), 0f, GroundMask) is Collider2D c && !c.usedByEffector) continue;
                    cero.TryWarpTo(feet);
                    yield return WaitFixed(2);
                    if (!cero.IsGrounded) continue;
                    anchors++;
                    Vector2 anchor = cero.transform.position;

                    // previous rule, for comparison only (no placement)
                    if (OldRejoin(anchor, kaelBody, bottomOffset, out var oldSpot))
                    {
                        oldPlaced++;
                        bool outside = !director.InsideAnyRoom(oldSpot);
                        bool behindWall = LineBlocked(anchor + Vector2.up * .7f, new Vector2(oldSpot.x, anchor.y + .7f)) || Mathf.Abs(oldSpot.y - anchor.y) > 2.6f;
                        if (outside || behindWall) { oldBad++; if (oldBadList.Count < 12) oldBadList.Add($"{room.id} ({anchor.x:0.0},{anchor.y:0.0}) → ({oldSpot.x:0.0},{oldSpot.y:0.0}) {(outside ? "fuera" : "tras pared/otro nivel")}"); }
                    }

                    if (!follower.TryFindSafeSpot(anchor, -1f, false, out var spot))
                    {
                        refused++;
                        string why = follower.LastRegroupRejection;
                        refusals[why] = refusals.TryGetValue(why, out int n) ? n + 1 : 1;
                        continue;
                    }
                    kael.TryWarpTo(spot);
                    yield return WaitFixed(2);
                    placed++;
                    float pen = SolidPenetration(kaelBody);
                    bool inside = director.InsideAnyRoom(kael.transform.position);
                    bool wall = LineBlocked(anchor + Vector2.up * .7f, new Vector2(spot.x, anchor.y + .7f));
                    if (pen > .06f || !inside || wall)
                    {
                        bad++;
                        badList.Add($"{room.id} ancla ({anchor.x:0.0},{anchor.y:0.0}) → ({spot.x:0.0},{spot.y:0.0}) penetración {pen:0.00} dentro {inside} pared {wall}");
                    }
                }
            }
            Log($"A · reagrupamiento: anclas {anchors} · colocaciones {placed} · rechazadas {refused} ({string.Join(", ", RefusalText(refusals))}) · inválidas {bad}");
            Log($"A · regla anterior sobre las mismas anclas: colocaría {oldPlaced}, de ellas inválidas (fuera de sala, tras pared u otro nivel) {oldBad}");
            foreach (var s in oldBadList) Log("   antes: " + s);
            foreach (var s in badList) Log("   AHORA: " + s);
            Assert.Greater(anchors, 40, "the map should provide many floor anchors");
            Assert.AreEqual(0, bad, "regroups that end inside terrain, outside the map or behind a wall:\n" + string.Join("\n", badList));
            Assert.Greater(placed, anchors * .7f, "most anchors must still allow a regroup beside the player");

            // a commanded hold far away toward a point buried in the floor: never placed inside it
            Vector2 a0 = new Vector2(592f, 31.85f);
            cero.TryWarpTo(a0);
            kael.TryWarpTo(a0 + new Vector2(-16f, 0f));
            yield return WaitFixed(3);
            kael.TryWarpTo(new Vector2(575f, 31.85f));
            follower.enabled = true;
            yield return Wait(.3f);
            Vector2 buried = a0 + new Vector2(2f, -1.2f);   // inside the floor slab
            follower.CommandHold(buried);
            yield return Wait(7.5f);
            float holdPen = SolidPenetration(kaelBody);
            Log($"A · orden de espera hacia un punto enterrado: posición ({kael.transform.position.x:0.0},{kael.transform.position.y:0.0}) · penetración {holdPen:0.00} · rechazo «{follower.LastRegroupRejection}» · reagrupes {follower.RegroupCount}");
            Assert.Less(holdPen, .06f, "a hold must never regroup the companion into the floor");
            follower.ReleaseHold();

            // Tab while a regroup fade is pending: the protagonist who becomes the player stays where it is
            Vector2 tabSpot = new Vector2(600f, 25.85f);
            cero.TryWarpTo(tabSpot);
            kael.TryWarpTo(tabSpot + new Vector2(-3f, 0f));
            yield return WaitFixed(3);
            yield return Wait(.5f);
            // an on-screen regroup fades first (≈0.28 s) and moves at the end of the fade: Tab right in the middle
            bool began = follower.TryFindSafeSpot(cero.transform.position, 1f, false, out var fadeSpot);
            if (began) typeof(CompanionFollower2D).GetMethod("BeginRegroup", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(follower, new object[] { fadeSpot, false });
            yield return null;
            bool fading = follower.State == CompanionFollowState.Recover && follower.RegroupFade < 1f;
            Vector2 kaelBefore = kael.transform.position;
            director.Switcher.TrySwitchCharacter();
            yield return WaitFixed(3);
            float moved = Vector2.Distance(kaelBefore, kael.transform.position);
            Log($"A · Tab durante un reagrupe (iniciado {began}, fundido pendiente {fading}): Kael activo {director.Active == kael} · desplazamiento {moved:0.00}");
            Assert.AreEqual(kael, director.Active);
            Assert.Less(moved, .3f, "the protagonist who became the player must not be moved by the pending regroup");
            director.Switcher.TrySwitchCharacter();
            yield return new ExitPlayMode();
        }

        private static IEnumerable<string> RefusalText(Dictionary<string, int> d)
        {
            foreach (var kv in d) yield return $"{kv.Key}: {kv.Value}";
        }

        /// <summary>The regroup rule before 2026-12-08 (ground searched from 4 u above, no line/room checks).</summary>
        private static bool OldRejoin(Vector2 target, Collider2D body, float bottomOffset, out Vector2 spot)
        {
            spot = default;
            for (int attempt = 0; attempt < 4; attempt++)
            {
                float side = attempt % 2 == 0 ? -1f : 1f;
                float x = target.x + side * 2.2f * (attempt < 2 ? 1f : .55f);
                var hit = Physics2D.Raycast(new Vector2(x, target.y + 4f), Vector2.down, 8f, GroundMask);
                if (hit.collider == null || hit.collider.isTrigger) continue;
                Vector2 candidate = new Vector2(x, hit.point.y + bottomOffset + .04f);
                Vector2 size = body.bounds.size * .8f;
                Vector2 center = candidate + Vector2.up * body.bounds.extents.y;
                bool blocked = false;
                foreach (var c in Physics2D.OverlapBoxAll(center, size, 0f, GroundMask))
                    if (!c.isTrigger && c.bounds.max.y > hit.point.y + .12f) { blocked = true; break; }
                if (blocked) continue;
                spot = candidate;
                return true;
            }
            return false;
        }

        /// <summary>The seven historical routes with Cero as the follower (Kael leads), plus the companion's regroups checked
        /// against real collisions.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator CompanionAI_A_CeroFollowsKaelAlongRealRoutes()
        {
            yield return new EnterPlayMode();
            yield return Load(true, "A3_GuardianDefeated", "act3.boss.threshold_guardian", "A3_HealingAttemptDisasterComplete", "A3_CityAftermathSeen", "ability.triple_jump");
            var director = GameplayDirector2D.Instance;
            var cero = director.Cero;
            var kael = director.Kael;
            director.Switcher.SetActiveCharacter(kael);
            var follower = cero.GetComponent<CompanionFollower2D>();
            var ceroBody = cero.GetComponent<Collider2D>();
            foreach (var m in new[] { cero, kael }) m.GetComponent<CombatHealth2D>().GrantInvulnerability(99999f);
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>()) e.gameObject.SetActive(false);
            var routes = new (string name, Vector2[] f)[]
            {
                ("C22→C24 bajada", new[] { new Vector2(592f, 31.8f), new Vector2(595f, 31.8f), new Vector2(597.6f, 31.8f), new Vector2(600f, 25.8f), new Vector2(604f, 25.8f), new Vector2(607f, 25.8f) }),
                ("C24→C22 subida", new[] { new Vector2(606f, 25.8f), new Vector2(602.6f, 27.8f), new Vector2(599.4f, 29.8f), new Vector2(597f, 31.8f), new Vector2(593f, 31.8f), new Vector2(589f, 31.8f) }),
                ("C22→C23 hueco", new[] { new Vector2(582f, 31.8f), new Vector2(589.5f, 33.8f), new Vector2(594f, 35.8f), new Vector2(589.8f, 37.8f), new Vector2(584.8f, 39.8f), new Vector2(585f, 41.8f), new Vector2(586.6f, 43.8f), new Vector2(590f, 43.8f), new Vector2(594f, 43.8f) }),
                ("C24→C25 escalada", new[] { new Vector2(610f, 25.8f), new Vector2(618.9f, 27.8f), new Vector2(614.9f, 29.8f), new Vector2(619.1f, 31.8f), new Vector2(615.1f, 33.8f), new Vector2(619.9f, 35.8f), new Vector2(624f, 37.8f), new Vector2(628f, 37.8f), new Vector2(632f, 37.8f) }),
                ("C15 torre", new[] { new Vector2(414f, 39.8f), new Vector2(415.5f, 41.8f), new Vector2(420.5f, 43.8f), new Vector2(425.5f, 45.8f), new Vector2(421.5f, 47.8f), new Vector2(426f, 49.8f), new Vector2(429.5f, 49.8f) }),
                ("C18 conducto", new[] { new Vector2(502f, 11.6f), new Vector2(498.5f, 13.8f), new Vector2(494.5f, 15.8f), new Vector2(489.5f, 17.8f), new Vector2(485f, 19.8f), new Vector2(490.5f, 23.8f), new Vector2(495.5f, 25.8f), new Vector2(500.5f, 27.8f), new Vector2(496.5f, 29.8f), new Vector2(492.5f, 31.8f), new Vector2(497.5f, 33.8f), new Vector2(500.9f, 35.8f) }),
                ("C10 canal (pulsos)", new[] { new Vector2(312f, 15.6f), new Vector2(318f, 15.6f), new Vector2(324f, 15.6f), new Vector2(335f, 15.6f), new Vector2(345f, 15.6f) }),
            };
            var failures = new List<string>();
            foreach (var (name, footholds) in routes)
            {
                kael.TryWarpTo(footholds[0] + Vector2.up * .1f);
                cero.TryWarpTo(footholds[0] + new Vector2(-1.2f, .1f));
                follower.enabled = true;
                yield return Wait(1f);
                int regroups = follower.RegroupCount;
                float worstPen = 0f;
                for (int i = 1; i < footholds.Length; i++)
                {
                    Vector2 a = footholds[i - 1], b = footholds[i];
                    bool level = Mathf.Approximately(a.y, b.y);
                    int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / (level ? .9f : 3f)));
                    for (int s = 1; s <= steps; s++)
                    {
                        bool landing = s == steps;
                        kael.TryWarpTo(Vector2.Lerp(a, b, (float)s / steps) + Vector2.up * (landing || level ? .1f : 1.2f));
                        float hold = Time.realtimeSinceStartup + (landing ? (level ? .18f : .7f) : level ? .18f : 0f);
                        do { worstPen = Mathf.Max(worstPen, follower.State == CompanionFollowState.Recover ? 0f : SolidPenetration(ceroBody)); yield return null; }
                        while (Time.realtimeSinceStartup < hold);
                    }
                }
                float end = Time.realtimeSinceStartup + 14f;
                while (Time.realtimeSinceStartup < end && Vector2.Distance(cero.transform.position, kael.transform.position) > 3f)
                {
                    worstPen = Mathf.Max(worstPen, SolidPenetration(ceroBody));
                    yield return null;
                }
                float gap = Vector2.Distance(cero.transform.position, kael.transform.position);
                int used = follower.RegroupCount - regroups;
                Log($"A · Cero sigue a Kael · {name}: {(gap <= 4.5f ? "llega" : "NO llega")} · reagrupes {used} · saltos aéreos {follower.AirJumps} · distancia {gap:0.0} · penetración máx {worstPen:0.00}");
                if (gap > 4.5f) failures.Add($"{name}: no llega ({gap:0.0})");
                if (worstPen > .1f) failures.Add($"{name}: dentro del terreno ({worstPen:0.00})");
                Capture("A_cero_follows_" + name.Split(' ')[0].Replace("→", "_"));
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
            yield return new ExitPlayMode();
        }
    
        // ================================================================== Stages B–C
        private static int HudField(string field)
        {
            var hud = Object.FindAnyObjectByType<AbyssHud>();
            if (hud == null) return -99;
            var f = typeof(AbyssHud).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            return f != null ? (int)f.GetValue(hud) : -98;
        }

        /// <summary>
        /// Health and energy are each protagonist's own: damage and powers touch only their owner, a switch shows the
        /// new protagonist's reserves in the HUD and never heals or refills the other, and a save keeps both — including
        /// a version-1 file whose single shared reserve becomes both protagonists' reserve.
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator CompanionAI_BC_IndependentHealthAndEnergy()
        {
            yield return new EnterPlayMode();
            yield return Load(true);
            var director = GameplayDirector2D.Instance;
            var cero = director.Cero;
            var kael = director.Kael;
            var ch = cero.GetComponent<CombatHealth2D>();
            var kh = kael.GetComponent<CombatHealth2D>();
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>()) e.gameObject.SetActive(false);
            director.Switcher.SetActiveCharacter(cero);
            cero.TryWarpTo(new Vector2(592f, 31.85f));
            kael.TryWarpTo(new Vector2(590f, 31.85f));
            GameSession.RestoreEnergyFull();
            yield return Wait(.6f);
            int max = ch.MaximumHealth;
            Assert.AreEqual(max, kh.MaximumHealth, "the health maximum is a shared upgrade");

            ch.RestoreTo(1, 0f);
            yield return Wait(.3f);
            Log($"B · Cero {ch.CurrentHealth}/{max} · Kael {kh.CurrentHealth}/{max} · HUD (Cero activo) {HudField("lastHealth")}");
            Assert.AreEqual(1, HudField("lastHealth"), "the HUD shows Cero's own health");
            Assert.IsTrue(director.Switcher.TrySwitchCharacter());
            yield return Wait(.3f);
            Log($"B · tras Tab: HUD (Kael activo) {HudField("lastHealth")} · Cero sigue {ch.CurrentHealth}");
            Assert.AreEqual(max, HudField("lastHealth"), "after Tab the HUD shows Kael's health");
            Assert.AreEqual(1, ch.CurrentHealth, "switching never heals the protagonist left behind");
            Capture("BC_hud_kael_full_cero_wounded");
            Assert.IsTrue(director.Switcher.TrySwitchCharacter());
            yield return Wait(.3f);
            Assert.AreEqual(1, HudField("lastHealth"), "back to Cero: 1 health again");

            // energy: Cero's Pulse spends only Cero's spheres
            int full = GameSession.MaxEnergy;
            var cp = cero.GetComponent<CharacterPower2D>();
            var kp = kael.GetComponent<CharacterPower2D>();
            Assert.IsTrue(cp.TryActivate(), "Cero's pulse fires");
            yield return Wait(.3f);
            Log($"C · tras el Pulso: Cero {GameSession.EnergyOf(GameSession.CeroId)}/{full} · Kael {GameSession.EnergyOf(GameSession.KaelId)}/{full} · HUD {HudField("lastEnergy")}");
            Assert.AreEqual(full - BalanceConfig.PowerEnergyCost, GameSession.EnergyOf(GameSession.CeroId));
            Assert.AreEqual(full, GameSession.EnergyOf(GameSession.KaelId), "Kael's reserve is untouched by Cero's power");
            Assert.AreEqual(full - BalanceConfig.PowerEnergyCost, HudField("lastEnergy"));
            Assert.IsTrue(director.Switcher.TrySwitchCharacter());
            yield return Wait(.3f);
            Assert.AreEqual(full, HudField("lastEnergy"), "after Tab the HUD shows Kael's own spheres");
            Assert.IsTrue(kp.TryActivate(), "Kael's barrier fires");
            yield return Wait(.3f);
            Log($"C · tras la Barrera: Cero {GameSession.EnergyOf(GameSession.CeroId)} · Kael {GameSession.EnergyOf(GameSession.KaelId)} · HUD {HudField("lastEnergy")}");
            Assert.AreEqual(full - BalanceConfig.PowerEnergyCost, GameSession.EnergyOf(GameSession.KaelId));
            Assert.AreEqual(full - BalanceConfig.PowerEnergyCost, GameSession.EnergyOf(GameSession.CeroId), "Cero's reserve is untouched by Kael's power");
            Capture("BC_hud_energy_kael");
            // a sphere found raises both maxima and both reserves by one (shared upgrade, no duplicate)
            int ceroBefore = GameSession.EnergyOf(GameSession.CeroId), kaelBefore = GameSession.EnergyOf(GameSession.KaelId);
            if (GameSession.IncreaseMaxEnergy())
            {
                Assert.AreEqual(ceroBefore + 1, GameSession.EnergyOf(GameSession.CeroId));
                Assert.AreEqual(kaelBefore + 1, GameSession.EnergyOf(GameSession.KaelId));
            }

            // save and load: both health values and both reserves survive, with Kael active
            kh.RestoreTo(2, 0f);
            int ceroE = GameSession.EnergyOf(GameSession.CeroId), kaelE = GameSession.EnergyOf(GameSession.KaelId);
            director.SnapshotHealthToSave();
            GameSession.SetPersistentRespawn(director.SceneName, "test", kael.transform.position);
            Assert.IsTrue(GameSession.Save("companion-ai-test"));
            Assert.IsTrue(GameSession.Load(GameSession.Slot));
            var previous = GameplayDirector2D.Instance;
            var load = SceneManager.LoadSceneAsync("SC_Act1_Prototype");
            while (!load.isDone) yield return null;
            float deadline = Time.realtimeSinceStartup + 15f;
            while (Time.realtimeSinceStartup < deadline && (GameplayDirector2D.Instance == null || GameplayDirector2D.Instance == previous)) yield return null;
            yield return Wait(1f);
            director = GameplayDirector2D.Instance;
            int ceroHp = director.HealthOf(director.Cero).CurrentHealth, kaelHp = director.HealthOf(director.Kael).CurrentHealth;
            Log($"K · tras cargar: activo {(director.Active == director.Kael ? "Kael" : "Cero")} · vida Cero {ceroHp} · Kael {kaelHp} · energía Cero {GameSession.EnergyOf(GameSession.CeroId)} · Kael {GameSession.EnergyOf(GameSession.KaelId)} · HUD energía {HudField("lastEnergy")}");
            Assert.AreEqual(director.Kael, director.Active, "the active protagonist is restored");
            Assert.AreEqual(1, ceroHp, "Cero's health is restored");
            Assert.AreEqual(2, kaelHp, "Kael's health is restored");
            Assert.AreEqual(ceroE, GameSession.EnergyOf(GameSession.CeroId), "Cero's energy is restored");
            Assert.AreEqual(kaelE, GameSession.EnergyOf(GameSession.KaelId), "Kael's energy is restored");

            // a version-1 file: one shared reserve becomes both protagonists' reserve (nobody loses or gains spheres)
            var v1 = GameSaveData.CreateNew();
            v1.version = 1;
            v1.maxEnergy = 4;
            v1.energy = 1;
            v1.energyCharge = .5f;
            string json = JsonUtility.ToJson(v1);
            json = System.Text.RegularExpressions.Regex.Replace(json, "\"(cero|kael)Energy(Charge)?\":[^,}]*,?", string.Empty);
            var migrated = JsonUtility.FromJson<GameSaveData>(json);
            migrated.Sanitize();
            Log($"K · guardado v1 (energía compartida 1 + 0,5): Cero {migrated.ceroEnergy}+{migrated.ceroEnergyCharge:0.0} · Kael {migrated.kaelEnergy}+{migrated.kaelEnergyCharge:0.0} · versión {migrated.version}");
            Assert.AreEqual(1, migrated.ceroEnergy);
            Assert.AreEqual(1, migrated.kaelEnergy);
            Assert.AreEqual(.5f, migrated.kaelEnergyCharge, .001f);
            Assert.AreEqual(GameSaveData.CurrentVersion, migrated.version);
            yield return new ExitPlayMode();
        }
    }
}
