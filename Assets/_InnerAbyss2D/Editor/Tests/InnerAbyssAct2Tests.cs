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

            // 2. walking from the arena into A01 triggers the first-breath reveal once
            cero.TryWarpTo(new Vector2(85.65f, -3.1f));   // just past the arena bounds, the Sentinel stays asleep
            kael.TryWarpTo(new Vector2(88.4f, -3.1f));
            yield return Wait(.3f);
            // the active protagonist ignores automated input: push it through the doorway physically
            float walk = 0f;
            while (cero.transform.position.x < 91.5f && walk < 4f)
            {
                walk += Time.deltaTime;
                cero.ApplyImpulseVelocity(new Vector2(6.5f, cero.Velocity.y));
                yield return null;
            }
            // past the door (x 87.15); the first-breath reveal then takes the camera and holds the body
            Assert.Greater(cero.transform.position.x, 88.2f, "Cero walks through the opened threshold into the forest | x=" + cero.transform.position.x);
            yield return Wait(.8f);
            Capture("act2_a01_reveal");
            yield return Wait(4.5f);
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
            yield return new ExitPlayMode();
        }
    }
}
