using System.Collections;
using System.IO;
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
    /// Articulated Floating Parasite: the bell is a separate warp mesh and six rope tentacles are
    /// simulated. Verifies the tentacles exist, stay attached, keep their length, trail behind the
    /// motion and react to a hit; writes before/after comparison captures (old single-sprite profile
    /// "parasite_flat" next to the new one) when INNER_ABYSS_CAPTURE_DIR is set.
    /// </summary>
    public sealed class InnerAbyssEnemyArticulationTests
    {
        private static string CaptureDir
        {
            get
            {
                var dir = System.Environment.GetEnvironmentVariable("INNER_ABYSS_CAPTURE_DIR");
                if (string.IsNullOrEmpty(dir) && File.Exists("Library/InnerAbyss_CaptureDir.txt")) dir = File.ReadAllText("Library/InnerAbyss_CaptureDir.txt").Trim();
                return dir;
            }
        }

        private static void Capture(string name, Vector2 focus, float size)
        {
            string dir = CaptureDir;
            var cam = Camera.main;
            if (string.IsNullOrEmpty(dir) || cam == null) return;
            Directory.CreateDirectory(dir);
            var rt = new RenderTexture(1280, 720, 24);
            var prevTarget = cam.targetTexture;
            var prevPos = cam.transform.position;
            float prevSize = cam.orthographicSize;
            cam.transform.position = new Vector3(focus.x, focus.y, prevPos.z);
            cam.orthographicSize = size;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prevTarget;
            cam.transform.position = prevPos;
            cam.orthographicSize = prevSize;
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
        }

        private static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return new WaitForFixedUpdate(); }

        [UnityTest]
        public IEnumerator FloatingParasite_TentaclesAreArticulatedAndPhysical()
        {
            string tempRoot = Path.Combine(Path.GetTempPath(), "InnerAbyssParasite_" + System.Guid.NewGuid().ToString("N"));
            SaveSystem.RootOverride = tempRoot;
            yield return new EnterPlayMode();
            GameSession.StartNew(SaveSystem.DebugSlot);
            GameSession.SetFlag(GameSession.CeroSwordFlag);
            var previous = GameplayDirector2D.Instance;
            var load = SceneManager.LoadSceneAsync("SC_Act1_Prototype");
            while (!load.isDone) yield return null;
            float deadline = Time.realtimeSinceStartup + 15f;
            while (Time.realtimeSinceStartup < deadline && (GameplayDirector2D.Instance == null || GameplayDirector2D.Instance == previous || Object.FindAnyObjectByType<AbyssUiRoot>() == null))
                yield return null;
            PrologueCinematic2D.Skip();
            yield return Frames(20);
            var director = GameplayDirector2D.Instance;
            var cero = director.Active;
            cero.GetComponent<CombatHealth2D>().GrantInvulnerability(60f);

            // a parasite (new articulated profile) and the old single-sprite one side by side, in open air
            Vector2 site = (Vector2)cero.transform.position + new Vector2(0f, 3.2f);
            var articulated = EnemyFactory2D.Spawn(WaveEnemyKind2D.FloatingParasite, site + new Vector2(1.1f, 0f), 2f, 50);
            var flat = EnemyFactory2D.Spawn(WaveEnemyKind2D.FloatingParasite, site + new Vector2(-1.1f, 0f), 2f, 50);
            flat.AnimationProfile = "parasite_flat";
            articulated.AnimationProfile = "parasite_jelly";   // rope-tentacle system (kept profile)
            yield return Frames(3);
            articulated.ScriptedState = EnemyState2D.Idle;
            flat.ScriptedState = EnemyState2D.Idle;
            var abody = articulated.GetComponent<Rigidbody2D>();
            var fbody = flat.GetComponent<Rigidbody2D>();
            abody.linearVelocity = fbody.linearVelocity = Vector2.zero;
            var trace = new System.Text.StringBuilder("trace:");
            var tent = articulated.GetComponent<ParasiteTentacles2D>();
            for (int f = 0; f < 60; f++)
            {
                yield return new WaitForFixedUpdate();
                if (tent != null && f % 6 == 0)
                    trace.Append($" f{f}:{articulated.AnimationState},dt={Time.deltaTime:0.0000},body={(Vector2)articulated.transform.position},tip2={tent.TipPosition(2)},root2={tent.RootPosition(2)}");
            }
            Debug.Log("[ParasiteTrace] " + trace);

            Assert.IsTrue(articulated.TryGetComponent(out ParasiteTentacles2D tentacles), "articulated parasite has rope tentacles");
            Assert.AreEqual(6, tentacles.Count, "six tentacles like the source design");
            Assert.IsFalse(flat.TryGetComponent(out ParasiteTentacles2D _), "the old profile keeps the single sprite");
            Assert.IsTrue(articulated.GetComponent<EnemyAnimator2D>().Warp.HasNormalMap, "bell is normal-mapped");
            var dump = new System.Text.StringBuilder($"body={(Vector2)articulated.transform.position} state={articulated.AnimationState} visualScale={articulated.transform.Find("Visual").lossyScale} tips:");
            for (int i = 0; i < tentacles.Count; i++) dump.Append($" [{i}] root={tentacles.RootPosition(i)} tip={tentacles.TipPosition(i)}");
            for (int i = 0; i < tentacles.Count; i++)
            {
                Vector2 tip = tentacles.TipPosition(i);
                Assert.IsFalse(float.IsNaN(tip.x) || float.IsNaN(tip.y), "finite simulation");
                Assert.Less(tip.y, tentacles.RootPosition(i).y - .1f, "at rest every tentacle hangs below its root | " + dump);
                Assert.Less(Vector2.Distance(tip, articulated.transform.position), 1.4f, "tentacles stay attached and keep their length");
            }
            Capture("parasite_compare_rest", site, 1.6f);

            // drag: moving right, the tips trail to the left of the bell
            for (int f = 0; f < 30; f++)
            {
                abody.linearVelocity = fbody.linearVelocity = new Vector2(4.5f, 0f);
                yield return new WaitForFixedUpdate();
            }
            float meanTipX = 0f;
            for (int i = 0; i < tentacles.Count; i++) meanTipX += tentacles.TipPosition(i).x;
            meanTipX /= tentacles.Count;
            Assert.Less(meanTipX, articulated.transform.position.x - .05f, "tentacles trail behind the motion");
            Capture("parasite_compare_moving", (Vector2)articulated.transform.position + new Vector2(-1.1f, 0f), 1.6f);
            abody.linearVelocity = fbody.linearVelocity = Vector2.zero;

            // wind-up curls them up; a hit makes them flail
            articulated.ScriptedState = EnemyState2D.Windup;
            flat.ScriptedState = EnemyState2D.Windup;
            yield return Frames(25);
            Capture("parasite_compare_windup", (Vector2)articulated.transform.position + new Vector2(-1.1f, 0f), 1.6f);
            articulated.ScriptedState = EnemyState2D.Idle;
            Vector2 before = tentacles.TipPosition(2);
            articulated.GetComponent<CombatHealth2D>().ApplyDamage(1, CombatTeam2D.Protagonists);
            yield return Frames(6);
            Assert.Greater(Vector2.Distance(before, tentacles.TipPosition(2)), .02f, "a hit makes the tentacles react");
            Capture("parasite_compare_hit", (Vector2)articulated.transform.position + new Vector2(-1.1f, 0f), 1.6f);

            yield return new ExitPlayMode();
            SaveSystem.RootOverride = null;
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        }
    }
}
