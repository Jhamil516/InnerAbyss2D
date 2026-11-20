using System.Collections;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// D04 · Membrana de la Elección (guion Acto II, escena 20). After the Madre de las Esporas falls, the torn membrane
    /// waits between two altars: green (Regenerar, Cero) and cyan (Contener, Kael). The conversation plays once and the
    /// game saves before the choice; the choice needs a confirming second interaction, happens once, is saved at once
    /// and changes the membrane for good (it does not decide the ending of Act IV). Then Act II is complete and the
    /// conduits towards the Ciudad de Carne open.
    /// </summary>
    public sealed class MembraneChoice2D : MonoBehaviour
    {
        public const string BossFlag = "act2.boss.spore_mother";
        public const string IntroFlag = "act2.dialogue.choice";
        public const string RegenerateFlag = "act2.choice.regenerate";
        public const string ContainFlag = "act2.choice.contain";
        public const string RegeneratedMembraneFlag = "act2.regenerated_membrane";
        public const string ContainedMembraneFlag = "act2.contained_membrane";
        public const string CompleteFlag = "act2.complete";
        public const string Act3AccessFlag = "act3.access";

        public static MembraneChoice2D Instance { get; private set; }
        public static bool Chosen => GameSession.HasFlag(RegenerateFlag) || GameSession.HasFlag(ContainFlag);
        public bool CanChoose => !busy && !Chosen && GameSession.HasFlag(BossFlag) && GameSession.HasFlag(IntroFlag);
        public bool Busy => busy;
        public ChoiceAltar2D RegenerateAltar { get; private set; }
        public ChoiceAltar2D ContainAltar { get; private set; }

        private SpriteRenderer membrane, seal, vein;
        private bool busy, introPlaying;
        private float pulse;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        public static MembraneChoice2D Create(Vector2 floorCenter)
        {
            var go = new GameObject("Membrana de la Elección");
            go.transform.position = floorCenter;
            var c = go.AddComponent<MembraneChoice2D>();
            Instance = c;
            c.membrane = Piece("hang_membrane_b", go.transform, new Vector2(0f, 4.6f), 4.4f, -4, new Vector2(.5f, .98f));
            c.seal = WorldArt2D.CreateSprite("glow_soft", go.transform, new Vector3(0f, 2.6f, 0f), 4.6f, new Color(.45f, 1f, 1f, 0f), -3);
            c.vein = Piece("flora_leaf", go.transform, new Vector2(.15f, .05f), .9f, -2, new Vector2(.5f, .02f));
            c.RegenerateAltar = ChoiceAltar2D.Create(c, true, floorCenter + new Vector2(-2.8f, 0f));
            c.ContainAltar = ChoiceAltar2D.Create(c, false, floorCenter + new Vector2(2.8f, 0f));
            var area = go.AddComponent<BoxCollider2D>();
            area.isTrigger = true;
            area.size = new Vector2(9f, 4f);
            area.offset = new Vector2(0f, 2f);
            c.ApplyState(true);
            return c;
        }

        private static SpriteRenderer Piece(string style, Transform parent, Vector2 local, float h, int order, Vector2 pivot)
        {
            var go = new GameObject(style);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var r = go.AddComponent<SpriteRenderer>();
            var tex = Resources.Load<Texture2D>("Npcs/Village/act2/" + style);
            r.sprite = tex != null ? NpcArt2D.Get("Village/act2/" + style, pivot, tex.height / h) : WorldArt2D.Get("glow_soft");
            r.sortingOrder = order;
            return r;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (introPlaying || GameSession.HasFlag(IntroFlag) || !GameSession.HasFlag(BossFlag)) return;
            var director = GameplayDirector2D.Instance;
            if (director == null || director.IsDeathSequence || director.IsLocked || !director.IsActiveProtagonist(other)) return;
            introPlaying = true;
            director.PlayDialogue(new[]
            {
                L("Cero", "Puedo devolverle su forma. Lo he sentido antes."),
                L("Kael", "Tal vez. Pero no sabemos qué provoca después."),
                L("Cero", "Si no hacemos nada, seguirá herida."),
                L("Kael", "Podemos contener el daño sin arriesgar el resto.")
            }, () =>
            {
                GameSession.SetFlag(IntroFlag);
                GameSession.Save(IntroFlag);   // pre-decision save
                introPlaying = false;
                director.ShowMessage("Altar verde: Cero regenera la membrana. Altar cian: Kael la contiene. La elección es definitiva.", 5.5f);
            });
        }

        /// <summary>Makes the choice (once). Tests call it directly; players go through the altars.</summary>
        public bool Choose(bool regenerate)
        {
            if (!CanChoose) return false;
            busy = true;
            GameSession.SetFlag(regenerate ? RegenerateFlag : ContainFlag);
            GameSession.SetFlag(regenerate ? RegeneratedMembraneFlag : ContainedMembraneFlag);
            GameSession.Save(regenerate ? RegenerateFlag : ContainFlag);
            StartCoroutine(Resolve(regenerate));
            return true;
        }

        private IEnumerator Resolve(bool regenerate)
        {
            var director = GameplayDirector2D.Instance;
            var actor = director != null ? (regenerate ? director.Cero : director.Kael) : null;
            if (actor != null)
            {
                WorldArt2D.Flash(regenerate ? "ring_green" : "ring_cyan", actor.transform.position + Vector3.up * 1f,
                    regenerate ? new Color(.6f, 1f, .7f, 1f) : new Color(.55f, 1f, 1f, 1f), 3f, .6f);
            }
            WorldArt2D.Flash(regenerate ? "ring_green" : "ring_cyan", transform.position + Vector3.up * 2.6f,
                regenerate ? new Color(.7f, 1f, .75f, 1f) : new Color(.6f, 1f, 1f, 1f), 6f, 1.2f);
            BossAudio2D.Play(BossCue2D.Chime);
            for (float t = 0f; t < 2.2f; t += Time.deltaTime)
            {
                ApplyState(false, t / 2.2f, regenerate);
                yield return null;
            }
            ApplyState(true);
            var lines = regenerate
                ? new[] { L("Cero", "Está viva otra vez."), L("Kael", "Espero que permanezca así.") }
                : new[] { L("Kael", "Resistirá mientras encontremos una solución."), L("Cero", "Quisiera haber hecho algo más.") };
            var exit = new[]
            {
                L("Cero", "¿Crees que podremos arreglarlo todo?"), L("Kael", "No lo sé."),
                L("Cero", "Pero lo intentaremos."), L("Kael", "Juntos.")
            };
            bool done = false;
            if (director != null) director.PlayDialogue(lines, () => done = true); else done = true;
            while (!done) yield return null;
            done = false;
            if (director != null) director.PlayDialogue(exit, () => done = true); else done = true;
            while (!done) yield return null;
            GameSession.SetFlag(CompleteFlag);
            GameSession.SetFlag(Act3AccessFlag);
            GameSession.Save(CompleteFlag);
            director?.ShowMessage("ACTO II · BOSQUE RESPIRANTE — LA INFECCIÓN. Los conductos hacia la Ciudad de Carne se abren al este.", 5f);
            busy = false;
        }

        private void ApplyState(bool settled, float u = 1f, bool regenerate = false)
        {
            bool regen = settled ? GameSession.HasFlag(RegenerateFlag) : regenerate;
            bool contain = settled ? GameSession.HasFlag(ContainFlag) : !regenerate;
            if (settled && !regen && !contain) u = 0f;
            var torn = new Color(.86f, .74f, .82f, .95f);
            var alive = new Color(1f, .78f, .96f, 1f);
            var stable = new Color(.74f, .78f, .9f, 1f);
            var target = regen ? alive : contain ? stable : torn;
            membrane.color = Color.Lerp(torn, target, u);
            float swell = regen ? Mathf.Lerp(.9f, 1.06f, u) : Mathf.Lerp(.9f, .96f, contain ? u : 0f);
            membrane.transform.localScale = new Vector3(swell, swell, 1f);
            seal.color = new Color(.45f, 1f, 1f, contain ? .45f * u : 0f);
            // a thin green vein survives in either outcome (guion: «pequeña vena verde que queda»)
            vein.color = new Color(.6f, 1f, .55f, regen ? .9f * u : contain ? .35f * u : 0f);
        }

        private void Update()
        {
            if (membrane == null) return;
            pulse += Time.deltaTime;
            float b = 1f + .015f * Mathf.Sin(pulse * (Chosen ? 1.2f : 2.4f));
            var s = membrane.transform.localScale;
            membrane.transform.localScale = new Vector3(s.x, Mathf.Abs(s.x) * b, 1f);
        }

        private static DialogueLine2D L(string speaker, string text) => new DialogueLine2D { speaker = speaker, text = text };
    }

    /// <summary>One of the two altars of the choice. A second interaction within a few seconds confirms.</summary>
    public sealed class ChoiceAltar2D : MonoBehaviour, IInteractable2D
    {
        public bool Regenerate { get; private set; }
        private MembraneChoice2D owner;
        private float confirmUntil;
        private SpriteRenderer beam;

        public static ChoiceAltar2D Create(MembraneChoice2D owner, bool regenerate, Vector2 floorPoint)
        {
            var go = new GameObject(regenerate ? "Altar · Regenerar (Cero)" : "Altar · Contener (Kael)");
            go.transform.SetParent(owner.transform, true);
            go.transform.position = floorPoint;
            var a = go.AddComponent<ChoiceAltar2D>();
            a.owner = owner;
            a.Regenerate = regenerate;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.4f, 2.2f);
            col.offset = new Vector2(0f, 1.1f);
            var tint = regenerate ? new Color(.55f, 1f, .6f, .85f) : new Color(.45f, .95f, 1f, .85f);
            a.beam = WorldArt2D.CreateSprite("glow_soft", go.transform, new Vector3(0f, 1.2f, 0f), 2.6f, tint, -1);
            var style = regenerate ? "flora_leaf" : "flora_crystal";
            var tex = Resources.Load<Texture2D>("Npcs/Village/act2/" + style);
            if (tex != null)
            {
                var p = new GameObject("Altar flora");
                p.transform.SetParent(go.transform, false);
                var r = p.AddComponent<SpriteRenderer>();
                r.sprite = NpcArt2D.Get("Village/act2/" + style, new Vector2(.5f, .02f), tex.height / 1.4f);
                r.color = regenerate ? new Color(.8f, 1f, .8f, 1f) : new Color(.75f, .95f, 1f, 1f);
                r.sortingOrder = 2;
            }
            WorldPickup2D.AddGlow(go, tint, 3.2f, .8f);
            return a;
        }

        public bool CanInteract => owner != null && owner.CanChoose;
        public string Prompt => Time.time < confirmUntil ? "Confirmar" : Regenerate ? "Regenerar la membrana (Cero)" : "Contener la membrana (Kael)";

        public void Interact(CharacterMotor2D actor)
        {
            if (!CanInteract) return;
            var director = GameplayDirector2D.Instance;
            if (Time.time > confirmUntil)
            {
                confirmUntil = Time.time + 4f;
                director?.ShowMessage(Regenerate
                    ? "Regenerar: Cero devolverá su forma a la membrana. Vuelve a interactuar para confirmar."
                    : "Contener: Kael sellará el daño con una barrera. Vuelve a interactuar para confirmar.", 4f);
                return;
            }
            confirmUntil = 0f;
            owner.Choose(Regenerate);
        }

        private void Update()
        {
            if (beam == null) return;
            var c = beam.color;
            bool available = owner != null && owner.CanChoose;
            c.a = available ? .55f + .3f * Mathf.Sin(Time.time * (Time.time < confirmUntil ? 9f : 2.2f)) : .2f;
            beam.color = c;
        }
    }
}
