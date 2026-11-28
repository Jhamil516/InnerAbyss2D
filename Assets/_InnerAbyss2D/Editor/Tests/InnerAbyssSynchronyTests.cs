using System.Collections;
using System.IO;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using InnerAbyss2D.Gameplay;
using InnerAbyss2D.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace InnerAbyss2D.EditorTests
{
    /// <summary>
    /// Sincronía (F, GDD §10.4): asleep until the first cooperation, refused when the partner is far,
    /// and with both together a shared wave that damages/staggers enemies and opens a twin sphincter
    /// (double mechanism), followed by a visible recharge that blocks repeating it.
    /// </summary>
    public sealed class InnerAbyssSynchronyTests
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

        private static IEnumerator WaitRealtime(float seconds)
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

        /// <summary>Frames a world point for one capture (the follow camera may still be travelling).</summary>
        private static void CaptureAt(string name, Vector2 focus)
        {
            var cam = Camera.main;
            if (cam == null) return;
            var keep = cam.transform.position;
            float size = cam.orthographicSize;
            cam.transform.position = new Vector3(focus.x, focus.y, keep.z);
            cam.orthographicSize = 3.2f;
            Capture(name);
            cam.orthographicSize = size;
            cam.transform.position = keep;
        }

        [UnityTest]
        public IEnumerator Synchrony_JointWave_DoubleMechanism_Recharge()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssSync_" + System.Guid.NewGuid().ToString("N"));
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
            yield return WaitRealtime(.5f);
            GameSession.SetFlag(GameSession.CeroSwordFlag);
            GameSession.SetFlag(SisterSwordCeremony2D.MeetingFlag);
            var director = GameplayDirector2D.Instance;
            director.ApplyWeaponState();
            yield return WaitRealtime(.2f);

            var sync = Synchrony2D.Instance;
            Assert.NotNull(sync, "the director installs the Synchrony");
            var cero = director.Cero;
            var kael = director.Kael;
            var ground = new Vector2(-20f, -3.1f);   // Pliegue del Encuentro: long continuous floor
            cero.TryWarpTo(ground);
            kael.TryWarpTo(ground + new Vector2(-1.4f, 0f));
            yield return WaitRealtime(.4f);

            // 1. asleep until the pair has cooperated once (no F before the bond is shown in play)
            Assert.IsFalse(sync.IsUnlocked, "Synchrony is not available before the first cooperation");
            Assert.IsFalse(sync.TryPerform(), "F does nothing while asleep");
            GameSession.SetFlag(Synchrony2D.AwakensAfterFlag);
            yield return null;
            yield return null;
            Assert.IsTrue(sync.IsUnlocked, "the first cooperation awakens the Synchrony");
            Assert.IsTrue(GameSession.HasFlag(Synchrony2D.UnlockFlag), "persisted as a save flag");

            // 2. refused when the partner is far
            kael.GetComponent<CompanionFollower2D>().enabled = false;
            kael.TryWarpTo(ground + new Vector2(-8f, 0f));
            yield return WaitRealtime(.2f);
            Assert.IsFalse(sync.PartnersInRange);
            Assert.IsFalse(sync.TryPerform(), "needs both close together");

            // 3. together: shared wave damages and staggers an enemy, opens a twin sphincter, recharges
            kael.TryWarpTo(ground + new Vector2(-1.4f, 0f));
            var enemy = EnemyFactory2D.Spawn(WaveEnemyKind2D.CorruptedFragment, ground + new Vector2(1.6f, .2f), 3f, 8);
            var gate = AbilityGate2D.Create(new GeoGate2D { id = "test.sync.sphincter", kind = "sync", x = ground.x - .6f, y = ground.y - .05f, h = 3f, w = .8f }, director.transform);
            Assert.IsFalse(gate.IsOpen);
            gate.OnSwordCut(null, Vector2.right);
            Assert.IsFalse(gate.IsOpen, "a sword cut does not open a twin sphincter");
            yield return WaitRealtime(.3f);
            Assert.IsTrue(sync.PartnersInRange);
            var enemyHealth = enemy.GetComponent<CombatHealth2D>();
            enemyHealth.ClearInvulnerability();
            int hpBefore = enemyHealth.CurrentHealth;

            Assert.IsTrue(sync.TryPerform(), "both together: the Synchrony starts");
            Assert.IsTrue(director.IsLocked, "both bodies are committed during the joint action");
            Assert.AreEqual(hpBefore, enemyHealth.CurrentHealth, "nothing happens during the preparation");
            yield return WaitRealtime(Synchrony2D.Preparation * .7f);
            Capture("sync_01_preparation");
            yield return WaitRealtime(Synchrony2D.Preparation * .5f);
            Capture("sync_02_release");
            Assert.Less(enemyHealth.CurrentHealth, hpBefore, "the shared wave damages nearby enemies");
            Assert.AreEqual(EnemyState2D.Stunned, enemy.State, "and staggers them");
            Assert.IsTrue(gate.IsOpen, "the twin sphincter opens to the synchrony");
            Assert.Greater(sync.CooldownNormalized, .5f, "visible recharge starts");
            yield return WaitRealtime(.6f);
            Assert.IsFalse(director.IsLocked, "control returns after the joint action");
            Assert.IsFalse(sync.IsPerforming);
            Assert.IsFalse(sync.TryPerform(), "cannot be repeated during the recharge");
            Assert.IsTrue(kael.GetComponent<CompanionFollower2D>() != null);

            // 4. the Act I twin vesicle, right after the first cooperative gate, opens only to the Synchrony
            SyncNode2D vesicle = null;
            foreach (var node in Object.FindObjectsByType<SyncNode2D>()) vesicle = node;
            Assert.NotNull(vesicle, "the level places a twin vesicle (sync_node)");
            Vector2 v = vesicle.transform.position;
            Assert.Less(Vector2.Distance(v, new Vector2(14.6f, -1f)), 1.6f, "it rests near its authored spot | at " + v);
            Assert.IsFalse(CaveTerrain2D.IsRock(v + Vector2.up * .6f), "not buried in rock | at " + v);
            bool floor = false;
            foreach (var hit in Physics2D.RaycastAll(v + Vector2.up * .2f, Vector2.down, 1f))
                if (hit.collider != null && !hit.collider.isTrigger && hit.collider.GetComponentInParent<CombatHealth2D>() == null) floor = true;
            Assert.IsTrue(floor, "standing on real floor | at " + v);
            Assert.IsFalse(vesicle.IsOpen);
            cero.TryWarpTo(v + new Vector2(-1.1f, .2f));
            kael.TryWarpTo(v + new Vector2(1.1f, .2f));
            yield return WaitRealtime(.5f);
            CaptureAt("sync_03_vesicle_closed", v + new Vector2(0f, 1.2f));
            sync.ResetCooldown();
            int mutagenBefore = GameSession.Data.mutagen;
            // pressed for real on a gamepad: LB is the Synchrony (2026-11-28; before, only F on the keyboard)
            Assert.IsFalse(sync.IsPerforming);
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.LeftShoulder));
                InputSystem.Update();
                yield return null;
                Assert.IsTrue(sync.IsPerforming, $"LB on a gamepad synchronizes beside the vesicle | inRange={sync.PartnersInRange} locked={director.IsLocked} "
                    + $"cero={cero.transform.position} kael={kael.transform.position} active={director.Active?.name} cd={sync.CooldownNormalized}");
                InputSystem.QueueStateEvent(pad, new GamepadState());
                InputSystem.Update();
            }
            finally { InputSystem.RemoveDevice(pad); }
            yield return WaitRealtime(Synchrony2D.Preparation + .25f);
            Assert.IsTrue(vesicle.IsOpen, "the twin vesicle opens to the synchrony (persistent)");
            CollectiblePickup2D reward = null;
            foreach (var pickup in Object.FindObjectsByType<CollectiblePickup2D>())
                if (pickup.name.Contains("act1.sync.vesicle.reward")) reward = pickup;
            // the reward appears beside them and may be picked up the same instant
            Assert.IsTrue(reward != null || GameSession.IsCollected("act1.sync.vesicle.reward"), "it releases its reward");
            yield return WaitRealtime(.6f);
            CaptureAt("sync_04_vesicle_open", v + new Vector2(0f, 1.2f));
            if (reward != null) cero.TryWarpTo(reward.transform.position);
            yield return WaitRealtime(.6f);
            Assert.Greater(GameSession.Data.mutagen, mutagenBefore, "the reward is Mutágeno");
            yield return new ExitPlayMode();
        }
    }
}
