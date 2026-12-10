using System.Collections;
using System.Collections.Generic;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using InnerAbyss2D.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Acto IV · the two endings (guion §8 and §9). The narrative route decides the ending, never the fight.
    ///  «La creación» (route of Cero): FC-01 Kael resists the mandate, FC-02 the hand that no longer reaches (a brief, sober
    ///  blow under a veil — no graphic violence), FC-03 the two sister swords, FC-04 the host goes out (montage: the infection
    ///  reaches the human world as abstract silhouettes), FC-05 Cero alone with both swords.
    ///  «El ciclo continúa» (route of Kael): FK-01 the automatic blow he stops, FK-02 Cero fades into green light, FK-03 a
    ///  decision of his own — he seals the central vessels with all the injected energy, FK-04 the organism goes on (montage),
    ///  FK-05 a human laboratory and another artificial sample: the experiments continue.
    /// At the end: the ending in the global profile and in the slot, and the final menu with «Revive la decisión» (loads the
    /// protected pre-decision fork, never erased), Créditos and Menú principal.
    /// </summary>
    public sealed class FinalEnding2D : MonoBehaviour
    {
        public const string SeenFlag = "FinalEndingSeen";
        public const string CeroEndingId = "cero";
        public const string KaelEndingId = "kael";
        private static readonly Color Green = new Color(.55f, 1f, .45f), Cyan = new Color(.39f, .87f, .84f);

        /// <summary>Playback speed of the waits (tests run the endings faster; dialogue is read at its own pace).</summary>
        public static float Speed = 1f;
        public static FinalEnding2D Instance { get; private set; }

        public string Stage { get; private set; } = string.Empty;
        public readonly List<string> Stages = new List<string>();
        public bool Finished { get; private set; }
        public CharacterId Route { get; private set; }

        private GameplayDirector2D director;
        private FinalDuel2D duel;
        private AbyssEndingScreen screen;
        private CharacterCameraTarget2D cam;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Instance = null; Speed = 1f; MeltProgress = -1f; ReleaseProgress = -1f; }

        /// <summary>Progress (0..1) of Cero's melt and of Kael's release while they play, -1 otherwise (tests capture them).</summary>
        public static float MeltProgress = -1f, ReleaseProgress = -1f;

        public static FinalEnding2D Play(FinalDuel2D duel)
        {
            if (Instance != null) return Instance;
            var go = new GameObject("[INNER ABYSS] Final ending");
            var e = go.AddComponent<FinalEnding2D>();
            e.duel = duel;
            e.director = GameplayDirector2D.Instance;
            e.Route = FinalRoute2D.Route ?? CharacterId.Cero;
            e.StartCoroutine(e.Run());
            return e;
        }

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Mark(string stage) { Stage = stage; Stages.Add(stage); }
        private static WaitForSeconds W(float s) => new WaitForSeconds(s / Mathf.Max(.1f, Speed));

        private IEnumerator Say(params (string speaker, string text)[] lines)
        {
            var list = new DialogueLine2D[lines.Length];
            for (int i = 0; i < lines.Length; i++) list[i] = new DialogueLine2D { speaker = lines[i].speaker, text = lines[i].text };
            bool done = false;
            director.PlayDialogue(list, () => done = true);
            while (!done) yield return null;
        }

        private void Frame(Vector2 at, float zoom, float smooth = 1.2f)
        {
            if (cam == null) return;
            cam.OverrideSmoothTime = smooth;
            cam.OverridePosition = new Vector3(at.x, at.y, 0f);
            BossCamera2D.Frame(zoom, 1.2f);
        }

        private bool skipped;

        private void Update()
        {
            // an ending can be skipped (hold Esc / Start): the story state, the save and the unlocked ending stay intact
            if (Finished || skipped || Stages.Count == 0) return;
            if (CinematicScript2D.PollSkip()) Skip();
        }

        /// <summary>Skips the rest of the ending: the world is left as the ending leaves it, then the final menu.</summary>
        public void Skip()
        {
            if (Finished || skipped) return;
            skipped = true;
            StopAllCoroutines();
            if (releaseBubble != null) Destroy(releaseBubble);
            if (meltObject != null) Destroy(meltObject);
            MeltProgress = ReleaseProgress = -1f;
            var ui = FindAnyObjectByType<AbyssUiRoot>();
            if (ui != null) for (int i = 0; i < 20 && ui.Dialogue.IsOpen; i++) ui.Dialogue.Skip();
            ui?.Cinema?.End();
            var cero = director.Cero;
            var kael = director.Kael;
            if (Route == CharacterId.Cero)
            {
                foreach (var go in GameObject.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
                    if (go.name == "Kael's sword (on the floor)") Destroy(go.gameObject);
                bool hasTwo = false;
                foreach (var r in cero.GetComponentsInChildren<SpriteRenderer>(true)) if (r.name == "Sister sword (Kael's)") hasTwo = true;
                if (!hasTwo) GiveSecondSword(cero, kael);
                Hide(kael);
            }
            else
            {
                if (swordOnFloor != null) Destroy(swordOnFloor);
                Hide(cero);
                Hide(kael);
            }
            if (screen != null)
            {
                screen.Begin();
                screen.ClearShots();
                screen.Veil(.86f, .3f);
                screen.Title(Route == CharacterId.Cero ? "LA CREACIÓN" : "EL CICLO CONTINÚA",
                             Route == CharacterId.Cero ? "Cero sobrevive. Lo ha perdido todo." : "El organismo sobrevive. Los experimentos también.");
            }
            director.Unlock("dialogue");
            Finish();
        }

        private IEnumerator Run()
        {
            CinematicScript2D.ResetSkip();
            yield return W(1.2f);   // the fall reads before anything else happens
            cam = FindAnyObjectByType<CharacterCameraTarget2D>();
            var ui = FindAnyObjectByType<AbyssUiRoot>();
            screen = ui != null ? ui.Ending : null;
            director.Lock("ending", true);
            BossAudio2D.SetCombatMusic(0);
            redesign = RedesignAvailable;
            if (Route == CharacterId.Cero) yield return CeroEnding();
            else yield return KaelEnding();
            Finish();
        }

        // ------------------------------------------------------------------ the redesigned keyframes (Codex, 2026-12-06)
        // One ink-and-wash keyframe per scene (Resources/Cinematics/Finales/C1..C7, K1..K8, copies of
        // 09_docs/Final_Endings_Redesign) replaces the retired anime plates: each former plate becomes a slow camera set-up
        // on the keyframe of its scene (a push in, a drift, a pull back), with the same length, caption and sound, so the
        // scenes, the lines and the rhythm stay those of the guion. Brief flashes and saturated particles give way to fades
        // to black and grey dust. The retired plates stay in Resources and come back by themselves if a keyframe is missing.
        private const string Finales = "Cinematics/Finales/";
        private static readonly string[] KeyNames = { "C1", "C2", "C3", "C4", "C5", "C6", "C7", "K1", "K2", "K3", "K4", "K5", "K6", "K7", "K8" };
        private static readonly Color Dimmed = new Color(.42f, .4f, .42f);
        private bool redesign;

        /// <summary>True when the fifteen redesigned keyframes are in the build.</summary>
        public static bool RedesignAvailable
        {
            get
            {
                foreach (var n in KeyNames) if (Resources.Load<Texture2D>(Finales + n) == null) return false;
                return true;
            }
        }

        /// <summary>A keyframe (or a region of it, uv origin bottom-left) as a sprite named after its set-up.</summary>
        private static Sprite Key(string name, string setup, Rect? uv = null)
        {
            var tex = Resources.Load<Texture2D>(Finales + name);
            if (tex == null) return null;
            Rect r = uv.HasValue ? new Rect(uv.Value.x * tex.width, uv.Value.y * tex.height, uv.Value.width * tex.width, uv.Value.height * tex.height)
                                 : new Rect(0f, 0f, tex.width, tex.height);
            var sprite = Sprite.Create(tex, r, new Vector2(.5f, .5f), 100f);
            sprite.name = Finales + name + "_" + setup;
            return sprite;
        }

        // the close-ups come from the scene itself: regions of the keyframes with a soft elliptical edge (Finales/Crops)
        private static readonly Dictionary<string, string> KaelBusts = new Dictionary<string, string>
        {
            { "C1", "C1_kael" }, { "C1pair", "C1_pair" }, { "K1", "K1_kael" }, { "K3", "K3_kael" }, { "K4", "K4_face" }, { "K5", "K5_kael" },
        };

        private static Sprite Crop(string name)
        {
            var tex = Resources.Load<Texture2D>(Finales + "Crops/" + name);
            if (tex == null) return null;
            var sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(.5f, .5f), 100f);
            sprite.name = Finales + name;
            return sprite;
        }

        /// <summary>A close-up of Kael: his painted expression, or (redesign) Kael as he is in the keyframe of the scene.</summary>
        private Sprite KaelFace(string mood, string scene) => redesign && KaelBusts.TryGetValue(scene, out var c) ? Crop(c) : Face(mood);

        /// <summary>One camera set-up on a keyframe: from focus0 at zoom0 to focus1 at zoom1 (zoom 1 = the whole picture).</summary>
        private void Cam(string key, string setup, Vector2 focus0, float zoom0, Vector2 focus1, float zoom1, float seconds, string caption = null,
                         string particles = null, bool alarm = false, float fade = 1.4f, Color? tint = null)
        {
            screen?.Shot(new[] { AbyssEndingScreen.ShotLayer.Frame(Key(key, setup), tint ?? Color.white, focus0, zoom0, focus1, zoom1) },
                         caption, seconds / Speed, particles, alarm, fade);
        }

        // ------------------------------------------------------------------ «La creación» — seven scenes
        private const string Plates = "Cinematics/LaCreacion/";
        private static Sprite Plate(string name) => CinematicScript2D.Illustration(Plates + name);
        private static Sprite Pose(string name) => CinematicScript2D.Illustration("Cinematics/Kael/" + name);
        // the painted expression sheet of Kael is of another style (removed 2026-12-10): no face where no ink keyframe crop exists
        private static Sprite Face(string mood) => null;
        private AbyssCinemaOverlay cinema;

        private IEnumerator SayMood(params (string speaker, string text, string mood)[] lines)
        {
            var list = new DialogueLine2D[lines.Length];
            // (redesign: no mood — the mood would bring the large painted close-up of the Act IV sheet over the ink keyframes;
            // the dialogue box keeps Kael's own portrait and the lines are the same)
            for (int i = 0; i < lines.Length; i++) list[i] = new DialogueLine2D { speaker = lines[i].speaker, text = lines[i].text, mood = redesign ? null : lines[i].mood };
            yield return CinematicScript2D.Run(list, Speed);
            cinema?.Letterbox(true, CinematicScript2D.SkipHint);
        }

        private IEnumerator CeroEnding()
        {
            var cero = director.Cero;
            var kael = director.Kael;
            var ceroAnim = cero.GetComponent<CutoutAnimator2D>();
            var kaelAnim = kael.GetComponent<CutoutAnimator2D>();
            var ui = FindAnyObjectByType<AbyssUiRoot>();
            cinema = ui != null ? ui.Cinema : null;
            Vector2 k = kael.transform.position;
            float side = cero.transform.position.x < k.x ? -1f : 1f;           // Cero stays on her side of the arena
            cero.TryWarpTo(new Vector2(k.x + side * 2.4f, duel.FloorY + .1f));
            cero.FaceDirection(side < 0 ? 1 : -1);
            kael.FaceDirection(side < 0 ? -1 : 1);
            Frame(new Vector2(k.x + side * 1.2f, duel.FloorY + 2f), 5.0f);
            kaelAnim?.Hold("kneel", .2f);
            cinema?.Letterbox(true, CinematicScript2D.SkipHint);
            BossAudio2D.SetCombatMusic(0);

            // 1 · La caída de Kael — the injection forces him on; for an instant his will comes back
            Mark("C1");
            yield return W(1.0f);
            KaelInjection2D.Ensure(kael)?.Surge();
            kaelAnim?.Hold("sword_raise", .12f);
            cinema?.CloseUp(KaelFace("perdida_control", "C1"), AbyssCinemaOverlay.Side.Right, redesign ? 620f : 760f, false, 2.4f);
            yield return W(.9f);
            ceroAnim?.Play("attack_fwd", .05f);
            BossAudio2D.Play(BossCue2D.Parry);
            BossVfx2D.Sparks(k + new Vector2(side * .6f, 1.5f), Color.white, 10);
            yield return W(.4f);
            kaelAnim?.Hold("kneel", .15f);
            KaelInjection2D.Ensure(kael)?.Calm();
            cinema?.CloseUp(KaelFace("arrepentimiento", "C1pair"), AbyssCinemaOverlay.Side.Right, redesign ? 620f : 760f, false, 4f);
            yield return W(1.4f);                                                 // a silence
            yield return SayMood(("Cero", "Basta, Kael. Ya terminó.", null), ("Kael", "Si pudiera... detener mi mano...", "dolor"), ("Cero", "Lo siento.", null));
            // Cero comes closer; the look between them; Kael tries to reach out, as in their first meeting
            cero.TryWarpTo(new Vector2(k.x + side * 1.3f, duel.FloorY + .1f));
            Frame(new Vector2(k.x + side * .6f, duel.FloorY + 1.7f), 3.8f, 1.6f);
            cinema?.CloseUp(KaelFace("ultima_mirada", "C1"), AbyssCinemaOverlay.Side.Right, redesign ? 620f : 760f, false, 4f);
            yield return W(2.2f);
            cinema?.Clear();
            kaelAnim?.Hold("offer_hand", .5f);
            screen?.Begin();
            if (redesign) Cam("C1", "approach", V(.45f, .5f), 1.0f, V(.5f, .56f), 1.12f, 4f);         // Kael on his knees, Cero coming
            else screen?.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(Plate("kael_reach"), Color.white, 1.02f, 1.14f, new Vector2(60, 0), new Vector2(-60, 0)) }, null, 4f / Speed);
            yield return W(3.6f);
            screen?.ClearShots();
            if (redesign) cinema?.CloseUp(Crop("C1_memory"), AbyssCinemaOverlay.Side.Center, 600f, true, 3f);   // the friend, as a memory
            else cinema?.CloseUp(Pose("pose_help_up"), AbyssCinemaOverlay.Side.Center, 600f, true, 3f);    // the hand of the Act I
            BossAudio2D.Play(BossCue2D.FriendshipPhrase);
            yield return W(2.6f);
            cinema?.Clear();
            yield return SayMood(("Kael", "Al menos... esta vez... sé que lo intentaste.", "ultima_mirada"), ("Cero", "No quería que fuera así.", null));
            // the end of Kael: a brief, sober gesture under the veil — then he comes apart into red petals
            ceroAnim?.Play("attack_fwd", .04f);
            screen?.Veil(1f, .2f, true);
            BossAudio2D.Play(BossCue2D.Impact);
            yield return W(.6f);
            screen?.Veil(1f, 0f);
            var swordLying = LeaveSword(kael);
            yield return W(.8f);
            screen?.Veil(0f, 1.4f);
            yield return Dissolve(kael, 3.0f, new Color(1f, .35f, .4f));
            if (!redesign) cinema?.CloseUp(Pose("pose_dissolve"), AbyssCinemaOverlay.Side.Center, 640f, false, 3f);
            yield return W(2.4f);                                                 // (redesign: the dissolve itself, then silence)
            cinema?.Clear();

            // 2 · Las espadas hermanas — the second sword, both hilts, then her face
            Mark("C2");
            ceroAnim?.Release(.2f);
            Vector2 s = swordLying != null ? (Vector2)swordLying.transform.position : k;
            cero.TryWarpTo(new Vector2(s.x + side * .7f, duel.FloorY + .1f));
            ceroAnim?.Hold("kneel", .3f);
            yield return W(1.2f);
            if (swordLying != null) Destroy(swordLying);
            GiveSecondSword(cero, kael);
            ceroAnim?.Hold("look_hands", .4f);
            var hilts = SwordsPlate(cero, kael);
            if (screen != null && hilts.Length > 0) { screen.Veil(.82f, .8f); screen.Shot(hilts, null, 3.4f / Speed, null, false, .8f); }
            yield return W(3.0f);
            if (redesign) Cam("C2", "both_swords", V(.5f, .46f), 1.0f, V(.5f, .52f), 1.15f, 5f);   // alone, a sword in each hand
            else screen?.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(Plate("cero_tear"), Color.white, 1.06f, 1.16f, new Vector2(-40, 0), new Vector2(40, 10)) }, null, 5f / Speed);
            yield return W(4.6f);
            screen?.ClearShots();
            screen?.Veil(0f, 1.2f);
            ceroAnim?.Release(.3f);
            yield return W(.8f);

            // 3 · La liberación de la infección — out of the dying organism, across the limits of the host
            Mark("C3");
            if (screen != null && redesign) yield return RedesignC3();
            else if (screen != null)
            {
                screen.Veil(1f, 1.2f);
                yield return W(1.2f);
                screen.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(Plate("organism_collapse"), Color.white, 1.02f, 1.12f, new Vector2(80, 0), new Vector2(-80, 20)) }, null, 4.6f / Speed, "embers");
                BossAudio2D.Play(BossCue2D.WallImpact);
                yield return W(4.2f);
                screen.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(Plate("cero_faces_infection"), Color.white, 1.0f, 1.16f) }, null, 4.6f / Speed, "spores");
                yield return W(4.2f);
                screen.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(Plate("cero_release"), Color.white, 1.04f, 1.22f, Vector2.zero, new Vector2(0, -30)) }, null, 4.4f / Speed, "spores");
                BossAudio2D.Play(BossCue2D.PhaseShift);
                yield return W(3.8f);
                // the threshold between the biological world and the human one: a green surge into white
                screen.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(Plate("cero_release"), new Color(.7f, 1f, .7f), 1.22f, 2.4f) }, null, 1.6f / Speed, "spores", false, .3f);
                yield return W(1.2f);
                screen.Veil(1f, .4f, true);
                yield return W(.9f);
                screen.ClearShots();
                yield return W(.4f);
                screen.Veil(1f, .6f);
            }

            // 4 · Los científicos — the laboratory before, the signals, the alarms, the fall of containment, abandonment
            Mark("C4");
            if (screen != null && redesign) yield return RedesignC4();
            else if (screen != null)
            {
                yield return W(.6f);
                screen.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(Plate("lab_hall"), Color.white, 1.02f, 1.1f, new Vector2(-60, 0), new Vector2(60, 0)) }, null, 4.4f / Speed);
                yield return W(4.0f);
                screen.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(Plate("lab_embryo"), Color.white, 1.0f, 1.12f) }, null, 3.6f / Speed);
                yield return W(3.2f);
                screen.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(Plate("lab_cero_capsule"), Color.white, 1.0f, 1.1f, new Vector2(0, -30), new Vector2(0, 20)) }, null, 3.6f / Speed);
                yield return W(3.2f);
                screen.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(Plate("lab_monitor"), Color.white, 1.0f, 1.14f) }, "La señal ya no responde a la contención.", 4f / Speed);
                BossAudio2D.Play(BossCue2D.Chime);
                yield return W(3.8f);
                screen.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(Plate("sci_worried"), Color.white, 1.02f, 1.12f) }, null, 3.6f / Speed, null, true);
                BossAudio2D.Play(BossCue2D.Swell);
                yield return W(3.2f);
                screen.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(Plate("lab_burst"), Color.white, 1.0f, 1.18f) }, "Ya no podemos contenerlo.", 3.8f / Speed, "embers", true);
                BossCamera2D.Shake(.2f, 1f);
                BossAudio2D.Play(BossCue2D.Burst);
                yield return W(3.6f);
                screen.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(Plate("lab_corridor"), new Color(.85f, .85f, .9f), 1.0f, 1.14f, new Vector2(0, 0), new Vector2(-50, 0)) }, null, 4.4f / Speed, "ash");
                yield return W(4.0f);
                screen.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(Plate("lab_corridor"), new Color(.35f, .2f, .22f), 1.14f, 1.3f) }, null, 2.4f / Speed, "ash");
                BossAudio2D.Play(BossCue2D.WallImpact);
                yield return W(2.2f);
            }

            // 5 · Las ciudades humanas — normal at first; then the organic structures; streets empty; collapse
            Mark("C5");
            if (screen != null && redesign) yield return RedesignC5();
            else if (screen != null)
            {
                var living = Plate("city_living");
                screen.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(living != null ? living : AbyssEndingScreen.HumanWorldPlate(3), Color.white, 1.02f, 1.1f, new Vector2(-50, 0), new Vector2(50, -10)) }, null, 4.2f / Speed);
                yield return W(3.8f);
                screen.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(Plate("city_ruin_wide"), new Color(.92f, .9f, .92f), 1.0f, 1.1f, new Vector2(60, 0), new Vector2(-60, 0)) }, null, 4.4f / Speed, "ash");
                yield return W(4.0f);
                screen.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(Plate("city_ruins"), Color.white, 1.02f, 1.14f) }, null, 4.4f / Speed, "ash");
                yield return W(4.0f);
                // the panorama in three layers: parallax as the camera travels across the devastated city
                screen.Shot(new[]
                {
                    AbyssEndingScreen.ShotLayer.Cover(Plate("city_layer_sky"), Color.white, 1.06f, 1.10f, new Vector2(30, 0), new Vector2(-30, 0)),
                    AbyssEndingScreen.ShotLayer.Cover(Plate("city_layer_mid"), Color.white, 1.08f, 1.16f, new Vector2(70, 0), new Vector2(-70, 0)),
                    AbyssEndingScreen.ShotLayer.Cover(Plate("city_layer_front"), Color.white, 1.12f, 1.26f, new Vector2(140, -10), new Vector2(-140, -10)),
                }, "Cero: «Quería ser aquello que los salvara.»", 6.4f / Speed, "embers");
                BossCamera2D.Shake(.12f, 1.4f);
                yield return W(6.0f);
            }

            // 6 · La caída del planeta — from the surface to orbit; the veins spread; the light turns crimson and dark
            Mark("C6");
            if (screen != null && redesign) yield return RedesignC6();
            else if (screen != null)
            {
                screen.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(Plate("planet_veins"), Color.white, 1.18f, 1.0f) }, null, 5.6f / Speed);
                yield return W(5.0f);
                screen.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(Plate("planet_red"), Color.white, 1.0f, 1.12f, new Vector2(40, 0), new Vector2(-40, 0)) }, null, 6f / Speed);
                yield return W(5.4f);
                screen.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(Plate("planet_red"), new Color(.45f, .12f, .14f), 1.12f, 1.2f) }, null, 4f / Speed, null, false, 2.2f);
                yield return W(3.6f);
            }

            // 7 · Cero, el único superviviente — alone, both swords; the memory of the hand; no words; the camera pulls away
            Mark("C7");
            if (screen != null && redesign)
            {
                yield return RedesignC7();
                yield break;
            }
            if (screen != null)
            {
                // a contemplative pull back from Cero, alone in the street with both swords: almost no motion
                if (redesign) Cam("C7", "alone", V(.72f, .4f), 1.24f, V(.6f, .46f), 1.04f, 5f);
                else screen.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(Plate("cero_alone"), Color.white, 1.12f, 1.0f) }, null, 5f / Speed, "petals");
                yield return W(4.4f);
                screen.ClearShots();
                yield return W(1.0f);
                screen.Veil(0f, 2.2f);
            }
            Frame((Vector2)cero.transform.position + new Vector2(0f, 1.5f), 3.6f, .8f);
            ceroAnim?.Hold("look_hands", .5f);                                    // she looks at one of the swords
            yield return W(2.6f);
            if (redesign) cinema?.CloseUp(Key("C1", "memory", new Rect(.36f, .08f, .34f, .86f)), AbyssCinemaOverlay.Side.Center, 600f, true, 3.5f);   // the friend
            else cinema?.CloseUp(Pose("pose_help_up"), AbyssCinemaOverlay.Side.Center, 600f, true, 3.5f);   // Kael helping her up
            yield return W(3.0f);
            if (!redesign) cinema?.CloseUp(Plate("kael_reach_light"), AbyssCinemaOverlay.Side.Center, 420f, true, 2.5f);
            yield return W(2.2f);
            cinema?.Clear();
            yield return SayMood(("Cero", "...", null));                         // she tries to say something; there are no words
            ceroAnim?.Release(.5f);
            for (int i = 0; i < 3; i++)
            {
                Frame((Vector2)cero.transform.position + new Vector2(0f, 2f + i * 2f), 5f + i * 3f, 2.4f);
                BossVfx2D.Ring((Vector2)cero.transform.position + Vector2.up, Green, 6f, 2.6f, false);
                yield return W(1.8f);
            }
            screen?.Veil(.86f, 2.4f);
            yield return W(2.2f);
            screen?.Title("LA CREACIÓN", "Cero sobrevive. Lo ha perdido todo.");
            yield return W(3.4f);
            cinema?.End();
        }

        private static Vector2 V(float x, float y) => new Vector2(x, y);

        // 3 · out of the injured organism toward the human threshold (C3): the tunnel, Cero from behind, the door — darkness
        private IEnumerator RedesignC3()
        {
            screen.Veil(1f, 1.2f);
            yield return W(1.2f);
            Cam("C3", "organism", V(.5f, .55f), 1.0f, V(.5f, .5f), 1.06f, 4.6f);
            BossAudio2D.Play(BossCue2D.WallImpact);
            yield return W(4.2f);
            Cam("C3", "cero", V(.47f, .4f), 1.3f, V(.5f, .43f), 1.42f, 4.6f);
            yield return W(4.2f);
            Cam("C3", "threshold", V(.6f, .5f), 1.35f, V(.73f, .56f), 1.9f, 4.4f);
            BossAudio2D.Play(BossCue2D.PhaseShift);
            yield return W(3.8f);
            // crossing the limit of the host: the door fills the frame and the light goes (no flash)
            Cam("C3", "crossing", V(.73f, .56f), 1.9f, V(.73f, .56f), 2.6f, 1.6f, null, null, false, .3f, new Color(.8f, .8f, .8f));
            yield return W(1.2f);
            screen.Veil(1f, .6f);
            yield return W(.9f);
            screen.ClearShots();
            yield return W(.4f);
            screen.Veil(1f, .6f);
        }

        // 4 · the laboratory whose containment fails (C4): the hall, the tank, the broken glass, the signal, the door forced,
        // the breach, the corridor abandoned
        private IEnumerator RedesignC4()
        {
            yield return W(.6f);
            Cam("C4", "hall", V(.42f, .52f), 1.0f, V(.55f, .5f), 1.06f, 4.4f);
            yield return W(4.0f);
            Cam("C4", "tank", V(.23f, .56f), 1.55f, V(.26f, .55f), 1.65f, 3.6f);
            yield return W(3.2f);
            Cam("C4", "glass", V(.12f, .68f), 1.8f, V(.14f, .66f), 1.92f, 3.6f);
            yield return W(3.2f);
            Cam("C4", "signal", V(.42f, .52f), 1.75f, V(.4f, .5f), 1.85f, 4f, "La señal ya no responde a la contención.");
            BossAudio2D.Play(BossCue2D.Chime);
            yield return W(3.8f);
            Cam("C4", "door", V(.66f, .5f), 1.5f, V(.68f, .5f), 1.6f, 3.6f);       // (no red alarm pulse: the failure reads in the picture)
            BossAudio2D.Play(BossCue2D.Swell);
            yield return W(3.2f);
            Cam("C4", "breach", V(.69f, .48f), 2.0f, V(.7f, .46f), 2.2f, 3.8f, "Ya no podemos contenerlo.");
            BossCamera2D.Shake(.2f, 1f);
            BossAudio2D.Play(BossCue2D.Burst);
            yield return W(3.6f);
            Cam("C4", "corridor", V(.84f, .46f), 1.4f, V(.9f, .45f), 1.6f, 4.4f, null, "ash", false, 1.4f, new Color(.85f, .85f, .9f));
            yield return W(4.0f);
            Cam("C4", "abandoned", V(.93f, .45f), 1.6f, V(.95f, .45f), 1.9f, 2.4f, null, "ash", false, 1.4f, new Color(.35f, .3f, .32f));
            BossAudio2D.Play(BossCue2D.WallImpact);
            yield return W(2.2f);
        }

        // 5 · the human city (C5): a street still recognisable, the tissue on its walls, the evacuated far end, then wide
        private IEnumerator RedesignC5()
        {
            Cam("C5", "street", V(.5f, .5f), 1.0f, V(.54f, .5f), 1.05f, 4.2f);
            yield return W(3.8f);
            Cam("C5", "wall", V(.14f, .6f), 1.45f, V(.17f, .58f), 1.55f, 4.4f, null, "ash");
            yield return W(4.0f);
            Cam("C5", "far_end", V(.7f, .52f), 1.4f, V(.74f, .52f), 1.7f, 4.4f, null, "ash");
            yield return W(4.0f);
            Cam("C5", "pull_back", V(.62f, .46f), 1.25f, V(.5f, .5f), 1.0f, 6.4f, "Cero: «Quería ser aquello que los salvara.»", "ash");
            yield return W(6.0f);
        }

        // 6 · the region (C6): close on a few foci of infection, pulling back to the coast and the city still standing, then dark
        private IEnumerator RedesignC6()
        {
            Cam("C6", "foci", V(.48f, .55f), 1.9f, V(.5f, .53f), 1.4f, 5.6f);
            yield return W(5.0f);
            Cam("C6", "region", V(.5f, .53f), 1.4f, V(.5f, .5f), 1.0f, 6f);
            yield return W(5.4f);
            Cam("C6", "region_dim", V(.5f, .5f), 1.0f, V(.5f, .5f), 1.04f, 4f, null, null, false, 2.2f, Dimmed);
            yield return W(3.6f);
        }

        // 7 · Cero, the only survivor (C7), on the keyframe to the end: almost still; the memory of the friend; she tries to say
        // something and there are no words (her line, as her line of the C5); a distant green pulse; darkness; the title
        private IEnumerator RedesignC7()
        {
            Cam("C7", "alone", V(.72f, .4f), 1.24f, V(.63f, .45f), 1.08f, 6f);
            yield return W(5.4f);
            Cam("C1", "memory", V(.55f, .52f), 1.5f, V(.55f, .52f), 1.56f, 3.6f, null, null, false, 1.8f, new Color(.74f, .76f, .84f));
            yield return W(3.4f);
            Cam("C7", "silence", V(.66f, .43f), 1.12f, V(.62f, .45f), 1.08f, 4.6f, "Cero: «...»", null, false, 1.8f);
            yield return W(4.4f);
            Cam("C7", "distance", V(.6f, .46f), 1.08f, V(.5f, .5f), 1.0f, 7f, null, null, false, 2.4f, new Color(.86f, .95f, .86f));   // a faint green pulse
            yield return W(5.4f);
            screen.Veil(1f, .2f);                                                    // black under the picture, which then goes
            screen.ClearShots();
            yield return W(2.4f);
            screen.Title("LA CREACIÓN", "Cero sobrevive. Lo ha perdido todo.");
            yield return W(3.4f);
            cinema?.End();
        }

        /// <summary>The two sister swords close up (the hilts), drawn from the two rigs.</summary>
        private static AbyssEndingScreen.ShotLayer[] SwordsPlate(CharacterMotor2D cero, CharacterMotor2D kael)
        {
            var list = new System.Collections.Generic.List<AbyssEndingScreen.ShotLayer>();
            foreach (var m in new[] { kael, cero })
            {
                var rig = m.GetComponent<CutoutRig2D>();
                var bone = rig != null ? rig.Bone("sword") : null;
                var r = bone != null ? bone.GetComponentInChildren<SpriteRenderer>(true) : null;
                if (r == null || r.sprite == null) continue;
                // the blade stands upright, the hilt below (the rig draws the sword lying along +x, hilt at the left)
                float aspect = r.sprite.rect.width / Mathf.Max(1f, r.sprite.rect.height);
                float length = 820f;
                var l = AbyssEndingScreen.ShotLayer.Fit(r.sprite, m == cero ? new Color(.85f, 1f, .85f) : new Color(1f, .85f, .85f),
                                                        aspect >= 1f ? length / aspect : length, 1f, 1.06f);
                l.rot = (aspect >= 1f ? 90f : 0f) + (m == cero ? 8f : -8f);
                l.pan0 = new Vector2(m == cero ? -150f : 150f, -20f);
                l.pan1 = new Vector2(m == cero ? -120f : 120f, -6f);
                list.Add(l);
            }
            return list.ToArray();
        }

        // ------------------------------------------------------------------ «El ciclo continúa» — eight scenes
        private const string Cycle = "Cinematics/ElCiclo/";
        private static Sprite Cyc(string name) => CinematicScript2D.Illustration(Cycle + name);
        private static readonly Color CyanTone = new Color(.39f, .87f, .84f);

        private void Shot(string plate, float seconds, string caption = null, string particles = null, float s0 = 1.04f, float s1 = 1.14f,
                          float panX = 40f, float fade = 1.2f)
        {
            var sprite = plate.Contains("/") ? AbyssEndingScreen.PlateFrom(plate) : Cyc(plate);
            screen?.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(sprite, Color.white, s0, s1, new Vector2(-panX, 0f), new Vector2(panX, 6f)) },
                         caption, seconds / Speed, particles, false, fade);
        }

        private IEnumerator KaelEnding()
        {
            var cero = director.Cero;
            var kael = director.Kael;
            var ceroAnim = cero.GetComponent<CutoutAnimator2D>();
            var kaelAnim = kael.GetComponent<CutoutAnimator2D>();
            var ui = FindAnyObjectByType<AbyssUiRoot>();
            cinema = ui != null ? ui.Cinema : null;
            var injection = KaelInjection2D.Ensure(kael);
            Vector2 c = cero.transform.position;
            float side = kael.transform.position.x < c.x ? -1f : 1f;           // Kael stays on his side of the arena
            kael.TryWarpTo(new Vector2(c.x + side * 2.2f, duel.FloorY + .1f));
            kael.FaceDirection(side < 0 ? 1 : -1);
            cero.FaceDirection(side < 0 ? -1 : 1);
            Frame(new Vector2(c.x + side * 1.1f, duel.FloorY + 2f), 5.2f);
            ceroAnim?.Hold("kneel", .2f);
            kaelAnim?.Hold("heavy_breath", .2f);
            cinema?.Letterbox(true, CinematicScript2D.SkipHint);
            BossAudio2D.SetCombatMusic(0);
            screen?.Begin();

            // 1 · La derrota de Cero — the mandate wants one more blow; Kael stops his own arm and the sword falls
            Mark("K1");
            yield return W(1.2f);
            injection?.Seize(3.6f, "resist_arm");
            cinema?.CloseUp(KaelFace("perdida_control", "K1"), AbyssCinemaOverlay.Side.Right, redesign ? 620f : 760f, false, 2.6f);
            yield return W(1.8f);
            cinema?.Clear();
            if (redesign) Cam("K1", "arm", V(.6f, .55f), 1.0f, V(.7f, .62f), 1.3f, 3.0f);           // he holds back his own arm
            else Shot("kael_resist", 3.0f);
            yield return W(2.8f);
            screen?.ClearShots();
            injection?.Regain();
            kaelAnim?.Hold("kneel_pain", .25f);
            swordOnFloor = LeaveSword(kael);
            SetSwordVisible(kael, false);
            BossAudio2D.Play(BossCue2D.WallImpact);
            BossVfx2D.Sparks((Vector2)kael.transform.position + Vector2.up * .2f, Color.white, 6);
            yield return W(1.2f);
            Frame(new Vector2(c.x + side * 1.1f, duel.FloorY + 1.7f), 3.9f, 2.6f);   // the camera comes in, slowly
            yield return W(1.4f);
            yield return SayMood(("Cero", "No me arrepiento de haberte conocido.", null), ("Kael", "Ni yo.", "agotamiento"));

            // 2 · El último encuentro — kneeling by him; the hand of the Act I, held out again
            Mark("K2");
            kael.TryWarpTo(new Vector2(c.x + side * 1.15f, duel.FloorY + .1f));
            kaelAnim?.Hold("reach_down", .4f);
            if (redesign) Cam("K2", "faces", V(.42f, .6f), 1.25f, V(.46f, .6f), 1.35f, 3.6f); else Shot("k2_faces", 3.6f);
            yield return W(3.2f);
            if (redesign) Cam("K2", "both", V(.5f, .5f), 1.0f, V(.5f, .52f), 1.06f, 3.6f); else Shot("k2_hold", 3.6f);
            yield return W(3.2f);
            screen?.ClearShots();
            if (redesign) cinema?.CloseUp(Crop("K2_hands"), AbyssCinemaOverlay.Side.Center, 420f, true, 3.4f);   // the hand of the Act I, again
            else cinema?.CloseUp(Cyc("k2_memory_reach"), AbyssCinemaOverlay.Side.Center, 640f, true, 3.4f);   // the Act I: a hand to get up
            yield return W(3.0f);
            cinema?.Clear();
            yield return SayMood(("Cero", "¿Cuidarás de ellos?", null), ("Kael", "Mientras me quede fuerza.", "tristeza"));
            kaelAnim?.Hold("hand_suspended", .5f);
            if (redesign) Cam("K2", "reach", V(.45f, .53f), 1.6f, V(.45f, .53f), 1.75f, 4.2f); else Shot("k2_last_gesture", 4.2f, null, null, 1.02f, 1.1f, 20f);
            yield return W(3.8f);
            if (redesign) Cam("K2", "touch", V(.45f, .52f), 2.2f, V(.45f, .52f), 2.35f, 3.4f); else Shot("k2_hands", 3.4f);
            yield return W(3.0f);
            screen?.ClearShots();
            yield return SayMood(("Cero", "Entonces... supongo que no estaré tan lejos.", null));

            // 3 · Cero desaparece — not at once: the infection lets go, the body thins, the hand fades in Kael's
            Mark("K3");
            BossAudio2D.SetCombatMusic(0);
            yield return FadeAway(cero, kaelAnim);
            if (redesign) Cam("K3", "hands", V(.45f, .52f), 2.0f, V(.44f, .52f), 2.15f, 3.4f); else Shot("k3_hands_part", 3.4f);
            yield return W(3.0f);
            screen?.ClearShots();
            kaelAnim?.Hold("hand_suspended", .4f);
            Frame(new Vector2(kael.transform.position.x, duel.FloorY + 1.8f), 4.4f, 2.4f);
            yield return W(2.6f);                                                    // silence
            if (redesign) Cam("K3", "fading", V(.28f, .46f), 1.35f, V(.45f, .5f), 1.05f, 4.2f); else Shot("k3_alone", 4.2f, null, "petals", 1.02f, 1.12f, 20f);
            yield return W(3.8f);
            if (redesign) Cam("K3", "kael", V(.66f, .7f), 1.9f, V(.66f, .7f), 2.0f, 3.6f); else Shot("k3_tear", 3.6f);
            yield return W(3.2f);
            screen?.ClearShots();

            // 4 · La recuperación de la voluntad — the mandate tries to take everything; for once, he does not let it
            Mark("K4");
            injection?.ChestPulse();
            injection?.Seize(2.8f, "clutch_chest");
            cinema?.CloseUp(KaelFace("ira_contenida", "K4"), AbyssCinemaOverlay.Side.Right, redesign ? 620f : 760f, false, 2.4f);
            yield return W(2.4f);
            injection?.ChestPulse();
            yield return W(.8f);
            injection?.Regain();
            injection?.Calm();
            if (redesign) cinema?.CloseUp(Crop("K4_face"), AbyssCinemaOverlay.Side.Right, 620f, false, 2.6f);
            else cinema?.CloseUp(Cyc("k4_resolve"), AbyssCinemaOverlay.Side.Right, 640f, false, 2.6f);
            yield return W(2.2f);
            cinema?.Clear();
            if (redesign) Cam("K4", "grip", V(.5f, .36f), 1.6f, V(.48f, .33f), 1.75f, 3.6f);     // his hand closes on the sword
            else Shot("k4_core", 3.6f);                                                   // the core of his energy
            yield return W(3.2f);
            screen?.ClearShots();
            kael.FaceDirection(c.x > kael.transform.position.x ? 1 : -1);           // where Cero was
            if (redesign) cinema?.CloseUp(Crop("K4_chest"), AbyssCinemaOverlay.Side.Left, 560f, false, 2.8f);   // the mandate, held down
            else cinema?.CloseUp(Cyc("k4_serene"), AbyssCinemaOverlay.Side.Left, 620f, false, 2.8f);
            yield return W(2.4f);
            cinema?.Clear();
            kaelAnim?.Hold("rise_slow", .3f);
            yield return W(2.6f);
            if (swordOnFloor != null) Destroy(swordOnFloor);                          // he takes his sword again
            SetSwordVisible(kael, true);
            kaelAnim?.Hold("heavy_breath", .3f);
            yield return SayMood(("Kael", "Esta decisión... sí es mía.", "determinacion"));

            // 5 · El sacrificio — to the centre of the Núcleo; the sword driven in; all the containment, given
            Mark("K5");
            Vector2 heart = new Vector2((duel.MinX + duel.MaxX) * .5f, duel.FloorY);
            if (redesign) Cam("K5", "core", V(.64f, .42f), 1.4f, V(.6f, .4f), 1.55f, 3.2f); else Shot("k5_nucleus", 3.2f);
            yield return W(1.0f);
            kael.TryWarpTo(heart + Vector2.up * .1f);
            kael.FaceDirection(1);
            Frame(heart + new Vector2(0f, 2.6f), 5.6f, .6f);
            yield return W(2.0f);
            screen?.ClearShots();
            kaelAnim?.Hold("sword_plant", .2f);                                      // preparation: the sword raised, driven in
            yield return W(1.05f);
            BossAudio2D.Play(BossCue2D.Impact);
            BossCamera2D.Shake(.18f, .5f);
            BossVfx2D.Ring(heart + Vector2.up * .3f, CyanTone, 3f, .5f, false);
            yield return W(1.2f);
            kaelAnim?.Hold("discharge_prepare", .4f);                                // gathering — and the pain of it
            for (int i = 0; i < 3; i++)
            {
                BossVfx2D.Ring(heart + Vector2.up * 1.1f, CyanTone, 5f - i, .8f, true);
                BossAudio2D.Play(BossCue2D.Swell);
                yield return W(.8f);
            }
            cinema?.CloseUp(KaelFace("dolor", "K5"), AbyssCinemaOverlay.Side.Right, redesign ? 620f : 700f, false, 2.0f);
            BossCamera2D.Shake(.1f, 1.6f);
            yield return W(1.8f);
            cinema?.Clear();
            kaelAnim?.Hold("discharge", .2f);                                        // the discharge
            BossAudio2D.Play(BossCue2D.Burst);
            BossCamera2D.Shake(.24f, 1.4f);
            Frame(heart + new Vector2(0f, 3.4f), 7.6f, .8f);
            for (int i = 0; i < 5; i++)
            {
                BossVfx2D.Ring(heart + Vector2.up * (1f + i * .9f), CyanTone, 4f + i * 3.2f, 1.2f, false);   // the barriers expand
                yield return W(.35f);
            }
            if (redesign) Cam("K5", "sword", V(.57f, .45f), 1.8f, V(.57f, .43f), 1.95f, 3.4f); else Shot("k5_dome", 3.4f, null, "spores");
            yield return W(3.0f);
            if (redesign) Cam("K5", "thread", V(.66f, .5f), 1.6f, V(.7f, .52f), 1.7f, 2.8f); else Shot("k5_storm", 2.8f);
            yield return W(2.4f);
            screen?.ClearShots();
            yield return ContainmentRelease(kael, 4.2f);                              // he is given to it, entirely
            if (redesign) Cam("K5", "given", V(.5f, .55f), 1.5f, V(.5f, .5f), 1.2f, 3.4f, null, null, false, 1.4f, new Color(.7f, .68f, .68f));
            else Shot("k5_dissolve", 3.4f, null, "spores");
            yield return W(3.0f);
            screen?.Veil(1f, .6f, !redesign);                                        // (redesign: a fade to black, no flash)
            yield return W(.8f);
            screen?.Veil(1f, 0f);
            screen?.ClearShots();
            yield return W(1.2f);

            // 6 · El organismo se recupera — slowly, not perfectly: it survives and begins to heal
            Mark("K6");
            if (!redesign) screen?.Veil(0f, 1.4f);                                   // (redesign: the montage stays on black, the world never shows)
            if (redesign)
            {
                // the organism goes on, scarred: seven set-ups on the keyframe K6 under the narration of the places
                Cam("K6", "thread", V(.55f, .6f), 1.4f, V(.6f, .58f), 1.5f, 4.4f, "La energía de contención recorre el organismo.");
                yield return W(4.0f);
                Cam("K6", "beat", V(.75f, .55f), 1.3f, V(.75f, .55f), 1.4f, 4.6f, "El núcleo vuelve a latir a un ritmo estable.");
                yield return W(4.2f);
                Cam("K6", "corridors", V(.16f, .56f), 1.5f, V(.2f, .52f), 1.6f, 4.6f, "Los corredores del Mar Carmesí, del Bosque y de la Ciudad se iluminan, débilmente.");
                yield return W(4.2f);
                Cam("K6", "breath", V(.26f, .7f), 1.4f, V(.3f, .68f), 1.5f, 4.6f, "El Bosque Respirante vuelve a respirar.");
                yield return W(4.2f);
                Cam("K6", "ground", V(.48f, .32f), 1.5f, V(.56f, .32f), 1.65f, 4.6f, "En la Aldea del Flujo, algo podría volver a crecer.");
                yield return W(4.2f);
                Cam("K6", "sprout", V(.63f, .3f), 2.4f, V(.63f, .3f), 2.6f, 3.8f);             // a small shoot among the scars
                yield return W(3.4f);
                Cam("K6", "scarred", V(.6f, .4f), 1.3f, V(.5f, .5f), 1.0f, 3.8f);
                yield return W(3.4f);
            }
            else
            {
                Shot("k5_purify_wide", 4.4f, "La energía de contención recorre el organismo.");
                yield return W(4.0f);
                Shot("World/Layers/distant_heart", 4.6f, "El núcleo vuelve a latir a un ritmo estable.");
                yield return W(4.2f);
                Shot("World/Layers/far_organs", 4.6f, "Los corredores del Mar Carmesí, del Bosque y de la Ciudad se iluminan, débilmente.");
                yield return W(4.2f);
                Shot("k6_heart_dawn", 4.6f, "El Bosque Respirante vuelve a respirar.", "spores");
                yield return W(4.2f);
                Shot("Npcs/Village/far_terraces", 4.6f, "En la Aldea del Flujo, algo podría volver a crecer.");
                yield return W(4.2f);
                Shot("k6_lily", 3.8f, null, "petals");
                yield return W(3.4f);
                Shot("k6_bloom", 3.8f);
                yield return W(3.4f);
            }

            // 7 · Los científicos — the organism survived; the research does not stop
            Mark("K7");
            if (redesign) Cam("K7", "hall", V(.5f, .5f), 1.0f, V(.46f, .5f), 1.06f, 4.2f); else Shot("k7_lab_exterior", 4.2f);
            yield return W(3.8f);
            if (redesign) Cam("K7", "desk", V(.1f, .48f), 1.7f, V(.12f, .47f), 1.8f, 4.4f, "Lejos, alguien examina los datos de un nuevo experimento.");
            else Shot("k7_monitors", 4.4f, "Lejos, alguien examina los datos de un nuevo experimento.");
            yield return W(4.0f);
            if (redesign) Cam("K7", "scientists", V(.4f, .52f), 1.9f, V(.41f, .52f), 2.0f, 3.8f); else Shot("k7_scientist", 3.8f);
            yield return W(3.4f);
            if (redesign) Cam("K7", "tissue", V(.22f, .66f), 1.6f, V(.3f, .64f), 1.7f, 4.2f); else Shot("k7_capsule_room", 4.2f);
            yield return W(3.8f);

            // 8 · El ciclo continúa — the new capsule; a heartbeat like the first of the Act I; darkness; the title
            Mark("K8");
            var core = AbyssTheme.Sprite("orb_energy");
            // redesign: a cold, slow approach from the laboratory to the capsule of the new, non-humanoid sample
            if (redesign) Cam("K8", "capsule", V(.4f, .5f), 1.0f, V(.15f, .42f), 1.55f, 9f, null, null, false, 2.2f);
            else screen?.Shot(new[]
            {
                AbyssEndingScreen.ShotLayer.Cover(Cyc("k8_capsule"), Color.white, 1.0f, 1.32f),
                AbyssEndingScreen.ShotLayer.Fit(core, new Color(.7f, 1f, .95f, .9f), 70f, .8f, 1.4f),
            }, null, 9f / Speed, null, false, 1.6f);
            for (int i = 0; i < 3; i++)
            {
                yield return W(1.6f);
                BossAudio2D.Play(BossCue2D.Heartbeat);
            }
            yield return W(1.6f);
            screen?.Veil(1f, redesign ? .2f : 2.4f);
            if (redesign) screen?.ClearShots();                                       // the capsule goes to black before the title
            yield return W(2.6f);
            screen?.ClearShots();
            cinema?.End();
            screen?.Title("EL CICLO CONTINÚA", "El organismo sobrevive. Los experimentos también.");
            yield return W(3.0f);
        }

        private GameObject swordOnFloor;

        private static void SetSwordVisible(CharacterMotor2D m, bool on)
        {
            var rig = m.GetComponent<CutoutRig2D>();
            var bone = rig != null ? rig.Bone("sword") : null;
            if (bone == null) return;
            foreach (var r in bone.GetComponentsInChildren<SpriteRenderer>(true)) r.enabled = on;
        }

        /// <summary>
        /// Cero fades in six steps: the infection lets go of the body (green motes), the figure loses consistency, the hand
        /// goes translucent first, Kael tries to hold it, the particles rise slowly, nothing is left.
        /// </summary>
        private IEnumerator FadeAway(CharacterMotor2D m, CutoutAnimator2D kaelAnim)
        {
            var rig = m.GetComponent<CutoutRig2D>();
            var hands = new System.Collections.Generic.List<SpriteRenderer>();
            if (rig != null)
                foreach (var bone in new[] { "hand_f", "fore_f", "hand_b", "fore_b" })
                {
                    var b = rig.Bone(bone);
                    if (b != null) hands.AddRange(b.GetComponentsInChildren<SpriteRenderer>(true));
                }
            System.Action<float, float> fade = (body, hand) =>
            {
                if (rig == null) return;
                foreach (var r in rig.Renderers)
                    if (r != null) { var col = r.color; col.a = hands.Contains(r) ? Mathf.Min(body, hand) : body; r.color = col; }
            };
            Vector2 at = m.transform.position;
            Sfx2D.PlayAt("energy.release", at + Vector2.up, .8f, .85f);
            // 1 · the infection lets go
            for (float t = 0f; t < 1.8f; t += Time.deltaTime * Speed)
            {
                if (Random.value < .6f) BossVfx2D.Sparks(at + new Vector2(Random.Range(-.6f, .6f), Random.Range(.2f, 2f)), Green, 2);
                yield return null;
            }
            // 2 · the figure loses consistency (a flicker)  3 · the hand goes translucent
            for (float t = 0f; t < 2.2f; t += Time.deltaTime * Speed)
            {
                float u = t / 2.2f;
                fade(Mathf.Lerp(1f, .62f, u) * (.92f + .08f * Mathf.Sin(t * 23f)), Mathf.Lerp(1f, .2f, u));
                yield return null;
            }
            // 4 · Kael tries to hold it
            kaelAnim?.Hold("reach_down", .3f);
            cinema?.CloseUp(KaelFace("dolor", "K3"), AbyssCinemaOverlay.Side.Right, redesign ? 620f : 700f, false, 2.2f);
            yield return W(1.8f);
            cinema?.Clear();
            // 5 · the particles rise slowly  6 · nothing is left: the body thins into strands, like tissue letting go
            // (a melt mask over the figure), while the green motes rise
            Fx2D.Play("fx_disintegrate", at + Vector2.up * 1.1f, 2.2f, new Color(.6f, 1f, .6f, .85f), order: 62, speed: .45f * Speed, drift: new Vector2(0f, .4f));
            var melt = BeginMelt(m, out var meltFrames);
            meltObject = melt != null ? melt.gameObject : null;
            for (float t = 0f; t < 3.6f; t += Time.deltaTime * Speed)
            {
                float u = t / 3.6f;
                if (melt != null) { melt.sprite = meltFrames[Mathf.Min(meltFrames.Length - 1, (int)(u * meltFrames.Length))]; MeltProgress = u; }
                fade(melt != null ? Mathf.Lerp(.62f, .3f, u) : Mathf.Lerp(.62f, 0f, u), 0f);
                if (Random.value < .7f)
                    BossVfx2D.Sparks(at + new Vector2(Random.Range(-.5f, .5f), Random.Range(.3f, 2.2f) + u * 1.5f), Random.value < .5f ? Green : Color.white, 2);
                yield return null;
            }
            EndMelt(m, melt);
            MeltProgress = -1f;
            Hide(m);
        }

        private GameObject releaseBubble, meltObject;

        /// <summary>Last melt mask frame used (tests).</summary>
        public static int MeltFramesShown { get; private set; }

        /// <summary>
        /// A melt mask (Resources/Fx/fx_melt, CC0 transition frames, whole to nothing) over the figure: only what is
        /// inside it stays drawn. It lives in the rig's sorting group, so it touches nobody else. Null without the sheet.
        /// </summary>
        private static SpriteMask BeginMelt(CharacterMotor2D m, out Sprite[] frames)
        {
            frames = null;
            var sheet = Fx2D.Get("fx_melt");
            var rig = m.GetComponent<CutoutRig2D>();
            if (sheet == null || sheet.Frames.Length == 0 || rig == null || rig.Sorting == null) return null;
            // the body only: parts near the character (a stray renderer far away must not stretch the mask)
            Vector2 root = m.transform.position;
            Bounds b = default;
            bool any = false;
            foreach (var r in rig.Renderers)
            {
                if (r == null || !r.enabled || r.sprite == null || Vector2.Distance(r.bounds.center, root + Vector2.up) > 2.2f) continue;
                if (!any) b = r.bounds; else b.Encapsulate(r.bounds);
                any = true;
            }
            if (!any) b = new Bounds(root + Vector2.up, new Vector3(1f, 2f, 0f));
            frames = sheet.Frames;
            var go = new GameObject("Melt mask");
            go.transform.position = new Vector3(b.center.x, b.center.y, 0f);
            go.transform.localScale = Vector3.one * Mathf.Clamp(Mathf.Max(b.size.x, b.size.y) * 1.15f, 1.6f, 3.2f);   // one cell is one unit
            go.transform.SetParent(rig.Sorting.transform, true);
            var mask = go.AddComponent<SpriteMask>();
            mask.sprite = frames[0];
            mask.alphaCutoff = .45f;
            foreach (var r in rig.Renderers) if (r != null) r.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            MeltFramesShown = 0;
            return mask;
        }

        private static void EndMelt(CharacterMotor2D m, SpriteMask mask)
        {
            if (mask == null) return;
            MeltFramesShown = System.Array.IndexOf(Fx2D.Get("fx_melt").Frames, mask.sprite) + 1;
            var rig = m.GetComponent<CutoutRig2D>();
            if (rig != null) foreach (var r in rig.Renderers) if (r != null) r.maskInteraction = SpriteMaskInteraction.None;
            Destroy(mask.gameObject);
        }

        // ------------------------------------------------------------------ helpers
        private void Finish()
        {
            if (Finished) return;
            string id = Route == CharacterId.Cero ? CeroEndingId : KaelEndingId;
            EndingsProfile.Unlock(Route == CharacterId.Cero ? EndingsProfile.Cero : EndingsProfile.Kael);
            GameSession.RecordEnding(id);
            GameSession.SetFlag(SeenFlag);
            GameSession.SetFlag(Route == CharacterId.Cero ? EndingsProfile.Cero : EndingsProfile.Kael);
            GameSession.Save("ending." + id);
            Finished = true;
            if (screen != null)
            {
                screen.ReviveRequested -= OnRevive;
                screen.MenuRequested -= OnMenu;
                screen.ReviveRequested += OnRevive;
                screen.MenuRequested += OnMenu;
                screen.ShowMenu(SaveSystem.Exists(GameSession.Slot, true));
            }
        }

        private void OnRevive() => ReviveDecision();
        private void OnMenu() => director.ReturnToMenu();

        /// <summary>
        /// «Revive la decisión»: loads the protected pre-decision snapshot of this slot (never overwritten after D2) and
        /// wakes at the Dos Umbrales. The endings already seen stay in the global profile.
        /// </summary>
        public static bool ReviveDecision()
        {
            int slot = GameSession.Slot;
            if (!SaveSystem.Exists(slot, true) || !GameSession.Load(slot, true)) return false;
            GameSession.SetPersistentRespawn(SceneManager.GetActiveScene().name, "act4.revive", new Vector2(831f, 37.8f));
            GameSession.PendingSpawnFromSave = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            return true;
        }

        private static void Hide(CharacterMotor2D m)
        {
            foreach (var r in m.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            foreach (var col in m.GetComponentsInChildren<Collider2D>(true)) col.enabled = false;
            if (m.TryGetComponent(out Rigidbody2D body)) { body.linearVelocity = Vector2.zero; body.simulated = false; }
        }

        private IEnumerator Dissolve(CharacterMotor2D m, float seconds) => Dissolve(m, seconds, Green);

        /// <summary>The body comes apart into particles of <paramref name="tone"/> (green light for Cero, red petals for Kael).</summary>
        private IEnumerator Dissolve(CharacterMotor2D m, float seconds, Color tone)
        {
            var rig = m.GetComponent<CutoutRig2D>();
            float t = 0f;
            // the body comes apart: an energy release and the electric dissolution of the figure, in its tone
            Sfx2D.PlayAt("energy.release", (Vector2)m.transform.position + Vector2.up, .9f);
            Fx2D.Play("fx_disintegrate", (Vector2)m.transform.position + Vector2.up * 1.1f, 2.2f, new Color(tone.r, tone.g, tone.b, .85f), order: 62,
                speed: Mathf.Max(.2f, 11f / 14f / Mathf.Max(.1f, seconds)) * Speed, drift: new Vector2(0f, .3f));
            while (t < seconds)
            {
                t += Time.deltaTime * Speed;
                float a = Mathf.Clamp01(1f - t / seconds);
                if (rig != null)
                    foreach (var r in rig.Renderers)
                        if (r != null) { var col = r.color; col.a = a; r.color = col; }
                if (Random.value < .5f)
                    BossVfx2D.Sparks((Vector2)m.transform.position + new Vector2(Random.Range(-.5f, .5f), Random.Range(.2f, 2f)), tone, 2);
                yield return null;
            }
            Hide(m);
        }

        /// <summary>Releases of the containment played (tests).</summary>
        public static int ContainmentReleases { get; private set; }

        /// <summary>
        /// Kael's sacrifice: not the dissolution of the other ending in another colour, but all his containment given at
        /// once. His barrier rises round him (the gate and the looping bubble, CC0), his body turns to cyan light, the
        /// barrier folds into a line and the energy goes out in widening rings.
        /// </summary>
        private IEnumerator ContainmentRelease(CharacterMotor2D m, float seconds)
        {
            ContainmentReleases++;
            var rig = m.GetComponent<CutoutRig2D>();
            Vector2 c = (Vector2)m.transform.position + Vector2.up * 1.1f;
            var light = new Color(.72f, 1f, 1f);
            var loop = Fx2D.Get("fx_ward_loop");
            SpriteRenderer bubble = null;
            if (loop != null && loop.Frames.Length > 0)
            {
                var go = new GameObject("Containment bubble");
                go.transform.position = c;
                bubble = go.AddComponent<SpriteRenderer>();
                if (Fx2D.Material != null) bubble.sharedMaterial = Fx2D.Material;
                bubble.sortingLayerName = Fx2D.CharactersLayer;
                bubble.sortingOrder = 58;
                releaseBubble = go;
            }
            System.Action<Color, float> body = (tint, alpha) =>
            {
                if (rig == null) return;
                foreach (var r in rig.Renderers) if (r != null) r.color = new Color(tint.r, tint.g, tint.b, alpha);
            };
            float gather = seconds * .62f, release = seconds - gather;
            // 1 · the barrier rises and closes round him; the body fills with cyan light
            Sfx2D.PlayAt("kael.barrier", c, 1f, .85f);
            Sfx2D.PlayAt("energy.surge", c, .9f);
            Fx2D.Play("fx_ward_open", c + Vector2.down * 1f, 5.4f, new Color(CyanTone.r, CyanTone.g, CyanTone.b, .7f), order: 57, speed: .8f * Speed);
            for (float t = 0f; t < gather; t += Time.deltaTime * Speed)
            {
                float u = t / gather;
                ReleaseProgress = u * .62f;
                body(Color.Lerp(Color.white, light, u), 1f);
                if (bubble != null)
                {
                    bubble.sprite = loop.Frames[(int)(t * loop.Fps) % loop.Frames.Length];
                    bubble.transform.localScale = Vector3.one * Mathf.Lerp(1.2f, 3.4f, Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, u * 1.6f))) * (1f + .04f * Mathf.Sin(t * 10f));
                    bubble.color = new Color(.55f, 1f, 1f, Mathf.Lerp(.2f, 1f, u));
                }
                if (Random.value < .45f) BossVfx2D.Sparks(c + Random.insideUnitCircle * 1.4f, Random.value < .6f ? CyanTone : Color.white, 1);
                yield return null;
            }
            // 2 · the release: the barrier folds into a line, the energy goes out, nothing of him is left
            Sfx2D.PlayAt("energy.release", c, 1f, .8f);
            Fx2D.Play("fx_ward_close", c + Vector2.down * 1f, 5.4f, new Color(CyanTone.r, CyanTone.g, CyanTone.b, .85f), order: 59, speed: 1.1f * Speed);
            Fx2D.Play("fx_glow", c, 3.2f, light, order: 60, flash: true);
            for (int i = 0; i < 3; i++) Fx2D.Play("fx_wave", c, 4f + i * 3.5f, new Color(CyanTone.r, CyanTone.g, CyanTone.b, .8f - i * .2f), order: 59, speed: (.9f - i * .2f) * Speed);
            BossVfx2D.Ring(c, CyanTone, 9f, 1.2f, false);
            for (float t = 0f; t < release; t += Time.deltaTime * Speed)
            {
                float u = t / release;
                ReleaseProgress = .62f + u * .38f;
                body(Color.Lerp(light, Color.white, u), Mathf.Clamp01(1f - u * 1.7f));
                if (bubble != null)
                {
                    bubble.sprite = loop.Frames[(int)((gather + t) * loop.Fps) % loop.Frames.Length];
                    bubble.transform.localScale = Vector3.one * Mathf.Lerp(3.4f, 11f, 1f - (1f - u) * (1f - u));
                    bubble.color = new Color(.55f, 1f, 1f, 1f - u);
                }
                if (Random.value < .6f) BossVfx2D.Sparks(c + Random.insideUnitCircle * (1f + u * 4f), CyanTone, 2);
                yield return null;
            }
            if (bubble != null) Destroy(bubble.gameObject);
            ReleaseProgress = -1f;
            Hide(m);
        }

        /// <summary>Kael's sword, left on the floor of the arena.</summary>
        private static GameObject LeaveSword(CharacterMotor2D kael)
        {
            var rig = kael.GetComponent<CutoutRig2D>();
            var bone = rig != null ? rig.Bone("sword") : null;
            var source = bone != null ? bone.GetComponentInChildren<SpriteRenderer>() : null;
            if (source == null) return null;
            var go = new GameObject("Kael's sword (on the floor)");
            go.transform.position = new Vector3(kael.transform.position.x + .2f, kael.transform.position.y + .12f, 0f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, 92f);
            go.transform.localScale = source.transform.lossyScale;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = source.sprite;
            r.sharedMaterial = source.sharedMaterial;
            r.sortingLayerName = "Characters";
            r.sortingOrder = 1;
            return go;
        }

        /// <summary>FC-03: Cero holds both sister swords — a narrative image, not a new playable weapon.</summary>
        private static void GiveSecondSword(CharacterMotor2D cero, CharacterMotor2D kael)
        {
            var cRig = cero.GetComponent<CutoutRig2D>();
            var kRig = kael.GetComponent<CutoutRig2D>();
            var hand = cRig != null ? cRig.Bone("hand_b") : null;
            var ownSword = cRig != null ? cRig.Bone("sword") : null;
            var kSword = kRig != null && kRig.Bone("sword") != null ? kRig.Bone("sword").GetComponentInChildren<SpriteRenderer>(true) : null;
            if (hand == null || ownSword == null || kSword == null) return;
            var go = new GameObject("Sister sword (Kael's)");
            go.transform.SetParent(hand, false);
            go.transform.localPosition = ownSword.localPosition;
            go.transform.localRotation = ownSword.localRotation;
            go.transform.localScale = ownSword.localScale;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = kSword.sprite;
            r.sharedMaterial = kSword.sharedMaterial;
            var own = ownSword.GetComponentInChildren<SpriteRenderer>();
            r.sortingLayerID = own != null ? own.sortingLayerID : 0;
            r.sortingOrder = own != null ? own.sortingOrder - 30 : 5;   // behind the body: the back hand
            r.enabled = true;
        }
    }
}
