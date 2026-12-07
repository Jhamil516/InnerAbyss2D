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
    /// Acto II regional bestiary (guion §6): every regional look is visible on its body and keeps its species' AI,
    /// the Raíz Enferma warns before it erupts, hurts in its lane and withers for good under Kael's purifying cut,
    /// and the music director follows the region. Close-up captures for review.
    /// </summary>
    public sealed class InnerAbyssAct2BestiaryTests
    {
        private const float F = 27.2f;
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

        private static IEnumerator WaitFor(System.Func<bool> condition, float timeout)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (Time.realtimeSinceStartup < end && !condition())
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
        public IEnumerator Act2_Bestiary_RootsAndMusic()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssAct2E_" + System.Guid.NewGuid().ToString("N"));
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
            foreach (var f in new[] { GameSession.CeroSwordFlag, SisterSwordCeremony2D.MeetingFlag, "act1.boss.crimson_sentinel", "act1.complete",
                                      "act2.entered", "act2.mirador", "ability.double_jump" })
                GameSession.SetFlag(f);
            GameSession.UnlockPower(PowerIds.KaelPurifyingCut);
            var director = GameplayDirector2D.Instance;
            director.ApplyWeaponState();
            var cero = director.Cero;
            var kael = director.Kael;

            // 1. every regional look is on stage, visible, with the species' AI
            var expected = new Dictionary<string, WaveEnemyKind2D>
            {
                { "a2_sporeling", WaveEnemyKind2D.FloatingParasite }, { "a2_volatile", WaveEnemyKind2D.FloatingParasite },
                { "a2_guardian", WaveEnemyKind2D.ImmuneSentinel }, { "a2_tracker", WaveEnemyKind2D.MacrophageTracker },
                { "a2_burst", WaveEnemyKind2D.SporeWisp }, { "a2_mushroom", WaveEnemyKind2D.CorruptedFragment }
            };
            var found = new Dictionary<string, WaveEnemy2D>();
            foreach (var e in Object.FindObjectsByType<WaveEnemy2D>())
                if (!string.IsNullOrEmpty(e.AnimationProfile) && !found.ContainsKey(e.AnimationProfile)) found[e.AnimationProfile] = e;
            foreach (var kv in expected)
            {
                Assert.IsTrue(found.ContainsKey(kv.Key), "regional enemy on stage: " + kv.Key);
                var enemy = found[kv.Key];
                Assert.AreEqual(kv.Value, enemy.Kind, kv.Key + " keeps its species' behaviour");
                var anim = enemy.GetComponentInChildren<EnemyAnimator2D>();
                Assert.NotNull(anim, kv.Key + " is animated");
                // the articulated body (2026-12-06) or, without its art, the warp mesh
                Assert.IsTrue(anim.Rig != null || anim.Warp != null, kv.Key + " has a visible body (rig or warp mesh)");
                var bounds = new Bounds(enemy.transform.position, Vector3.zero);
                bool shown = false;
                if (anim.Rig != null)
                {
                    foreach (var r in anim.Rig.Renderers)
                        if (r.enabled) { if (shown) bounds.Encapsulate(r.bounds); else bounds = r.bounds; shown = true; }
                }
                else
                {
                    var mesh = anim.Warp.GetComponent<Renderer>();
                    if (mesh != null && mesh.enabled) { bounds = mesh.bounds; shown = true; }
                }
                Assert.IsTrue(shown && bounds.size.y > .5f, kv.Key + " is visible with a real size | " + bounds.size);
            }
            Assert.AreEqual("hunter", found["a2_volatile"].Variant, "the current hunter dives faster with a longer wind-up");

            // close-ups (the camera follows the active protagonist)
            foreach (var kv in found)
            {
                if (!expected.ContainsKey(kv.Key)) continue;
                var e = kv.Value;
                if (e == null) continue;   // the companion's assist may have defeated it during an earlier close-up
                Vector2 at = e.transform.position;
                cero.TryWarpTo(at + new Vector2(-3.2f, 0f));
                kael.TryWarpTo(at + new Vector2(-4.2f, 0f));
                yield return Wait(1.2f);
                Capture("act2_bestiary_" + kv.Key);
            }

            // 2. Raíz Enferma (C03): warns, erupts in its lane and hurts, then Kael's cut withers it for good
            DiseasedRoot2D root = null;
            foreach (var r in Object.FindObjectsByType<DiseasedRoot2D>()) if (r.Id == "act2.root.intervention") root = r;
            Assert.NotNull(root, "the diseased roots are spawned from the level data");
            Assert.IsFalse(root.Disabled, "the root starts alive");
            var ceroHealth = cero.GetComponent<CombatHealth2D>();
            ceroHealth.RestoreFull(0f);
            int hp = ceroHealth.CurrentHealth;
            cero.TryWarpTo(new Vector2(root.transform.position.x, F + .1f));
            kael.TryWarpTo(new Vector2(root.transform.position.x - 3.4f, F + .1f));
            yield return WaitFor(() => root.State == DiseasedRootState2D.Warn, 3.5f);   // may be resting after a close-up passed by
            Assert.AreEqual(DiseasedRootState2D.Warn, root.State, "it warns before erupting");
            Capture("act2_root_warn");
            yield return WaitFor(() => ceroHealth.CurrentHealth < hp, 2.5f);
            Assert.Less(ceroHealth.CurrentHealth, hp, "standing in the lane hurts");
            Capture("act2_root_erupt");
            ceroHealth.RestoreFull(3f);
            director.Switcher.SetActiveCharacter(kael);
            yield return Wait(.3f);
            kael.TryWarpTo(new Vector2(root.transform.position.x - 1.4f, F + .1f));
            kael.FaceDirection(1);
            var loadout = kael.GetComponent<PowerLoadout2D>();
            Assert.IsTrue(loadout.TrySelect(1), "Kael equips the Corte purificador");
            GameSession.RestoreEnergyFull();
            yield return Wait(.2f);
            Assert.IsTrue(kael.GetComponent<CharacterPower2D>().TryActivate(), "the purifying cut fires");
            Assert.IsTrue(root.Disabled, "the cut withers the root");
            Assert.IsTrue(GameSession.HasFlag(root.Id), "and it stays withered (saved)");
            yield return Wait(.6f);
            Capture("act2_root_withered");

            // 3. music follows the region (tracks are optional files: the context changes either way)
            var music = MusicDirector2D.Instance;
            Assert.NotNull(music, "the music director exists in every scene");
            kael.TryWarpTo(new Vector2(100f, -3.1f));
            yield return WaitFor(() => music.Context == MusicContext2D.ForestBreath, 2f);
            Assert.AreEqual(MusicContext2D.ForestBreath, music.Context, "Bosque Respirante music");
            kael.TryWarpTo(new Vector2(190f, F + .1f));
            yield return WaitFor(() => music.Context == MusicContext2D.ForestWithered, 2f);
            Assert.AreEqual(MusicContext2D.ForestWithered, music.Context, "withered region music");
            kael.TryWarpTo(new Vector2(40f, 0f));
            yield return WaitFor(() => music.Context == MusicContext2D.ActOne, 2f);
            Assert.AreEqual(MusicContext2D.ActOne, music.Context, "Act I music");
            Debug.Log("[Music] tracks present: menu=" + (MusicDirector2D.Load(MusicContext2D.Menu) != null)
                      + " act1=" + (MusicDirector2D.Load(MusicContext2D.ActOne) != null) + " current=" + music.CurrentTrack);
            yield return new ExitPlayMode();
        }
    }
}
