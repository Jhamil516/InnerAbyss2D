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
    /// The five common enemies of the Act IV (Santuario del Pulso) as articulated creatures (Codex's Enemies_Act4_Redesign
    /// pieces, EnemyRig2D): built from their pieces, driven by the real AI states — the Eco's shield, the Rastreador's
    /// legs and jaws, the Defensor's branches, the Errante's tentacles, the Brote's charge and mouth — with Game View
    /// captures and a contrast measure on the real rooms. Behaviour, stats, hitboxes and spawns are WaveEnemy2D's
    /// (checked, not changed).
    /// </summary>
    public sealed class InnerAbyssEnemyRigAct4Tests
    {
        private static AbyssUiRoot Ui => Object.FindAnyObjectByType<AbyssUiRoot>();
        private static readonly Vector2 Site = new Vector2(728f, 25.8f);   // IV03 Ventrículo Caído: a long open floor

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

        /// <summary>Kael out of the staged fights: his assists (re-enabled by the director) would interrupt the attacks checked.</summary>
        private static void Sideline()
        {
            if (director == null || director.Kael == null) return;
            var follower = director.Kael.GetComponent<CompanionFollower2D>();
            if (follower != null && follower.enabled) follower.enabled = false;
            if (Mathf.Abs(director.Kael.transform.position.x - Site.x) < 20f) director.Kael.TryWarpTo(Site + new Vector2(-26f, .1f));
        }

        private static Texture2D Render(Vector2 center, float size, int w = 1280, int h = 720)
        {
            var cam = Camera.main;
            var p = cam.transform.position;
            float s = cam.orthographicSize;
            cam.transform.position = new Vector3(center.x, center.y, p.z);
            cam.orthographicSize = size;
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            cam.transform.position = p;
            cam.orthographicSize = s;
            rt.Release();
            Object.Destroy(rt);
            return tex;
        }

        private static void Capture(string name, Vector2 center, float size)
        {
            string dir = CaptureDir;
            if (string.IsNullOrEmpty(dir) || Camera.main == null) return;
            Directory.CreateDirectory(dir);
            var tex = Render(center, size);
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        private static float Lum(Color c) => .2126f * c.r + .7152f * c.g + .0722f * c.b;

        /// <summary>
        /// How the silhouette stands out from the real room, as the player sees it: the view rendered with and without the
        /// body gives the body's pixels; along its outline each pixel is compared with its neighbour just outside it (the
        /// mean luminance step, and the share of the outline that steps by more than .08). Measured with the dark halo and,
        /// for comparison, without it.
        /// </summary>
        private static (float edge, float readable, int pixels) Contrast(EnemyRig2D rig, Vector2 center, float size, bool halo = true)
        {
            const int W = 640, H = 360;
            var backdrop = rig.transform.Find("Backdrop") != null ? rig.transform.Find("Backdrop").GetComponent<SpriteRenderer>() : null;
            bool haloWas = backdrop != null && backdrop.enabled;
            if (backdrop != null) backdrop.enabled = halo;
            var with = Render(center, size, W, H);
            var shown = new List<SpriteRenderer>();
            foreach (var r in rig.Renderers) if (r.enabled) { shown.Add(r); r.enabled = false; }
            var without = Render(center, size, W, H);
            foreach (var r in shown) r.enabled = true;
            if (backdrop != null) backdrop.enabled = haloWas;
            var a = with.GetPixels();
            var b = without.GetPixels();
            var body = new bool[a.Length];
            int n = 0;
            for (int i = 0; i < a.Length; i++)
            {
                float d = Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b);
                if (d >= .03f) { body[i] = true; n++; }
            }
            double sum = 0;
            int edge = 0, readable = 0;
            for (int y = 1; y < H - 1; y++)
                for (int x = 1; x < W - 1; x++)
                {
                    int i = y * W + x;
                    if (!body[i]) continue;
                    foreach (int j in new[] { i - 1, i + 1, i - W, i + W })
                    {
                        if (body[j]) continue;
                        float step = Mathf.Abs(Lum(a[i]) - Lum(a[j]));
                        sum += step; edge++;
                        if (step > .08f) readable++;
                    }
                }
            Object.Destroy(with);
            Object.Destroy(without);
            return (edge > 0 ? (float)(sum / edge) : 0f, edge > 0 ? readable / (float)edge : 0f, n);
        }

        private static GameplayDirector2D director;

        private static IEnumerator LoadAct4()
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
            director.Cero.GetComponent<CombatHealth2D>().GrantInvulnerability(900f);
            director.Kael.GetComponent<CombatHealth2D>().GrantInvulnerability(900f);
            director.Kael.GetComponent<CompanionFollower2D>().enabled = false;   // its assists would interrupt the attacks checked
        }

        private static EnemyRig2D RigOf(WaveEnemy2D e) => e != null && e.TryGetComponent(out EnemyAnimator2D a) ? a.Rig : null;

        private static readonly Dictionary<string, (WaveEnemyKind2D kind, string variant, int bones, int placed)> Species =
            new Dictionary<string, (WaveEnemyKind2D, string, int, int)>
        {
            { "a4_echo", (WaveEnemyKind2D.ImmuneSentinel, null, 22, 2) },
            { "a4_crawler", (WaveEnemyKind2D.MacrophageTracker, null, 21, 2) },
            { "a4_defender", (WaveEnemyKind2D.CorruptedFragment, "agile", 19, 1) },
            { "a4_drifter", (WaveEnemyKind2D.FloatingParasite, null, 22, 1) },
            { "a4_sprout", (WaveEnemyKind2D.SporeWisp, null, 17, 4) },
        };

        /// <summary>Every visible piece touches its parent (no floating parts, no open joints).</summary>
        private static void AssertJointsClosed(EnemyRig2D rig, string label)
        {
            foreach (var r in rig.Renderers)
            {
                if (!r.enabled || r.color.a < .5f) continue;
                var parent = r.transform.parent != null ? r.transform.parent.GetComponent<SpriteRenderer>() : null;
                if (parent == null || !parent.enabled || parent.color.a < .5f) continue;
                var a = r.bounds;
                var b = parent.bounds;
                b.Expand(.06f);
                Assert.IsTrue(a.Intersects(b), $"{label}: {r.name} stays attached to {parent.name}");
            }
        }

        private static WaveEnemy2D Spawn(string profile, Vector2 at, float zone = 3f, int hp = 40)
        {
            var sp = Species[profile];
            var e = EnemyFactory2D.Spawn(sp.kind, EnemyWaveSpawner2D.SafeSpawnPoint(at, sp.kind == WaveEnemyKind2D.FloatingParasite), zone, hp);
            e.AnimationProfile = profile;
            if (sp.variant != null) e.SetVariant(sp.variant);
            return e;
        }

        private static void ClearAround(Vector2 at, float radius)
        {
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
                if (Vector2.Distance(e.transform.position, at) < radius) Object.Destroy(e.gameObject);
        }

        private static IEnumerator HurtAndDie(WaveEnemy2D e, string name, Vector2 viewOffset, float size)
        {
            Vector2 view = (Vector2)e.transform.position + viewOffset;
            var rig = RigOf(e);
            var h = e.GetComponent<CombatHealth2D>();
            h.ClearInvulnerability();
            int before = h.CurrentHealth;
            bool landed = h.ApplyDamage(1, CombatTeam2D.Protagonists);
            Assert.IsTrue(landed && h.CurrentHealth == before - 1, $"{name}: the hit lands ({before} → {h.CurrentHealth})");
            Assert.IsTrue(rig.Flashing, name + ": the body flashes on the hit");
            Assert.IsTrue(e.TryGetComponent(out WorldHealthBar2D _), name + ": its health bar");
            yield return Hold(.06f);
            Capture(name + "_dano", view, size);
            yield return Hold(.5f);
            h.ClearInvulnerability();
            h.ApplyDamage(999, CombatTeam2D.Protagonists);
            yield return Hold(.4f);
            Assert.IsTrue(rig.Dying, name + " dies (its body falls on its own)");
            Assert.IsNull(rig.transform.parent, name + ": the body leaves the enemy");
            yield return Hold(.55f);
            Capture(name + "_muerte", view, size);
            yield return Hold(1.9f);
            Assert.IsTrue(rig == null && e == null, name + ": body and enemy gone");
        }

        private static IEnumerator WaitUntil(System.Func<bool> condition, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end && !condition()) yield return null;
        }

        /// <summary>Keeps Cero at a distance from the enemy on its facing side (re-warped when the AI moved off).</summary>
        private static void Keep(CharacterMotor2D cero, WaveEnemy2D e, float distance, float slack = 3.4f)
        {
            Sideline();
            if (Mathf.Abs(cero.transform.position.x - e.transform.position.x) > slack || Mathf.Abs(cero.transform.position.y - e.transform.position.y) > 1.5f)
                cero.TryWarpTo((Vector2)e.transform.position + new Vector2(e.Facing * distance, .1f));
        }

        // ================================================================== census, the real rooms, the five species
        [UnityTest, Timeout(720000)]
        public IEnumerator Act4Enemies_ArticulatedRigs()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssEnemyRigA4_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadAct4();
            var cero = director.Cero;
            yield return Hold(.5f);

            // the hitboxes of the species without any regional look (the factory's own): the Act IV bodies must keep them
            var baseline = new Dictionary<WaveEnemyKind2D, (Vector2 size, Vector2 offset)>();
            foreach (var kind in new[] { WaveEnemyKind2D.ImmuneSentinel, WaveEnemyKind2D.MacrophageTracker, WaveEnemyKind2D.CorruptedFragment,
                                         WaveEnemyKind2D.FloatingParasite, WaveEnemyKind2D.SporeWisp })
            {
                var probe = EnemyFactory2D.Spawn(kind, new Vector2(Site.x, Site.y + 40f), 1f, 5);
                var pc = probe.GetComponent<CapsuleCollider2D>();
                baseline[kind] = (pc.size, pc.offset);
                Object.Destroy(probe.gameObject);
            }
            yield return null;

            // 1–2, 12–15 · the placed enemies: rigs, pieces, normal maps, hitboxes, health bars, spawns
            var count = new Dictionary<string, int>();
            var placed = new List<WaveEnemy2D>();
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
            {
                if (string.IsNullOrEmpty(e.AnimationProfile) || !Species.ContainsKey(e.AnimationProfile)) continue;
                var sp = Species[e.AnimationProfile];
                count[e.AnimationProfile] = count.TryGetValue(e.AnimationProfile, out var n) ? n + 1 : 1;
                placed.Add(e);
                var rig = RigOf(e);
                Assert.NotNull(rig, $"{e.AnimationProfile} @{e.Home} is articulated");
                Assert.AreEqual(e.AnimationProfile, rig.RigId);
                Assert.AreEqual(sp.kind, e.Kind, e.AnimationProfile + " keeps its species' AI");
                if (sp.variant != null) Assert.AreEqual(sp.variant, e.Variant, e.AnimationProfile + " variant");
                Assert.AreEqual(sp.bones, rig.PieceCount, e.AnimationProfile + " pieces");
                Assert.AreEqual(rig.PieceCount, rig.NormalMappedPieces, e.AnimationProfile + " normal-mapped");
                var cap = e.GetComponent<CapsuleCollider2D>();
                Assert.AreEqual(baseline[e.Kind].size, cap.size, e.AnimationProfile + " hitbox size unchanged");
                Assert.AreEqual(baseline[e.Kind].offset, cap.offset, e.AnimationProfile + " hitbox offset unchanged");
                Assert.IsTrue(e.TryGetComponent(out WorldHealthBar2D _), e.AnimationProfile + " keeps its health bar");
                Assert.IsNull(e.GetComponentInChildren<WarpSprite2D>(), e.AnimationProfile + ": the warp does not compete with the rig");
                Assert.IsNull(e.GetComponentInChildren<ParasiteTentacles2D>(), e.AnimationProfile + ": no second tentacle simulation");
                foreach (var r in rig.Renderers) Assert.NotNull(r.sprite, $"{e.AnimationProfile}/{r.name} sprite");
            }
            Debug.Log("[EnemyRigA4] census: " + string.Join(", ", count));
            foreach (var kv in Species) Assert.AreEqual(kv.Value.placed, count.TryGetValue(kv.Key, out var cnt) ? cnt : 0, kv.Key + " placed");
            Assert.AreEqual(10, placed.Count, "the ten common enemies of the Act IV");

            // 10 (contrast) · each placed enemy in its own room, as the player meets it: a capture and a measure
            var contrast = new System.Text.StringBuilder("[EnemyRigA4] outline contrast on the real rooms (without → with the halo):");
            int index = 0;
            foreach (var e in placed)
            {
                if (e == null) continue;
                var rig = RigOf(e);
                Vector2 spot = e.transform.position;
                bool flier = e.Kind == WaveEnemyKind2D.FloatingParasite;
                cero.TryWarpTo(EnemyWaveSpawner2D.SafeSpawnPoint(spot + new Vector2(-6.5f, flier ? -1.5f : 0f), false) + Vector2.up * .1f);
                yield return Hold(1f);
                if (e == null) continue;
                Vector2 view = (Vector2)e.transform.position + new Vector2(-1.2f, flier ? 0f : rig.transform.lossyScale.y * .9f);
                var bare = Contrast(rig, view, 2.6f, false);
                var m = Contrast(rig, view, 2.6f);
                contrast.Append($" {e.AnimationProfile}@{spot.x:F0},{spot.y:F0}: edge {bare.edge:F3}→{m.edge:F3}, readable outline {bare.readable:P0}→{m.readable:P0}, {m.pixels} px;");
                Capture($"fondo_real_{index++:00}_{e.AnimationProfile}", view, 2.6f);
                Assert.Greater(m.pixels, 400, e.AnimationProfile + " is on screen");
                if (e.AnimationProfile == "a4_sprout") Assert.AreEqual(0f, rig.BackdropOpacity, "the Brote reads by its bulb: no halo");
                else
                {
                    Assert.Greater(rig.BackdropOpacity, 0f, e.AnimationProfile + " has its faint halo");
                    Assert.GreaterOrEqual(m.edge, bare.edge - .005f, e.AnimationProfile + ": the halo never lowers the outline's contrast");
                }
            }
            Debug.Log(contrast.ToString());

            ClearAround(Site, 26f);
            cero.TryWarpTo(Site + new Vector2(-8f, .1f));
            Sideline();
            yield return Hold(.8f);
            var timings = new System.Text.StringBuilder("[EnemyRigA4] states:");
            var seen = new HashSet<string>();

            // 4 · Eco Inmunológico: the shield on its arm — guard, wind-up, bash, the opening
            var eco = Spawn("a4_echo", Site + new Vector2(3.4f, 0f));
            yield return Hold(1f);
            var er = RigOf(eco);
            AssertJointsClosed(er, "echo idle");
            Assert.AreEqual(3, er.PlantedLegs, "two legs and the far fore-claw planted");
            Vector2 ev = (Vector2)eco.transform.position + new Vector2(-.1f, 1.05f);
            Capture("eco_reposo", ev, 1.6f);
            var shield = er.BoneTransform("Escudo_Cian");
            var front = new Dictionary<EnemyState2D, float>();
            var height = new Dictionary<EnemyState2D, float>();
            foreach (var (state, shot) in new[] { (EnemyState2D.Block, "eco_defendiendo"), (EnemyState2D.Windup, "eco_preparando_golpe"),
                                                  (EnemyState2D.Attack, "eco_atacando"), (EnemyState2D.Exposed, "eco_recuperacion_vulnerable") })
            {
                eco.ScriptedState = state;
                yield return Hold(.5f);
                Capture(shot, ev, 1.6f);
                AssertJointsClosed(er, "echo " + state);
                var plate = shield.GetComponent<SpriteRenderer>().bounds.center;
                front[state] = (plate.x - eco.transform.position.x) * eco.Facing;
                height[state] = plate.y - eco.transform.position.y;
                Assert.Greater(front[state], 0f, $"echo {state}: the shield stays on the side it faces");
            }
            eco.ScriptedState = null;
            timings.Append($" echo shield front block {front[EnemyState2D.Block]:F2} bash {front[EnemyState2D.Attack]:F2} open {front[EnemyState2D.Exposed]:F2}" +
                           $" height block {height[EnemyState2D.Block]:F2} open {height[EnemyState2D.Exposed]:F2}");
            Assert.Greater(front[EnemyState2D.Attack], front[EnemyState2D.Windup] + .15f, "the bash throws the shield forward");
            Assert.Greater(height[EnemyState2D.Block], height[EnemyState2D.Exposed] + .1f, "the guard raises it; the opening drops it");
            Assert.Less(er.ShieldTilt, -30f, "in the opening the shield swings down on its hinge");
            // the real AI: it approaches, guards, bashes, opens
            cero.TryWarpTo((Vector2)eco.transform.position + new Vector2(eco.Facing * 1.6f, .1f));
            seen.Clear();
            for (float end = Time.realtimeSinceStartup + 14f; Time.realtimeSinceStartup < end && !(seen.Contains("attack") && seen.Contains("exposed"));)
            {
                seen.Add(er.State);
                Sideline();
                Keep(cero, eco, 1.4f);
                yield return null;
            }
            timings.Append($" echo[{string.Join(",", seen)}] drift={er.MaxPlantedDrift:F3}");
            Assert.IsTrue(seen.Contains("windup") && seen.Contains("attack"), "the Eco winds up and bashes | " + string.Join(",", seen));
            yield return HurtAndDie(eco, "eco", new Vector2(-.1f, 1.05f), 1.6f);

            // 5 · Rastreador del Santuario: four planted legs, the jaws, the lunge
            cero.TryWarpTo(Site + new Vector2(-8f, .1f));
            yield return Hold(.4f);
            var cra = Spawn("a4_crawler", Site + new Vector2(-4f, 0f));   // clear of the ventricle lift's lever (x 732–736)
            yield return Hold(1f);
            var cr = RigOf(cra);
            AssertJointsClosed(cr, "crawler idle");
            Assert.AreEqual(4, cr.PlantedLegs, "four planted legs");
            Capture("rastreador_reposo", (Vector2)cra.transform.position + new Vector2(-.2f, .6f), 1.3f);
            int steps0 = cr.Footsteps;
            cero.TryWarpTo(Site + new Vector2(-8.6f, .1f));
            seen.Clear();
            float jawWide = 0f, jawLunge = 0f;
            bool walkShot = false, windShot = false, lungeShot = false, brakeShot = false;
            for (float end = Time.realtimeSinceStartup + 18f; Time.realtimeSinceStartup < end && !(seen.Contains("attack") && seen.Contains("recover"));)
            {
                seen.Add(cr.State);
                Vector2 v = (Vector2)cra.transform.position + new Vector2(-.2f, .6f);
                if (cr.State == "windup") jawWide = Mathf.Max(jawWide, -cr.BonePosture("Mandibula_Inferior"));
                if (cr.State == "attack") jawLunge = Mathf.Max(jawLunge, -cr.BonePosture("Mandibula_Inferior"));
                if (!walkShot && Mathf.Abs(cra.GetComponent<Rigidbody2D>().linearVelocity.x) > .8f && cr.State != "attack" && cr.Footsteps > steps0 + 1) { walkShot = true; Capture("rastreador_caminando", v, 1.3f); }
                if (!windShot && cr.State == "windup" && cr.StateTime > .25f) { windShot = true; Capture("rastreador_preparando_embestida", v, 1.3f); }
                if (!lungeShot && cr.State == "attack" && cr.StateTime > .08f) { lungeShot = true; Capture("rastreador_embistiendo", v, 1.4f); }
                if (!brakeShot && cr.State == "recover" && cr.StateTime > .05f) { brakeShot = true; Capture("rastreador_frenando", v, 1.3f); }
                // once it has walked a few steps, Cero stands within its lunge range (2.4 u) on the side it faces
                if (cr.Footsteps > steps0 + 4 && cr.State != "windup" && cr.State != "attack") Keep(cero, cra, 2.1f, 3.2f);
                yield return null;
            }
            timings.Append($" crawler[{string.Join(",", seen)}] steps={cr.Footsteps - steps0} jaw wind {jawWide:F0} lunge {jawLunge:F0} drift={cr.MaxPlantedDrift:F3} at {cr.MaxDriftAt}");
            Assert.IsTrue(seen.Contains("windup") && seen.Contains("attack"), "the Rastreador winds up and lunges | " + string.Join(",", seen));
            Assert.Greater(cr.Footsteps - steps0, 3, "its legs step as it walks (no sliding)");
            Assert.Less(cr.MaxPlantedDrift, .03f, "a planted foot does not skate | " + cr.MaxDriftAt);
            Assert.Greater(jawWide, 18f, "the maw opens wide in the wind-up");
            Assert.Greater(jawLunge, 18f, "and stays open through the lunge");
            yield return HurtAndDie(cra, "rastreador", new Vector2(-.2f, .6f), 1.3f);

            // 6 · Defensor del Santuario: the branches lag, the crouch, the leap, the landing
            cero.TryWarpTo(Site + new Vector2(-8f, .1f));
            yield return Hold(.4f);
            var def = Spawn("a4_defender", Site + new Vector2(-4f, 0f));   // clear of the ventricle lift's lever
            yield return Hold(1f);
            var dr = RigOf(def);
            AssertJointsClosed(dr, "defender idle");
            Assert.AreEqual(2, dr.PlantedLegs);
            Vector2 dv0 = (Vector2)def.transform.position + new Vector2(-.1f, 1.25f);
            Capture("defensor_reposo", dv0, 1.8f);
            float twigMin = 99f, twigMax = -99f, plateMin = 99f, plateMax = -99f, lagMax = 0f;
            // the branches on their own (a window longer than their slowest sway, the Defensor patrolling, Cero out of its senses)
            for (float end = Time.realtimeSinceStartup + 4f; Time.realtimeSinceStartup < end;)
            {
                float a = dr.BoneAngle("Rama_Secundaria"), b = dr.BoneAngle("Placa_Dorsal");
                twigMin = Mathf.Min(twigMin, a); twigMax = Mathf.Max(twigMax, a); plateMin = Mathf.Min(plateMin, b); plateMax = Mathf.Max(plateMax, b);
                lagMax = Mathf.Max(lagMax, dr.BranchLag);
                Sideline();
                yield return null;
            }
            cero.TryWarpTo(Site + new Vector2(-8.6f, .1f));
            int dSteps0 = dr.Footsteps;
            seen.Clear();
            bool prepShot = false, leapShot = false, landShot = false;
            for (float end = Time.realtimeSinceStartup + 18f; Time.realtimeSinceStartup < end && !(seen.Contains("attack") && seen.Contains("recover"));)
            {
                seen.Add(dr.State);
                Vector2 v = (Vector2)def.transform.position + new Vector2(-.1f, 1.25f);
                lagMax = Mathf.Max(lagMax, dr.BranchLag);
                Sideline();
                if (!prepShot && dr.State == "windup" && dr.StateTime > .2f) { prepShot = true; Capture("defensor_preparando_salto", v, 1.8f); }
                if (!leapShot && dr.State == "attack" && dr.StateTime > .06f) { leapShot = true; Capture("defensor_atacando", v + new Vector2(0f, .1f), 1.9f); }
                if (!landShot && dr.State == "recover" && dr.StateTime > .1f) { landShot = true; Capture("defensor_aterrizando", v, 1.8f); }
                if (dr.Footsteps > dSteps0 + 4 && dr.State != "windup" && dr.State != "attack") Keep(cero, def, 1.5f, 3.2f);
                yield return null;
            }
            timings.Append($" defender[{string.Join(",", seen)}] branch lag {lagMax:F1} twig {twigMax - twigMin:F1} plate {plateMax - plateMin:F1} drift={dr.MaxPlantedDrift:F3}");
            Assert.IsTrue(seen.Contains("windup") && seen.Contains("attack"), "the Defensor crouches and leaps (its real AI) | " + string.Join(",", seen));
            Assert.Greater(lagMax, 3f, "the branches lag behind the body's motion");
            Assert.Greater(twigMax - twigMin, 6f, "the far arm's twig moves");
            Assert.Greater(plateMax - plateMin, 4f, "the dorsal branches move");
            Assert.Less(dr.MaxPlantedDrift, .03f, "a planted foot does not skate | " + dr.MaxDriftAt);
            yield return HurtAndDie(def, "defensor", new Vector2(-.1f, 1.25f), 1.8f);

            // 7 · Errante del Santuario: fins and four tentacles, never in unison; the contraction and the dive
            cero.TryWarpTo(Site + new Vector2(-8f, .1f));
            yield return Hold(.4f);
            var dri = Spawn("a4_drifter", Site + new Vector2(-4f, 2f), 2.4f);   // its leash: zone + .4 u from home
            yield return Hold(1.2f);
            var fr = RigOf(dri);
            AssertJointsClosed(fr, "drifter idle");
            Capture("errante_flotando", (Vector2)dri.transform.position + new Vector2(0f, -.1f), 1.5f);
            var tips = new[] { "Tentaculo_A_Medio", "Tentaculo_B_Medio", "Tentaculo_A_Medio_Lejos", "Tentaculo_B_Medio_Lejos" };
            var series = new List<float>[4];
            var frameTimes = new List<float>();
            for (int i = 0; i < 4; i++) series[i] = new List<float>();
            float finMin = 99f, finMax = -99f;
            for (float end = Time.realtimeSinceStartup + 4f; Time.realtimeSinceStartup < end;)
            {
                // each tentacle's own curl: the middle segment's angle on its proximal one (the body's roll and the drag of
                // its motion act on the whole chain; the wave that runs down each tentacle is its own)
                for (int i = 0; i < 4; i++) series[i].Add(fr.BoneAngle(tips[i]) * (i < 2 ? 1f : -1f));
                frameTimes.Add(Time.deltaTime);
                float f = fr.BoneAngle("Aleta_Frontal");
                finMin = Mathf.Min(finMin, f); finMax = Mathf.Max(finMax, f);
                yield return null;
            }
            float worstCorr = -1f;
            // compared by their swing (frame-to-frame change of each tentacle's own curl): the slow drift the patrol gives
            // all four together is physical; swinging in unison is not
            var swing = new List<float>[4];
            for (int i = 0; i < 4; i++)
            {
                swing[i] = new List<float>();
                // angular speed (a long batch frame moves every spring at once: per second, not per frame)
                for (int k = 1; k < series[i].Count; k++) swing[i].Add((series[i][k] - series[i][k - 1]) / Mathf.Max(1e-3f, frameTimes[k]));
            }
            for (int i = 0; i < 4; i++)
                for (int j = i + 1; j < 4; j++)
                    worstCorr = Mathf.Max(worstCorr, Correlation(swing[i], swing[j]));
            Assert.Greater(finMax - finMin, 8f, "the fins beat");
            Assert.Less(worstCorr, .9f, "the four tentacles never swing in unison | " + worstCorr);
            // within its territory: the Parásito family engages only a target within zone + .4 u of its home (it patrols up
            // to 2.4 u around it, so the spot is taken from the home, not from where the patrol happens to have it)
            cero.TryWarpTo(dri.Home + new Vector2(-1.2f, -1.9f));
            Debug.Log($"[EnemyRigA4] drifter home {dri.Home} at {(Vector2)dri.transform.position}, cero {(Vector2)cero.transform.position}");
            seen.Clear();
            bool contractShot = false, diveShot = false;
            Vector2 home = dri.Home;
            for (float end = Time.realtimeSinceStartup + 16f; Time.realtimeSinceStartup < end && !(seen.Contains("attack") && (seen.Contains("recover") || seen.Contains("return")));)
            {
                seen.Add(fr.State);
                Sideline();
                Vector2 v = (Vector2)dri.transform.position + new Vector2(0f, -.1f);
                if (!contractShot && fr.State == "windup" && fr.StateTime > .15f) { contractShot = true; Capture("errante_contraccion", v, 1.5f); }
                if (!diveShot && fr.State == "attack" && fr.StateTime > .08f) { diveShot = true; Capture("errante_picado", v, 1.6f); }
                yield return null;
            }
            timings.Append($" drifter[{string.Join(",", seen)}] tentacle corr {worstCorr:F2}");
            Assert.IsTrue(seen.Contains("windup") && seen.Contains("attack"), "the Errante contracts and dives | " + string.Join(",", seen));
            Assert.AreEqual(home, dri.Home, "its patrol zone is the same");
            yield return HurtAndDie(dri, "errante", new Vector2(0f, -.1f), 1.5f);

            // 8–9 · Brote Infeccioso: rooted; the stem gathers, the bulb charges, membranes open, the mouth fires the spore
            cero.TryWarpTo(Site + new Vector2(-9f, .1f));
            yield return Hold(.4f);
            var bro = Spawn("a4_sprout", Site + new Vector2(1.5f, 0f), 1f);
            yield return Hold(1.2f);
            var br = RigOf(bro);
            AssertJointsClosed(br, "sprout idle");
            Vector2 bv = (Vector2)bro.transform.position + new Vector2(-.2f, .95f);
            Capture("brote_reposo", bv, 1.3f);
            Vector3 base0 = br.BoneTransform("Base_Enraizada").position;
            cero.TryWarpTo((Vector2)bro.transform.position + new Vector2(-4.6f, .1f));
            cero.FaceDirection(1);
            int shots0 = br.ShotsShown;
            float chargeMax = 0f, openMax = 0f, contractMax = 0f, baseMove = 0f;
            bool chargeShot = false, fireShot = false, recoverShot = false, sporeSeen = false;
            for (float end = Time.realtimeSinceStartup + 16f; Time.realtimeSinceStartup < end && !(br.ShotsShown > shots0 && recoverShot);)
            {
                chargeMax = Mathf.Max(chargeMax, br.Charge); openMax = Mathf.Max(openMax, br.Openness); contractMax = Mathf.Max(contractMax, br.Contraction);
                baseMove = Mathf.Max(baseMove, Vector3.Distance(base0, br.BoneTransform("Base_Enraizada").position));
                if (!chargeShot && br.State == "windup" && br.Charge > .7f && br.Openness < .5f) { chargeShot = true; Capture("brote_cargando", bv, 1.3f); }
                if (!fireShot && br.ShotsShown > shots0)
                {
                    fireShot = true;
                    sporeSeen = GameObject.Find("Spore Wisp - hostile spore") != null;
                    Assert.IsTrue(br.IsShown("Saco_Carga_Abierto"), "the mouth is open at the shot");
                    Capture("brote_disparando", bv, 1.3f);
                }
                if (fireShot && !recoverShot && br.State == "recover" && br.StateTime > .25f) { recoverShot = true; Capture("brote_recuperandose", bv, 1.3f); }
                yield return null;
            }
            timings.Append($" sprout: shots {br.ShotsShown - shots0} charge {chargeMax:F2} open {openMax:F2} contract {contractMax:F2} mouth@shot {br.MouthAtShot:F2} muzzle err {br.MuzzleError:F2} base {baseMove:F3}");
            Assert.Greater(br.ShotsShown, shots0, "it fires (its own AI)");
            Assert.IsTrue(sporeSeen, "the real spore leaves at the shot");
            Assert.Greater(chargeMax, .9f, "the bulb charges");
            Assert.Greater(contractMax, .5f, "the stem gathers first");
            Assert.Greater(br.MouthAtShot, .85f, "the mouth is open when the spore leaves");
            Assert.IsTrue(br.MuzzleError >= 0f && br.MuzzleError < .3f, "the spore leaves by the mouth | " + br.MuzzleError);
            Assert.Less(baseMove, .005f, "the rooted base never moves");
            cero.TryWarpTo(Site + new Vector2(-9f, .1f));
            yield return Hold(.4f);
            yield return HurtAndDie(bro, "brote", new Vector2(-.2f, .95f), 1.3f);
            Debug.Log(timings.ToString());
            yield return new ExitPlayMode();
        }

        private static float Correlation(List<float> a, List<float> b)
        {
            int n = Mathf.Min(a.Count, b.Count);
            if (n < 3) return 1f;
            double ma = 0, mb = 0;
            for (int i = 0; i < n; i++) { ma += Mathf.DeltaAngle(0f, a[i]); mb += Mathf.DeltaAngle(0f, b[i]); }
            ma /= n; mb /= n;
            double sab = 0, saa = 0, sbb = 0;
            for (int i = 0; i < n; i++)
            {
                double da = Mathf.DeltaAngle(0f, a[i]) - ma, db = Mathf.DeltaAngle(0f, b[i]) - mb;
                sab += da * db; saa += da * da; sbb += db * db;
            }
            return saa < 1e-6 || sbb < 1e-6 ? 1f : Mathf.Abs((float)(sab / System.Math.Sqrt(saa * sbb)));
        }

        // ================================================================== real speed, several on screen, the cost
        [UnityTest, Timeout(480000)]
        public IEnumerator Act4Enemies_RealTimeAndCost()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssEnemyRigA4b_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadAct4();
            var cero = director.Cero;
            ClearAround(Site, 26f);
            // all on the free stretch of IV03, clear of the ventricle lift's lever (x 732–736)
            foreach (var (profile, offset, cero0, name, size, keep) in new[]
                     {
                         ("a4_sprout", new Vector2(-4f, 0f), -4.6f, "brote", 1.4f, 0f),
                         ("a4_echo", new Vector2(-4f, 0f), -1.6f, "eco", 1.7f, 1.4f),
                         ("a4_crawler", new Vector2(-4f, 0f), -5f, "rastreador", 1.4f, 2.1f),
                         ("a4_defender", new Vector2(-4f, 0f), -5f, "defensor", 1.9f, 1.5f),
                         ("a4_drifter", new Vector2(-4f, 2f), -1.2f, "errante", 1.7f, 0f),
                     })
            {
                // the enemy appears first, then Cero walks into its senses (as in play: it never spawns on top of him)
                cero.TryWarpTo(Site + new Vector2(-14f, .1f));
                yield return Hold(.3f);
                var e = Spawn(profile, Site + offset, profile == "a4_drifter" ? 2.4f : 3f);
                yield return Hold(.6f);
                cero.TryWarpTo((Vector2)e.transform.position + new Vector2(cero0, profile == "a4_drifter" ? -1.9f : .1f));
                var rig = RigOf(e);
                Assert.NotNull(rig, name + " articulated");
                int frame = 0, attacks = 0;
                string prev = rig.State;
                float t0 = Time.realtimeSinceStartup;
                float stop = float.MaxValue;
                for (float next = Time.realtimeSinceStartup, end = next + 22f; Time.realtimeSinceStartup < end && Time.realtimeSinceStartup < stop;)
                {
                    bool attacked = rig.State == "attack" && prev != "attack" || prev == "windup" && rig.State == "recover";
                    if (attacked) attacks++;
                    if (stop == float.MaxValue && attacks > 0) stop = Time.realtimeSinceStartup + 1.2f;
                    if (keep > 0f && Time.realtimeSinceStartup > t0 + 2f && rig.State != "windup" && rig.State != "attack") Keep(cero, e, keep, 3.2f);
                    prev = rig.State;
                    Sideline();
                    if (Time.realtimeSinceStartup >= next)
                    {
                        next = Time.realtimeSinceStartup + .1f;
                        Vector2 at = (Vector2)e.transform.position + new Vector2(-.4f, profile == "a4_drifter" ? -.1f : size * .6f);
                        Capture($"rt_{name}_{frame++:00}_{rig.State}", at, size);
                    }
                    yield return null;
                }
                Assert.Greater(attacks, 0, name + " attacked at real speed");
                Object.Destroy(e.gameObject);
                yield return Hold(.3f);
            }

            // several on screen
            cero.TryWarpTo(Site + new Vector2(-10f, .1f));
            yield return Hold(.3f);
            var group = new List<WaveEnemy2D>
            {
                Spawn("a4_echo", Site + new Vector2(-4.2f, 0f)), Spawn("a4_crawler", Site + new Vector2(-1.4f, 0f)),
                Spawn("a4_defender", Site + new Vector2(1.2f, 0f)), Spawn("a4_sprout", Site + new Vector2(5.4f, 0f), 1f),
                Spawn("a4_drifter", Site + new Vector2(3.2f, 2.8f), 2.4f),
            };
            yield return Hold(1.2f);
            Capture("varios_en_pantalla", Site + new Vector2(.4f, 1.5f), 4f);
            cero.TryWarpTo(Site + new Vector2(-6.5f, .1f));
            yield return Hold(1.4f);
            Capture("varios_en_pantalla_combate", Site + new Vector2(.4f, 1.5f), 4f);

            // the cost: every Act IV rig ticked; no garbage per frame
            var rigs = new List<EnemyRig2D>();
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
                if (RigOf(e) is EnemyRig2D r && r.RigId.StartsWith("a4_")) rigs.Add(r);
            for (int i = 0; i < 20; i++) foreach (var r in rigs) r.Tick(1f / 60f, "chase", false);
            long gc0 = System.GC.GetAllocatedBytesForCurrentThread();
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 300; i++) foreach (var r in rigs) r.Tick(1f / 60f, i % 120 < 60 ? "chase" : "windup", false);
            sw.Stop();
            long gc1 = System.GC.GetAllocatedBytesForCurrentThread();
            float ms = (float)sw.Elapsed.TotalMilliseconds / 300f;
            int pieces = 0;
            foreach (var r in rigs) pieces += r.PieceCount;
            float sum = 0f, worst = 0f;
            int frames = 0;
            for (float end = Time.realtimeSinceStartup + 2f; Time.realtimeSinceStartup < end;)
            {
                yield return null;
                sum += Time.unscaledDeltaTime; worst = Mathf.Max(worst, Time.unscaledDeltaTime); frames++;
            }
            Debug.Log($"[EnemyRigA4] {rigs.Count} Act IV rigs ({pieces} pieces): {ms:F3} ms per frame for all, {(gc1 - gc0) / 300f:F1} B/frame; " +
                      $"with the group on screen {sum / Mathf.Max(1, frames) * 1000f:F1} ms avg, {worst * 1000f:F1} ms worst (editor, batch)");
            Assert.Less(ms, 1.5f, "the Act IV rigs cost little");
            Assert.Less((gc1 - gc0) / 300f, 64f, "no garbage per frame from the rigs");
            foreach (var e in group) if (e != null) Object.Destroy(e.gameObject);
            yield return new ExitPlayMode();
        }
    }
}
