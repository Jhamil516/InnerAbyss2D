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
    /// The five regional enemies of the Act III (Ciudad de Carne) as articulated creatures (Codex's Enemies_Act3_Redesign
    /// pieces, EnemyRig2D): built from their pieces, driven by the real AI states — the Nexo's burst, pulse and
    /// interruption, the Autómata's guard, bash and stomp — with Game View captures. Behaviour, stats, hitboxes and spawns
    /// are those of WaveEnemy2D (checked, not changed).
    /// </summary>
    public sealed class InnerAbyssEnemyRigAct3Tests
    {
        private static AbyssUiRoot Ui => Object.FindAnyObjectByType<AbyssUiRoot>();
        private static readonly Vector2 Site = new Vector2(352f, 15.6f);   // the city's lower street (C04-C06): long open floor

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

        private static IEnumerator LoadAct3()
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
                                      "act2.entered", "ability.double_jump", "ability.triple_jump", "act2.boss.spore_mother", "act2.complete",
                                      "A3_ArrivalSeen", "A3_CityEntryAuthorized", "A3_CityHubVisited" })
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
            { "a3_fragment", (WaveEnemyKind2D.CorruptedFragment, null, 16, 6) },
            { "a3_patroller", (WaveEnemyKind2D.ImmuneSentinel, null, 20, 2) },
            { "a3_blade", (WaveEnemyKind2D.CorruptedFragment, "agile", 15, 4) },
            { "a3_nexus", (WaveEnemyKind2D.SporeWisp, "nexus", 16, 4) },
            { "a3_automaton", (WaveEnemyKind2D.ImmuneSentinel, "warden", 25, 2) },
        };

        private static Vector2 Hitbox(string profile, out Vector2 offset)
        {
            switch (profile)
            {
                case "a3_nexus": offset = new Vector2(0f, 1.15f); return new Vector2(1.1f, 2.3f);
                case "a3_automaton": offset = new Vector2(0f, 1.05f); return new Vector2(1.2f, 2.1f);
                case "a3_patroller": offset = new Vector2(0f, .72f); return new Vector2(.85f, 1.45f);
                default: offset = new Vector2(0f, .57f); return new Vector2(.9f, 1.15f);
            }
        }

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
            var e = EnemyFactory2D.Spawn(sp.kind, EnemyWaveSpawner2D.SafeSpawnPoint(at, false), zone, hp);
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

        // ================================================================== census + the five species one by one
        [UnityTest, Timeout(600000)]
        public IEnumerator Act3Enemies_ArticulatedRigs()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssEnemyRigA3_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadAct3();
            var cero = director.Cero;
            yield return Hold(.5f);

            // 1–4, 13, 16–18 · the placed enemies: rigs, pieces, normal maps, hitboxes, health bars, spawns; the three
            // reused Parásitos keep their Act I body
            var count = new Dictionary<string, int>();
            int parasites = 0;
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
            {
                if (e.Home.x > 380f && e.Home.x < 620f && e.Kind == WaveEnemyKind2D.FloatingParasite && string.IsNullOrEmpty(e.AnimationProfile))
                {
                    parasites++;
                    Assert.AreEqual("parasite", RigOf(e)?.RigId, "a reused Parásito keeps its Act I articulated body");
                }
                if (string.IsNullOrEmpty(e.AnimationProfile) || !Species.ContainsKey(e.AnimationProfile)) continue;
                var sp = Species[e.AnimationProfile];
                count[e.AnimationProfile] = count.TryGetValue(e.AnimationProfile, out var n) ? n + 1 : 1;
                var rig = RigOf(e);
                Assert.NotNull(rig, $"{e.AnimationProfile} @{e.Home} is articulated");
                Assert.AreEqual(e.AnimationProfile, rig.RigId);
                Assert.AreEqual(sp.kind, e.Kind, e.AnimationProfile + " keeps its species' AI");
                if (sp.variant != null) Assert.AreEqual(sp.variant, e.Variant, e.AnimationProfile + " variant");
                Assert.AreEqual(sp.bones, rig.PieceCount, e.AnimationProfile + " pieces");
                Assert.AreEqual(rig.PieceCount, rig.NormalMappedPieces, e.AnimationProfile + " normal-mapped");
                var cap = e.GetComponent<CapsuleCollider2D>();
                Assert.AreEqual(Hitbox(e.AnimationProfile, out var off), cap.size, e.AnimationProfile + " hitbox size unchanged");
                Assert.AreEqual(off, cap.offset, e.AnimationProfile + " hitbox offset unchanged");
                Assert.IsTrue(e.TryGetComponent(out WorldHealthBar2D _), e.AnimationProfile + " keeps its health bar");
                Assert.IsNull(e.GetComponentInChildren<WarpSprite2D>(), e.AnimationProfile + ": the warp does not compete with the rig");
                foreach (var r in rig.Renderers) Assert.NotNull(r.sprite, $"{e.AnimationProfile}/{r.name} sprite");
            }
            Debug.Log("[EnemyRigA3] census: " + string.Join(", ", count) + $"; reused parasites {parasites}");
            foreach (var kv in Species) Assert.AreEqual(kv.Value.placed, count.TryGetValue(kv.Key, out var n) ? n : 0, kv.Key + " placed");
            Assert.AreEqual(3, parasites, "the three reused Parásitos");

            ClearAround(Site, 22f);
            cero.TryWarpTo(Site + new Vector2(-7f, .1f));
            director.Kael.TryWarpTo(Site + new Vector2(-9f, .1f));
            yield return Hold(.8f);
            var timings = new System.Text.StringBuilder("[EnemyRigA3] states:");
            var seen = new HashSet<string>();

            // 5 · Fragmento Urbano: four planted legs, walks, crouches, leaps, lands
            var fra = Spawn("a3_fragment", Site + new Vector2(4.2f, 0f));
            yield return Hold(.8f);
            var fr = RigOf(fra);
            AssertJointsClosed(fr, "fragment idle");
            Assert.AreEqual(4, fr.PlantedLegs, "four planted legs");
            Capture("fragmento_reposo", (Vector2)fra.transform.position + new Vector2(-.3f, .5f), 1.2f);
            int steps0 = fr.Footsteps;
            cero.TryWarpTo(Site + new Vector2(.4f, .1f));
            bool walkShot = false, crouchShot = false, leapShot = false, landShot = false;
            for (float end = Time.realtimeSinceStartup + 12f; Time.realtimeSinceStartup < end && !(seen.Contains("attack") && seen.Contains("recover"));)
            {
                seen.Add(fr.State);
                Vector2 v = (Vector2)fra.transform.position + new Vector2(-.3f, .5f);
                if (!walkShot && Mathf.Abs(fra.GetComponent<Rigidbody2D>().linearVelocity.x) > .8f && fr.State != "attack" && fr.Footsteps > steps0 + 1) { walkShot = true; Capture("fragmento_caminando", v, 1.2f); }
                if (!crouchShot && fr.State == "windup" && fr.StateTime > .2f) { crouchShot = true; Capture("fragmento_preparando_salto", v, 1.2f); }
                if (!leapShot && fr.State == "attack" && fr.StateTime > .06f) { leapShot = true; Capture("fragmento_saltando", v + new Vector2(0f, .1f), 1.3f); }
                if (!landShot && fr.State == "recover" && fr.StateTime > .1f) { landShot = true; Capture("fragmento_aterrizando", v, 1.2f); }
                yield return null;
            }
            timings.Append($" fragment[{string.Join(",", seen)}] steps={fr.Footsteps - steps0} drift={fr.MaxPlantedDrift:F3} at {fr.MaxDriftAt}");
            Assert.IsTrue(seen.Contains("windup") && seen.Contains("attack"), "the Fragmento crouches and leaps | " + string.Join(",", seen));
            Assert.Greater(fr.Footsteps - steps0, 3, "its legs step as it walks");
            Assert.Less(fr.MaxPlantedDrift, .03f, "a planted foot does not skate | " + fr.MaxDriftAt);
            yield return HurtAndDie(fra, "fragmento", new Vector2(-.3f, .5f), 1.2f);

            // 6 · Patrullero Inmunológico: the carapace closes to guard, braces, bashes, lifts open
            cero.TryWarpTo(Site + new Vector2(-7f, .1f));
            yield return Hold(.4f);
            var pat = Spawn("a3_patroller", Site + new Vector2(3.4f, 0f));
            yield return Hold(.8f);
            var pr = RigOf(pat);
            AssertJointsClosed(pr, "patroller idle");
            Vector2 pv = (Vector2)pat.transform.position + new Vector2(-.15f, .75f);
            Capture("patrullero_reposo", pv, 1.15f);
            foreach (var (state, shot) in new[] { (EnemyState2D.Block, "patrullero_defendiendo"), (EnemyState2D.Windup, "patrullero_preparando_embestida"),
                                                  (EnemyState2D.Attack, "patrullero_embistiendo"), (EnemyState2D.Exposed, "patrullero_expuesto") })
            {
                pat.ScriptedState = state;
                yield return Hold(.45f);
                Capture(shot, pv, 1.15f);
                AssertJointsClosed(pr, "patroller " + state);
                if (state == EnemyState2D.Block) Assert.Greater(pr.CarapaceClosure, 10f, "the carapace closes over the front");
                if (state == EnemyState2D.Attack) Assert.Greater(pr.BonePosture("Hombro"), 12f, "the bash drives the claw forward");
                if (state == EnemyState2D.Exposed) Assert.Less(pr.CarapaceClosure, -15f, "after the bash the carapace lifts open");
            }
            pat.ScriptedState = null;
            Assert.IsNull(pat.transform.Find("Visual/Membrane shield"), "no hand shield");
            yield return HurtAndDie(pat, "patrullero", new Vector2(-.15f, .75f), 1.2f);

            // 7 · Cuchilla de Tejido: both sickles move, each on its own; the leap
            cero.TryWarpTo(Site + new Vector2(-7f, .1f));
            yield return Hold(.4f);
            var bla = Spawn("a3_blade", Site + new Vector2(4.2f, 0f));
            yield return Hold(.8f);
            var br = RigOf(bla);
            AssertJointsClosed(br, "blade idle");
            Assert.AreEqual(2, br.PlantedLegs);
            float fMin = 99f, fMax = -99f, bMin = 99f, bMax = -99f;
            var diff = new List<float>();
            for (float end = Time.realtimeSinceStartup + 1.6f; Time.realtimeSinceStartup < end;)
            {
                float a = br.BoneAngle("Hoz_Derecha"), b = br.BoneAngle("Hoz_Izquierda");
                fMin = Mathf.Min(fMin, a); fMax = Mathf.Max(fMax, a); bMin = Mathf.Min(bMin, b); bMax = Mathf.Max(bMax, b);
                diff.Add(a + b);
                yield return null;
            }
            float dMin = 99f, dMax = -99f;
            foreach (var d in diff) { dMin = Mathf.Min(dMin, d); dMax = Mathf.Max(dMax, d); }
            Assert.Greater(fMax - fMin, 4f, "the front sickle moves");
            Assert.Greater(bMax - bMin, 4f, "the back sickle moves");
            Assert.Greater(dMax - dMin, 3f, "each on its own (never one rigid pair)");
            cero.TryWarpTo(Site + new Vector2(.4f, .1f));
            seen.Clear();
            bool openShot = false, bladeTell = false, bladeHit = false;
            for (float end = Time.realtimeSinceStartup + 12f; Time.realtimeSinceStartup < end && !(seen.Contains("attack") && seen.Contains("recover"));)
            {
                seen.Add(br.State);
                Vector2 v = (Vector2)bla.transform.position + new Vector2(-.2f, .8f);
                if (!openShot && (br.State == "detect" || br.State == "chase")) { openShot = true; Capture("cuchilla_hoces_desplegadas", v, 1.4f); }
                if (!bladeTell && br.State == "windup" && br.StateTime > .18f) { bladeTell = true; Capture("cuchilla_preparando", v, 1.4f); }
                if (!bladeHit && br.State == "attack" && br.StateTime > .05f) { bladeHit = true; Capture("cuchilla_atacando", v, 1.5f); }
                yield return null;
            }
            timings.Append($" blade[{string.Join(",", seen)}] drift={br.MaxPlantedDrift:F3}");
            Assert.IsTrue(seen.Contains("windup") && seen.Contains("attack"), "the Cuchilla crouches and leaps | " + string.Join(",", seen));
            Assert.Less(br.MaxPlantedDrift, .03f, "a planted foot does not skate | " + br.MaxDriftAt);
            yield return HurtAndDie(bla, "cuchilla", new Vector2(-.2f, .8f), 1.4f);

            // 8–10 · Nexo Infeccioso: rest, the burst (contraction, charge, three spores), the interruption, the close pulse
            cero.TryWarpTo(Site + new Vector2(-6.5f, .1f));                    // beyond its senses (8 u from the Nexo)
            yield return Hold(.4f);
            var nex = Spawn("a3_nexus", Site + new Vector2(2.2f, 0f));
            yield return Hold(1.2f);
            var nr = RigOf(nex);
            AssertJointsClosed(nr, "nexus idle");
            Vector2 nv = (Vector2)nex.transform.position + new Vector2(-.3f, 1.3f);
            Capture("nexo_reposo", nv, 1.9f);
            float ves0 = nr.BoneTransform("Vesicula_Posterior").localScale.x, vesMin = 9f, vesMax = -9f, stalkMin = 99f, stalkMax = -99f;
            for (float end = Time.realtimeSinceStartup + 3f; Time.realtimeSinceStartup < end;)
            {
                float sx = nr.BoneTransform("Vesicula_Posterior").localScale.x;
                vesMin = Mathf.Min(vesMin, sx); vesMax = Mathf.Max(vesMax, sx);
                float a = nr.BoneAngle("Tallo_Superior");
                stalkMin = Mathf.Min(stalkMin, a); stalkMax = Mathf.Max(stalkMax, a);
                yield return null;
            }
            Assert.Greater(vesMax - vesMin, .02f, "the vesicle pulses at rest");
            Assert.Greater(stalkMax - stalkMin, 1.5f, "the stalk sways by segments");
            // the burst: Cero in its range, not close enough for the pulse
            cero.TryWarpTo((Vector2)nex.transform.position + new Vector2(-5f, .1f));
            cero.FaceDirection(1);
            int shotsSeen = 0, spores0 = nr.SporesReleased;
            float contractMax = 0f, chargeMax = 0f, openMax = 0f;
            bool chargeShot = false, fireShot = false, tensed = false;
            GameObject lastSpore = null;
            for (float end = Time.realtimeSinceStartup + 14f; Time.realtimeSinceStartup < end && !(nr.SporesReleased - spores0 >= 3 && nr.State == "recover");)
            {
                var sp = GameObject.Find("Spore Wisp - hostile spore");
                if (sp != null && sp != lastSpore) { lastSpore = sp; shotsSeen++; }
                contractMax = Mathf.Max(contractMax, nr.Contraction);
                chargeMax = Mathf.Max(chargeMax, nr.Charge);
                openMax = Mathf.Max(openMax, nr.Openness);
                tensed |= nr.State == "windup" && Mathf.Abs(nr.BonePosture("Conducto_Derecho")) > 3f;
                if (!chargeShot && nr.State == "windup" && nr.Charge > .6f) { chargeShot = true; Capture("nexo_cargando", nv, 1.9f); }
                if (!fireShot && nr.State == "attack" && nr.SporesReleased > spores0) { fireShot = true; Capture("nexo_disparando", nv, 1.9f); }
                yield return null;
            }
            timings.Append($" nexus burst: spores shown {nr.SporesReleased - spores0}, contract {contractMax:F2} charge {chargeMax:F2} open {openMax:F2}");
            Assert.AreEqual(3, nr.SporesReleased - spores0, "three spores leave by the emission duct, one per real shot");
            Assert.Greater(contractMax, .5f, "the vesicle contracts");
            Assert.Greater(chargeMax, .9f, "the charge sac fills");
            Assert.Greater(openMax, .9f, "the emission membrane opens");
            Assert.IsTrue(tensed, "the stalk and ducts tense");
            yield return Hold(.6f);
            // the interruption: a hit during the next tell breaks it (WaveEnemy2D) — the rig drops the charge at once
            int interrupts = nex.InterruptedBursts;
            yield return WaitUntil(() => nex.IsTelegraphing && nr.Charge > .3f, 12f);
            Assert.IsTrue(nex.IsTelegraphing, "a new tell");
            int sporesAtBreak = nr.SporesReleased;
            nex.GetComponent<CombatHealth2D>().ClearInvulnerability();
            nex.GetComponent<CombatHealth2D>().ApplyDamage(1, CombatTeam2D.Protagonists, Vector2.zero, cero.GetComponent<MeleeAttack2D>());
            yield return Hold(.12f);
            Assert.AreEqual(interrupts + 1, nex.InterruptedBursts, "the controller broke the burst");
            Assert.IsTrue(nr.Interrupted, "the rig shows the interruption");
            Assert.Less(nr.Charge, .05f, "the charge is cancelled at once");
            Assert.IsTrue(nr.IsShown("Herida_Interrupcion"), "the wound opens on the vesicle");
            Capture("nexo_interrumpido", nv, 1.9f);
            yield return Hold(1f);
            Assert.AreEqual(sporesAtBreak, nr.SporesReleased, "no shot is shown after the controller broke it");
            // the close pulse: a different gesture
            cero.TryWarpTo((Vector2)nex.transform.position + new Vector2(-1.6f, .1f));
            int pulses0 = nr.PulsesReleased;
            bool pulseTell = false, pulseShot = false;
            for (float end = Time.realtimeSinceStartup + 12f; Time.realtimeSinceStartup < end && nr.PulsesReleased == pulses0;)
            {
                if (!pulseTell && nr.State == "windup" && nex.NexusPulseTell && nr.StateTime > .3f) { pulseTell = true; Capture("nexo_pulso_acumulando", nv, 1.9f); }
                yield return null;
            }
            yield return Hold(.08f);
            if (!pulseShot) { pulseShot = true; Capture("nexo_pulso_liberando", nv, 1.9f); }
            Assert.Greater(nr.PulsesReleased, pulses0, "the close pulse is released (its own gesture)");
            Assert.IsTrue(pulseTell, "the pulse gathers first");
            cero.TryWarpTo(Site + new Vector2(-7f, .1f));
            yield return Hold(.4f);
            yield return HurtAndDie(nex, "nexo", new Vector2(-.3f, 1.3f), 1.9f);

            // 11–12 · Autómata de Contención: guard, bash, the stomp (the foot on the real impact point), exposed recovery
            var aut = Spawn("a3_automaton", Site + new Vector2(3.4f, 0f));
            yield return Hold(1f);
            var ar = RigOf(aut);
            AssertJointsClosed(ar, "automaton idle");
            Vector2 av = (Vector2)aut.transform.position + new Vector2(-.3f, 1.1f);
            Capture("automata_reposo", av, 1.8f);
            aut.ScriptedState = EnemyState2D.Block;
            yield return Hold(.5f);
            Capture("automata_defendiendo", av, 1.8f);
            Assert.Less(ar.BonePosture("Antebrazo"), -25f, "the forearms rise before the body");
            aut.ScriptedState = null;
            yield return Hold(.2f);
            int stomps0 = aut.Stomps;
            bool bashSeen = false, liftShot = false, stompShot = false, exposedShot = false;
            float footLift = 0f;
            for (float end = Time.realtimeSinceStartup + 20f; Time.realtimeSinceStartup < end && !(aut.Stomps > stomps0 && exposedShot);)
            {
                float want = aut.State == EnemyState2D.Recover || aut.State == EnemyState2D.Exposed ? 2.6f : 1.2f;
                if (Mathf.Abs(cero.transform.position.x - aut.transform.position.x) > 3.4f || Mathf.Abs(cero.transform.position.y - aut.transform.position.y) > 1.5f)
                    cero.TryWarpTo((Vector2)aut.transform.position + new Vector2(aut.Facing * want, .1f));
                if (ar.State == "attack" && aut.Stomps == stomps0) bashSeen = true;
                if (ar.State == "windup" && aut.NextIsStomp)
                {
                    var foot = ar.BoneTransform("Pie");
                    footLift = Mathf.Max(footLift, foot.position.y - aut.GetComponent<Collider2D>().bounds.min.y);
                    if (!liftShot && ar.StateTime > .35f) { liftShot = true; Capture("automata_preparando_pisoton", (Vector2)aut.transform.position + new Vector2(-.3f, 1.1f), 1.8f); }
                }
                if (!stompShot && aut.Stomps > stomps0) { stompShot = true; yield return null; Capture("automata_pisoteando", (Vector2)aut.transform.position + new Vector2(-.3f, 1f), 1.9f); }
                if (stompShot && !exposedShot && ar.State == "exposed" && ar.StateTime > .5f) { exposedShot = true; Capture("automata_recuperandose", (Vector2)aut.transform.position + new Vector2(-.3f, 1.1f), 1.8f); }
                yield return null;
            }
            bool waves = Object.FindObjectsByType<GroundWave2D>().Length > 0;
            timings.Append($" automaton: bash={bashSeen} stomps {aut.Stomps - stomps0} shown {ar.StompsShown} footError {ar.StompFootError:F3} lift {footLift:F2}");
            Assert.IsTrue(bashSeen, "it bashes");
            Assert.Greater(aut.Stomps, stomps0, "it stomps (its own AI)");
            Assert.GreaterOrEqual(ar.StompsShown, 1, "the rig shows the stomp");
            Assert.Greater(footLift, .2f, "the foot rises in the wind-up");
            Assert.IsTrue(ar.StompFootError >= 0f && ar.StompFootError < .25f, "the foot comes down on the waves' real origin | " + ar.StompFootError);
            Assert.IsTrue(exposedShot, "the long exposed recovery");
            Debug.Log("[EnemyRigA3] waves present at the stomp: " + waves);
            yield return HurtAndDie(aut, "automata", new Vector2(-.3f, 1.1f), 1.9f);
            Debug.Log(timings.ToString());
            yield return new ExitPlayMode();
        }

        // ================================================================== real speed, several on screen, the cost
        [UnityTest, Timeout(420000)]
        public IEnumerator Act3Enemies_RealTimeAndCost()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssEnemyRigA3b_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return LoadAct3();
            var cero = director.Cero;
            ClearAround(Site, 22f);
            foreach (var (profile, offset, cero0, name, size) in new[] { ("a3_nexus", new Vector2(2.2f, 0f), -2.8f, "nexo", 2f),
                                                                         ("a3_automaton", new Vector2(3.4f, 0f), -1.2f, "automata", 2f),
                                                                         ("a3_fragment", new Vector2(4.2f, 0f), -3.8f, "fragmento", 1.4f),
                                                                         ("a3_blade", new Vector2(4.2f, 0f), -3.8f, "cuchilla", 1.6f) })
            {
                cero.TryWarpTo(Site + offset + new Vector2(cero0, .1f));
                yield return Hold(.4f);
                var e = Spawn(profile, Site + offset);
                yield return null;
                yield return null;
                var rig = RigOf(e);
                Assert.NotNull(rig, name + " articulated");
                int frame = 0, attacks = 0;
                string prev = rig.State;
                float stop = float.MaxValue;
                // the Autómata alternates bash and stomp: film until its stomp; the others until their first attack
                for (float next = Time.realtimeSinceStartup, end = next + 14f; Time.realtimeSinceStartup < end && Time.realtimeSinceStartup < stop;)
                {
                    bool attacked = rig.State == "attack" && prev != "attack" || prev == "windup" && rig.State == "recover";
                    if (attacked) attacks++;
                    if (stop == float.MaxValue && (profile == "a3_automaton" ? e.Stomps > 0 : attacks > 0)) stop = Time.realtimeSinceStartup + 1.4f;
                    if (profile == "a3_automaton" && Mathf.Abs(cero.transform.position.x - e.transform.position.x) > 3.4f)
                        cero.TryWarpTo((Vector2)e.transform.position + new Vector2(e.Facing * 1.2f, .1f));
                    prev = rig.State;
                    if (Time.realtimeSinceStartup >= next)
                    {
                        next = Time.realtimeSinceStartup + .1f;
                        Capture($"rt_{name}_{frame++:00}_{rig.State}", (Vector2)e.transform.position + new Vector2(-.6f, size * .6f), size);
                    }
                    yield return null;
                }
                Assert.Greater(attacks, 0, name + " attacked at real speed");
                Object.Destroy(e.gameObject);
                yield return Hold(.3f);
            }

            // several on screen
            cero.TryWarpTo(Site + new Vector2(-8f, .1f));
            yield return Hold(.3f);
            var group = new List<WaveEnemy2D>
            {
                Spawn("a3_automaton", Site + new Vector2(-3.2f, 0f)), Spawn("a3_fragment", Site + new Vector2(-1.2f, 0f)),
                Spawn("a3_patroller", Site + new Vector2(.8f, 0f)), Spawn("a3_blade", Site + new Vector2(2.8f, 0f)),
                Spawn("a3_nexus", Site + new Vector2(5f, 0f)),
            };
            yield return Hold(1.2f);
            Capture("varios_en_pantalla", Site + new Vector2(.6f, 1.3f), 3.6f);
            cero.TryWarpTo(Site + new Vector2(-5f, .1f));
            yield return Hold(1.4f);
            Capture("varios_en_pantalla_combate", Site + new Vector2(.6f, 1.3f), 3.6f);

            // the cost: every Act III rig of the map ticked for a frame; no garbage per frame
            var rigs = new List<EnemyRig2D>();
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
                if (RigOf(e) is EnemyRig2D r && r.RigId.StartsWith("a3_")) rigs.Add(r);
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
            Debug.Log($"[EnemyRigA3] {rigs.Count} Act III rigs ({pieces} pieces): {ms:F3} ms per frame for all, {(gc1 - gc0) / 300f:F1} B/frame; " +
                      $"with the group on screen {sum / Mathf.Max(1, frames) * 1000f:F1} ms avg, {worst * 1000f:F1} ms worst (editor, batch)");
            Assert.Less(ms, 1.5f, "the Act III rigs cost little");
            Assert.Less((gc1 - gc0) / 300f, 64f, "no garbage per frame from the rigs");
            foreach (var e in group) if (e != null) Object.Destroy(e.gameObject);
            yield return new ExitPlayMode();
        }
    }
}
