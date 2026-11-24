using System.Collections.Generic;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Acto IV: something to examine (E) that plays a short conversation — the engraving of the sister blades (IV-03), the
    /// echoes of the Aldea, the Bosque and the enfermería in the Cámara de los Ecos (IV-05…IV-07). Never a pickup and never a
    /// resource. Its lines may hold sections chosen by the decision of the Act II (D1): a line whose speaker is
    /// "#regenerate", "#contain" or "#neutral" starts that section; lines before any section are always said. A save with
    /// no D1 hears the neutral section (nothing of its history is invented). The flag (id) is set the first time it is heard;
    /// it can be examined again.
    /// </summary>
    public sealed class EchoInteractable2D : MonoBehaviour, IInteractable2D
    {
        private string flag, label;
        private DialogueLine2D[] lines;
        private SpriteRenderer art;
        private UnityEngine.Rendering.Universal.Light2D glow;
        private float phase;

        public string Flag => flag;
        public bool CanInteract => GameplayDirector2D.Instance != null && !GameplayDirector2D.Instance.IsLocked;
        public string Prompt => (GameSession.HasFlag(flag) ? "Recordar · " : "Examinar · ") + label;

        public static EchoInteractable2D Create(string id, string label, Vector2 groundPoint, DialogueLine2D[] lines, string style, float height)
        {
            var go = new GameObject($"Echo [{id}]");
            go.transform.position = groundPoint;
            var e = go.AddComponent<EchoInteractable2D>();
            e.flag = id; e.label = string.IsNullOrEmpty(label) ? "eco" : label; e.lines = lines;
            e.phase = Mathf.Abs(groundPoint.x * .37f) % 6.28f;
            if (VillagePiece2D.Exists(style))
            {
                var tex = Resources.Load<Texture2D>("Npcs/Village/" + style);
                float h = height > 0f ? height : 1.6f;
                e.art = NpcArt2D.Part("Village/" + style, go.transform, new Vector2(.5f, 0f), Vector2.zero, tex.height / h, 1f, -3);
            }
            e.glow = WorldPickup2D.AddGlow(go, new Color(.55f, 1f, .92f), 2.6f, .7f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(2.2f, 2.4f);
            box.offset = new Vector2(0f, 1.1f);
            return e;
        }

        private void Update()
        {
            if (glow == null) return;
            bool heard = GameSession.HasFlag(flag);
            float pulse = .5f + .5f * Mathf.Sin(Time.time * 1.6f + phase);
            glow.intensity = heard ? .25f + .1f * pulse : .55f + .35f * pulse;   // unheard echoes call softly
        }

        /// <summary>The lines this save hears (prelude + the section of its D1, or the neutral one).</summary>
        public DialogueLine2D[] LinesForThisSave()
        {
            string section = GameSession.HasFlag(MembraneChoice2D.RegenerateFlag) ? "#regenerate"
                           : GameSession.HasFlag(MembraneChoice2D.ContainFlag) ? "#contain" : "#neutral";
            var result = new List<DialogueLine2D>();
            string current = null;
            if (lines == null) return result.ToArray();
            foreach (var l in lines)
            {
                if (l == null) continue;
                if (!string.IsNullOrEmpty(l.speaker) && l.speaker.StartsWith("#")) { current = l.speaker; continue; }
                if (current == null || current == section) result.Add(l);
            }
            return result.ToArray();
        }

        public void Interact(CharacterMotor2D actor)
        {
            var d = GameplayDirector2D.Instance;
            if (d == null || d.IsLocked) return;
            var said = LinesForThisSave();
            if (said.Length == 0) { GameSession.SetFlag(flag); return; }
            d.PlayDialogue(said, () => GameSession.SetFlag(flag));
        }
    }
}
