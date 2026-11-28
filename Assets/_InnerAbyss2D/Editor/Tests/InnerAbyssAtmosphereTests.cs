using System.Collections;
using System.IO;
using InnerAbyss2D.Core;
using InnerAbyss2D.Gameplay;
using InnerAbyss2D.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace InnerAbyss2D.EditorTests
{
    /// <summary>
    /// The cinematic atmosphere (runtime post-process volume + foreground silhouettes) is installed
    /// in Act I, never hides the active protagonist, and the three standard rooms (Cápsula, Pozo,
    /// Pliegue del Encuentro) are captured wide and at gameplay zoom for visual review.
    /// Scenes and profile assets on disk are not modified.
    /// </summary>
    public sealed class InnerAbyssAtmosphereTests
    {
        private static IEnumerator WaitRealtime(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        private static void Capture(string name, Vector2 focus, float orthoSize)
        {
            var dir = System.Environment.GetEnvironmentVariable("INNER_ABYSS_CAPTURE_DIR");
            if (string.IsNullOrEmpty(dir) && File.Exists("Library/InnerAbyss_CaptureDir.txt")) dir = File.ReadAllText("Library/InnerAbyss_CaptureDir.txt").Trim();
            var cam = Camera.main;
            if (string.IsNullOrEmpty(dir) || cam == null) return;
            Directory.CreateDirectory(dir);
            var rt = new RenderTexture(1280, 720, 24);
            var previous = cam.targetTexture;
            Vector3 previousPosition = cam.transform.position;
            float previousSize = cam.orthographicSize;
            cam.transform.position = new Vector3(focus.x, focus.y, previousPosition.z);
            cam.orthographicSize = orthoSize;
            // silhouettes follow the camera in LateUpdate; re-place them for this off-frame render
            AtmosphereFx2D.Instance?.SendMessage("LateUpdate", SendMessageOptions.DontRequireReceiver);
            cam.targetTexture = rt;
            cam.Render();
            cam.transform.position = previousPosition;
            cam.orthographicSize = previousSize;
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            cam.targetTexture = previous;
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
        }

        [UnityTest]
        public IEnumerator Act1_AtmosphereFramesRoomsWithoutHidingPlay()
        {
            string tempRoot = Path.Combine(Path.GetTempPath(), "InnerAbyssAtmos_" + System.Guid.NewGuid().ToString("N"));
            SaveSystem.RootOverride = tempRoot;
            yield return new EnterPlayMode();
            GameSession.StartNew(SaveSystem.DebugSlot);
            // the meeting with Kael is done: walking the fold must not start the sword cutscene (it owns the camera)
            GameSession.SetFlag(GameSession.CeroSwordFlag);
            GameSession.SetFlag(SisterSwordCeremony2D.MeetingFlag);
            var previous = GameplayDirector2D.Instance;
            var load = SceneManager.LoadSceneAsync("SC_Act1_Prototype");
            while (!load.isDone) yield return null;
            float deadline = Time.realtimeSinceStartup + 15f;
            while (Time.realtimeSinceStartup < deadline &&
                   (GameplayDirector2D.Instance == null || GameplayDirector2D.Instance == previous || Object.FindAnyObjectByType<AbyssUiRoot>() == null))
                yield return null;
            yield return null;
            PrologueCinematic2D.Skip();
            yield return WaitRealtime(.5f);
            var ui = Object.FindAnyObjectByType<AbyssUiRoot>();
            if (ui != null && ui.Dialogue.IsOpen) ui.Dialogue.Skip();
            var director = GameplayDirector2D.Instance;

            var fx = AtmosphereFx2D.Instance;
            Assert.NotNull(fx, "atmosphere installed with the level");
            Assert.IsTrue(fx.PostProcessingActive, "global post-process volume active");
            Assert.IsTrue(Camera.main.GetUniversalAdditionalCameraData().renderPostProcessing, "camera renders post-processing");
            Assert.GreaterOrEqual(fx.SilhouetteCount, 10, "rooms are framed by foreground silhouettes");

            // no placeholder art in the playfield: scene TEMP_* blocks or Unity primitive sprites
            // (blank-texture health bars are deliberate UI and excluded)
            var placeholders = new System.Text.StringBuilder();
            foreach (var r in Object.FindObjectsByType<SpriteRenderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || r.sprite == null || r.color.a < .05f) continue;
                if (r.GetComponentInParent<WorldHealthBar2D>() != null || r.transform.parent != null && r.transform.parent.name.Contains("Vitality")) continue;
                string sprite = r.sprite.name;
                bool placeholder = sprite.StartsWith("TEMP_") || sprite == "Square" || sprite == "Circle" || sprite == "Triangle" || sprite == "Capsule";
                if (!placeholder) continue;
                var path = r.name;
                for (var t = r.transform.parent; t != null; t = t.parent) path = t.name + "/" + path;
                placeholders.AppendLine($"{path} ({sprite}) at {r.transform.position}");
            }
            Assert.AreEqual(0, placeholders.Length, "placeholder sprites visible:\n" + placeholders);

            // the three standard rooms, wide and at gameplay zoom
            Capture("std_capsule_wide", new Vector2(-58f, 1.5f), 7f);
            Capture("std_shaft_wide", new Vector2(-48f, 3f), 7f);
            Capture("std_fold_wide", new Vector2(-10f, 0f), 9f);
            Capture("std_fold_right", new Vector2(2f, -.5f), 5f);
            Capture("std_fold_left", new Vector2(-20f, -.8f), 5f);
            Capture("std_fold_exit_conduits", new Vector2(10f, 1.2f), 4.5f);

            // walk the protagonist across the fold: a silhouette in front of him must fade
            var cero = director.Active;
            foreach (var x in new[] { -26f, -18f, -10f, -4f, 2f, 7f })
            {
                cero.TryWarpTo(new Vector2(x, -2.9f));
                yield return WaitRealtime(1.2f);
                Vector3 hero = cero.transform.position + Vector3.up * .8f;
                foreach (var r in fx.GetComponentsInChildren<SpriteRenderer>())
                {
                    if (!r.enabled) continue;
                    var b = r.bounds;
                    b.Expand(new Vector3(.2f, .2f, 10f));
                    if (b.Contains(new Vector3(hero.x, hero.y, b.center.z)))
                        Assert.Less(r.color.a, .5f, $"{r.name} fades while the hero at x={x} is behind it");
                }
                Capture($"std_fold_play_{x:+00;-00}", (Vector2)Camera.main.transform.position, Camera.main.orthographicSize);
            }

            // the deep conduits at gameplay zoom (the camera follows normally): depth planes must cover the view
            foreach (var spot in new[] { new Vector2(34.5f, -26.8f), new Vector2(62.6f, -30.8f), new Vector2(81.5f, -30.8f) })
            {
                Assert.IsTrue(cero.TryWarpTo(spot), $"warp to {spot}");
                yield return new WaitForFixedUpdate();   // the body moves now; the transform follows on this physics step
                // with an interpolated body the transform can still show the previous spot for a frame or two
                // (frames now run faster than the physics step)
                float settle = Time.realtimeSinceStartup + .5f;
                do { yield return null; } while (Time.realtimeSinceStartup < settle && Vector2.Distance(cero.transform.position, spot) >= 1f);
                Assert.Less(Vector2.Distance(cero.transform.position, spot), 1f, $"Cero stands at {spot}");
                float t0 = Time.time, r0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - r0 < 6f && Vector2.Distance(Camera.main.transform.position, cero.transform.position) > 1.5f) yield return null;
                var camPos = (Vector2)Camera.main.transform.position;
                float gameSeconds = Time.time - t0;
                Debug.Log($"[Atmosphere] deep spot {spot}: cero={cero.transform.position} cam={camPos} caught up in {gameSeconds:0.00} game s ({Time.realtimeSinceStartup - r0:0.00} real s)");
                Assert.Less(Vector2.Distance(camPos, cero.transform.position), 1.5f, $"camera follows Cero into the deep conduits at {spot}");
                Assert.Less(gameSeconds, 2.5f, "camera catches up in under 2.5 s of game time");
                yield return WaitRealtime(.3f);
                Capture($"std_deep_play_{spot.x:00}", camPos, Camera.main.orthographicSize);
            }

            yield return new ExitPlayMode();
            SaveSystem.RootOverride = null;
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        }
    }
}
