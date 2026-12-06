using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using InnerAbyss2D.Gameplay;
using InnerAbyss2D.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace InnerAbyss2D.EditorTests
{
    /// <summary>
    /// Sound effects and visual effects from the CC0 libraries: the banks load, imports are right, and in play the
    /// feedback follows real events (steps only on the ground, jumps, dash, swings, hits at contact, parries, powers,
    /// enemies, bosses), never doubles, cleans up after itself and leaves the music alone.
    /// Report: Logs/InnerAbyss_FxReport.txt (captures with INNER_ABYSS_CAPTURE_DIR).
    /// </summary>
    public sealed class InnerAbyssFxTests
    {
        private const string SfxFolder = "Assets/_InnerAbyss2D/Resources/Audio/Sfx/";
        private const string FxFolder = "Assets/_InnerAbyss2D/Resources/Fx/";

        [Test]
        public void Fx_BanksLoadWithTheirImportSettings()
        {
            var ids = Sfx2D.Ids.ToList();
            Assert.GreaterOrEqual(ids.Count, 70, "the sound bank");
            int files = 0;
            foreach (var id in ids)
            {
                var cue = Sfx2D.Get(id);
                Assert.IsTrue(cue.Bus == "sfx" || cue.Bus == "ui" || cue.Bus == "ambient", id + " bus");
                Assert.That(cue.Volume, Is.InRange(.02f, .8f), id + " volume stays under the music and dialogue");
                foreach (var f in cue.Files)
                {
                    var clip = Resources.Load<AudioClip>("Audio/Sfx/" + f);
                    Assert.NotNull(clip, id + " → " + f);
                    files++;
                }
            }
            var imported = Directory.GetFiles(SfxFolder, "*.*", SearchOption.AllDirectories).Where(p => p.EndsWith(".ogg") || p.EndsWith(".wav") || p.EndsWith(".mp3") || p.EndsWith(".flac")).ToList();
            Assert.AreEqual(84 + 6 + 1, imported.Count, "84 library sounds (2 left out: 4.7 s and 5 s takes that cannot be cut without conversion) + 6 of the second collection + the Spore Mother's gasp (breath.ogg, 2026-12-04)");
            foreach (var path in imported)
            {
                var importer = (AudioImporter)AssetImporter.GetAtPath(path.Replace('\\', '/'));
                Assert.NotNull(importer, path);
                Assert.IsTrue(importer.forceToMono, path + " mono");
                bool bed = path.Contains("Environments") || path.Contains("computerNoise");
                Assert.AreEqual(bed ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad, importer.defaultSampleSettings.loadType, path);
            }
            foreach (var sheet in new[] { "fx_puff", "fx_flash", "fx_blast", "fx_wave", "fx_ringspark", "fx_burst", "fx_sparks", "fx_glow", "fx_splash", "fx_column", "fx_slash", "fx_disintegrate", "fx_bubbles",
                                              "fx_ward_loop", "fx_ward_open", "fx_ward_close", "fx_cut", "fx_melt" })
            {
                var s = Fx2D.Get(sheet);
                Assert.NotNull(s, sheet);
                Assert.Greater(s.Frames.Length, 0, sheet);
                var ti = (TextureImporter)AssetImporter.GetAtPath(FxFolder + sheet + ".png");
                Assert.IsFalse(ti.mipmapEnabled, sheet + " no mipmaps");
                Assert.AreEqual(TextureWrapMode.Clamp, ti.wrapMode, sheet);
            }
            foreach (BossCue2D cue in new[] { BossCue2D.Step, BossCue2D.Impact, BossCue2D.Parry, BossCue2D.Hiss, BossCue2D.Death, BossCue2D.PhaseShift })
                Assert.NotNull(BossAudio2D.SampleOf(cue), "boss cue with a recorded sample: " + cue);
            Assert.IsNull(BossAudio2D.SampleOf(BossCue2D.Roar), "the voices stay the original synthesis");
            Assert.AreEqual("boss.roar.sentinel", BossAudio2D.SampleOf(BossCue2D.SentinelRoar), "the Sentinel's roar layers a creature roar");
            Assert.AreEqual(33, Fx2D.Get("fx_ward_loop").Frames.Length, "the whole forcefield loop");
            Assert.AreEqual(15, Fx2D.Get("fx_melt").Frames.Length, "the whole melt transition");
            Assert.AreEqual(6, Fx2D.Get("fx_cut").Frames.Length, "six crescents");
            Debug.Log($"[Fx] {ids.Count} cues, {files} file references, {imported.Count} sounds imported");
        }
        // ------------------------------------------------------------------ in play
        private static AbyssUiRoot Ui => Object.FindAnyObjectByType<AbyssUiRoot>();
        private static GameplayDirector2D director;
        private static readonly StringBuilder report = new StringBuilder();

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

        private static int Mark() => Sfx2D.Played;

        // the 4 s power cooldown is not under test here: cleared between powers instead of waiting
        private static void Ready(CharacterPower2D p)
        {
            typeof(CharacterPower2D).GetField("cooldownRemaining", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(p, 0f);
            GameSession.RestoreEnergyFull();
        }
        /// <summary>The cues played since a mark (the history keeps the last 64).</summary>
        private static List<string> Since(int mark)
        {
            int n = Mathf.Clamp(Sfx2D.Played - mark, 0, Sfx2D.History.Count);
            return Sfx2D.History.GetRange(Sfx2D.History.Count - n, n);
        }

        private static void Expect(int mark, string cue, string what)
        {
            var got = Since(mark);
            report.AppendLine($"{what}: {string.Join(", ", got)} · efectos vivos {Fx2D.Alive}");
            CollectionAssert.Contains(got, cue, what + " plays " + cue + " (got: " + string.Join(", ", got) + ")");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Fx_GameplayFeedbackFollowsRealEvents()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssFx_" + System.Guid.NewGuid().ToString("N"));
            float sfxOption = AudioSettingsStore.Sfx;
            report.Clear();
            report.AppendLine("Sound and effects on real events (cue · effects alive)");
            yield return new EnterPlayMode();
            try
            {
                var point = ActSelect2D.Find("act4");
                var previous = GameplayDirector2D.Instance;
                var load = SceneManager.LoadSceneAsync(ActSelect2D.Prepare(point, false));
                while (!load.isDone) yield return null;
                float deadline = Time.realtimeSinceStartup + 20f;
                while (Time.realtimeSinceStartup < deadline && (GameplayDirector2D.Instance == null || GameplayDirector2D.Instance == previous)) yield return null;
                director = GameplayDirector2D.Instance;
                yield return WaitFor(() => !director.IsLocked, 25f);
                yield return Wait(.5f);
                var cero = director.Cero;
                var kael = director.Kael;
                foreach (var m in new[] { cero, kael }) m.GetComponent<CombatHealth2D>().GrantInvulnerability(0f);
                var ceroFx = cero.GetComponent<CharacterFeedback2D>();
                Assert.NotNull(ceroFx, "Cero has his feedback");
                Assert.NotNull(kael.GetComponent<CharacterFeedback2D>(), "Kael has his feedback");
                var music = MusicDirector2D.Instance;
                Assert.IsTrue(music != null && music.PlayingTrack, "the music plays (untouched)");
                string track = music.CurrentTrack;

                // 1. steps: on the ground at a run, by distance; none while airborne (the camera has come back to
                // Cero after the opening scene: sounds well off screen are skipped on purpose)
                director.Switcher.SetActiveCharacter(cero);
                yield return WaitFor(() => Camera.main != null && Vector2.Distance(Camera.main.transform.position, cero.transform.position) < 4f, 8f);
                var body = cero.GetComponent<Rigidbody2D>();
                Vector2 home = cero.transform.position;
                int steps = ceroFx.Steps, mark = Mark();
                float end = Time.realtimeSinceStartup + 1.2f;
                while (Time.realtimeSinceStartup < end) { body.linearVelocity = new Vector2(6f, body.linearVelocity.y); yield return null; }
                Assert.Greater(ceroFx.Steps, steps + 2, "steps while running on the ground");
                Expect(mark, "step.muffled", "pasos en el Santuario");
                cero.TryWarpTo(home);
                yield return Wait(.3f);
                int landMark = Mark();
                // lift him into the free space above (the room's ceiling decides how high)
                var ceiling = Physics2D.Raycast(home + Vector2.up * 2f, Vector2.up, 6f, 1 << LevelGeometry2D.GroundLayer);
                // a short drop (1.8 u ≈ 10 u/s on landing): high enough to sound, too low to meet a platform on the way
                float lift = Mathf.Min(1.8f, ceiling.collider != null ? ceiling.distance + .3f : 1.8f);
                int landings = ceroFx.Landings;
                cero.TryWarpTo(home + new Vector2(0f, lift));
                report.AppendLine($"caída desde {lift:0.0} u");
                yield return null;
                Assert.IsFalse(cero.IsGrounded, "airborne");
                steps = ceroFx.Steps;
                end = Time.realtimeSinceStartup + .35f;
                while (Time.realtimeSinceStartup < end && !cero.IsGrounded) { body.linearVelocity = new Vector2(6f, body.linearVelocity.y); yield return null; }
                Assert.AreEqual(steps, ceroFx.Steps, "no steps in the air");
                yield return WaitFor(() => cero.IsGrounded, 3f);
                // the landing is reported on the next physics step after the contact
                yield return new WaitForFixedUpdate();
                yield return Wait(.05f);
                report.AppendLine($"aterrizajes {ceroFx.Landings - landings}, caída {ceroFx.LastFallSpeed:0.0} u/s");
                Assert.AreEqual(landings + 1, ceroFx.Landings, "one landing reported");
                Expect(landMark, "land", "aterrizaje");
                Capture("fx_land");

                // 2. jumps of the companion (automated input): jump, double jump, Cero's triple jump; dash
                director.Switcher.SetActiveCharacter(kael);
                var follower = cero.GetComponent<CompanionFollower2D>();
                if (follower != null) follower.enabled = false;
                cero.TryWarpTo(home);
                yield return Wait(.4f);
                mark = Mark();
                cero.SetAutomatedInput(0f, true);
                yield return WaitFor(() => !cero.IsGrounded, 1f);
                Expect(mark, "jump.cero", "salto de Cero");
                Capture("fx_jump");
                yield return Wait(.15f);
                mark = Mark();
                Assert.IsTrue(cero.TryAutomatedAirJump(), "double jump");
                yield return Wait(.12f);
                Expect(mark, "jump.air", "doble salto");
                mark = Mark();
                Assert.IsTrue(cero.TryAutomatedAirJump(), "triple jump (Act IV)");
                yield return Wait(.12f);
                Expect(mark, "jump.triple", "triple salto de Cero");
                Capture("fx_triple_jump");
                yield return WaitFor(() => cero.IsGrounded, 3f);
                cero.SetAutomatedInput(0f);
                yield return Wait(.3f);
                mark = Mark();
                typeof(CharacterMotor2D).GetField("dashQueued", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(cero, true);
                yield return Wait(.12f);
                Expect(mark, "dash", "dash");
                Capture("fx_dash");
                if (follower != null) follower.enabled = true;

                // 3. the sword: the swing sounds at once, the hit only when the blade connects, at the contact
                director.Switcher.SetActiveCharacter(cero);
                yield return Wait(.3f);
                var enemy = WaveEnemy2D.Enabled.Where(e => e != null && !e.IsAerial && e.GetComponent<CombatHealth2D>() != null && !e.GetComponent<CombatHealth2D>().IsDead)
                    .OrderBy(e => Mathf.Abs(e.transform.position.x - cero.transform.position.x)).FirstOrDefault();
                Assert.NotNull(enemy, "an enemy to strike");
                var enemyHealth = enemy.GetComponent<CombatHealth2D>();
                enemyHealth.ClearInvulnerability();
                // the enemy is brought in front of Cero, where the camera already is (camera bounds follow the rooms)
                cero.TryWarpTo(home);
                yield return WaitFor(() => Vector2.Distance(Camera.main.transform.position, cero.transform.position) < 3f, 6f);
                var enemyBody = enemy.GetComponent<Rigidbody2D>();
                Vector2 spot = home + new Vector2(1.2f, .3f);
                if (enemyBody != null) { enemyBody.position = spot; enemyBody.linearVelocity = Vector2.zero; } else enemy.transform.position = spot;
                Physics2D.SyncTransforms();
                cero.FaceDirection(1);
                yield return Wait(.25f);
                int hp = enemyHealth.CurrentHealth;
                mark = Mark();
                var melee = cero.GetComponent<MeleeAttack2D>();
                Assert.IsTrue(melee.TryAttack(), "Cero swings");
                yield return null;
                var atSwing = Since(mark);
                report.AppendLine($"corte: oídos {ceroFx.Swings} · {string.Join(", ", atSwing)} · cámara a {Vector2.Distance(Camera.main.transform.position, cero.transform.position):0.0} u");
                CollectionAssert.Contains(atSwing, "sword.swing", "the swing sounds when the attack starts");
                CollectionAssert.DoesNotContain(atSwing, "hit.flesh", "but the hit does not sound before the blade connects");
                yield return WaitFor(() => enemyHealth.CurrentHealth < hp || enemyHealth.IsDead, 1.2f);
                yield return null;
                Capture("fx_hit");
                var afterHit = Since(mark);
                report.AppendLine("golpe: " + string.Join(", ", afterHit));
                if (enemyHealth.CurrentHealth < hp)
                    Assert.AreEqual(1, afterHit.Count(c => c == "hit.flesh" || c == "hit.armor"), "one hit sound per blow (no doubles)");
                mark = Mark();
                enemyHealth.ClearInvulnerability();
                enemyHealth.ApplyDamage(999, CombatTeam2D.Protagonists, Vector2.zero, melee);
                yield return Wait(.1f);
                Expect(mark, "enemy.death", "derrota de un enemigo");

                // 4. Kael: guard and the parry in its window (distinct), his powers
                director.Switcher.SetActiveCharacter(kael);
                kael.TryWarpTo(home);
                yield return WaitFor(() => Vector2.Distance(Camera.main.transform.position, kael.transform.position) < 3f, 6f);
                yield return Wait(.4f);
                var defense = kael.GetComponent<ProtagonistDefense2D>();
                var kaelHealth = kael.GetComponent<CombatHealth2D>();
                var source = enemy != null ? (Component)enemy : director;
                defense.SimulatedGuard = true;
                yield return Wait(.3f);
                mark = Mark();
                kaelHealth.ApplyDamage(1, CombatTeam2D.Hostile, Vector2.zero, source);
                yield return null;
                Expect(mark, "block", "guardia de Kael");
                yield return Wait(.4f);
                mark = Mark();
                defense.PressDefendNow();
                kaelHealth.ApplyDamage(1, CombatTeam2D.Hostile, Vector2.zero, source);
                yield return null;
                Expect(mark, "parry.perfect", "parry de Kael en su ventana");
                Capture("fx_parry");
                defense.SimulatedGuard = false;
                var power = kael.GetComponent<CharacterPower2D>();
                var loadout = kael.GetComponent<PowerLoadout2D>();
                yield return Wait(.6f);
                Ready(power);
                mark = Mark();
                Assert.IsTrue(power.TryPurifyingCut(), "purifying cut");
                yield return null;
                Expect(mark, "kael.purify", "corte purificador");
                Capture("fx_purify");
                yield return WaitFor(() => !power.IsCasting, 2f);
                yield return Wait(.6f);
                Ready(power);
                mark = Mark();
                Assert.IsTrue(power.TryContainmentImpact(), "containment impact");
                yield return WaitFor(() => !power.IsCasting, 3f);
                yield return null;
                Expect(mark, "kael.impact", "impacto de contención");
                Capture("fx_impact");
                yield return Wait(.6f);
                if (loadout != null) loadout.TrySelect(0);
                Ready(power);
                mark = Mark();
                Assert.IsTrue(power.TryActivate(), "Kael's barrier");
                yield return null;
                Expect(mark, "kael.barrier", "barrera de contención");

                // 5. Cero's powers: the viral pulse and the Organic Rupture (charge, then release)
                director.Switcher.SetActiveCharacter(cero);
                cero.TryWarpTo(home + Vector2.right * 3f);
                yield return WaitFor(() => Vector2.Distance(Camera.main.transform.position, cero.transform.position) < 3f, 6f);
                yield return Wait(.3f);
                var ceroPower = cero.GetComponent<CharacterPower2D>();
                var ceroLoadout = cero.GetComponent<PowerLoadout2D>();
                if (ceroLoadout != null) ceroLoadout.TrySelect(0);
                Ready(ceroPower);
                mark = Mark();
                Assert.IsTrue(ceroPower.TryActivate(), "viral pulse");
                yield return null;
                Expect(mark, "cero.pulse", "pulso viral");
                Capture("fx_pulse");
                yield return Wait(.6f);
                Ready(ceroPower);
                mark = Mark();
                Assert.IsTrue(ceroPower.TryOrganicRupture(), "organic rupture");
                yield return null;
                Expect(mark, "cero.rupture.charge", "carga de la Ruptura");
                yield return WaitFor(() => !ceroPower.IsCasting, 2f);
                yield return null;
                Expect(mark, "cero.rupture", "liberación de la Ruptura");
                Capture("fx_rupture");

                // 6. the options reach the effects; effects end; the music never moved
                AudioSettingsStore.SetSfx(.5f);
                yield return Wait(.3f);
                Assert.IsTrue(Sfx2D.Play("land"), "a cue plays");
                Assert.AreEqual(Sfx2D.Get("land").Volume * .5f, SfxPlayer2D.Instance.LastVolume, .001f, "EFECTOS scales the effects");
                AudioSettingsStore.SetSfx(sfxOption);
                yield return Wait(2.5f);
                Assert.AreEqual(0, Fx2D.Alive, "every temporary effect has ended");
                Assert.LessOrEqual(BossVfx2D.AliveParticles, 10, "no particle left behind");
                Assert.IsTrue(music.PlayingTrack, "the music still plays");
                report.AppendLine($"música: {track} → {music.CurrentTrack}; efectos iniciados {Fx2D.Started}; sonidos {Sfx2D.Played}; ambiente {SfxPlayer2D.Instance.Bed}");
                Assert.IsFalse(string.IsNullOrEmpty(SfxPlayer2D.Instance.Bed), "the ambience bed of the act plays");
            }
            finally
            {
                AudioSettingsStore.SetSfx(sfxOption);
                File.WriteAllText("Logs/InnerAbyss_FxReport.txt", report.ToString());
                Debug.Log("[Fx]\n" + report);
            }
            yield return new ExitPlayMode();
        }
    }
}
