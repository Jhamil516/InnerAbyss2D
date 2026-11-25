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

        private IEnumerator Run()
        {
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

        // ------------------------------------------------------------------ «La creación»
        private IEnumerator CeroEnding()
        {
            var cero = director.Cero;
            var kael = director.Kael;
            var ceroAnim = cero.GetComponent<CutoutAnimator2D>();
            var kaelAnim = kael.GetComponent<CutoutAnimator2D>();
            Vector2 k = kael.transform.position;
            cero.TryWarpTo(new Vector2(k.x - 2.2f, duel.FloorY + .1f));
            cero.FaceDirection(1);
            kael.FaceDirection(-1);
            Frame(new Vector2(k.x - 1.1f, duel.FloorY + 2f), 5.2f);
            kaelAnim?.Hold("kneel", .2f);

            // FC-01 · Kael's arm still tries to raise the sword; Cero turns it aside
            Mark("FC-01");
            yield return W(.8f);
            kaelAnim?.Hold("sword_raise", .12f);
            KaelInjection2D.Ensure(kael)?.Surge();
            yield return W(.6f);
            ceroAnim?.Play("attack_fwd", .05f);
            BossAudio2D.Play(BossCue2D.Parry);
            BossVfx2D.Sparks(k + new Vector2(-.6f, 1.5f), Color.white, 10);
            yield return W(.3f);
            kaelAnim?.Hold("kneel", .15f);
            yield return Say(("Cero", "Basta, Kael. Ya terminó."), ("Kael", "Si pudiera... detener mi mano..."), ("Cero", "Lo siento."));

            // FC-02 · the hand of the Act I, in mirror — and he can no longer take it
            Mark("FC-02");
            cero.TryWarpTo(new Vector2(k.x - 1.3f, duel.FloorY + .1f));
            ceroAnim?.Hold("offer_hand", .3f);
            BossAudio2D.Play(BossCue2D.FriendshipPhrase);
            yield return W(2.0f);
            kaelAnim?.Hold("sword_raise", .2f);      // the mandate takes the body back
            yield return W(.7f);
            yield return Say(("Kael", "Al menos... esta vez... sé que lo intentaste."), ("Cero", "No quería que fuera así."));
            ceroAnim?.Release(.05f);
            ceroAnim?.Play("attack_fwd", .04f);
            screen?.Begin();
            screen?.Veil(1f, .18f, true);
            BossAudio2D.Play(BossCue2D.Impact);
            yield return W(.5f);
            screen?.Veil(1f, 0f);                     // a brief, sober gesture: the blow happens under the veil
            var swordLying = LeaveSword(kael);
            Hide(kael);
            yield return W(1.6f);
            screen?.Veil(0f, 1.6f);
            yield return W(1.8f);

            // FC-03 · the two swords
            Mark("FC-03");
            ceroAnim?.Release(.2f);
            Vector2 s = swordLying != null ? (Vector2)swordLying.transform.position : k;
            cero.TryWarpTo(new Vector2(s.x - .7f, duel.FloorY + .1f));
            ceroAnim?.Hold("kneel", .3f);
            yield return W(1.0f);
            if (swordLying != null) Destroy(swordLying);
            GiveSecondSword(cero, kael);
            ceroAnim?.Release(.3f);
            yield return W(.8f);
            Frame(new Vector2((duel.MinX + duel.MaxX) * .5f, duel.FloorY + 6f), 8f, 2.4f);   // the worn heart and the way out
            BossVfx2D.Ring(new Vector2((duel.MinX + duel.MaxX) * .5f, duel.FloorY + 4f), Green, 9f, 2.4f, false);
            yield return W(3.0f);

            // FC-04 · the host goes out
            Mark("FC-04");
            if (screen != null)
            {
                screen.Veil(1f, 1.4f);
                yield return W(1.5f);
                screen.Plate(AbyssEndingScreen.PlateFrom("Npcs/Village/act4/bg_3"), new Color(.55f, .5f, .55f), "Los vasos, abandonados.");
                yield return W(4.2f);
                screen.Plate(AbyssEndingScreen.PlateFrom("World/Layers/mid_vessels"), new Color(.6f, 1f, .55f), "La luz verde alcanza los conductos mayores.");
                yield return W(4.2f);
                screen.Plate(AbyssEndingScreen.PlateFrom("World/Layers/distant_heart"), new Color(.75f, 1f, .7f), "Cruza el último límite del organismo.");
                yield return W(4.2f);
                screen.Plate(AbyssEndingScreen.HumanWorldPlate(7), new Color(.8f, 1f, .8f), "Más allá, el mundo de quienes los crearon se apaga.");
                yield return W(4.6f);
                screen.Plate(AbyssEndingScreen.HumanWorldPlate(11), new Color(.55f, .9f, .5f), "Cero: «Quería ser aquello que los salvara.»");
                yield return W(5.0f);
            }

            // FC-05 · Cero alone, both swords; silence and a distant green pulse
            Mark("FC-05");
            Frame((Vector2)cero.transform.position + new Vector2(0f, 1.6f), 4.4f, .8f);
            if (screen != null)
            {
                screen.ClearPlates();
                yield return W(1.2f);
                screen.Veil(0f, 2.4f);
            }
            for (int i = 0; i < 3; i++)
            {
                BossVfx2D.Ring((Vector2)cero.transform.position + Vector2.up, Green, 6f, 2.4f, false);
                yield return W(1.6f);
            }
            screen?.Veil(.82f, 2.0f);
            yield return W(1.6f);
            screen?.Title("FINAL — LA CREACIÓN", "Cero vive, y sabe lo que ha perdido.");
            yield return W(3.0f);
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

        private IEnumerator Dissolve(CharacterMotor2D m, float seconds)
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
                    BossVfx2D.Sparks((Vector2)m.transform.position + new Vector2(Random.Range(-.5f, .5f), Random.Range(.2f, 2f)), Green, 2);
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
