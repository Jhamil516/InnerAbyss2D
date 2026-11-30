using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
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
    /// <summary>Shared check used by the act, boss, escape and ending tests: the music follows the real event.</summary>
    public static class MusicExpect
    {
        public static IEnumerator Context(MusicContext2D context, string track, float timeout = 2.5f)
        {
            var music = MusicDirector2D.Instance;
            Assert.NotNull(music, "the music director exists");
            float end = Time.realtimeSinceStartup + timeout;
            while (Time.realtimeSinceStartup < end && (music.Context != context || music.CurrentTrack != track)) yield return null;
            Assert.AreEqual(context, music.Context, "music context");
            Assert.AreEqual(track, music.CurrentTrack, "track of " + context);
            Assert.LessOrEqual(music.PlayingSources, 2, "never more than the crossfade pair");
        }
    }

    /// <summary>
    /// The licensed music (Kevin MacLeod, CC BY 4.0) imported once per track as streamed Vorbis, the context table,
    /// and in play: each act started from «PROBAR UN ACTO», room changes without a restart, resume after a region,
    /// pause, a cinematic lock, death and retry, the MÚSICA option and the return to the main menu.
    /// Report: Logs/InnerAbyss_MusicReport.txt.
    /// </summary>
    public sealed class InnerAbyssMusicTests
    {
        private const string Folder = "Assets/_InnerAbyss2D/Resources/Audio/Music/";

        // context → expected file (SOUNDTRACK_INDEX.md)
        private static readonly Dictionary<MusicContext2D, string> Expected = new Dictionary<MusicContext2D, string>
        {
            { MusicContext2D.Menu, "km_cryptic_sorrow" },
            { MusicContext2D.ActOne, "km_long_road_ahead" },
            { MusicContext2D.ActOneDiscovery, "km_ascending_the_vale" },
            { MusicContext2D.ForestBreath, "km_ascending_the_vale" },
            { MusicContext2D.ForestWithered, "km_fairytale_waltz" },
            { MusicContext2D.CityOfFlesh, "km_colorless_aura" },
            { MusicContext2D.CityRevelation, "km_cryptic_sorrow" },
            { MusicContext2D.Sanctuary, "km_halls_of_the_undead" },
            { MusicContext2D.SanctuaryTension, "km_rising_game" },
            { MusicContext2D.SanctuaryTragedy, "km_despair_and_triumph" },
            { MusicContext2D.BossSentinel, "km_five_armies" },
            { MusicContext2D.BossMother, "km_the_descent" },
            { MusicContext2D.BossGuardian, "km_division" },
            { MusicContext2D.DuelPhaseOne, "km_halls_of_the_undead" },
            { MusicContext2D.DuelPhaseTwo, "km_rising_game" },
            { MusicContext2D.EscapeCero, "km_feral_chase" },
            { MusicContext2D.EscapeKael, "km_chase" },
            { MusicContext2D.EndingCero, "km_despair_and_triumph" },
            { MusicContext2D.EndingKael, "km_at_rest" },
            { MusicContext2D.EndingKaelEpilogue, "km_rains_will_fall" },
        };

        private static AbyssUiRoot Ui => Object.FindAnyObjectByType<AbyssUiRoot>();
        private static GameplayDirector2D director;

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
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

        private static IEnumerator StartAtPoint(string id)
        {
            var point = ActSelect2D.Find(id);
            Assert.NotNull(point, id);
            var previous = GameplayDirector2D.Instance;
            string scene = ActSelect2D.Prepare(point, false);
            var load = SceneManager.LoadSceneAsync(scene);
            while (!load.isDone) yield return null;
            float deadline = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < deadline && (GameplayDirector2D.Instance == null || GameplayDirector2D.Instance == previous || Ui == null))
                yield return null;
            director = GameplayDirector2D.Instance;
            yield return null;
            PrologueCinematic2D.Skip();
        }

        [Test]
        public void Music_EachTrackImportedOnceStreamedAndMapped()
        {
            var files = Directory.GetFiles(Folder, "*.mp3").Select(f => Path.GetFileNameWithoutExtension(f)).OrderBy(n => n).ToList();
            Assert.AreEqual(15, files.Count, "15 tracks, one copy each: " + string.Join(", ", files));
            var used = new HashSet<string>(Expected.Values);
            CollectionAssert.AreEquivalent(used, files, "every imported track is used and every used track is imported");
            foreach (var name in files)
            {
                string path = Folder + name + ".mp3";
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                Assert.NotNull(importer, path);
                var s = importer.defaultSampleSettings;
                Assert.AreEqual(AudioClipLoadType.Streaming, s.loadType, name + " streams from disk");
                Assert.AreEqual(AudioCompressionFormat.Vorbis, s.compressionFormat, name + " Vorbis");
                Assert.IsFalse(s.preloadAudioData, name + " is not preloaded with the scene");
                Assert.IsTrue(importer.loadInBackground, name + " loads in the background");
                Assert.IsFalse(importer.forceToMono, name + " keeps stereo");
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                Assert.NotNull(clip, path);
                Assert.Greater(clip.length, 60f, name + " is a full track");
            }
            foreach (var kv in Expected)
                Assert.AreEqual(kv.Value, MusicDirector2D.TrackName(kv.Key), "context " + kv.Key);
            Assert.AreSame(MusicDirector2D.Load(MusicContext2D.ForestBreath), MusicDirector2D.Load(MusicContext2D.ActOneDiscovery), "one copy of Ascending the Vale");
            Assert.AreSame(MusicDirector2D.Load(MusicContext2D.Sanctuary), MusicDirector2D.Load(MusicContext2D.DuelPhaseOne), "one copy of Halls of the Undead");
            Assert.IsNull(MusicDirector2D.TrackName(MusicContext2D.Silence), "the Silence has no track");
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Music_FollowsActsRoomsPauseDeathVolumeAndMenu()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssMusic_" + System.Guid.NewGuid().ToString("N"));
            float musicOption = AudioSettingsStore.Music;
            var report = new StringBuilder("Music (context · track · time · volume · sources · starts)\n");
            void Note(string what)
            {
                var m = MusicDirector2D.Instance;
                report.AppendLine($"{what}: {m.Context} · {m.CurrentTrack ?? "-"} · t {m.CurrentTime:0.0}s · vol {m.Volume:0.00} · gain {m.Gain:0.00} {m.Duck} · fuentes {m.PlayingSources} · inicios {m.Starts} · playing {m.PlayingTrack}");
            }
            yield return new EnterPlayMode();
            try
            {
                // Act I from the start (prologue): the opening of the Mar Carmesí
                yield return StartAtPoint("act1");
                yield return MusicExpect.Context(MusicContext2D.ActOne, "km_long_road_ahead", 4f);
                Note("Acto I (inicio)");

                // Act II, Act III and Act IV as «PROBAR UN ACTO» starts them
                yield return StartAtPoint("act2");
                yield return MusicExpect.Context(MusicContext2D.ForestBreath, "km_ascending_the_vale", 4f);
                Note("Acto II (entrada del Bosque)");

                yield return StartAtPoint("act3");
                yield return WaitFor(() => !director.IsLocked, 20f);
                yield return MusicExpect.Context(MusicContext2D.CityOfFlesh, "km_colorless_aura", 4f);
                Note("Acto III (llegada)");
                var music = MusicDirector2D.Instance;

                // a room change inside the region never restarts the track
                int starts = music.Starts;
                float t0 = music.CurrentTime;
                var active = director.Active;
                active.TryWarpTo(new Vector2(313.6f, 21.7f));   // C05, the return chamber
                yield return Wait(1.2f);
                active.TryWarpTo(new Vector2(330f, 31.3f));   // C02, the portico
                yield return Wait(1.2f);
                Assert.AreEqual(MusicContext2D.CityOfFlesh, music.Context);
                Assert.AreEqual("km_colorless_aura", music.CurrentTrack, "the same track across the rooms");
                Assert.AreEqual(starts, music.Starts, "no restart on a room change");
                Note("Acto III (otra sala)");
                bool timeRuns = music.CurrentTime > t0 + .5f;
                report.AppendLine("the audio clock runs in this player: " + timeRuns);

                // the buried labs (the revelation), then back: the city track resumes where it was left
                float before = music.CurrentTime;
                active.TryWarpTo(new Vector2(420.5f, 43.9f));
                yield return MusicExpect.Context(MusicContext2D.CityRevelation, "km_cryptic_sorrow");
                yield return Wait(2f);
                Note("Acto III (Laboratorios)");
                active.TryWarpTo(new Vector2(313.6f, 21.7f));
                yield return MusicExpect.Context(MusicContext2D.CityOfFlesh, "km_colorless_aura");
                Note("Acto III (regreso)");
                if (timeRuns) Assert.GreaterOrEqual(music.CurrentTime, before - .1f, "the city track resumes, not from the start");
                Assert.AreEqual(starts + 1, music.Starts, "only the labs track started from its beginning");

                // a cinematic lock and the pause menu step the music aside; it comes back after
                yield return Wait(2.5f);
                director.Lock("music-test");
                yield return WaitFor(() => music.Gain <= MusicDirector2D.CinematicGain + .02f, 2f);
                Assert.AreEqual("cinematic", music.Duck);
                Note("cinemática");
                director.Unlock("music-test");
                var ui = Ui;
                ui.Pause.Open();
                yield return WaitFor(() => music.Gain <= MusicDirector2D.PauseGain + .02f, 2f);
                Assert.AreEqual("pause", music.Duck, "paused");
                Assert.AreEqual(0f, Time.timeScale, "the game is paused");
                Assert.AreEqual("km_colorless_aura", music.CurrentTrack, "the track keeps playing, quieter");
                Note("pausa");
                ui.Pause.Close();
                yield return WaitFor(() => music.Gain >= .98f, 4f);
                Assert.AreEqual(string.Empty, music.Duck, "resumed");
                Note("reanudar");

                // the MÚSICA option scales it
                yield return WaitFor(() => music.Gain >= .999f && music.PlayingSources == 1, 4f);
                AudioSettingsStore.SetMusic(1f);
                yield return Wait(.2f);
                float full = music.Volume;
                AudioSettingsStore.SetMusic(.25f);
                yield return Wait(.2f);
                Assert.AreEqual(full * .25f, music.Volume, .01f, "the option sets the music volume");
                AudioSettingsStore.SetMusic(0f);
                yield return Wait(.2f);
                Assert.AreEqual(0f, music.Volume, .001f, "muted by the option");
                AudioSettingsStore.SetMusic(musicOption);
                Note("volumen restaurado");

                // death and retry: the music ducks, the context is frozen, the retry finds the same track
                starts = music.Starts;
                var health = active.GetComponent<CombatHealth2D>();
                health.ApplyDamage(999, CombatTeam2D.Hostile);
                yield return WaitFor(() => director.IsDeathSequence, 3f);
                Assert.IsTrue(director.IsDeathSequence, "the death sequence");
                yield return WaitFor(() => music.Duck == "death", 2f);
                Assert.AreEqual("death", music.Duck);
                Note("muerte");
                yield return WaitFor(() => !director.IsDeathSequence, 15f);
                yield return Wait(1.5f);
                Note("reintento");
                Assert.AreEqual(starts, music.Starts, "the retry does not restart the track");
                Assert.IsNotNull(music.CurrentTrack, "no unexpected silence after the retry");

                // Act IV: the Sanctuary, the two thresholds after the injection, the routes, the duel antechamber
                yield return StartAtPoint("act4");
                yield return MusicExpect.Context(MusicContext2D.Sanctuary, "km_halls_of_the_undead", 4f);
                Note("Acto IV (IV00)");
                yield return StartAtPoint("act4.thresholds");
                Assert.IsTrue(GameSession.HasFlag(KaelInjection2D.Flag), "the injection is behind at IV08");
                yield return MusicExpect.Context(MusicContext2D.SanctuaryTragedy, "km_despair_and_triumph", 4f);
                Note("Acto IV (Dos Umbrales)");
                yield return StartAtPoint("act4.kael");
                yield return MusicExpect.Context(MusicContext2D.SanctuaryTension, "km_rising_game", 4f);
                Note("Acto IV (K01)");
                yield return StartAtPoint("act4.duel.cero");
                yield return MusicExpect.Context(MusicContext2D.SanctuaryTension, "km_rising_game", 4f);
                Note("Acto IV (antesala del duelo)");

                // back to the main menu: the game music fades out, nothing keeps playing over the menu
                if (Application.CanStreamedLevelBeLoaded("SC_MainMenu"))
                {
                    var menuLoad = SceneManager.LoadSceneAsync("SC_MainMenu");
                    while (!menuLoad.isDone) yield return null;
                    yield return WaitFor(() => music.Context == MusicContext2D.Menu, 3f);
                    Assert.AreEqual(MusicContext2D.Menu, music.Context, "the menu context");
                    yield return MusicExpect.Context(MusicContext2D.Menu, "km_cryptic_sorrow", MusicDirector2D.FadeSeconds + 3f);   // the menu has its own track
                    Note("menú principal");
                }
            }
            finally
            {
                AudioSettingsStore.SetMusic(musicOption);
                File.WriteAllText("Logs/InnerAbyss_MusicReport.txt", report.ToString());
                Debug.Log("[Music]\n" + report);
            }
            yield return new ExitPlayMode();
        }
    }
}
