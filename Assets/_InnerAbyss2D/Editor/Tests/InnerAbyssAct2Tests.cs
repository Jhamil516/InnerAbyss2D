using System.Collections;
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
    /// Acto II, zona A (Raíces del Aliento, A01–A04): the Act I arena opens east only after the
    /// Sentinel, the forest is reached on foot, the breathing bladder moves, the air current lifts
    /// both protagonists and lets them sink when holding down, the Refugio del Suspiro is the
    /// illustrated lotus sanctuary, and the first-breath reveal plays once. Captures for review.
    /// </summary>
    public sealed class InnerAbyssAct2Tests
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
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Object.Destroy(rt);
        }

        [UnityTest]
        public IEnumerator Act2_ZoneA_BreathingForest()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct2_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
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
            GameSession.SetFlag(GameSession.CeroSwordFlag);
            GameSession.SetFlag(SisterSwordCeremony2D.MeetingFlag);
            var director = GameplayDirector2D.Instance;
            director.ApplyWeaponState();
            var cero = director.Cero;
            var kael = director.Kael;

            // 1. the forest is sealed behind the Sentinel: the threshold door stays shut until it falls
            FlowDoor2D door = null;
            foreach (var d in Object.FindObjectsByType<FlowDoor2D>()) if (d.Id == "act2.door.breath_threshold") door = d;
            Assert.NotNull(door, "the Act I arena has an eastern door to the Bosque Respirante");
            Assert.IsFalse(door.IsOpen, "sealed while the Crimson Sentinel guards the barrier");
            GameSession.SetFlag("act1.boss.crimson_sentinel");
            yield return Wait(1.2f);
            Assert.IsTrue(door.IsOpen, "the Sentinel's defeat opens the way east");

            // 1b. regression: completing Act I (sample + Sentinel) on the arena's exit must not stop the player
            // (it used to open a full-screen «Act I results» with MENÚ PRINCIPAL selected, sending players to the menu)
            var objectives = Object.FindAnyObjectByType<Act1ObjectiveController2D>();
            Assert.NotNull(objectives);
            objectives.RegisterSample();
            objectives.RegisterEnemyDefeated();
            var flow = Object.FindAnyObjectByType<Act1GameFlow2D>();
            Assert.IsTrue(flow.CanExit);
            flow.CompleteLevel();
            yield return Wait(.3f);
            Assert.IsTrue(GameSession.HasFlag("act1.complete"), "Act I is recorded as complete");
            Assert.IsFalse(director.IsLocked, "completing Act I never locks the protagonists");
            Assert.IsFalse(Ui.Results.IsOpen, "no blocking results screen between Act I and Act II");

            // 2. walking from the arena into A01 triggers the first-breath reveal once
            cero.TryWarpTo(new Vector2(85.65f, -3.1f));   // just past the arena bounds, the Sentinel stays asleep
            kael.TryWarpTo(new Vector2(88.4f, -3.1f));
            yield return Wait(.3f);
            // walk (no warps) from the arena through the threshold and across the whole A01: the active
            // protagonist ignores automated input, so it is pushed physically; the push pauses while the
            // first-breath reveal holds the camera and the body (regression: an invisible «Right boundary»
            // wall from the original scene stood at x 90 and stopped players right after the door)
            float walk = 0f, revealSeenAt = -1f, lastX = cero.transform.position.x, stuck = 0f;
            while (cero.transform.position.x < 104f && walk < 18f)
            {
                walk += Time.deltaTime;
                if (Ui.Dialogue.IsOpen) Ui.Dialogue.Skip();
                if (director.IsLocked)
                {
                    if (revealSeenAt < 0f) { revealSeenAt = walk; Capture("act2_a01_reveal"); }
                    yield return null;
                    continue;
                }
                cero.ApplyImpulseVelocity(new Vector2(6.5f, cero.Velocity.y));
                // small hops over the root lips, as a player would
                float x = cero.transform.position.x;
                stuck = Mathf.Abs(x - lastX) < .002f ? stuck + Time.deltaTime : 0f;
                lastX = x;
                if (stuck > .25f && cero.IsGrounded) { cero.ApplyImpulseVelocity(new Vector2(6.5f, 9f)); stuck = 0f; }
                yield return null;
            }
            Assert.Greater(cero.transform.position.x, 104f,
                "Cero walks from the arena across the Umbral del Primer Aliento (no invisible wall) | x=" + cero.transform.position.x);
            Assert.IsTrue(GameSession.HasFlag("act2.entered"), "Act2_Entered persisted by the first-breath reveal");
            Assert.AreEqual("Bosque Respirante", director.Layout.AreaNameAt(cero.transform.position.x), "region name");
            Capture("act2_a01_threshold");

            // 3. A02: the breathing bladder rises and falls
            MovingPlatform2D bladder = null;
            foreach (var m in Object.FindObjectsByType<MovingPlatform2D>()) if (m.Id == "act2.mover.breath_bladder") bladder = m;
            Assert.NotNull(bladder);
            float y0 = bladder.transform.position.y;
            yield return Wait(2.5f);
            Assert.Greater(Mathf.Abs(bladder.transform.position.y - y0), .3f, "the bladder breathes (moves)");
            cero.TryWarpTo(new Vector2(110.5f, -3.1f));
            kael.TryWarpTo(new Vector2(109.0f, -3.1f));
            yield return Wait(1.2f);
            Capture("act2_a02_garden");

            // 4. A03: the current lifts both protagonists; holding down lets them sink
            AirCurrent2D current = Object.FindAnyObjectByType<AirCurrent2D>();
            Assert.NotNull(current, "the Nido de Corrientes has an air current");
            var follower = kael.GetComponent<CompanionFollower2D>();
            follower.enabled = false;
            cero.TryWarpTo(new Vector2(127.2f, -3.0f));
            kael.TryWarpTo(new Vector2(126.4f, -3.0f));
            yield return Wait(.2f);
            float start = cero.transform.position.y, kaelStart = kael.transform.position.y;
            yield return Wait(2.6f);
            Assert.Greater(cero.transform.position.y, start + 6f, "the current carries Cero up | y=" + cero.transform.position.y);
            Assert.Greater(kael.transform.position.y, kaelStart + 6f, "and Kael | y=" + kael.transform.position.y);
            Capture("act2_a03_current");
            float top = kael.transform.position.y;
            float sink = 0f;
            while (sink < 1.4f) { sink += Time.deltaTime; kael.SetAutomatedVertical(-1f); yield return null; }
            kael.SetAutomatedVertical(0f);
            Assert.Less(kael.transform.position.y, top - .5f, "holding down inside the current sinks gently | y=" + kael.transform.position.y);
            follower.enabled = true;

            // 5. A04: the illustrated lotus sanctuary, Refugio del Suspiro
            Sanctuary2D refuge = null;
            foreach (var s in Object.FindObjectsByType<Sanctuary2D>()) if (s.Id == "act2.sanctuary.breath") refuge = s;
            Assert.NotNull(refuge, "Refugio del Suspiro exists");
            bool lotus = false;
            foreach (var r in refuge.GetComponentsInChildren<SpriteRenderer>()) if (r.sprite != null && r.sprite.name.Contains("shrine_lotus")) lotus = true;
            Assert.IsTrue(lotus, "the refuge is the lotus shrine from the Act II kit");
            cero.TryWarpTo(new Vector2(138.0f, -3.1f));
            kael.TryWarpTo(new Vector2(136.6f, -3.1f));
            yield return Wait(1.5f);
            Capture("act2_a04_refuge");

            // ---------------------------------------------------------------- zone B: Copas Alveolares
            // 6. B01 trunk above the current, then B02: the double pulse grants the double jump to BOTH
            cero.TryWarpTo(new Vector2(134.8f, 14.4f));
            kael.TryWarpTo(new Vector2(133.6f, 14.4f));
            yield return Wait(1.2f);
            Capture("act2_b01_trunk");
            Assert.AreEqual(0, cero.ExtraAirJumps, "no double jump before the Copas");
            cero.TryWarpTo(new Vector2(152.6f, 14.4f));
            kael.TryWarpTo(new Vector2(150.6f, 14.4f));
            yield return Wait(1.5f);
            Assert.IsTrue(GameSession.HasFlag("ability.double_jump"), "the double pulse grants the double jump");
            Assert.AreEqual(1, cero.ExtraAirJumps, "Cero can jump again in the air");
            Assert.AreEqual(1, kael.ExtraAirJumps, "and Kael too (shared milestone)");
            Capture("act2_b02_canopy");

            // 7. the shortcut lift to the Refugio sleeps until it is woken from B02
            MovingPlatform2D lift = null;
            foreach (var m in Object.FindObjectsByType<MovingPlatform2D>()) if (m.Id == "act2.mover.refuge_lift") lift = m;
            Assert.NotNull(lift);
            Assert.IsFalse(lift.IsAwake, "the lift sleeps at the Refugio until woken from above");
            MoverValve2D valve = null;
            foreach (var v in Object.FindObjectsByType<MoverValve2D>()) if (v.CanInteract && Mathf.Abs(v.transform.position.x - 150f) < .5f) valve = v;
            Assert.NotNull(valve, "the lever stands in the Copas");
            valve.Interact(cero);
            Assert.IsTrue(lift.IsAwake, "woken: persistent shortcut between the Copas and the Refugio");

            // 8. B04 Mirador: the panorama and the friendship scene play once
            cero.TryWarpTo(new Vector2(164.6f, 18.7f));
            kael.TryWarpTo(new Vector2(163.2f, 18.7f));
            yield return Wait(.9f);
            Capture("act2_b04_mirador");
            yield return Wait(4.5f);
            Assert.IsTrue(GameSession.HasFlag("act2.mirador"), "Act2_MiradorSeen");

            // 9. B05 bridge and B06 secret chamber with the Bosque Respirante memory core
            cero.TryWarpTo(new Vector2(165.4f, 27.3f));
            kael.TryWarpTo(new Vector2(164.2f, 27.3f));
            yield return Wait(1.2f);
            Capture("act2_b05_bridge");
            bool core = false;
            foreach (var c in Object.FindObjectsByType<MemoryCore2D>()) if (c.transform.position.x > 160f) core = true;
            Assert.IsTrue(core, "the Cámara del Eco Hueco keeps the forest's memory core");
            cero.TryWarpTo(new Vector2(172.6f, 35.1f));
            kael.TryWarpTo(new Vector2(171.6f, 35.1f));
            yield return Wait(1.4f);
            Assert.IsTrue(GameSession.HasFlag("act2.dialogue.echo"), "the echo chamber scene played");
            Capture("act2_b06_echo");

            // 10. Luma's lumen flower (optional errand of the Acto I) and her thanks
            StoryPickup2D flower = null;
            foreach (var f in Object.FindObjectsByType<StoryPickup2D>()) flower = f;
            Assert.NotNull(flower, "the lumen flower grows in the Puente de Venas");
            cero.TryWarpTo((Vector2)flower.transform.position + new Vector2(0f, -.4f));
            yield return Wait(.8f);
            Assert.IsTrue(GameSession.HasFlag("act1.quest.luma_flower"), "picked up the lumen flower");
            cero.TryWarpTo(new Vector2(52.6f, -3.1f));
            kael.TryWarpTo(new Vector2(51.2f, -3.1f));
            yield return Wait(1.6f);
            Assert.IsTrue(GameSession.HasFlag("act1.quest.luma_flower.done"), "Luma thanks Cero for the flower");

            // ---------------------------------------------------------------- zone C: Membranas Marchitas
            GameSession.SetFlag(Synchrony2D.UnlockFlag);
            // 11. C01: first withering
            cero.TryWarpTo(new Vector2(181.6f, 27.3f));
            kael.TryWarpTo(new Vector2(180.2f, 27.3f));
            yield return Wait(1.4f);
            Assert.IsTrue(GameSession.HasFlag("act2.dialogue.withered"), "Act2_InfectionFound");
            Assert.AreEqual("Membranas Marchitas", director.Layout.AreaNameAt(183f), "the withered region has its own name");
            Capture("act2_c01_withered");

            // 12. C02: the infected focus awakens Infiltración; only Cero passes the emerald veil
            AbilityGate2D Gate(string id) { foreach (var g in Object.FindObjectsByType<AbilityGate2D>()) if (g.Id == id) return g; return null; }
            var emerald = Gate("act2.gate.emerald_veil");
            Assert.NotNull(emerald);
            Assert.IsFalse(emerald.IsOpen);
            cero.TryWarpTo(new Vector2(195.6f, 27.3f));
            yield return Wait(1.4f);
            Assert.IsTrue(GameSession.IsPowerUnlocked(PowerIds.CeroInfiltration), "Power_Cero_Infiltration");
            director.Switcher.SetActiveCharacter(kael);
            yield return Wait(.2f);
            kael.TryWarpTo(new Vector2(199.4f, 27.3f));
            for (float t = 0f; t < .6f; t += Time.deltaTime) { kael.ApplyImpulseVelocity(new Vector2(4f, kael.Velocity.y)); yield return null; }
            Assert.IsFalse(emerald.IsOpen, "Kael cannot infiltrate the veil");
            director.Switcher.SetActiveCharacter(cero);
            yield return Wait(.2f);
            cero.TryWarpTo(new Vector2(199.4f, 27.3f));
            for (float t = 0f; t < .6f && !emerald.IsOpen; t += Time.deltaTime) { cero.ApplyImpulseVelocity(new Vector2(4f, cero.Velocity.y)); yield return null; }
            Assert.IsTrue(emerald.IsOpen, "Cero infiltrates the emerald veil");
            Capture("act2_c02_veil");

            // 13. C03: the immune station awakens the Corte purificador; Kael cleans the crust (2 energy)
            cero.TryWarpTo(new Vector2(207.8f, 27.3f));
            kael.TryWarpTo(new Vector2(206.6f, 27.3f));
            yield return Wait(1.4f);
            Assert.IsTrue(GameSession.IsPowerUnlocked(PowerIds.KaelPurifyingCut), "Power_Kael_PurifyingSlash");
            cero.TryWarpTo(new Vector2(210.6f, 27.3f));
            yield return Wait(1.4f);
            Assert.IsTrue(GameSession.HasFlag("act2.dialogue.false_healing"), "Act2_FirstFalseHealingSeen");
            var crust = Gate("act2.gate.intervention_crust");
            director.Switcher.SetActiveCharacter(kael);
            yield return Wait(.2f);
            var kaelPower = kael.GetComponent<CharacterPower2D>();
            var loadout = kael.GetComponent<PowerLoadout2D>();
            Assert.IsTrue(loadout.TrySelect(1), "Kael equips the Corte purificador");
            kael.TryWarpTo(new Vector2(212.4f, 27.3f));
            kael.FaceDirection(1);
            GameSession.RestoreEnergyFull();
            yield return Wait(.2f);
            int energyBefore = GameSession.Energy;
            Assert.IsTrue(kaelPower.TryActivate(), "the cut fires");
            Assert.AreEqual(energyBefore - BalanceConfig.PurifyingCutEnergyCost, GameSession.Energy, "it costs 2 shared energy");
            Assert.IsTrue(crust.IsOpen, "the purifying cut dissolves the infected crust");
            Capture("act2_c03_purify");

            // 14. C04: Sincronía puzzle — high conduit (Cero), floor crust (Kael), then F together
            var sphincter = Gate("act2.gate.twin_sphincter");
            var sync = Synchrony2D.Instance;
            director.Switcher.SetActiveCharacter(cero);
            yield return Wait(.2f);
            cero.TryWarpTo(new Vector2(225.4f, 27.3f));
            kael.TryWarpTo(new Vector2(224.4f, 27.3f));
            yield return Wait(.3f);
            sync.ResetCooldown();
            Assert.IsTrue(sync.TryPerform());
            yield return Wait(1.0f);
            Assert.IsFalse(sphincter.IsOpen, "the twin sphincter waits for both tasks");
            cero.TryWarpTo(new Vector2(219.4f, 30.7f));
            for (float t = 0f; t < .8f && !Gate("act2.gate.shadow_veil").IsOpen; t += Time.deltaTime) { cero.ApplyImpulseVelocity(new Vector2(4f, cero.Velocity.y)); yield return null; }
            Assert.IsTrue(Gate("act2.gate.shadow_veil").IsOpen, "Cero infiltrates the high conduit");
            director.Switcher.SetActiveCharacter(kael);
            yield return Wait(.6f);
            kael.TryWarpTo(new Vector2(222.2f, 27.3f));
            kael.FaceDirection(1);
            GameSession.RestoreEnergyFull();
            yield return Wait(4.2f);   // power cooldown
            Assert.IsTrue(kaelPower.TryActivate());
            Assert.IsTrue(Gate("act2.gate.shadow_crust").IsOpen, "Kael purifies the floor crust");
            director.Switcher.SetActiveCharacter(cero);
            yield return Wait(.2f);
            cero.TryWarpTo(new Vector2(225.4f, 27.3f));
            kael.TryWarpTo(new Vector2(224.4f, 27.3f));
            yield return Wait(.3f);
            sync.ResetCooldown();
            Assert.IsTrue(sync.TryPerform());
            yield return Wait(1.0f);
            Assert.IsTrue(sphincter.IsOpen, "both tasks done: the Synchrony opens the twin sphincter");
            Capture("act2_c04_synchrony");
            cero.TryWarpTo(new Vector2(228.2f, 27.3f));
            yield return Wait(1.6f);
            Assert.IsTrue(GameSession.HasFlag("act2.synchrony_solved"), "Act2_SynchronySolved");

            // 15. C05: the silent tissue below, Sira's echo
            cero.TryWarpTo(new Vector2(200.0f, 18.7f));
            kael.TryWarpTo(new Vector2(198.8f, 18.7f));
            yield return Wait(1.4f);
            Assert.IsTrue(GameSession.HasFlag("act2.dialogue.silent_echo"), "Sira's echo in the Tejido Silencioso");
            Capture("act2_c05_silent");
            yield return new ExitPlayMode();
        }
    }
}
