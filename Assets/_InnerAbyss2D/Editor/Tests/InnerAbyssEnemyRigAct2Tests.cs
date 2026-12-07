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
    /// The regional enemies of the Act II (Bosque Respirante) as articulated creatures (Codex's Enemies_Act2_Redesign
    /// pieces, EnemyRig2D) and the Raíz Enferma as a continuous articulated stalk (DiseasedRootRig2D): built from their
    /// pieces, driven by the real AI states, with Game View captures. Behaviour, stats, hitboxes, spawns and the root's
    /// damage logic are those of WaveEnemy2D / DiseasedRoot2D (checked, not changed).
    /// </summary>
    public sealed class InnerAbyssEnemyRigAct2Tests
    {
        private static AbyssUiRoot Ui => Object.FindAnyObjectByType<AbyssUiRoot>();
        private const float F = 27.2f;
        private static readonly Vector2 Site = new Vector2(192f, F);   // open floor of the withered forest (a pillar stands at x 200)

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

        private static IEnumerator LoadAct2()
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
                                      "act2.entered", "act2.mirador",
                                      // the zone's conversations already seen: a scene holds every enemy still (by design)
                                      "act2.dialogue.echo", "act2.dialogue.withered", "act2.dialogue.focus", "act2.dialogue.intervention",
                                      "act2.dialogue.false_healing", "act2.dialogue.silent_echo" })
                GameSession.SetFlag(f);
            director = GameplayDirector2D.Instance;
            director.ApplyWeaponState();
            director.Cero.GetComponent<CombatHealth2D>().GrantInvulnerability(900f);
            director.Kael.GetComponent<CombatHealth2D>().GrantInvulnerability(900f);
        }

        private static EnemyRig2D RigOf(WaveEnemy2D e) => e != null && e.TryGetComponent(out EnemyAnimator2D a) ? a.Rig : null;

        private static readonly Dictionary<string, (WaveEnemyKind2D kind, int pieces)> Species = new Dictionary<string, (WaveEnemyKind2D, int)>
        {
            { "a2_sporeling", (WaveEnemyKind2D.FloatingParasite, 12) }, { "a2_volatile", (WaveEnemyKind2D.FloatingParasite, 12) },
            { "a2_guardian", (WaveEnemyKind2D.ImmuneSentinel, 16) }, { "a2_tracker", (WaveEnemyKind2D.MacrophageTracker, 12) },
            { "a2_burst", (WaveEnemyKind2D.SporeWisp, 12) }, { "a2_mushroom", (WaveEnemyKind2D.CorruptedFragment, 12) },
        };

        private static readonly Dictionary<WaveEnemyKind2D, (Vector2 size, Vector2 offset)> Hitboxes = new Dictionary<WaveEnemyKind2D, (Vector2, Vector2)>
        {
            { WaveEnemyKind2D.ImmuneSentinel, (new Vector2(.85f, 1.45f), new Vector2(0f, .72f)) },
            { WaveEnemyKind2D.FloatingParasite, (new Vector2(.85f, .85f), new Vector2(0f, .7f)) },
            { WaveEnemyKind2D.MacrophageTracker, (new Vector2(1.15f, 1.25f), new Vector2(0f, .625f)) },
            { WaveEnemyKind2D.SporeWisp, (new Vector2(1.1f, 1.45f), new Vector2(0f, .725f)) },
            { WaveEnemyKind2D.CorruptedFragment, (new Vector2(.9f, 1.15f), new Vector2(0f, .57f)) },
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

        private static WaveEnemy2D Spawn(string profile, Vector2 at, float zone = 3f, int hp = 40, string variant = null)
        {
            var kind = Species[profile].kind;
            var e = EnemyFactory2D.Spawn(kind, EnemyWaveSpawner2D.SafeSpawnPoint(at, kind == WaveEnemyKind2D.FloatingParasite), zone, hp);
            e.AnimationProfile = profile;
            if (variant != null) e.SetVariant(variant);
            return e;
        }

        private static void ClearAround(Vector2 at, float radius)
        {
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
                if (Vector2.Distance(e.transform.position, at) < radius) Object.Destroy(e.gameObject);
        }

        /// <summary>The angle a bone shows in the rig's own (right-facing) space: the sum of its chain.</summary>
        private static float WorldAngle(EnemyRig2D rig, string bone)
        {
            var t = rig.BoneTransform(bone);
            Vector2 up = rig.transform.InverseTransformVector(t.up);              // with the root's mirror (a Direction ignores scale)
            return Mathf.Atan2(-up.x, up.y) * Mathf.Rad2Deg;
        }

        private static float Pearson(List<float> a, List<float> b)
        {
            float ma = 0f, mb = 0f;
            for (int i = 0; i < a.Count; i++) { ma += a[i]; mb += b[i]; }
            ma /= a.Count; mb /= b.Count;
            float sab = 0f, saa = 0f, sbb = 0f;
            for (int i = 0; i < a.Count; i++) { sab += (a[i] - ma) * (b[i] - mb); saa += (a[i] - ma) * (a[i] - ma); sbb += (b[i] - mb) * (b[i] - mb); }
            return sab / Mathf.Sqrt(Mathf.Max(1e-6f, saa * sbb));
        }

        private static IEnumerator HurtAndDie(WaveEnemy2D e, string name, Vector2 view, float size)
        {
            var rig = RigOf(e);
            var h = e.GetComponent<CombatHealth2D>();
            h.ClearInvulnerability();
            int before = h.CurrentHealth;
            bool landed = h.ApplyDamage(1, CombatTeam2D.Protagonists);
            Assert.IsTrue(landed && h.CurrentHealth == before - 1, $"{name}: the hit lands ({before} → {h.CurrentHealth})");
            bool flashed = rig.Flashing;                                            // the body's flash starts with the hit
            yield return Hold(.06f);
            // the light species flinch (hurt state); the heavy Guardián does not by its AI, but every body flashes
            Assert.IsTrue(e.AnimationState == "hurt" || e.AnimationState == "stunned" || flashed, $"{name} reacts to damage | {e.AnimationState} flash={flashed}");
            Assert.IsTrue(flashed, name + ": the body flashes on the hit");
            Capture(name + "_dano", view, size);
            yield return Hold(.5f);
            h.ClearInvulnerability();
            h.ApplyDamage(999, CombatTeam2D.Protagonists);
            yield return Hold(.35f);
            Assert.IsTrue(rig.Dying, name + " dies (its body wilts)");
            Assert.IsNull(rig.transform.parent, name + ": the body leaves the enemy");
            Capture(name + "_muerte", view, size);
            yield return Hold(2.3f);
            Assert.IsTrue(rig == null && e == null, name + ": body and enemy gone");
        }

        // ================================================================== census + the six species one by one + the roots
        [UnityTest, Timeout(600000)]
        public IEnumerator Act2Enemies_ArticulatedRigs()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssEnemyRigA2_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadAct2();
            var cero = director.Cero;
            var kael = director.Kael;

            // 1–2, 13–17 · the placed regional enemies are articulated with their pieces, art and normal maps; hitboxes and
            // health bars unchanged; the spawn conditions hold (the double-jump Hongo waits for its flag, the last Esporita
            // for the Madre de las Esporas)
            var count = new Dictionary<string, int>();
            void Census()
            {
                count.Clear();
                foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
                {
                    if (string.IsNullOrEmpty(e.AnimationProfile) || !Species.ContainsKey(e.AnimationProfile)) continue;
                    count[e.AnimationProfile] = count.TryGetValue(e.AnimationProfile, out var n) ? n + 1 : 1;
                    var rig = RigOf(e);
                    Assert.NotNull(rig, $"{e.AnimationProfile} @{e.Home} is articulated");
                    Assert.AreEqual(e.AnimationProfile, rig.RigId);
                    Assert.AreEqual(Species[e.AnimationProfile].kind, e.Kind, e.AnimationProfile + " keeps its species' AI");
                    Assert.AreEqual(Species[e.AnimationProfile].pieces, rig.PieceCount, e.AnimationProfile + " pieces");
                    Assert.AreEqual(rig.PieceCount, rig.NormalMappedPieces, e.AnimationProfile + " normal-mapped");
                    var cap = e.GetComponent<CapsuleCollider2D>();
                    Assert.AreEqual(Hitboxes[e.Kind].size, cap.size, e.AnimationProfile + " hitbox size unchanged");
                    Assert.AreEqual(Hitboxes[e.Kind].offset, cap.offset, e.AnimationProfile + " hitbox offset unchanged");
                    Assert.IsTrue(e.TryGetComponent(out WorldHealthBar2D _), e.AnimationProfile + " keeps its health bar");
                    foreach (var r in rig.Renderers) Assert.NotNull(r.sprite, $"{e.AnimationProfile}/{r.name} sprite");
                    if (e.AnimationProfile == "a2_guardian")
                    {
                        foreach (var t in e.GetComponentsInChildren<Transform>(true))
                            Assert.AreNotEqual("Membrane shield", t.name, "no second, floating shield besides the held one");
                        Assert.IsNull(e.GetComponentInChildren<WarpSprite2D>(), "the warp does not compete with the rig");
                    }
                }
            }
            yield return Hold(.5f);
            Census();
            Debug.Log("[EnemyRigA2] before the double jump: " + string.Join(", ", count));
            Assert.AreEqual(2, count.TryGetValue("a2_mushroom", out var m0) ? m0 : 0, "two Hongos before the double jump");
            GameSession.SetFlag("ability.double_jump");
            yield return Hold(1.5f);
            Census();
            Debug.Log("[EnemyRigA2] census: " + string.Join(", ", count));
            var expected = new Dictionary<string, int> { { "a2_sporeling", 3 }, { "a2_volatile", 3 }, { "a2_guardian", 2 }, { "a2_tracker", 1 }, { "a2_burst", 1 }, { "a2_mushroom", 3 } };
            int regional = 0;
            foreach (var kv in expected)
            {
                Assert.AreEqual(kv.Value, count.TryGetValue(kv.Key, out var n) ? n : 0, kv.Key + " placed");
                regional += kv.Value;
            }
            Assert.AreEqual(13, regional, "13 regional enemies now, the 14th (an Esporita) waits for the Madre de las Esporas");
            Assert.IsFalse(GameSession.HasFlag("act2.boss.spore_mother"));
            // the Act I Fragmento reused in the Act II keeps its own (Act I) articulated body
            WaveEnemy2D reused = null;
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
                if (string.IsNullOrEmpty(e.AnimationProfile) && Vector2.Distance(e.Home, new Vector2(121.5f, -3.15f)) < 2f) reused = e;
            Assert.NotNull(reused, "the Act I Fragmento of the Act II");
            Assert.AreEqual("fragment", RigOf(reused).RigId, "not rebuilt: the Act I rig");
            // the four roots: articulated, their trigger lane unchanged
            var roots = Object.FindObjectsByType<DiseasedRoot2D>();
            Assert.AreEqual(4, roots.Length, "four diseased roots");
            foreach (var r in roots)
            {
                Assert.NotNull(r.Rig, r.Id + " is articulated");
                var box = r.GetComponent<BoxCollider2D>();
                Assert.AreEqual(new Vector2(DiseasedRoot2D.LaneWidth, DiseasedRoot2D.Reach), box.size, r.Id + " lane unchanged");
                Assert.AreEqual(new Vector2(0f, DiseasedRoot2D.Reach * .5f), box.offset, r.Id + " lane offset unchanged");
                Assert.IsFalse(r.transform.Find("Stalk").GetComponent<SpriteRenderer>().enabled, r.Id + ": the old tentacle does not compete with the rig");
            }

            // the test ground in the withered forest: nobody else around, Cero far enough for the creatures to rest
            ClearAround(Site, 20f);
            cero.TryWarpTo(Site + new Vector2(-6f, .1f));
            kael.TryWarpTo(Site + new Vector2(-8f, .1f));
            kael.GetComponent<CompanionFollower2D>().enabled = false;               // its assists would interrupt the attacks being checked
            yield return Hold(.8f);
            var timings = new System.Text.StringBuilder("[EnemyRigA2] states:");
            var seen = new HashSet<string>();

            // 3, 5 · Esporita Errante: petals with their own beat and lag; the body is never scaled whole
            var spo = Spawn("a2_sporeling", Site + new Vector2(4f, 1.8f), 3.2f);
            yield return Hold(1.2f);
            var so = RigOf(spo);
            AssertJointsClosed(so, "sporeling idle");
            Vector2 sv = (Vector2)spo.transform.position + new Vector2(0f, .3f);
            Capture("esporita_reposo", sv, 1.4f);
            float pMin = 99f, pMax = -99f, scaleDev = 0f;
            var petA = new List<float>();
            for (float end = Time.realtimeSinceStartup + 1.6f; Time.realtimeSinceStartup < end;)
            {
                float a = so.BoneAngle("Petalo_Superior_Der");
                pMin = Mathf.Min(pMin, a); pMax = Mathf.Max(pMax, a);
                petA.Add(a + so.BoneAngle("Petalo_Superior_Izq"));                  // mirrored pair: the sum is their phase gap
                scaleDev = Mathf.Max(scaleDev, Mathf.Abs(so.BoneTransform("Torso").localScale.x - 1f), Mathf.Abs(so.BoneTransform("Torso").localScale.y - 1f));
                yield return null;
            }
            Assert.Greater(pMax - pMin, 8f, "the petals beat | " + (pMax - pMin));
            float gapMin = 99f, gapMax = -99f;
            foreach (var g in petA) { gapMin = Mathf.Min(gapMin, g); gapMax = Mathf.Max(gapMax, g); }
            Assert.Greater(gapMax - gapMin, 6f, "the two upper petals beat out of step (never one rigid image) | " + (gapMax - gapMin));
            Assert.Less(scaleDev, .001f, "no whole-image scaling of the body");
            cero.TryWarpTo(new Vector2(spo.Home.x - 1f, F + .1f));                    // on the floor inside its territory (zone + .4)
            seen.Clear();
            bool movingShot = false, diveShot = false;
            for (float end = Time.realtimeSinceStartup + 12f; Time.realtimeSinceStartup < end && !(seen.Contains("attack") && seen.Contains("recover"));)
            {
                seen.Add(so.State);
                if (!movingShot && (so.State == "chase" || so.State == "patrol") && spo.GetComponent<Rigidbody2D>().linearVelocity.magnitude > .8f)
                { movingShot = true; Capture("esporita_movimiento", (Vector2)spo.transform.position + new Vector2(0f, .3f), 1.5f); }
                if (!diveShot && so.State == "attack" && so.StateTime > .05f) { diveShot = true; Capture("esporita_ataque", (Vector2)spo.transform.position + new Vector2(0f, .2f), 1.6f); }
                yield return null;
            }
            timings.Append(" sporeling[" + string.Join(",", seen) + "]");
            Assert.IsTrue(seen.Contains("windup") && seen.Contains("attack"), $"the Esporita tells and dives | {string.Join(",", seen)} home {spo.Home} cero {(Vector2)cero.transform.position}");
            yield return HurtAndDie(spo, "esporita", sv, 1.5f);

            // 3, 6 · Medusa Volátil (hunter): floats and contracts, tentacles out of step, the dive unchanged
            cero.TryWarpTo(Site + new Vector2(-6f, .1f));
            yield return Hold(.4f);
            var med = Spawn("a2_volatile", Site + new Vector2(4f, 2f), 3.2f, 40, "hunter");
            yield return Hold(1.2f);
            var mr = RigOf(med);
            AssertJointsClosed(mr, "volatile idle");
            Vector2 mv = (Vector2)med.transform.position + new Vector2(-.3f, .3f);
            Capture("medusa_reposo", mv, 1.7f);
            float cMin = 99f, cMax = -99f;
            var tA = new List<float>();
            var tB = new List<float>();
            bool contractedShot = false;
            for (float end = Time.realtimeSinceStartup + 3f; Time.realtimeSinceStartup < end;)
            {
                float a = mr.BoneAngle("Petalo_Sup_Frontal");
                cMin = Mathf.Min(cMin, a); cMax = Mathf.Max(cMax, a);
                if (!contractedShot && a > 20f) { contractedShot = true; Capture("medusa_contraida", (Vector2)med.transform.position + new Vector2(-.3f, .3f), 1.7f); }
                tA.Add(mr.BoneAngle("Tentaculo_Corto_Izq")); tB.Add(mr.BoneAngle("Tentaculo_Corto_Der"));
                yield return null;
            }
            Assert.Greater(cMax - cMin, 15f, "the bell contracts and releases | " + (cMax - cMin));
            Assert.Less(Pearson(tA, tB), .9f, "the tentacles are not in step");
            cero.TryWarpTo(new Vector2(med.Home.x - 1f, F + .1f));
            seen.Clear();
            bool tellShot = false;
            diveShot = false;
            for (float end = Time.realtimeSinceStartup + 12f; Time.realtimeSinceStartup < end && !(seen.Contains("attack") && seen.Contains("recover"));)
            {
                seen.Add(mr.State);
                if (!tellShot && mr.State == "windup" && mr.StateTime > .25f) { tellShot = true; Capture("medusa_anticipacion", (Vector2)med.transform.position + new Vector2(-.3f, .2f), 1.8f); }
                if (!diveShot && mr.State == "attack" && mr.StateTime > .05f) { diveShot = true; Capture("medusa_ataque", (Vector2)med.transform.position + new Vector2(-.3f, .2f), 1.8f); }
                yield return null;
            }
            timings.Append(" volatile[" + string.Join(",", seen) + "]");
            Assert.IsTrue(seen.Contains("windup") && seen.Contains("attack"), "the Medusa tells and dives | " + string.Join(",", seen));
            yield return HurtAndDie(med, "medusa", mv, 1.7f);

            // 3, 7 · Guardián Alveolar: the leaf shield held by the hand through every state, always in front of the body
            cero.TryWarpTo(Site + new Vector2(-6f, .1f));
            yield return Hold(.4f);
            var gua = Spawn("a2_guardian", Site + new Vector2(3.4f, 0f));
            yield return Hold(.6f);
            var gr = RigOf(gua);
            AssertJointsClosed(gr, "guardian idle");
            Assert.AreEqual("Mano_Frontal", gr.BoneTransform("Escudo_Hoja").parent.name, "the shield hangs from the front hand");
            Vector2 gv = (Vector2)gua.transform.position + new Vector2(-.4f, .95f);
            Capture("guardian_reposo", gv, 1.6f);
            Vector2 guardLeaf = Vector2.zero, blockLeaf = Vector2.zero, attackLeaf = Vector2.zero;
            foreach (var (state, shot) in new[] { (EnemyState2D.Block, "guardian_defensa"), (EnemyState2D.Windup, "guardian_anticipacion"),
                                                  (EnemyState2D.Attack, "guardian_ataque"), (EnemyState2D.Exposed, "guardian_expuesto"),
                                                  (EnemyState2D.Hurt, "guardian_golpeado"), (EnemyState2D.Patrol, "guardian_patrulla") })
            {
                gua.ScriptedState = state;
                yield return Hold(.45f);
                Capture(shot, gv, 1.6f);
                // the grip stays in the hand (a child at its rest place), the leaf in front of the torso, at the pose's tilt
                var shield = gr.BoneTransform("Escudo_Hoja");
                var hand = gr.BoneTransform("Mano_Frontal");
                Assert.Less(shield.localPosition.magnitude, 2f, state + ": the grip at the hand");
                AssertJointsClosed(gr, "guardian " + state);
                float shieldX = gr.transform.InverseTransformPoint(shield.GetComponent<SpriteRenderer>().bounds.center).x;
                float torsoX = gr.transform.InverseTransformPoint(gr.BoneTransform("Torso_Compacto").position).x;
                Assert.Greater(shieldX, torsoX + .15f, state + $": the leaf stays in front of the body | shield {shieldX:F2} torso {torsoX:F2}");
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(WorldAngle(gr, "Escudo_Hoja"), gr.ShieldTilt)), 6f,
                    state + $": the leaf at its pose's tilt | {WorldAngle(gr, "Escudo_Hoja"):F1} vs {gr.ShieldTilt:F1}");
                Vector2 leaf = gr.transform.InverseTransformPoint(shield.GetComponent<SpriteRenderer>().bounds.center);
                if (state == EnemyState2D.Patrol) guardLeaf = leaf;
                if (state == EnemyState2D.Block) { Assert.Greater(gr.BonePosture("Brazo_Frontal_Antebrazo"), 60f, "the shield raised before the body"); blockLeaf = leaf; }
                if (state == EnemyState2D.Attack) { Assert.Greater(gr.BonePosture("Brazo_Frontal_Superior"), 25f, "the bash throws the shield forward"); attackLeaf = leaf; }
                if (state == EnemyState2D.Exposed) Assert.Less(gr.ShieldTilt, -30f, "after the bash the leaf drops: the opening reads");
                Assert.IsNotNull(hand);
            }
            gua.ScriptedState = null;
            Assert.Greater(blockLeaf.y, guardLeaf.y + .05f, $"blocking raises the leaf | guard {guardLeaf} block {blockLeaf}");
            Assert.Greater(attackLeaf.x, guardLeaf.x + .2f, $"the bash thrusts it forward | guard {guardLeaf} bash {attackLeaf}");
            yield return HurtAndDie(gua, "guardian", gv, 1.6f);

            // 3, 8 · Rastreador del Bosque: four legs, the planted feet never skate; the lunge unchanged
            cero.TryWarpTo(Site + new Vector2(-6f, .1f));
            yield return Hold(.4f);
            var tra = Spawn("a2_tracker", Site + new Vector2(4.4f, 0f));
            yield return Hold(.8f);
            var tr = RigOf(tra);
            AssertJointsClosed(tr, "tracker idle");
            Assert.AreEqual(4, tr.PlantedLegs, "four planted legs");
            Capture("rastreador_reposo", (Vector2)tra.transform.position + new Vector2(-.6f, .7f), 1.6f);
            int steps0 = tr.Footsteps;
            cero.TryWarpTo(Site + new Vector2(-1.6f, .1f));
            seen.Clear();
            bool walkShot = false, lungeShot = false;
            for (float end = Time.realtimeSinceStartup + 12f; Time.realtimeSinceStartup < end && !(seen.Contains("attack") && seen.Contains("recover"));)
            {
                seen.Add(tr.State);
                if (!walkShot && tr.State == "chase" && Mathf.Abs(tra.GetComponent<Rigidbody2D>().linearVelocity.x) > .8f && tr.Footsteps > steps0 + 1)
                { walkShot = true; Capture("rastreador_caminando", (Vector2)tra.transform.position + new Vector2(-.6f, .7f), 1.6f); }
                if (!lungeShot && tr.State == "attack" && tr.StateTime > .08f) { lungeShot = true; Capture("rastreador_ataque", (Vector2)tra.transform.position + new Vector2(-.8f, .7f), 1.8f); }
                yield return null;
            }
            timings.Append($" tracker[{string.Join(",", seen)}] steps={tr.Footsteps - steps0} drift={tr.MaxPlantedDrift:F3}");
            Assert.IsTrue(seen.Contains("windup") && seen.Contains("attack"), "the Rastreador crouches and lunges | " + string.Join(",", seen));
            Assert.Greater(tr.Footsteps - steps0, 3, "its legs step as it walks");
            Assert.Less(tr.MaxPlantedDrift, .03f, "a planted foot does not skate | " + tr.MaxDriftAt);
            yield return HurtAndDie(tra, "rastreador", (Vector2)tra.transform.position + new Vector2(-.6f, .7f), 1.6f);

            // 3, 9 · Entidad Explosiva: rest → contraction → charge → glow → crown open → the shot from the organ → recovery
            cero.TryWarpTo(Site + new Vector2(-5f, .1f));                          // out of its range (8): it rests closed
            yield return Hold(.4f);
            var bur = Spawn("a2_burst", Site + new Vector2(5.2f, 0f));
            yield return Hold(1f);
            var br = RigOf(bur);
            AssertJointsClosed(br, "burst idle");
            Vector2 bv = (Vector2)bur.transform.position + new Vector2(-.5f, .85f);
            Assert.Less(br.Openness, .05f, "closed at rest");
            Assert.IsFalse(br.IsShown("Venas_Carga"), "no charge at rest");
            Capture("entidad_reposo", bv, 1.6f);
            cero.TryWarpTo(Site + new Vector2(.6f, .1f));
            seen.Clear();
            float contractAt = -1f, openAt = -1f, shotAt = -1f, maxContract = 0f, chargeMax = 0f, openMax = 0f, sacScale = 0f, petalSwing = 0f;
            bool chargeShot = false, contractShot = false, openShot = false, fireShot = false, recoverShot = false;
            int seeds = br.SeedsShown;
            GameObject spore = null;
            Vector2 sporeStart = Vector2.zero;
            float flew = 0f, t0 = Time.time;
            float petalMin = 999f, petalMax = -999f;
            for (float end = Time.realtimeSinceStartup + 14f; Time.realtimeSinceStartup < end && !(seen.Contains("attack") && recoverShot);)
            {
                seen.Add(br.State);
                float now = Time.time - t0;
                if (spore == null) { spore = GameObject.Find("Spore Wisp - hostile spore"); if (spore != null) { sporeStart = spore.transform.position; shotAt = now; } }
                if (spore != null) flew = Mathf.Max(flew, Vector2.Distance(spore.transform.position, sporeStart));
                maxContract = Mathf.Max(maxContract, br.Contraction);
                if (contractAt < 0f && br.Contraction > .8f) contractAt = now;
                if (openAt < 0f && br.Openness > .5f) openAt = now;
                chargeMax = Mathf.Max(chargeMax, br.Charge);
                openMax = Mathf.Max(openMax, br.Openness);
                sacScale = Mathf.Max(sacScale, Mathf.Abs(br.BoneTransform("Saco_Principal").localScale.x - 1f));
                petalMin = Mathf.Min(petalMin, br.BoneAngle("Petalo_Superior_Izq"));
                petalMax = Mathf.Max(petalMax, br.BoneAngle("Petalo_Superior_Izq"));
                petalSwing = petalMax - petalMin;                                    // closed in the contraction .. spread at the shot
                if (!chargeShot && br.Charge > .45f && br.Openness < .2f) { chargeShot = true; Capture("entidad_cargando", bv, 1.6f); }
                if (!contractShot && br.State == "windup" && br.Contraction > .85f) { contractShot = true; Capture("entidad_contraccion", bv, 1.6f); }
                if (!openShot && br.State == "windup" && br.Openness > .6f) { openShot = true; Capture("entidad_apertura", bv, 1.6f); }
                if (!fireShot && br.State == "attack") { fireShot = true; Capture("entidad_disparo", bv, 1.6f); }
                if (!recoverShot && br.State == "recover" && br.StateTime > .2f) { recoverShot = true; Capture("entidad_recuperacion", bv, 1.6f); }
                yield return null;
            }
            for (float follow = Time.realtimeSinceStartup + 1.2f; Time.realtimeSinceStartup < follow && spore != null;)
            {
                flew = Mathf.Max(flew, Vector2.Distance(spore.transform.position, sporeStart));
                yield return null;
            }
            timings.Append($" burst[{string.Join(",", seen)}] contract@{contractAt:F2} open@{openAt:F2} shot@{shotAt:F2} sac±{sacScale:F3} petal {petalSwing:F0}°");
            Assert.IsTrue(seen.Contains("windup") && seen.Contains("attack") && seen.Contains("recover"), "charge, shot, recovery | " + string.Join(",", seen));
            Assert.Greater(maxContract, .85f, "the sac contracts first");
            Assert.Greater(chargeMax, .9f, "the charge fills the veins");
            Assert.Greater(openMax, .9f, "crown and membranes open on their joints");
            Assert.IsTrue(contractAt >= 0f && openAt > contractAt && shotAt >= openAt - .02f, $"in order: contraction {contractAt:F2} → opening {openAt:F2} → shot {shotAt:F2}");
            Assert.Greater(br.SeedsShown, seeds, "the projectile leaves the organ");
            Assert.Greater(flew, .5f, "the real spore flies (a projectile, not a self-destruction)");
            Assert.Less(sacScale, .06f, "the sac is not animated by scaling");
            Assert.Greater(petalSwing, 20f, "the petals move on their own joints");
            // after the shot it closes again while its cooldown runs (then the next charge may begin: Cero is still in range)
            bool closed = false;
            for (float end = Time.realtimeSinceStartup + 3f; Time.realtimeSinceStartup < end && !closed;)
            {
                closed = br.State != "windup" && br.State != "attack" && br.Openness < .3f;
                yield return null;
            }
            Assert.IsTrue(closed, "it closes again after the shot");
            yield return HurtAndDie(bur, "entidad", bv, 1.6f);

            // 3, 10 · Hongo del Bosque: cap with inertia, legs planted, the hop unchanged
            cero.TryWarpTo(Site + new Vector2(-6f, .1f));
            yield return Hold(.4f);
            var hon = Spawn("a2_mushroom", Site + new Vector2(4.2f, 0f), 3f, 40, "agile");
            yield return Hold(.8f);
            var hr = RigOf(hon);
            AssertJointsClosed(hr, "mushroom idle");
            Assert.AreEqual(2, hr.PlantedLegs, "two planted legs");
            Assert.AreEqual("Tallo_Cuerpo", hr.BoneTransform("Sombrero").parent.name, "the cap rides on the stalk");
            Capture("hongo_reposo", (Vector2)hon.transform.position + new Vector2(-.4f, .6f), 1.4f);
            float capMin = 99f, capMax = -99f;
            int hsteps = hr.Footsteps;
            cero.TryWarpTo(Site + new Vector2(.2f, .1f));
            seen.Clear();
            bool hmove = false, hhop = false, hcrouch = false;
            for (float end = Time.realtimeSinceStartup + 12f; Time.realtimeSinceStartup < end && !(seen.Contains("attack") && seen.Contains("recover"));)
            {
                seen.Add(hr.State);
                float a = hr.BoneAngle("Sombrero");
                capMin = Mathf.Min(capMin, a); capMax = Mathf.Max(capMax, a);
                if (!hmove && Mathf.Abs(hon.GetComponent<Rigidbody2D>().linearVelocity.x) > .8f && hr.State != "attack") { hmove = true; Capture("hongo_movimiento", (Vector2)hon.transform.position + new Vector2(-.4f, .6f), 1.4f); }
                if (!hcrouch && hr.State == "windup" && hr.StateTime > .2f) { hcrouch = true; Capture("hongo_anticipacion", (Vector2)hon.transform.position + new Vector2(-.4f, .6f), 1.4f); }
                if (!hhop && hr.State == "attack" && hr.StateTime > .06f) { hhop = true; Capture("hongo_salto", (Vector2)hon.transform.position + new Vector2(-.4f, .5f), 1.5f); }
                yield return null;
            }
            timings.Append($" mushroom[{string.Join(",", seen)}] cap {capMax - capMin:F1}° steps={hr.Footsteps - hsteps} drift={hr.MaxPlantedDrift:F3}");
            Assert.IsTrue(seen.Contains("windup") && seen.Contains("attack"), "the Hongo crouches and hops | " + string.Join(",", seen));
            Assert.Greater(capMax - capMin, 3f, "the cap moves with inertia");
            Assert.Less(hr.MaxPlantedDrift, .03f, "a planted foot does not skate | " + hr.MaxDriftAt);
            yield return HurtAndDie(hon, "hongo", (Vector2)Site + new Vector2(3f, .6f), 1.5f);

            // 11 · the Raíz Enferma: rest, contraction and anticipation (warning), extension, attack (hurts in its lane),
            // recovery; continuous bends, smooth thickness; then Kael's cut withers it
            DiseasedRoot2D root = null;
            foreach (var r in roots) if (r.Id == "act2.root.intervention") root = r;
            var rig = root.Rig;
            Vector2 rp = root.transform.position;
            ClearAround(rp, 12f);
            cero.TryWarpTo(rp + new Vector2(-7f, .1f));
            kael.TryWarpTo(rp + new Vector2(-8.5f, .1f));
            yield return WaitUntil(() => root.State == DiseasedRootState2D.Dormant, 6f);
            yield return Hold(.5f);
            Vector2 rv = rp + new Vector2(0f, 1.3f);
            Assert.Less(rig.StalkTop, 1f, "at rest only the tip shows above its base");
            Capture("raiz_reposo", rv, 1.9f);
            var ceroHealth = cero.GetComponent<CombatHealth2D>();
            // a first cycle filmed with Cero beside the lane (it wakes within 4.2 u, it only hurts inside its lane)
            cero.TryWarpTo(rp + new Vector2(-1.9f, .1f));
            cero.FaceDirection(1);
            float maxTurn = 0f, maxWidth = 1f, minBend = 999f, holdTop = 0f;
            bool warnShot = false, straightShot = false, attackShot = false, retractShot = false, hurt = false;
            var rootStates = new HashSet<DiseasedRootState2D>();
            for (float end = Time.realtimeSinceStartup + 8f; Time.realtimeSinceStartup < end && !(rootStates.Contains(DiseasedRootState2D.Rest));)
            {
                rootStates.Add(root.State);
                maxTurn = Mathf.Max(maxTurn, rig.MaxRowTurn);
                maxWidth = Mathf.Max(maxWidth, rig.MaxWidthStep);
                float bendSum = 0f;
                foreach (var b in rig.Bends) bendSum += Mathf.Abs(b);
                if (!warnShot && root.State == DiseasedRootState2D.Warn && root.Rig.Bends[4] < -12f) { warnShot = true; Capture("raiz_doblada_anticipacion", rv, 1.9f); }
                if (root.State == DiseasedRootState2D.Erupt || root.State == DiseasedRootState2D.Hold)
                {
                    if (bendSum < minBend && rig.Extension > .5f) { minBend = bendSum; if (bendSum < 25f && !straightShot) { straightShot = true; Capture("raiz_recta_extension", rv, 1.9f); } }
                }
                if (root.State == DiseasedRootState2D.Hold)
                {
                    holdTop = Mathf.Max(holdTop, rig.StalkTop);
                    if (!attackShot && rig.ImpactShown) { attackShot = true; Capture("raiz_ataque", rv, 1.9f); }
                }
                if (!retractShot && root.State == DiseasedRootState2D.Retract && root.Rig.Extension < .7f) { retractShot = true; Capture("raiz_recuperacion", rv, 1.9f); }
                yield return null;
            }
            timings.Append($" root[{string.Join(",", rootStates)}] turn={maxTurn:F1}° width×{maxWidth:F3} minBend={minBend:F0} top={holdTop:F2}");
            Assert.IsTrue(rootStates.Contains(DiseasedRootState2D.Warn) && rootStates.Contains(DiseasedRootState2D.Erupt) && rootStates.Contains(DiseasedRootState2D.Hold)
                          && rootStates.Contains(DiseasedRootState2D.Retract), "warn → erupt → hold → retract | " + string.Join(",", rootStates));
            // a second cycle with Cero standing in the lane: it hurts (damage logic unchanged)
            ceroHealth.ClearInvulnerability();
            ceroHealth.RestoreFull(0f);
            int hp = ceroHealth.CurrentHealth;
            cero.TryWarpTo(rp + new Vector2(0f, .1f));
            for (float end = Time.realtimeSinceStartup + 6f; Time.realtimeSinceStartup < end && !hurt;)
            {
                hurt = ceroHealth.CurrentHealth < hp;
                if (!hurt) yield return null;
            }
            Capture("raiz_golpea_en_su_carril", rv, 1.9f);
            Assert.IsTrue(hurt, "standing in its lane hurts (damage logic unchanged)");
            Assert.Less(maxTurn, 8f, "continuous bends: no row turns sharply against the next");
            Assert.Less(maxWidth, 1.06f, "the thickness changes smoothly");
            Assert.Greater(holdTop, 1.7f, "fully extended it rises toward the top of its lane");
            Assert.IsTrue(attackShot, "the impact flashes at the horn when it strikes");
            ceroHealth.RestoreFull(0f);
            ceroHealth.GrantInvulnerability(900f);
            // Kael withers it
            director.Switcher.SetActiveCharacter(kael);
            yield return Hold(.3f);
            kael.TryWarpTo(rp + new Vector2(-1.4f, .1f));
            kael.FaceDirection(1);
            GameSession.UnlockPower(PowerIds.KaelPurifyingCut);
            var loadout = kael.GetComponent<PowerLoadout2D>();
            Assert.IsTrue(loadout.TrySelect(1), "Kael equips the Corte purificador");
            GameSession.RestoreEnergyFull();
            yield return Hold(.2f);
            Assert.IsTrue(kael.GetComponent<CharacterPower2D>().TryActivate(), "the purifying cut fires");
            Assert.IsTrue(root.Disabled && rig.IsWithered, "the root withers (and its body with it)");
            yield return Hold(.6f);
            Capture("raiz_marchita", rv, 1.9f);
            Debug.Log(timings.ToString());
            yield return new ExitPlayMode();
        }

        private static IEnumerator WaitUntil(System.Func<bool> condition, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end && !condition()) yield return null;
        }

        // ================================================================== real speed, several on screen, the cost
        [UnityTest, Timeout(420000)]
        public IEnumerator Act2Enemies_RealTimeAndCost()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssEnemyRigA2b_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadAct2();
            var cero = director.Cero;
            ClearAround(Site, 20f);
            director.Kael.GetComponent<CompanionFollower2D>().enabled = false;      // its assists would interrupt the attacks being filmed

            // real-speed sequences (a frame every 0.1 s): the Entidad's shot, the Guardián's bash, the Rastreador's walk
            foreach (var (profile, offset, name, size) in new[] { ("a2_burst", new Vector2(5.2f, 0f), "entidad", 1.8f),
                                                                  ("a2_guardian", new Vector2(3.6f, 0f), "guardian", 1.9f),
                                                                  ("a2_tracker", new Vector2(4.4f, 0f), "rastreador", 1.9f) })
            {
                // Cero within reach, the companion out of the way (it would engage the enemy first)
                cero.TryWarpTo(Site + offset + new Vector2(profile == "a2_burst" ? -4.6f : -2.2f, .1f));
                director.Kael.TryWarpTo(Site + new Vector2(-9f, .1f));
                yield return Hold(.4f);
                var e = Spawn(profile, Site + offset);
                yield return null;
                yield return null;
                var rig = RigOf(e);
                Assert.NotNull(rig, name + " articulated");
                int frame = 0;
                bool attacked = false;
                string prev = rig.State;
                float stop = float.MaxValue;
                for (float next = Time.realtimeSinceStartup, end = next + 9f; Time.realtimeSinceStartup < end && Time.realtimeSinceStartup < stop;)
                {
                    if (!attacked && (rig.State == "attack" || prev == "windup" && rig.State == "recover")) { attacked = true; stop = Time.realtimeSinceStartup + 1.3f; }
                    prev = rig.State;
                    if (Time.realtimeSinceStartup >= next)
                    {
                        next = Time.realtimeSinceStartup + .1f;
                        Vector2 view = (Vector2)e.transform.position + new Vector2(-1f, .9f);
                        Capture($"rt_{name}_{frame++:00}_{rig.State}", view, size);
                    }
                    yield return null;
                }
                Assert.IsTrue(attacked, name + " attacked at real speed");
                Object.Destroy(e.gameObject);
                yield return Hold(.3f);
            }

            // several on screen: the six species together with the withered-edge root, Cero among them
            cero.TryWarpTo(Site + new Vector2(-7f, .1f));
            yield return Hold(.3f);
            var group = new List<WaveEnemy2D>
            {
                Spawn("a2_guardian", Site + new Vector2(-2.5f, 0f)), Spawn("a2_mushroom", Site + new Vector2(-.6f, 0f)),
                Spawn("a2_tracker", Site + new Vector2(1.6f, 0f)), Spawn("a2_burst", Site + new Vector2(3.8f, 0f)),
                Spawn("a2_sporeling", Site + new Vector2(-1.4f, 2.3f), 2f), Spawn("a2_volatile", Site + new Vector2(1.8f, 2.6f), 2f),
            };
            yield return Hold(1.2f);
            Capture("varios_en_pantalla", Site + new Vector2(.4f, 1.6f), 3.4f);
            cero.TryWarpTo(Site + new Vector2(-4.4f, .1f));
            yield return Hold(1.4f);
            Capture("varios_en_pantalla_combate", Site + new Vector2(.4f, 1.6f), 3.4f);

            // the cost: every Act II rig of the map ticked for a frame, and the roots' bodies; no garbage per frame
            var rigs = new List<EnemyRig2D>();
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
                if (RigOf(e) is EnemyRig2D r && r.RigId.StartsWith("a2_")) rigs.Add(r);
            var roots = new List<DiseasedRootRig2D>();
            foreach (var r in Object.FindObjectsByType<DiseasedRoot2D>()) if (r.Rig != null) roots.Add(r.Rig);
            for (int i = 0; i < 20; i++) foreach (var r in rigs) r.Tick(1f / 60f, "chase", false);
            long gc0 = System.GC.GetAllocatedBytesForCurrentThread();
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 300; i++) foreach (var r in rigs) r.Tick(1f / 60f, i % 120 < 60 ? "chase" : "windup", false);
            sw.Stop();
            long gc1 = System.GC.GetAllocatedBytesForCurrentThread();
            float ms = (float)sw.Elapsed.TotalMilliseconds / 300f;
            var sw2 = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 300; i++) foreach (var r in roots) r.Drive(1f / 60f, DiseasedRootState2D.Hold, i / 60f, 1f);
            sw2.Stop();
            long gc2 = System.GC.GetAllocatedBytesForCurrentThread();
            float rootMs = (float)sw2.Elapsed.TotalMilliseconds / 300f;
            int pieces = 0;
            foreach (var r in rigs) pieces += r.PieceCount;
            // a real frame with the whole group on screen
            float sum = 0f, worst = 0f;
            int frames = 0;
            for (float end = Time.realtimeSinceStartup + 2f; Time.realtimeSinceStartup < end;)
            {
                yield return null;
                sum += Time.unscaledDeltaTime; worst = Mathf.Max(worst, Time.unscaledDeltaTime); frames++;
            }
            Debug.Log($"[EnemyRigA2] {rigs.Count} Act II rigs ({pieces} pieces): {ms:F3} ms per frame for all, {(gc1 - gc0) / 300f:F1} B/frame; " +
                      $"{roots.Count} roots: {rootMs:F3} ms, {(gc2 - gc1) / 300f:F1} B/frame; with the group on screen {sum / Mathf.Max(1, frames) * 1000f:F1} ms avg, {worst * 1000f:F1} ms worst (editor, batch)");
            Assert.Less(ms, 1.5f, "the Act II rigs cost little");
            Assert.Less(rootMs, .5f, "the roots cost little");
            Assert.Less((gc1 - gc0) / 300f, 64f, "no garbage per frame from the rigs");
            Assert.Less((gc2 - gc1) / 300f, 64f, "no garbage per frame from the roots");
            foreach (var e in group) if (e != null) Object.Destroy(e.gameObject);
            yield return new ExitPlayMode();
        }
    }
}
