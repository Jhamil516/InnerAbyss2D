using System.Collections;
using System.IO;
using System.Linq;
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
    /// The one-scene world must cost what the camera sees, not its size (measured in the Windows build on 2026-11-27:
    /// 12.5 ms of CPU per frame before, about 7 ms after). Off-screen decor and village pieces are not animated,
    /// enemies far from the player sleep and wake long before they could sense the player.
    /// </summary>
    public sealed class InnerAbyssPerformanceTests
    {
        private static AbyssUiRoot Ui => Object.FindAnyObjectByType<AbyssUiRoot>();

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

        [UnityTest, Timeout(300000)]
        public IEnumerator Performance_OffscreenWorldSleeps()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssPerf_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            var point = ActSelect2D.Find("act3");
            var previous = GameplayDirector2D.Instance;
            var load = SceneManager.LoadSceneAsync(ActSelect2D.Prepare(point, false));
            while (!load.isDone) yield return null;
            float deadline = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < deadline && (GameplayDirector2D.Instance == null || GameplayDirector2D.Instance == previous)) yield return null;
            var director = GameplayDirector2D.Instance;
            yield return Wait(3f);

            // decor: thousands registered, only the few around the camera animated
            Assert.Greater(ViewTicker2D.Count, 1500, "decor and village pieces are driven by the view ticker");
            Assert.Greater(ViewTicker2D.Ticked, 0, "what the camera sees is animated");
            Assert.Less(ViewTicker2D.Ticked, ViewTicker2D.Count / 5, "the rest of the world is not");
            const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            Assert.IsNull(typeof(DecorAnimator2D).GetMethod("Update", any), "no per-piece Update left on decor");
            Assert.IsNull(typeof(VillagePiece2D).GetMethod("Update", any), "nor on village pieces");

            // enemies: the far ones sleep; walking up to one wakes it before it can sense the player (≤ 8 u)
            var enemies = WaveEnemy2D.Enabled.Where(e => e != null).ToList();
            Assert.Greater(enemies.Count, 30);
            int dormant = enemies.Count(e => e.Dormant);
            Assert.Greater(dormant, enemies.Count / 2, "most of the world's enemies sleep while the player is in the city gates");
            var active = director.Active;
            var far = enemies.Where(e => e.Dormant && !e.IsAerial).OrderBy(e => Mathf.Abs(e.transform.position.x - active.transform.position.x)).FirstOrDefault();
            Assert.NotNull(far, "a sleeping ground enemy");
            Vector2 at = far.transform.position;
            active.TryWarpTo(at + new Vector2(far.Facing * 12f, .3f));
            yield return Wait(.6f);
            Assert.IsFalse(far.Dormant, $"the enemy at {at} wakes when the player is 12 u away (beyond its senses)");
            Assert.Greater(WaveEnemy2D.WakeDistanceX, 8f * 3f, "wakes far beyond the widest detection range");
            yield return new ExitPlayMode();
        }
    }
}
