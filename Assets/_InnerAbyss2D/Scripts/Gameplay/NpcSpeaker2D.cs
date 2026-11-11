using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Talkable community member (E). Provisional visual: a generated cell-being sprite tinted per NPC.
    /// After the first conversation it repeats a short idle line.
    /// </summary>
    public sealed class NpcSpeaker2D : MonoBehaviour, IInteractable2D
    {
        public string NpcName { get; private set; }
        private DialogueLine2D[] lines;
        private string repeatLine;
        private string flagId;
        private SpriteRenderer visual;
        private float phase;

        public bool CanInteract => GameplayDirector2D.Instance != null && !GameplayDirector2D.Instance.IsLocked;
        public string Prompt => $"Hablar · {NpcName}";

        public static NpcSpeaker2D Create(string id, string npcName, Vector2 position, Color tint, DialogueLine2D[] lines, string repeatLine)
        {
            var go = new GameObject($"NPC - {npcName}");
            go.transform.position = position;
            var npc = go.AddComponent<NpcSpeaker2D>();
            npc.NpcName = npcName;
            npc.lines = lines;
            npc.repeatLine = repeatLine;
            npc.flagId = id;
            npc.visual = WorldArt2D.CreateSprite("npc_cell", go.transform, new Vector3(0f, .55f, .1f), 1.1f, tint, 4);
            npc.phase = Random.Range(0f, 6f);
            WorldPickup2D.AddGlow(go, tint, 1.4f, .5f);
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.2f, 1.6f);
            trigger.offset = new Vector2(0f, .6f);
            return npc;
        }

        private void Update()
        {
            if (visual == null) return;
            float s = 1f + .04f * Mathf.Sin(Time.time * 2.4f + phase);
            visual.transform.localScale = new Vector3(Mathf.Abs(visual.transform.localScale.y) * s, visual.transform.localScale.y, 1f);
        }

        public void Interact(CharacterMotor2D actor)
        {
            var director = GameplayDirector2D.Instance;
            if (director == null) return;
            if (GameSession.HasFlag(flagId) && !string.IsNullOrEmpty(repeatLine))
            {
                director.PlayDialogue(new[] { new DialogueLine2D { speaker = NpcName, text = repeatLine } });
                return;
            }
            director.PlayDialogue(lines, () => GameSession.SetFlag(flagId));
        }
    }
}
