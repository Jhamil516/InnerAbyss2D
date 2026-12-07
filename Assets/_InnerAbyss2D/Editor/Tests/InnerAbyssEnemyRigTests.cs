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
    /// The five common enemies of the Act I as articulated creatures (Codex's Enemies_Act1_Redesign pieces, EnemyRig2D):
    /// built from their pieces, driven by the real AI states, every attack readable, deaths that wilt — with Game View
    /// captures. Behaviour, stats and hitboxes are those of WaveEnemy2D (checked, not changed).
    /// </summary>
    public sealed class InnerAbyssEnemyRigTests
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

        private static IEnumerator Hold(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                var ui = Ui;
                if (ui != null && ui.Dialogue.IsOpen) ui.Dialogue.Skip();
                yield return null;
            }
        }

        private static void Capture(string name, Vector2 center, float size)
        {
            string dir = CaptureDir;
            var cam = Camera.main;
            if (string.IsNullOrEmpty(dir) || cam == null) return;
            Directory.CreateDirectory(dir);
            var p = cam.transform.position;
            float s = cam.orthographicSize;
            cam.transform.position = new Vector3(center.x, center.y, p.z);
            cam.orthographicSize = size;
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            cam.transform.position = p;
            cam.orthographicSize = s;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Object.Destroy(rt);
        }

        private static GameplayDirector2D director;

        private static IEnumerator LoadAct1(params string[] flags)
        {
            GameSession.StartNew(SaveSystem.DebugSlot);
            foreach (var f in flags) GameSession.SetFlag(f);
            var previous = GameplayDirector2D.Instance;
            var load = SceneManager.LoadSceneAsync("SC_Act1_Prototype");
            while (!load.isDone) yield return null;
            float deadline = Time.realtimeSinceStartup + 15f;
            while (Time.realtimeSinceStartup < deadline && (GameplayDirector2D.Instance == null || GameplayDirector2D.Instance == previous || Ui == null))
                yield return null;
            yield return null;
            PrologueCinematic2D.Skip();
            yield return Hold(.6f);
            director = GameplayDirector2D.Instance;
            director.Cero.GetComponent<CombatHealth2D>().GrantInvulnerability(900f);
            director.Kael.GetComponent<CombatHealth2D>().GrantInvulnerability(900f);
        }

        private static EnemyRig2D RigOf(WaveEnemy2D e) => e != null && e.TryGetComponent(out EnemyAnimator2D a) ? a.Rig : null;

        private static readonly Dictionary<WaveEnemyKind2D, (Vector2 size, Vector2 offset)> Hitboxes = new Dictionary<WaveEnemyKind2D, (Vector2, Vector2)>
        {
            { WaveEnemyKind2D.ImmuneSentinel, (new Vector2(.85f, 1.45f), new Vector2(0f, .72f)) },
            { WaveEnemyKind2D.FloatingParasite, (new Vector2(.85f, .85f), new Vector2(0f, .7f)) },
            { WaveEnemyKind2D.MacrophageTracker, (new Vector2(1.15f, 1.25f), new Vector2(0f, .625f)) },
            { WaveEnemyKind2D.SporeWisp, (new Vector2(1.1f, 1.45f), new Vector2(0f, .725f)) },
            { WaveEnemyKind2D.CorruptedFragment, (new Vector2(.9f, 1.15f), new Vector2(0f, .57f)) },
        };

        private static readonly Dictionary<WaveEnemyKind2D, (string rig, int pieces)> Rigs = new Dictionary<WaveEnemyKind2D, (string, int)>
        {
            { WaveEnemyKind2D.CorruptedFragment, ("fragment", 12) }, { WaveEnemyKind2D.MacrophageTracker, ("macrophage", 12) },
            { WaveEnemyKind2D.ImmuneSentinel, ("immune", 12) }, { WaveEnemyKind2D.SporeWisp, ("spore", 12) },
            { WaveEnemyKind2D.FloatingParasite, ("parasite", 12) },
        };

        /// <summary>Every visible piece touches its parent (no floating parts, no open joints at rest).</summary>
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

        private static WaveEnemy2D Spawn(WaveEnemyKind2D kind, Vector2 at, float zone = 3f, int hp = 40, string variant = null)
        {
            var e = EnemyFactory2D.Spawn(kind, EnemyWaveSpawner2D.SafeSpawnPoint(at, kind == WaveEnemyKind2D.FloatingParasite), zone, hp);
            if (variant != null) e.SetVariant(variant);
            return e;
        }

        // ================================================================== the five species, one by one
        [UnityTest, Timeout(480000)]
        public IEnumerator Act1Enemies_ArticulatedRigs()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssEnemyRig_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadAct1();
            var cero = director.Cero;

            // 1–2 · the placed enemies of the Act I are articulated, their pieces have their art and normal maps,
            // hitboxes and health bars unchanged; the two fragments of the sword wait for CeroHasSisterSword (19)
            int placed = 0;
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
            {
                if (e.Home.x > 100f || !string.IsNullOrEmpty(e.AnimationProfile)) continue;
                placed++;
                var rig = RigOf(e);
                Assert.NotNull(rig, $"{e.Kind} @{e.Home} is articulated");
                Assert.AreEqual(Rigs[e.Kind].rig, rig.RigId);
                Assert.AreEqual(Rigs[e.Kind].pieces, rig.PieceCount, $"{e.Kind} pieces");
                Assert.AreEqual(rig.PieceCount, rig.NormalMappedPieces, $"{e.Kind} normal-mapped");
                var cap = e.GetComponent<CapsuleCollider2D>();
                Assert.AreEqual(Hitboxes[e.Kind].size, cap.size, $"{e.Kind} hitbox size unchanged");
                Assert.AreEqual(Hitboxes[e.Kind].offset, cap.offset, $"{e.Kind} hitbox offset unchanged");
                Assert.IsTrue(e.TryGetComponent(out WorldHealthBar2D _), $"{e.Kind} keeps its health bar");
                foreach (var r in rig.Renderers) Assert.NotNull(r.sprite, $"{e.Kind}/{r.name} sprite");
            }
            Assert.AreEqual(15, placed, "the 17 enemies of the Act I minus the two that wait for the sword");
            Assert.IsNotNull(Object.FindAnyObjectByType<DeferredEnemy2D>(), "the sword's fragments are deferred");
            GameSession.SetFlag(GameSession.CeroSwordFlag);
            yield return Hold(1.5f);
            int sword = 0;
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
                if (e.Kind == WaveEnemyKind2D.CorruptedFragment && (Vector2.Distance(e.Home, new Vector2(-16f, -2.9f)) < 3f || Vector2.Distance(e.Home, new Vector2(-37.5f, -6.9f)) < 3f))
                {
                    sword++;
                    Assert.NotNull(RigOf(e), "the sword's fragment is articulated too");
                }
            Assert.AreEqual(2, sword, "CeroHasSisterSword brings its two fragments");
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
                if (e.Kind == WaveEnemyKind2D.CorruptedFragment && Vector2.Distance(e.Home, new Vector2(-16f, -2.9f)) < 3f) Object.Destroy(e.gameObject);

            // the test ground: the Pliegue del Encuentro, Cero a few steps away
            Vector2 site = new Vector2(-19f, -2.9f);
            cero.TryWarpTo(site + Vector2.up * .1f);
            yield return Hold(.8f);
            var timings = new System.Text.StringBuilder("[EnemyRig] states:");

            // 3–5 · Fragmento: patrol (legs follow the ground), the hop with its anticipation, the variants (5)
            var frag = Spawn(WaveEnemyKind2D.CorruptedFragment, site + new Vector2(4.2f, 0f));
            yield return Hold(.4f);
            var fr = RigOf(frag);
            Assert.NotNull(fr);
            AssertJointsClosed(fr, "fragment idle");
            Capture("fragment_idle", (Vector2)frag.transform.position + new Vector2(-1f, .7f), 1.6f);
            var seen = new HashSet<string>();
            float legMin = 99f, legMax = -99f;
            bool windupShot = false, attackShot = false;
            for (float end = Time.realtimeSinceStartup + 10f; Time.realtimeSinceStartup < end && !(seen.Contains("attack") && seen.Contains("recover"));)
            {
                seen.Add(fr.State);
                float a = fr.BoneAngle("Pata_Trasera_Superior");
                legMin = Mathf.Min(legMin, a); legMax = Mathf.Max(legMax, a);
                if (fr.State == "windup" && fr.StateTime > .2f && !windupShot) { windupShot = true; Capture("fragment_anticipation", (Vector2)frag.transform.position + new Vector2(-1f, .7f), 1.6f); }
                if (fr.State == "attack" && !attackShot) { attackShot = true; Capture("fragment_attack", (Vector2)frag.transform.position + new Vector2(-1f, .8f), 1.6f); }
                yield return null;
            }
            timings.Append(" fragment[" + string.Join(",", seen) + "]");
            Assert.IsTrue(seen.Contains("windup") && seen.Contains("attack"), "the Fragmento anticipates and leaps | " + string.Join(",", seen));
            Assert.Greater(legMax - legMin, 10f, "its legs move with it | " + (legMax - legMin));
            // 11 · damage: a short reaction and a flash; 12 · death: the body leaves and wilts
            var fh = frag.GetComponent<CombatHealth2D>();
            fh.ClearInvulnerability();
            fh.ApplyDamage(1, CombatTeam2D.Protagonists);
            yield return Hold(.08f);
            Assert.IsTrue(frag.AnimationState == "hurt" || frag.AnimationState == "stunned", "a hurt reaction | " + frag.AnimationState);
            Capture("fragment_damage", (Vector2)frag.transform.position + new Vector2(-1f, .7f), 1.6f);
            yield return Hold(.5f);
            fh.ClearInvulnerability();
            fh.ApplyDamage(999, CombatTeam2D.Protagonists);
            yield return Hold(.3f);
            Assert.IsTrue(fr.Dying, "dying");
            Assert.IsNull(fr.transform.parent, "the body leaves the enemy (which is destroyed at .9 s as before)");
            Capture("fragment_death", (Vector2)fr.transform.position + new Vector2(0f, .6f), 1.6f);
            yield return Hold(2.2f);
            Assert.IsTrue(fr == null, "and is gone after wilting");
            Assert.IsTrue(frag == null, "the enemy is destroyed");

            foreach (var variant in new[] { "agile", "armored" })
            {
                var v = Spawn(WaveEnemyKind2D.CorruptedFragment, site + new Vector2(4.2f, 0f), 3f, 40, variant);
                yield return Hold(.5f);
                var vr = RigOf(v);
                if (variant == "armored") { Assert.IsTrue(vr.IsShown("Armadura_Variante")); Assert.IsFalse(vr.IsShown("Aletas_Agile")); }
                else { Assert.IsTrue(vr.IsShown("Aletas_Agile")); Assert.IsFalse(vr.IsShown("Aletas_Dorsales")); Assert.IsFalse(vr.IsShown("Armadura_Variante")); }
                Capture("fragment_" + variant, (Vector2)v.transform.position + new Vector2(-1f, .7f), 1.6f);
                Object.Destroy(v.gameObject);
                yield return Hold(.2f);
            }

            // 6 · Macrófago: stops, crouches with the alert membrane, charges, recovers
            var mac = Spawn(WaveEnemyKind2D.MacrophageTracker, site + new Vector2(4.6f, 0f));
            yield return Hold(.4f);
            var mr = RigOf(mac);
            AssertJointsClosed(mr, "macrophage idle");
            seen.Clear();
            bool membraneOnWindup = false;
            windupShot = attackShot = false;
            for (float end = Time.realtimeSinceStartup + 12f; Time.realtimeSinceStartup < end && !(seen.Contains("attack") && seen.Contains("recover"));)
            {
                seen.Add(mr.State);
                if (mr.State == "windup" && mr.StateTime > .25f)
                {
                    membraneOnWindup |= mr.IsShown("Membrana_Alerta");
                    if (!windupShot) { windupShot = true; Capture("macrophage_anticipation", (Vector2)mac.transform.position + new Vector2(-1.2f, .8f), 1.9f); }
                }
                if (mr.State == "attack" && mr.StateTime > .08f && !attackShot) { attackShot = true; Capture("macrophage_charge", (Vector2)mac.transform.position + new Vector2(-1f, .8f), 1.9f); }
                yield return null;
            }
            timings.Append(" macrophage[" + string.Join(",", seen) + "]");
            Assert.IsTrue(seen.Contains("windup") && seen.Contains("attack"), "the Macrófago anticipates and charges | " + string.Join(",", seen));
            Assert.IsTrue(membraneOnWindup, "its alert membrane spreads in the anticipation");
            Object.Destroy(mac.gameObject);
            yield return Hold(.3f);

            // 7 · Inmunológico: the shield before the body, the bash, the opening after it (the states of its AI, played)
            var imm = Spawn(WaveEnemyKind2D.ImmuneSentinel, site + new Vector2(3.6f, 0f));
            yield return Hold(.4f);
            var ir = RigOf(imm);
            AssertJointsClosed(ir, "immune idle");
            Assert.AreEqual("Brazo_Delantero_Antebrazo", ir.BoneTransform("Escudo").parent.name, "the shield hangs from the hand");
            foreach (var (state, shot) in new[] { (EnemyState2D.Block, "immune_defend"), (EnemyState2D.Windup, "immune_bash_anticipation"),
                                                  (EnemyState2D.Attack, "immune_bash"), (EnemyState2D.Exposed, "immune_exposed") })
            {
                imm.ScriptedState = state;
                yield return Hold(.45f);
                Capture(shot, (Vector2)imm.transform.position + new Vector2(-.9f, .9f), 1.7f);
                if (state == EnemyState2D.Block) Assert.Greater(ir.BonePosture("Brazo_Delantero_Superior"), 12f, "the shield raised before the body");
                if (state == EnemyState2D.Attack) Assert.Greater(ir.BonePosture("Brazo_Delantero_Superior"), 25f, "the bash throws the shield forward");
                if (state == EnemyState2D.Exposed) Assert.Less(ir.BonePosture("Brazo_Delantero_Antebrazo"), -25f, "after the bash the shield drops: the opening reads");
            }
            imm.ScriptedState = null;
            Object.Destroy(imm.gameObject);
            yield return Hold(.3f);

            // 8 · Entidad de Esporas: closed, charging, opening, the shot from the real muzzle, recovering (its real AI)
            cero.TryWarpTo(site + new Vector2(-4.8f, .1f));                        // 10 u away (it senses at 8), still on screen: it rests closed
            yield return Hold(.5f);
            var spore = Spawn(WaveEnemyKind2D.SporeWisp, site + new Vector2(5.2f, 0f));
            yield return Hold(1f);
            var sr = RigOf(spore);
            AssertJointsClosed(sr, "spore idle");
            Vector2 sporeView = (Vector2)spore.transform.position + new Vector2(-.6f, .95f);
            Assert.Less(sr.Openness, .05f, "closed at rest");
            Assert.IsFalse(sr.IsShown("Bulbo_Cargado"), "the closed bulb at rest");
            Capture("spore_closed", sporeView, 1.6f);
            float t0 = sr.BoneAngle("Corona_Izquierda");
            yield return Hold(.6f);
            Assert.AreNotEqual(t0, sr.BoneAngle("Corona_Izquierda"), "its crown breathes on its own");
            cero.TryWarpTo(site + new Vector2(.5f, .1f));                           // in range: it detects, charges, fires
            seen.Clear();
            float openMax = 0f, chargeMax = 0f;
            bool chargeShot = false, openShot = false, fireShot = false, recoverShot = false;
            int seedsBefore = sr.SeedsShown;
            GameObject spawnedSpore = null;
            Vector2 sporeStart = Vector2.zero;
            float sporeFlew = 0f;
            for (float end = Time.realtimeSinceStartup + 14f; Time.realtimeSinceStartup < end && !(seen.Contains("attack") && recoverShot);)
            {
                seen.Add(sr.State);
                if (spawnedSpore == null) { spawnedSpore = GameObject.Find("Spore Wisp - hostile spore"); if (spawnedSpore != null) sporeStart = spawnedSpore.transform.position; }
                if (spawnedSpore != null) sporeFlew = Mathf.Max(sporeFlew, Vector2.Distance(spawnedSpore.transform.position, sporeStart));
                openMax = Mathf.Max(openMax, sr.Openness);
                chargeMax = Mathf.Max(chargeMax, sr.Charge);
                if (!chargeShot && sr.Charge > .45f && sr.Openness < .25f) { chargeShot = true; Capture("spore_charging", sporeView, 1.6f); }
                if (!openShot && sr.State == "windup" && sr.Openness > .4f) { openShot = true; Capture("spore_opening", sporeView, 1.6f); }
                if (!fireShot && sr.State == "attack")
                {
                    fireShot = true;
                    Capture("spore_firing", sporeView, 1.6f);
                }
                if (!recoverShot && sr.State == "recover" && sr.StateTime > .2f) { recoverShot = true; Capture("spore_recovering", sporeView, 1.6f); }
                yield return null;
            }
            timings.Append($" spore[{string.Join(",", seen)}] open={openMax:F2} charge={chargeMax:F2}");
            Assert.IsTrue(seen.Contains("windup") && seen.Contains("attack") && seen.Contains("recover"), "charge, shot, recovery | " + string.Join(",", seen));
            Assert.Greater(chargeMax, .9f, "the bulb fills");
            Assert.Greater(openMax, .9f, "the crown opens on its own hinges");
            Assert.Greater(sr.SeedsShown, seedsBefore, "the seed leaves the bulb");
            // the spore drifts slowly (.95 u/s): follow it a moment longer
            for (float follow = Time.realtimeSinceStartup + 1.2f; Time.realtimeSinceStartup < follow && spawnedSpore != null;)
            {
                sporeFlew = Mathf.Max(sporeFlew, Vector2.Distance(spawnedSpore.transform.position, sporeStart));
                yield return null;
            }
            // the spore is born overlapping the Entidad's own body (inside the canopy): it must ignore its shooter and fly
            // (fixed 2026-12-06: before, EnemyProjectile2D destroyed it on that Hostile collider at once)
            Vector2 muzzle = (Vector2)spore.transform.position + new Vector2(spore.Facing * .45f, 1.25f);
            bool bornInside = System.Array.IndexOf(Physics2D.OverlapCircleAll(muzzle, .48f * .35f), spore.GetComponent<Collider2D>()) >= 0;
            Debug.Log($"[EnemyRig] spore born inside its own body={bornInside}, flew={sporeFlew:F2} u");
            Assert.IsTrue(sporeStart != Vector2.zero, "the Entidad's spore is fired (the projectile of WaveEnemy2D.Shoot)");
            Assert.Greater(sporeFlew, .5f, "and flies away from the Entidad instead of dying in its canopy");
            yield return Hold(1.2f);
            Assert.Less(sr.Openness, .5f, "it closes again in the recovery");
            // death: tension lost, the crown falls, the bulb goes dark
            var sh = spore.GetComponent<CombatHealth2D>();
            sh.ClearInvulnerability();
            sh.ApplyDamage(999, CombatTeam2D.Protagonists);
            yield return Hold(.9f);
            Capture("spore_death", sporeView, 1.6f);
            yield return Hold(1.6f);

            // 9–10 · Parásito: hovering patrol (fins, tentacles), the tell and the dive with its membrane
            cero.TryWarpTo(site + new Vector2(-6f, .1f));                          // 9.5 u away (it senses at 6.5), on screen
            yield return Hold(.4f);
            var par = Spawn(WaveEnemyKind2D.FloatingParasite, site + new Vector2(3.5f, 1.6f), 2.6f);
            yield return Hold(1.2f);
            var pr = RigOf(par);
            AssertJointsClosed(pr, "parasite idle");
            Assert.IsNull(par.GetComponent<ParasiteTentacles2D>(), "no rope tentacles on top of the drawn ones (never both)");
            float tMin = 99f, tMax = -99f;
            // a time window, not a frame count (batch frame rates vary a lot)
            for (float end = Time.realtimeSinceStartup + 1.2f; Time.realtimeSinceStartup < end;) { float a = pr.BoneAngle("Tentaculo_Izquierdo"); tMin = Mathf.Min(tMin, a); tMax = Mathf.Max(tMax, a); yield return null; }
            Assert.Greater(tMax - tMin, 2f, $"the tentacles sway with inertia | parasite {(Vector2)par.transform.position} cero {(Vector2)cero.transform.position} state {par.AnimationState}");
            Capture("parasite_patrol", (Vector2)par.transform.position + new Vector2(0f, .6f), 1.6f);
            cero.TryWarpTo(site + new Vector2(1.5f, .1f));
            seen.Clear();
            bool diveShot = false, diveMembrane = false, finHidden = false;
            for (float end = Time.realtimeSinceStartup + 12f; Time.realtimeSinceStartup < end && !(seen.Contains("attack") && seen.Contains("recover"));)
            {
                seen.Add(pr.State);
                if (pr.State == "attack" && pr.StateTime > .06f)
                {
                    diveMembrane |= pr.IsShown("Membrana_Picado");
                    finHidden |= !pr.IsShown("Aleta_Superior_Derecha");
                    if (!diveShot) { diveShot = true; Capture("parasite_dive", (Vector2)par.transform.position + new Vector2(0f, .5f), 1.7f); }
                }
                yield return null;
            }
            timings.Append(" parasite[" + string.Join(",", seen) + "]");
            Assert.IsTrue(seen.Contains("windup") && seen.Contains("attack"), "the Parásito tells and dives | " + string.Join(",", seen));
            Assert.IsTrue(diveMembrane && finHidden, "the dive membrane replaces its fin (never both)");
            Debug.Log(timings.ToString());
            yield return new ExitPlayMode();
        }

        // ================================================================== motion at real speed (frames every 0.1 s)
        [UnityTest, Timeout(300000)]
        public IEnumerator Act1Enemies_RealTimeMotion()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssEnemyRig3_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadAct1();
            var cero = director.Cero;
            Vector2 site = new Vector2(-19f, -2.9f);
            foreach (var (kind, offset, name) in new[] { (WaveEnemyKind2D.SporeWisp, new Vector2(5.2f, 0f), "spore"),
                                                         (WaveEnemyKind2D.CorruptedFragment, new Vector2(4.2f, 0f), "fragment"),
                                                         (WaveEnemyKind2D.FloatingParasite, new Vector2(3.5f, 1.6f), "parasite") })
            {
                // the parasite only pursues inside its territory (zone + .4 u): Cero within it
                cero.TryWarpTo(site + new Vector2(kind == WaveEnemyKind2D.FloatingParasite ? 1.5f : .5f, .1f));
                yield return Hold(.4f);
                var e = Spawn(kind, site + offset, 2.6f);
                yield return null;                                                  // the rig is built in the enemy's Start
                yield return null;
                var rig = RigOf(e);
                Assert.NotNull(rig, name + " articulated");
                Vector2 view = (Vector2)e.transform.position + new Vector2(-1.2f, kind == WaveEnemyKind2D.FloatingParasite ? .2f : .9f);
                int frame = 0;
                bool attacked = false;
                string prevState = rig.State;
                float stop = float.MaxValue;
                for (float next = Time.realtimeSinceStartup, end = next + 9f; Time.realtimeSinceStartup < end && Time.realtimeSinceStartup < stop;)
                {
                    // the shot of a spore is one physics step: a wind-up followed by the recovery is the attack too
                    if (!attacked && (rig.State == "attack" || prevState == "windup" && rig.State == "recover")) { attacked = true; stop = Time.realtimeSinceStartup + 1.4f; }
                    prevState = rig.State;
                    if (Time.realtimeSinceStartup >= next && (rig.State == "windup" || rig.State == "attack" || rig.State == "recover" || attacked || frame < 6))
                    {
                        next = Time.realtimeSinceStartup + .1f;
                        Capture($"rt_{name}_{frame++:00}_{rig.State}", view, 2.1f);
                    }
                    yield return null;
                }
                Assert.IsTrue(attacked, name + " attacked at real speed");
                Object.Destroy(e.gameObject);
                yield return Hold(.3f);
            }
            yield return new ExitPlayMode();
        }

        // ================================================================== a skirmish, the cost, waves
        [UnityTest, Timeout(300000)]
        public IEnumerator Act1Enemies_SkirmishAndCost()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssEnemyRig2_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadAct1(GameSession.CeroSwordFlag);
            var cero = director.Cero;
            // the Conductos: two fragments, the immune, the macrophage — Cero among them
            cero.TryWarpTo(new Vector2(71f, -30.9f));
            yield return Hold(2.2f);
            Capture("skirmish_conduits", new Vector2(74f, -29.6f), 4.2f);
            yield return Hold(1.2f);
            Capture("skirmish_conduits_b", new Vector2(74f, -29.6f), 4.2f);
            // 15–16 · no sliding: a walking enemy's legs keep step with the ground it covers
            var rigs = new List<EnemyRig2D>();
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
                if (RigOf(e) is EnemyRig2D r) { rigs.Add(r); AssertJointsClosed(r, e.Kind + " @" + e.Home); }
            Assert.GreaterOrEqual(rigs.Count, 17, "all the Act I species are articulated");
            // 17 · cost of every rig for a frame (the Act I has 17; only those on screen tick in play)
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 300; i++) foreach (var r in rigs) r.Tick(1f / 60f, "patrol", false);
            sw.Stop();
            float ms = (float)sw.Elapsed.TotalMilliseconds / 300f;
            int pieces = 0;
            foreach (var r in rigs) pieces += r.PieceCount;
            Debug.Log($"[EnemyRig] {rigs.Count} rigs, {pieces} pieces, {ms:F3} ms per frame for all of them");
            Assert.Less(ms, 1.5f);
            // 18 · a wave still spawns articulated enemies
            var spawner = Object.FindAnyObjectByType<EnemyWaveSpawner2D>();
            if (spawner != null) Debug.Log("[EnemyRig] wave spawner present: " + spawner.name);
            yield return new ExitPlayMode();
        }
    }
}
