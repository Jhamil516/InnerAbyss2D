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
        private static void ResetStatics() { Instance = null; Speed = 1f; }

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
            else { Hide(cero); Hide(kael); }
            if (screen != null)
            {
                screen.Begin();
                screen.ClearShots();
                screen.Veil(.86f, .3f);
                screen.Title(Route == CharacterId.Cero ? "LA CREACIÓN" : "FINAL — EL CICLO CONTINÚA",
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
            if (Route == CharacterId.Cero) yield return CeroEnding();
            else yield return KaelEnding();
            Finish();
        }

        // ------------------------------------------------------------------ «La creación» — seven scenes
        private const string Plates = "Cinematics/LaCreacion/";
        private static Sprite Plate(string name) => CinematicScript2D.Illustration(Plates + name);
        private static Sprite Pose(string name) => CinematicScript2D.Illustration("Cinematics/Kael/" + name);
        private static Sprite Face(string mood) => CinematicScript2D.KaelExpression(mood);
        private AbyssCinemaOverlay cinema;

        private IEnumerator SayMood(params (string speaker, string text, string mood)[] lines)
        {
            var list = new DialogueLine2D[lines.Length];
            for (int i = 0; i < lines.Length; i++) list[i] = new DialogueLine2D { speaker = lines[i].speaker, text = lines[i].text, mood = lines[i].mood };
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
            cinema?.CloseUp(Face("perdida_control"), AbyssCinemaOverlay.Side.Right, 760f, false, 2.4f);
            yield return W(.9f);
            ceroAnim?.Play("attack_fwd", .05f);
            BossAudio2D.Play(BossCue2D.Parry);
            BossVfx2D.Sparks(k + new Vector2(side * .6f, 1.5f), Color.white, 10);
            yield return W(.4f);
            kaelAnim?.Hold("kneel", .15f);
            KaelInjection2D.Ensure(kael)?.Calm();
            cinema?.CloseUp(Face("arrepentimiento"), AbyssCinemaOverlay.Side.Right, 760f, false, 4f);
            yield return W(1.4f);                                                 // a silence
            yield return SayMood(("Cero", "Basta, Kael. Ya terminó.", null), ("Kael", "Si pudiera... detener mi mano...", "dolor"), ("Cero", "Lo siento.", null));
            // Cero comes closer; the look between them; Kael tries to reach out, as in their first meeting
            cero.TryWarpTo(new Vector2(k.x + side * 1.3f, duel.FloorY + .1f));
            Frame(new Vector2(k.x + side * .6f, duel.FloorY + 1.7f), 3.8f, 1.6f);
            cinema?.CloseUp(Face("ultima_mirada"), AbyssCinemaOverlay.Side.Right, 760f, false, 4f);
            yield return W(2.2f);
            cinema?.Clear();
            kaelAnim?.Hold("offer_hand", .5f);
            screen?.Begin();
            screen?.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(Plate("kael_reach"), Color.white, 1.02f, 1.14f, new Vector2(60, 0), new Vector2(-60, 0)) }, null, 4f / Speed);
            yield return W(3.6f);
            screen?.ClearShots();
            cinema?.CloseUp(Pose("pose_help_up"), AbyssCinemaOverlay.Side.Center, 600f, true, 3f);    // the hand of the Act I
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
            cinema?.CloseUp(Pose("pose_dissolve"), AbyssCinemaOverlay.Side.Center, 640f, false, 3f);
            yield return W(2.4f);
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
            screen?.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(Plate("cero_tear"), Color.white, 1.06f, 1.16f, new Vector2(-40, 0), new Vector2(40, 10)) }, null, 5f / Speed);
            yield return W(4.6f);
            screen?.ClearShots();
            screen?.Veil(0f, 1.2f);
            ceroAnim?.Release(.3f);
            yield return W(.8f);

            // 3 · La liberación de la infección — out of the dying organism, across the limits of the host
            Mark("C3");
            if (screen != null)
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
            if (screen != null)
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
            if (screen != null)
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
            if (screen != null)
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
            if (screen != null)
            {
                screen.Shot(new[] { AbyssEndingScreen.ShotLayer.Cover(Plate("cero_alone"), Color.white, 1.12f, 1.0f) }, null, 5f / Speed, "petals");
                yield return W(4.4f);
                screen.ClearShots();
                yield return W(1.0f);
                screen.Veil(0f, 2.2f);
            }
            Frame((Vector2)cero.transform.position + new Vector2(0f, 1.5f), 3.6f, .8f);
            ceroAnim?.Hold("look_hands", .5f);                                    // she looks at one of the swords
            yield return W(2.6f);
            cinema?.CloseUp(Pose("pose_help_up"), AbyssCinemaOverlay.Side.Center, 600f, true, 3.5f);   // Kael helping her up
            yield return W(3.0f);
            cinema?.CloseUp(Plate("kael_reach_light"), AbyssCinemaOverlay.Side.Center, 420f, true, 2.5f);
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

        // ------------------------------------------------------------------ «El ciclo continúa»
        private IEnumerator KaelEnding()
        {
            var cero = director.Cero;
            var kael = director.Kael;
            var ceroAnim = cero.GetComponent<CutoutAnimator2D>();
            var kaelAnim = kael.GetComponent<CutoutAnimator2D>();
            Vector2 c = cero.transform.position;
            kael.TryWarpTo(new Vector2(c.x - 2.0f, duel.FloorY + .1f));
            kael.FaceDirection(1);
            cero.FaceDirection(-1);
            Frame(new Vector2(c.x - 1f, duel.FloorY + 2f), 5.2f);
            ceroAnim?.Hold("kneel", .2f);

            // FK-01 · the automatic blow of the mandate, stopped at the edge of consciousness
            Mark("FK-01");
            yield return W(.8f);
            kaelAnim?.Hold("sword_raise", .1f);
            var injection = KaelInjection2D.Ensure(kael);
            injection?.Surge();
            yield return W(1.1f);
            kaelAnim?.Release(.4f);
            BossAudio2D.Play(BossCue2D.GuardRing);
            yield return Say(("Cero", "No me arrepiento de haberte conocido."), ("Kael", "Ni yo."));

            // FK-02 · the impossible promise: the hand of the Act I, and Cero comes apart into green light
            Mark("FK-02");
            kael.TryWarpTo(new Vector2(c.x - 1.3f, duel.FloorY + .1f));
            kaelAnim?.Hold("offer_hand", .3f);
            BossAudio2D.Play(BossCue2D.FriendshipPhrase);
            yield return W(1.4f);
            yield return Say(("Cero", "¿Cuidarás de ellos?"), ("Kael", "Mientras me quede fuerza."), ("Cero", "Entonces... supongo que no estaré tan lejos."));
            yield return Dissolve(cero, 3.4f);
            kaelAnim?.Release(.4f);

            // FK-03 · a decision of his own: the injected energy seals the central vessels
            Mark("FK-03");
            injection?.Calm();
            yield return W(1.2f);
            yield return Say(("Kael", "Esta decisión... sí es mía."));
            Vector2 heart = new Vector2((duel.MinX + duel.MaxX) * .5f, duel.FloorY);
            screen?.Begin();
            screen?.Veil(1f, .8f);
            yield return W(.9f);
            kael.TryWarpTo(heart + Vector2.up * .1f);
            kael.FaceDirection(1);
            Frame(heart + new Vector2(0f, 3.5f), 7.2f, .6f);
            screen?.Veil(0f, .8f);
            yield return W(.9f);
            kaelAnim?.Play("containment_impact", .05f);
            BossAudio2D.Play(BossCue2D.Burst);
            BossCamera2D.Shake(.22f, 1.2f);
            for (int i = 0; i < 4; i++)
            {
                BossVfx2D.Ring(heart + Vector2.up * (1f + i * 1.2f), Cyan, 4f + i * 3f, 1.2f, false);
                yield return W(.35f);
            }
            screen?.Veil(1f, .5f, true);
            yield return W(.7f);
            screen?.Veil(1f, 0f);
            Hide(kael);
            yield return W(1.4f);

            // FK-04 · the organism goes on — without pretending every loss was undone
            Mark("FK-04");
            if (screen != null)
            {
                screen.Plate(AbyssEndingScreen.PlateFrom("World/Layers/distant_heart"), new Color(1f, .82f, .82f), "El núcleo vuelve a latir a un ritmo estable.");
                yield return W(4.4f);
                screen.Plate(AbyssEndingScreen.PlateFrom("World/Layers/far_organs"), new Color(.95f, .85f, .85f), "Los corredores del Mar Carmesí, del Bosque y de la Ciudad se iluminan, débilmente.");
                yield return W(4.6f);
                screen.Plate(AbyssEndingScreen.PlateFrom("Npcs/Village/far_terraces"), new Color(1f, .95f, .88f), "En la Aldea del Flujo, algo podría volver a crecer.");
                yield return W(4.6f);
                // FK-05 · the cycle goes on
                Mark("FK-05");
                screen.Plate(AbyssEndingScreen.LaboratoryPlate(), Color.white, "Lejos, alguien examina los datos de un nuevo experimento.");
                yield return W(5.4f);
                screen.SetCaption(null);
                screen.Title("FINAL — EL CICLO CONTINÚA", "El organismo sobrevive. Los experimentos también.");
                yield return W(3.0f);
            }
            else Mark("FK-05");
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
