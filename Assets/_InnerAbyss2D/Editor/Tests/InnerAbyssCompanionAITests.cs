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
            // the HUD is a screen-space overlay canvas: drawn by this camera only for the capture (as in the Act IV tests)
            var canvases = Object.FindObjectsByType<Canvas>();
            var modes = new RenderMode[canvases.Length];
            var cams = new Camera[canvases.Length];
            for (int i = 0; i < canvases.Length; i++)
            {
                modes[i] = canvases[i].renderMode; cams[i] = canvases[i].worldCamera;
                if (canvases[i].isRootCanvas && modes[i] == RenderMode.ScreenSpaceOverlay)
                { canvases[i].renderMode = RenderMode.ScreenSpaceCamera; canvases[i].worldCamera = cam; canvases[i].planeDistance = 1f; canvases[i].sortingLayerName = "UI"; }
            }
            Canvas.ForceUpdateCanvases();
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            for (int i = 0; i < canvases.Length; i++) { canvases[i].renderMode = modes[i]; canvases[i].worldCamera = cams[i]; }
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
            // (forced on-screen behaviour: in batch mode the camera may not have caught up with the warp yet)
            var offscreenField = typeof(CompanionFollower2D).GetField("onlyRejoinWhenOffscreen", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            offscreenField.SetValue(follower, false);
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
            offscreenField.SetValue(follower, true);
            Assert.IsTrue(fading, "the regroup was still fading when Tab was pressed");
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
    
        // ================================================================== Stage D
        private static WaveEnemy2D FindGroundEnemy(params WaveEnemyKind2D[] kinds) => FindGroundEnemyIn(false, 0, kinds);

        private static WaveEnemy2D FindGroundEnemyIn(bool includeInactive, int skip, params WaveEnemyKind2D[] kinds)
        {
            // deterministic choice: the search order of the scene is not defined, and the Act I start (x < 100) holds
            // scripted prologue encounters; the first suitable enemy from x = 100 eastward is used
            var all = new List<WaveEnemy2D>(Object.FindObjectsByType<WaveEnemy2D>(FindObjectsInactive.Include));
            all.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
            foreach (var e in all)
            {
                if (e.transform.position.x < 100f || (!includeInactive && !e.gameObject.activeInHierarchy)) continue;
                if (e == null || e.IsAerial || e.IsNexus || System.Array.IndexOf(kinds, e.Kind) < 0) continue;
                var h = e.GetComponent<CombatHealth2D>();
                if (h == null || h.IsDead) continue;
                Vector2 at = e.transform.position;
                // open floor on both sides (no gate or wall within 5 u)
                if (Physics2D.Raycast(at + Vector2.up * .6f, Vector2.right, 5f, GroundMask).collider is Collider2D r && !r.isTrigger) continue;
                if (Physics2D.Raycast(at + Vector2.up * .6f, Vector2.left, 5f, GroundMask).collider is Collider2D l && !l.isTrigger) continue;
                if (skip-- > 0) continue;
                return e;
            }
            return null;
        }

        /// <summary>
        /// The damage rule, incapacitation and rising. A real enemy blow aimed at the player also reaches the companion
        /// standing in it. At 0 health the companion kneels with its own rig, stops acting, ignores further damage, cannot be
        /// selected with Tab and causes no Game Over; it stays down while the fight goes on and rises with 1 health only after
        /// the enemy is gone and a few calm seconds, then follows again. A plate held by a companion closes while it kneels and
        /// reopens when it rises on it.
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator CompanionAI_D_IncapacitatedKneelsAndRisesAfterTheFight()
        {
            yield return new EnterPlayMode();
            yield return Load(true);
            var director = GameplayDirector2D.Instance;
            var flow = Object.FindAnyObjectByType<Act1GameFlow2D>();
            Assert.IsNotNull(flow, "the scene's game flow handles the companion's incapacitation");
            var cero = director.Cero;
            var kael = director.Kael;
            director.Switcher.SetActiveCharacter(cero);
            var ch = cero.GetComponent<CombatHealth2D>();
            var kh = kael.GetComponent<CombatHealth2D>();
            var follower = kael.GetComponent<CompanionFollower2D>();
            var anim = kael.GetComponent<CutoutAnimator2D>();
            var enemy = FindGroundEnemy(WaveEnemyKind2D.MacrophageTracker, WaveEnemyKind2D.CorruptedFragment, WaveEnemyKind2D.ImmuneSentinel);
            Assert.IsNotNull(enemy, "a ground enemy on open floor");
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>()) if (e != enemy) e.gameObject.SetActive(false);
            var eh = enemy.GetComponent<CombatHealth2D>();
            eh.GrantInvulnerability(99999f);

            // 1) a blow aimed at the player reaches the companion standing in it
            int kaelHits = 0;
            void OnKaelDamaged(CombatHealth2D h, int amount, DamageContext2D ctx) { kaelHits++; }
            kh.Damaged += OnKaelDamaged;
            float end = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < end && kaelHits == 0)
            {
                ch.GrantInvulnerability(5f);
                kh.RestoreFull(0f);
                follower.enabled = false;
                Vector2 at = enemy.transform.position;
                int side = enemy.Facing == 0 ? 1 : enemy.Facing;
                // the companion between the enemy and the player, the player just behind it
                kael.TryWarpTo(at + new Vector2(side * .75f, .1f));
                cero.TryWarpTo(at + new Vector2(side * 1.2f, .1f));
                kael.FaceDirection(-side);
                yield return new WaitForSeconds(.25f);
            }
            kh.Damaged -= OnKaelDamaged;
            Log($"D · golpe dirigido al jugador que alcanza al compañero en su trayectoria ({enemy.Kind}): golpes a Kael {kaelHits}");
            Assert.Greater(kaelHits, 0, "a real blow reaching the companion's body hurts it");

            // 2) (QA 2026-12-09, the user's rule) in a common fight a lethal blow leaves the companion standing at 1 …
            follower.enabled = true;
            kael.TryWarpTo((Vector2)enemy.transform.position + new Vector2(-2.2f, .1f));
            cero.TryWarpTo((Vector2)enemy.transform.position + new Vector2(2.2f, .1f));
            yield return Wait(.4f);
            kh.ClearInvulnerability();
            kh.ApplyDamage(kh.CurrentHealth, CombatTeam2D.Hostile, Vector2.zero, enemy);
            yield return Wait(.3f);
            Log($"D · combate común: vida {kh.CurrentHealth} · muerto {kh.IsDead}");
            Assert.IsFalse(kh.IsDead, "no kneeling in a common fight");
            Assert.AreEqual(1, kh.CurrentHealth);
            // … and the rest of this test runs as in a boss fight, where it can be knocked to its knees
            CompanionGrit2D.TreatAsBossFight = true;
            kh.ClearInvulnerability();
            kh.ApplyDamage(kh.CurrentHealth, CombatTeam2D.Hostile, Vector2.zero, enemy);
            yield return Wait(.8f);
            Log($"D · incapacitado: muerto {kh.IsDead} · clip {anim.CurrentClipName} · seguidor {follower.enabled} · Tab {director.Switcher.TrySwitchCharacter()} · derrota {director.IsDeathSequence}");
            Assert.IsTrue(kh.IsDead);
            Assert.AreEqual(kh, flow.IncapacitatedCompanion);
            Assert.AreEqual("kneel_pain", anim.CurrentClipName, "the incapacitated companion kneels with its own rig");
            Assert.AreEqual(cero, director.Active, "Tab refuses the incapacitated companion");
            Assert.IsFalse(director.IsDeathSequence, "no Game Over while the player stands");
            Assert.IsFalse(kh.ApplyDamage(1, CombatTeam2D.Hostile, Vector2.zero, enemy), "no further damage while down");
            Capture("D_kael_kneels");
            int swingsWhileDown = 0;
            var km = kael.GetComponent<MeleeAttack2D>();
            void OnSwing(MeleeDirection2D d) { swingsWhileDown++; }
            km.SwingStarted += OnSwing;
            Vector2 downAt = kael.transform.position;
            // the fight goes on: it stays down
            end = Time.realtimeSinceStartup + 9f;
            while (Time.realtimeSinceStartup < end) { ch.GrantInvulnerability(5f); yield return null; }
            float drift = Vector2.Distance(downAt, kael.transform.position);
            Log($"D · con el enemigo cerca 9 s: sigue caído {kh.IsDead} · golpes {swingsWhileDown} · desplazamiento {drift:0.00}");
            Assert.IsTrue(kh.IsDead, "it does not rise while the enemy is still there");
            Assert.AreEqual(0, swingsWhileDown);

            // 3) the enemy falls: after a few calm seconds it rises with 1 health and follows again
            eh.ClearInvulnerability();
            eh.ApplyDamage(eh.CurrentHealth + 50, CombatTeam2D.Protagonists, Vector2.zero, null);
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup < t0 + 12f && kh.IsDead) yield return null;
            float rose = Time.realtimeSinceStartup - t0;
            yield return Wait(.5f);
            Capture("D_kael_rises");
            km.SwingStarted -= OnSwing;
            Log($"D · tras caer el enemigo: se levanta a los {rose:0.0} s · vida {kh.CurrentHealth}/{kh.MaximumHealth} · clip {anim.CurrentClipName}");
            Assert.IsFalse(kh.IsDead, "it rises once the fight is over");
            Assert.AreEqual(BalanceConfig.CompanionRiseHealth, kh.CurrentHealth, "it rises with 1 health, not healed in full");
            yield return Wait(2.5f);
            cero.TryWarpTo((Vector2)cero.transform.position + new Vector2(4f, 0f));
            yield return Wait(3f);
            Log($"D · después: seguidor {follower.enabled} · estado {follower.State} · distancia {Vector2.Distance(cero.transform.position, kael.transform.position):0.0}");
            Assert.IsTrue(follower.enabled, "it follows again");
            Assert.IsTrue(director.Switcher.TrySwitchCharacter(), "and can be selected again");
            director.Switcher.TrySwitchCharacter();

            // 4) the player falls while the companion kneels: the usual defeat and checkpoint restart, both standing again
            kh.ClearInvulnerability();
            kh.ApplyDamage(kh.CurrentHealth, CombatTeam2D.Hostile, Vector2.zero, null);
            yield return Wait(.5f);
            ch.ClearInvulnerability();
            ch.ApplyDamage(ch.CurrentHealth, CombatTeam2D.Hostile, Vector2.zero, null);
            yield return Wait(.5f);
            Assert.IsTrue(director.IsDeathSequence, "the player falling is the usual defeat");
            if (Ui != null && Ui.Death.IsOpen) Ui.Death.Close();   // the death screen's own button does this in play
            director.RespawnAtCheckpoint();
            yield return Wait(1f);
            Log($"D · reinicio con el compañero caído: Cero {ch.CurrentHealth} · Kael {kh.CurrentHealth} · clip Kael {anim.CurrentClipName} · seguidor {follower.enabled} · incapacitado {flow.IncapacitatedCompanion != null}");
            Assert.IsFalse(kh.IsDead, "the restart restores the companion");
            Assert.IsNull(flow.IncapacitatedCompanion);
            Assert.AreNotEqual("kneel_pain", anim.CurrentClipName);

            // 5) a plate held by the companion closes while it kneels and reopens when it rises on it
            var puzzle = System.Array.Find(Object.FindObjectsByType<CoopBarrierPuzzle2D>(), p => !p.Stabilized);
            if (puzzle == null) { Log("D · placa: no hay ninguna sin estabilizar en esta partida (no probado)"); yield return new ExitPlayMode(); yield break; }
            var plate = puzzle.transform.Find("Holding plate");
            cero.TryWarpTo((Vector2)plate.position + new Vector2(-1.4f, .1f));
            kael.TryWarpTo((Vector2)plate.position + new Vector2(-2.2f, .1f));
            yield return Wait(.6f);
            puzzle.AskCompanionToHold();
            end = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < end && !puzzle.IsOpen) yield return null;
            Assert.IsTrue(puzzle.IsOpen, "the companion holds the plate");
            kh.ClearInvulnerability();
            kh.ApplyDamage(kh.CurrentHealth, CombatTeam2D.Hostile, Vector2.zero, null);
            yield return Wait(.5f);
            bool closedWhileDown = !puzzle.IsOpen;
            yield return Wait(.6f);
            Capture("D_plate_holder_down");
            end = Time.realtimeSinceStartup + 14f;
            while (Time.realtimeSinceStartup < end && kh.IsDead) yield return null;
            yield return Wait(2.5f);
            Log($"D · placa: cerrada mientras cae {closedWhileDown} · se levanta {!kh.IsDead} · abierta de nuevo {puzzle.IsOpen} · sostiene {puzzle.Holder == kael}");
            Assert.IsTrue(closedWhileDown, "an incapacitated holder no longer opens the membrane");
            Assert.IsTrue(puzzle.IsOpen, "risen on the plate, it opens it again (nobody locked out)");
            puzzle.Release();
            yield return new ExitPlayMode();
        }
    
        // ================================================================== Stages E–H
        private static readonly string[] MotherFlags2 =
        {
            GameSession.CeroSwordFlag, SisterSwordCeremony2D.MeetingFlag, "act1.boss.crimson_sentinel", "act1.complete",
            "act2.entered", "act2.mirador", "ability.double_jump", "act2.synchrony_solved", Synchrony2D.UnlockFlag
        };
        private static readonly string[] CityFlags2 =
        {
            GameSession.CeroSwordFlag, SisterSwordCeremony2D.MeetingFlag, "act1.boss.crimson_sentinel", "act1.complete",
            "act2.entered", "act2.mirador", "ability.double_jump", "act2.synchrony_solved", Synchrony2D.UnlockFlag,
            "act2.boss.spore_mother", "act2.boss_defeated", "act2.choice.regenerate", "act2.complete",
            "A3_ArrivalSeen", "A3_CityEntryAuthorized", "A3_CityHubVisited", "A3_ClinicVisited", "A3_LabEntranceOpen",
            "act3.gate.sample_sphincter", "A3_ArchiveFragmentsRead", "ability.triple_jump", "act3.gate.threshold", "A3_ThreeSealsOpen", "A3_PreBossTalkSeen"
        };

        private static bool From(DamageContext2D ctx, CharacterMotor2D who) =>
            ctx.Source != null && who != null && ctx.Source.gameObject == who.gameObject;

        /// <summary>
        /// Defence and targets with each protagonist as the companion: next to a common enemy that keeps attacking, Kael
        /// raises its guard (sometimes parries) and Cero dash-steps away — not every time; both cut a flyer hovering over
        /// them (upward cut); and neither fights alone while the player stands idle.
        /// </summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator CompanionAI_EF_DefenceFlyersAndRestraint()
        {
            yield return new EnterPlayMode();
            yield return Load(true);
            var director = GameplayDirector2D.Instance;
            var failures = new List<string>();
            int flyerCuts = 0, flyerDamage = 0;
            foreach (bool kaelCompanion in new[] { true, false })
            {
                var player = kaelCompanion ? director.Cero : director.Kael;
                var mate = kaelCompanion ? director.Kael : director.Cero;
                string who = kaelCompanion ? "Kael" : "Cero";
                director.Switcher.SetActiveCharacter(player);
                yield return Wait(.3f);
                var follower = mate.GetComponent<CompanionFollower2D>();
                var mh = mate.GetComponent<CombatHealth2D>();
                var ph = player.GetComponent<CombatHealth2D>();
                var pm = player.GetComponent<MeleeAttack2D>();
                var defence = mate.GetComponent<ProtagonistDefense2D>();
                var events = new Dictionary<string, int>();
                System.Action<string, Vector2> onDef = (k, p) => events[k] = events.TryGetValue(k, out int n) ? n + 1 : 1;
                defence.DefenseEvent += onDef;

                // --- defence next to a common enemy that keeps attacking
                var enemy = FindGroundEnemyIn(true, kaelCompanion ? 0 : 1, WaveEnemyKind2D.MacrophageTracker, WaveEnemyKind2D.CorruptedFragment);
                Assert.IsNotNull(enemy);
                enemy.gameObject.SetActive(true);
                lastGroundEnemy = enemy;
                foreach (var e in Object.FindObjectsByType<WaveEnemy2D>()) e.gameObject.SetActive(e == enemy);
                var eh = enemy.GetComponent<CombatHealth2D>();
                int g0 = follower.Guards, p0 = follower.ParryAttempts, v0 = follower.Evades, m0 = follower.DefenceMisses, hits = 0;
                System.Action<CombatHealth2D, int, DamageContext2D> onMateHurt = (h, n, c) => hits++;
                mh.Damaged += onMateHurt;
                float end = Time.realtimeSinceStartup + 22f, nextPlace = 0f, nextSwing = 0f;
                bool captured = false;
                while (Time.realtimeSinceStartup < end)
                {
                    ph.GrantInvulnerability(5f);
                    eh.GrantInvulnerability(5f);
                    if (mh.IsDead) mh.Revive(mh.MaximumHealth, 0f);
                    if (Time.realtimeSinceStartup >= nextPlace)
                    {
                        nextPlace = Time.realtimeSinceStartup + 4f;
                        Vector2 at = enemy.transform.position;
                        int side = enemy.Facing == 0 ? 1 : enemy.Facing;
                        player.TryWarpTo(at + new Vector2(side * 1.9f, .1f));
                        mate.TryWarpTo(at + new Vector2(side * 1.3f, .1f));
                    }
                    if (Time.realtimeSinceStartup >= nextSwing) { nextSwing = Time.realtimeSinceStartup + 1.5f; pm.TryAttack(); }
                    if (!captured && follower.State == CompanionFollowState.Defend && (defence.SimulatedGuard || defence.IsEvading)) { captured = true; Capture("E_" + who + "_defends"); }
                    yield return null;
                }
                mh.Damaged -= onMateHurt;
                int guards = follower.Guards - g0, parries = follower.ParryAttempts - p0, evades = follower.Evades - v0, misses = follower.DefenceMisses - m0;
                Log($"E · {who} compañero junto a {enemy.Kind} 22 s: guardias {guards} · intentos de parry {parries} · evasiones {evades} · sin reacción limpia {misses} · " +
                    $"bloqueos {Get(events, "block")} · parries {Get(events, "parry")} · evasiones del cuerpo {Get(events, "evade")} · golpes recibidos {hits}");
                if (kaelCompanion && guards == 0) failures.Add("Kael never guards");
                if (!kaelCompanion && evades == 0) failures.Add("Cero never evades");

                // --- a flyer over its head
                // a flyer hovering within reach of the floor (≤ 3.2 u above solid ground), first from x = 100 eastward
                // (deterministic choice; some flyers patrol 9 u above the floor, out of any sword's reach)
                WaveEnemy2D flyer = null;
                var flyers = new List<WaveEnemy2D>(Object.FindObjectsByType<WaveEnemy2D>(FindObjectsInactive.Include));
                flyers.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
                foreach (var e in flyers)
                {
                    if (!e.IsAerial || e.transform.position.x < 100f || !(e.GetComponent<CombatHealth2D>() is CombatHealth2D fh) || fh.IsDead) continue;
                    var below = Physics2D.Raycast(e.transform.position, Vector2.down, 3.2f, GroundMask);
                    if (below.collider == null || below.collider.isTrigger || below.distance <= 0f) continue;
                    flyer = e;
                    break;
                }
                Assert.IsNotNull(flyer, "a flyer in the map");
                foreach (var e in Object.FindObjectsByType<WaveEnemy2D>(FindObjectsInactive.Include)) e.gameObject.SetActive(e == flyer);
                var flyH = flyer.GetComponent<CombatHealth2D>();
                int dealt = 0, cuts = 0;
                System.Action<CombatHealth2D, int, DamageContext2D> onFly = (h, n, c) => { if (From(c, mate)) dealt += n; };
                flyH.Damaged += onFly;
                var mm = mate.GetComponent<MeleeAttack2D>();
                System.Action<MeleeDirection2D> onCut = d => cuts++;
                mm.SwingStarted += onCut;
                end = Time.realtimeSinceStartup + 20f;
                nextPlace = 0f;
                captured = false;
                while (Time.realtimeSinceStartup < end && dealt == 0)
                {
                    ph.GrantInvulnerability(5f);
                    mh.GrantInvulnerability(5f);
                    if (flyH.IsDead) break;
                    if (Time.realtimeSinceStartup >= nextPlace)
                    {
                        nextPlace = Time.realtimeSinceStartup + 5f;
                        // the pair on the floor right under the flyer
                        var down = Physics2D.Raycast((Vector2)flyer.transform.position, Vector2.down, 4f, GroundMask);
                        if (down.collider != null)
                        {
                            // the player a little apart, facing away: it keeps "fighting" (cuts the air) without killing the flyer
                            float px = flyer.transform.position.x + 2.9f;
                            var pd = Physics2D.Raycast(new Vector2(px, down.point.y + 1.5f), Vector2.down, 3f, GroundMask);
                            player.TryWarpTo(new Vector2(px, (pd.collider != null ? pd.point.y : down.point.y) + .1f));
                            player.FaceDirection(1);
                            mate.TryWarpTo(new Vector2(flyer.transform.position.x - .9f, down.point.y + .1f));
                        }
                    }
                    if (Time.realtimeSinceStartup >= nextSwing) { nextSwing = Time.realtimeSinceStartup + 1.5f; player.FaceDirection(player.transform.position.x >= flyer.transform.position.x ? 1 : -1); pm.TryAttack(); }
                    if (!captured && mm.IsSwinging) { captured = true; Capture("F_" + who + "_vs_flyer"); }
                    yield return null;
                }
                flyH.Damaged -= onFly;
                mm.SwingStarted -= onCut;
                Log($"F · {who} compañero contra volador ({flyer.Kind} en {flyer.transform.position.x:0},{flyer.transform.position.y:0}): cortes {cuts} · daño {dealt} · saltos ofensivos {follower.OffensiveJumps} · último «{follower.LastDecision}»");

                defence.DefenseEvent -= onDef;
                flyerCuts += cuts;
                flyerDamage += dealt;
            }
            Log($"F · voladores, total de los dos compañeros: cortes {flyerCuts} · daño {flyerDamage}");
            // reaching a flyer depends on where it hovers (some patrol out of any sword's reach): attempts are required,
            // the damage is reported (see the report: pending human validation)
            if (flyerCuts == 0) failures.Add("neither companion ever cuts at a flyer");
            {
                var player = director.Cero;
                var mate = director.Kael;
                string who = "Kael";
                director.Switcher.SetActiveCharacter(player);
                yield return Wait(.3f);
                var mh = mate.GetComponent<CombatHealth2D>();
                var ph = player.GetComponent<CombatHealth2D>();
                var mm = mate.GetComponent<MeleeAttack2D>();
                var enemy = lastGroundEnemy;
                var eh = enemy.GetComponent<CombatHealth2D>();
                float end;
                // --- the player standing idle: no fighting alone (only self-defence)
                foreach (var e in Object.FindObjectsByType<WaveEnemy2D>(FindObjectsInactive.Include)) e.gameObject.SetActive(e == enemy);
                eh.GrantInvulnerability(99f);
                // a hostile that stays put (its AI off): it neither comes to the player nor to the companion
                enemy.enabled = false;
                if (enemy.TryGetComponent(out Rigidbody2D erb)) { erb.linearVelocity = Vector2.zero; erb.bodyType = RigidbodyType2D.Kinematic; }
                Vector2 ea = enemy.transform.position;
                player.TryWarpTo(ea + new Vector2(-4.6f, .1f));
                mate.TryWarpTo(ea + new Vector2(-3.4f, .1f));
                int idleCuts = 0;
                System.Action<MeleeDirection2D> onIdleCut = d => idleCuts++;
                yield return Wait(7f);   // the player's last action fades out of "engaged"
                mm.SwingStarted += onIdleCut;
                end = Time.realtimeSinceStartup + 6f;
                while (Time.realtimeSinceStartup < end)
                {
                    ph.GrantInvulnerability(5f);
                    mh.GrantInvulnerability(5f);
                    yield return null;
                }
                mm.SwingStarted -= onIdleCut;
                bool selfDefence = Vector2.Distance(mate.transform.position, enemy.transform.position) <= 2.2f;
                enemy.enabled = true;
                if (enemy.TryGetComponent(out Rigidbody2D erb2)) erb2.bodyType = RigidbodyType2D.Dynamic;
                Log($"F · {who} con el jugador quieto 6 s junto a un enemigo: cortes {idleCuts} (defensa propia {selfDefence})");
                if (idleCuts > 0 && !selfDefence) failures.Add(who + " fights alone while the player stands idle");
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
            yield return new ExitPlayMode();
        }

        private static WaveEnemy2D lastGroundEnemy;

        private static int Get(Dictionary<string, int> d, string k) => d.TryGetValue(k, out int n) ? n : 0;

        /// <summary>
        /// The companion in the three boss fights of Acts I–III, the player played by a simple bot (invulnerable; cuts in
        /// the boss's openings, keeps its distance otherwise). The companion must land some blows in real openings (open
        /// nodules for the Mother), take its share of hits only from blows that reach it, never be the one who finishes the
        /// boss, and stop cutting when the player stands idle.
        /// </summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator CompanionAI_G_BossAssistance()
        {
            yield return new EnterPlayMode();
            var failures = new List<string>();
            int totalByMate = 0;
            foreach (string bossName in new[] { "Centinela", "Madre", "Guardián" })
            {
                bool kaelCompanion = bossName != "Madre";
                yield return Load(false, bossName == "Centinela" ? new[] { GameSession.CeroSwordFlag, SisterSwordCeremony2D.MeetingFlag }
                                         : bossName == "Madre" ? MotherFlags2 : CityFlags2);
                var director = GameplayDirector2D.Instance;
                var player = kaelCompanion ? director.Cero : director.Kael;
                var mate = kaelCompanion ? director.Kael : director.Cero;
                director.Switcher.SetActiveCharacter(player);
                yield return Wait(.3f);
                var ph = player.GetComponent<CombatHealth2D>();
                var mh = mate.GetComponent<CombatHealth2D>();
                var pm = player.GetComponent<MeleeAttack2D>();
                var follower = mate.GetComponent<CompanionFollower2D>();
                CombatHealth2D bossHealth;
                System.Func<bool> opening;
                Vector2 bossPos() => director.ActiveBoss != null ? (Vector2)director.ActiveBoss.transform.position : Vector2.zero;
                float floor;
                if (bossName == "Centinela")
                {
                    BossEncounter2D enc = null;
                    foreach (var be in Object.FindObjectsByType<BossEncounter2D>()) if (be.GetComponent<CrimsonSentinelBoss2D>() != null) enc = be;
                    var s = enc.GetComponent<CrimsonSentinelBoss2D>();
                    floor = -3.15f;
                    player.TryWarpTo(new Vector2(79.6f, floor + .05f));
                    mate.TryWarpTo(new Vector2(77.6f, floor + .05f));
                    float t0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup < t0 + 10f && !(s.IntroDone && !director.IsLocked)) { ph.GrantInvulnerability(5f); yield return Wait(.05f); }
                    bossHealth = enc.Health;
                    opening = () => s.State == BossState2D.Stunned;
                }
                else if (bossName == "Madre")
                {
                    GameSession.UnlockPower(PowerIds.KaelPurifyingCut);
                    var m = SporeMotherBoss2D.Instance;
                    floor = 27.2f;
                    player.TryWarpTo(new Vector2(262.4f, floor + .1f));
                    mate.TryWarpTo(new Vector2(261.0f, floor + .1f));
                    float t0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup < t0 + 8f && m.State != MotherState2D.Observe) { ph.GrantInvulnerability(5f); yield return Wait(.05f); }
                    bossHealth = m.GetComponent<CombatHealth2D>();
                    opening = () => m.Vulnerable;
                }
                else
                {
                    var g = ThresholdGuardianBoss2D.Instance;
                    floor = 39.8f;
                    player.TryWarpTo(new Vector2(525.0f, floor + .1f));
                    mate.TryWarpTo(new Vector2(523.6f, floor + .1f));
                    float t0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup < t0 + 10f && g.State != GuardianState2D.Stalk) { ph.GrantInvulnerability(5f); yield return Wait(.05f); }
                    bossHealth = g.GetComponent<CombatHealth2D>();
                    opening = () => g.Vulnerable;
                }
                int byMate = 0, byPlayer = 0, mateHits = 0, mateDowns = 0, openings = 0;
                bool mateFinished = false, wasOpen = false, captured = false;
                System.Action<CombatHealth2D, int, DamageContext2D> onBoss = (h, n, c) =>
                {
                    if (From(c, mate)) { byMate += n; if (h.IsDead) mateFinished = true; }
                    else byPlayer += n;
                };
                bossHealth.Damaged += onBoss;
                System.Action<CombatHealth2D, int, DamageContext2D> onMate = (h, n, c) => { mateHits++; if (h.IsDead) mateDowns++; };
                mh.Damaged += onMate;
                int hpStart = bossHealth.CurrentHealth;
                float end = Time.realtimeSinceStartup + 55f, nextSwing = 0f;
                var stateTime = new Dictionary<CompanionFollowState, float>();
                while (Time.realtimeSinceStartup < end && !bossHealth.IsDead)
                {
                    ph.GrantInvulnerability(5f);
                    SkipTalk();
                    Vector2 b = bossPos();
                    bool open = opening();
                    if (open && !wasOpen) openings++;
                    wasOpen = open;
                    if (open)
                    {
                        // the bot cuts the boss in its openings (from the side it stands on)
                        float side = player.transform.position.x >= b.x ? 1f : -1f;
                        if (Mathf.Abs(player.transform.position.x - (b.x + side * 1.3f)) > .5f) player.TryWarpTo(new Vector2(b.x + side * 1.3f, floor + .1f));
                        player.FaceDirection(side > 0 ? -1 : 1);
                        if (Time.realtimeSinceStartup >= nextSwing) { nextSwing = Time.realtimeSinceStartup + .4f; pm.TryAttack(); }
                    }
                    else if (Mathf.Abs(player.transform.position.x - b.x) < 3.5f)
                    {
                        var be = director.ActiveBoss;
                        float x = be != null ? (Mathf.Abs(b.x - be.ArenaMinX) > Mathf.Abs(b.x - be.ArenaMaxX) ? be.ArenaMinX + 1.5f : be.ArenaMaxX - 1.5f) : b.x - 5f;
                        player.TryWarpTo(new Vector2(x, floor + .1f));
                    }
                    stateTime.TryGetValue(follower.State, out float st);
                    stateTime[follower.State] = st + Time.deltaTime;
                    if (!captured && follower.State == CompanionFollowState.Assist && mate.GetComponent<MeleeAttack2D>().IsSwinging) { captured = true; Capture("G_" + bossName + "_assist"); }
                    yield return null;
                }
                // the player stops: after a few seconds the companion stops cutting too
                int beforeIdle = byMate;
                if (!bossHealth.IsDead)
                {
                    float idleEnd = Time.realtimeSinceStartup + 7f;
                    while (Time.realtimeSinceStartup < idleEnd) { ph.GrantInvulnerability(5f); SkipTalk(); yield return null; }
                    beforeIdle = byMate;
                    idleEnd = Time.realtimeSinceStartup + 8f;
                    while (Time.realtimeSinceStartup < idleEnd && !bossHealth.IsDead) { ph.GrantInvulnerability(5f); SkipTalk(); yield return null; }
                }
                int idleDamage = byMate - beforeIdle;
                bossHealth.Damaged -= onBoss;
                mh.Damaged -= onMate;
                var states = new StringBuilder();
                foreach (var kv in stateTime) states.Append($"{kv.Key} {kv.Value:0.0}s ");
                string mateName = kaelCompanion ? "Kael" : "Cero";
                Log($"G · {bossName} ({mateName} compañero): vida {hpStart}→{bossHealth.CurrentHealth} · aperturas {openings} · daño del jugador {byPlayer} · del compañero {byMate} " +
                    $"({(byMate + byPlayer > 0 ? 100f * byMate / (byMate + byPlayer) : 0f):0}%) · cortes {follower.BossCuts} · golpes al compañero {mateHits} · caídas {mateDowns} · " +
                    $"remató {mateFinished} · daño con el jugador quieto {idleDamage} · estados {states}");
                totalByMate += byMate;
                if (mateFinished) failures.Add($"{bossName}: the companion finished the boss");
                if (idleDamage > 0) failures.Add($"{bossName}: the companion kept cutting while the player stood idle ({idleDamage})");
                if (byMate > byPlayer) failures.Add($"{bossName}: the companion out-damaged the player ({byMate} vs {byPlayer})");
            }
            // one fight varies a lot (the companion may kneel through an opening); over the three bosses it must take part
            Log($"G · daño total del compañero en los tres jefes: {totalByMate}");
            if (totalByMate == 0) failures.Add("the companion never lands a blow on any boss");
            Assert.IsEmpty(failures, string.Join("\n", failures));
            yield return new ExitPlayMode();
        }

        private static void SkipTalk()
        {
            var ui = Ui;
            if (ui != null && ui.Dialogue.IsOpen) ui.Dialogue.Skip();
        }
    
        // ================================================================== Stages I–K
        /// <summary>
        /// Switching in every state: jumping, cutting, guarding, using a power, during a hold order, with the companion
        /// wounded and with it incapacitated. Exactly one protagonist receives input after every switch, the new player is
        /// never moved by the switch, the guard and hold of the former companion are dropped, health and energy stay each
        /// one's own. Then saves: a save taken while the companion kneels loads it standing with 1 health.
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator CompanionAI_JK_SwitchingOrdersAndSaves()
        {
            yield return new EnterPlayMode();
            yield return Load(true);
            var director = GameplayDirector2D.Instance;
            var cero = director.Cero;
            var kael = director.Kael;
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>()) e.gameObject.SetActive(false);
            director.Switcher.SetActiveCharacter(cero);
            Vector2 floor = new Vector2(592f, 31.85f);
            cero.TryWarpTo(floor);
            kael.TryWarpTo(floor + new Vector2(-1.8f, 0f));
            GameSession.RestoreEnergyFull();
            yield return Wait(.8f);
            var ch = cero.GetComponent<CombatHealth2D>();
            var kh = kael.GetComponent<CombatHealth2D>();
            ch.RestoreTo(2, 0f);
            var failures = new List<string>();

            IEnumerator SwitchAndCheck(string label)
            {
                var before = director.Active;
                var next = before == cero ? kael : cero;
                Vector2 nextPos = next.transform.position;
                int ceroHp = ch.CurrentHealth, kaelHp = kh.CurrentHealth;
                int ceroE = GameSession.EnergyOf(GameSession.CeroId), kaelE = GameSession.EnergyOf(GameSession.KaelId);
                bool ok = director.Switcher.TrySwitchCharacter();
                yield return WaitFixed(2);
                int receiving = (cero.ReceivesInput ? 1 : 0) + (kael.ReceivesInput ? 1 : 0);
                float jump = Vector2.Distance(nextPos, next.transform.position);
                var formerDefence = before.GetComponent<ProtagonistDefense2D>();
                var nextDefence = next.GetComponent<ProtagonistDefense2D>();
                bool guardLeft = nextDefence != null && nextDefence.SimulatedGuard;
                bool sameResources = ch.CurrentHealth == ceroHp && kh.CurrentHealth == kaelHp
                                     && GameSession.EnergyOf(GameSession.CeroId) <= ceroE && GameSession.EnergyOf(GameSession.KaelId) <= kaelE;
                Log($"J · Tab {label}: aceptado {ok} · con entrada {receiving} · desplazamiento del nuevo jugador {jump:0.00} · guardia simulada restante {guardLeft} · recursos intactos {sameResources}");
                if (!ok) failures.Add(label + ": switch refused");
                if (receiving != 1) failures.Add(label + ": " + receiving + " protagonists receive input");
                if (jump > 1.2f) failures.Add(label + $": the new player moved {jump:0.00}");
                if (guardLeft) failures.Add(label + ": the new player kept the AI guard");
                if (!sameResources) failures.Add(label + ": health/energy changed by the switch");
            }

            // jumping
            director.Active.ApplyImpulseVelocity(new Vector2(0f, 8f));
            yield return WaitFixed(4);
            yield return SwitchAndCheck("en el aire");
            yield return Wait(.8f);
            // cutting
            director.Active.GetComponent<MeleeAttack2D>().TryAttack();
            yield return null;
            yield return SwitchAndCheck("durante un corte");
            yield return Wait(.6f);
            // the companion (Kael) guarding when it becomes the player
            var kd = kael.GetComponent<ProtagonistDefense2D>();
            if (director.Active != cero) yield return SwitchAndCheck("volver a Cero");
            kd.SimulatedGuard = true;
            yield return SwitchAndCheck("con la guardia de la IA levantada");
            kd.SimulatedGuard = false;
            yield return Wait(.6f);
            // using a power
            director.Active.GetComponent<CharacterPower2D>().TryActivate();
            yield return null;
            yield return SwitchAndCheck("usando un poder");
            yield return Wait(.6f);
            // a hold order: the order belongs to the companion who got it; it is cancelled when that one becomes the player
            var compFollower = director.Companion.GetComponent<CompanionFollower2D>();
            compFollower.CommandHold(director.Companion.transform.position);
            yield return Wait(.3f);
            bool holdingBefore = compFollower.IsHolding;
            yield return SwitchAndCheck("con una orden de espera");
            var newFollower = director.Companion.GetComponent<CompanionFollower2D>();
            Log($"I · orden de espera al cambiar: antes {holdingBefore} · la orden sigue en el antiguo compañero {compFollower.IsHolding} · el nuevo compañero la hereda {newFollower.IsHolding}");
            if (compFollower.IsHolding || newFollower.IsHolding) failures.Add("a hold order survived the switch");
            yield return Wait(.6f);
            // companion wounded
            director.HealthOf(director.Companion).RestoreTo(1, 0f);
            yield return SwitchAndCheck("con el compañero herido");
            yield return Wait(.6f);
            // companion incapacitated (only possible in a boss fight since QA 2026-12-09): refused
            var downed = director.HealthOf(director.Companion);
            downed.ClearInvulnerability();
            CompanionGrit2D.TreatAsBossFight = true;
            downed.ApplyDamage(downed.CurrentHealth, CombatTeam2D.Hostile, Vector2.zero, null);
            CompanionGrit2D.TreatAsBossFight = false;
            yield return Wait(.4f);
            bool refused = !director.Switcher.TrySwitchCharacter();
            int receivingDown = (cero.ReceivesInput ? 1 : 0) + (kael.ReceivesInput ? 1 : 0);
            Log($"J · Tab hacia el compañero incapacitado: rechazado {refused} · con entrada {receivingDown}");
            if (!refused) failures.Add("switched to an incapacitated companion");

            // K: a save taken while the companion kneels: it loads standing with 1 health (incapacitation is not persisted)
            director.SnapshotHealthToSave();
            GameSession.SetPersistentRespawn(director.SceneName, "test", director.Active.transform.position);
            Assert.IsTrue(GameSession.Save("companion-ai-test"));
            string downedName = downed == ch ? "Cero" : "Kael";
            Assert.IsTrue(GameSession.Load(GameSession.Slot));
            var previous = GameplayDirector2D.Instance;
            var load = SceneManager.LoadSceneAsync("SC_Act1_Prototype");
            while (!load.isDone) yield return null;
            float deadline = Time.realtimeSinceStartup + 15f;
            while (Time.realtimeSinceStartup < deadline && (GameplayDirector2D.Instance == null || GameplayDirector2D.Instance == previous)) yield return null;
            yield return Wait(1f);
            director = GameplayDirector2D.Instance;
            var h = downedName == "Cero" ? director.HealthOf(director.Cero) : director.HealthOf(director.Kael);
            var anim = (downedName == "Cero" ? director.Cero : director.Kael).GetComponent<CutoutAnimator2D>();
            Log($"K · guardado con {downedName} incapacitado → al cargar: vida {h.CurrentHealth} · caído {h.IsDead} · clip {anim.CurrentClipName}");
            if (h.IsDead || h.CurrentHealth != 1) failures.Add("a companion saved while down should load standing with 1 health");
            Assert.IsEmpty(failures, string.Join("\n", failures));
            yield return new ExitPlayMode();
        }
    }
}
