using InnerAbyss2D.Characters;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Sanctuary: E restores both protagonists and energy, writes the save slot, becomes the
    /// persistent respawn and opens the Mutagen trees (purchases only allowed here).
    /// </summary>
    public sealed class Sanctuary2D : MonoBehaviour, IInteractable2D
    {
        public string Id { get; private set; }
        public string DisplayName { get; private set; }

        public bool CanInteract => GameplayDirector2D.Instance != null && !GameplayDirector2D.Instance.IsDeathSequence;
        public string Prompt => $"Descansar · {DisplayName}";

        public static Sanctuary2D Create(string id, string displayName, Vector2 position, string style = null)
        {
            var go = new GameObject($"Sanctuary [{id}]");
            go.transform.position = position;
            var sanctuary = go.AddComponent<Sanctuary2D>();
            sanctuary.Id = id;
            sanctuary.DisplayName = string.IsNullOrEmpty(displayName) ? "Santuario" : displayName;
            if (VillagePiece2D.Exists(style))
            {
                // the village's own petal shrine (illustrated), standing on the floor
                var tex = Resources.Load<Texture2D>("Npcs/Village/" + style);
                NpcArt2D.Part("Village/" + style, go.transform, new Vector2(.5f, 0f), new Vector2(0f, -.08f), tex.height / 2.9f, 1f, -6);
                WorldPickup2D.AddGlow(go, new Color(.75f, .6f, 1f), 3.6f, .9f);
            }
            else
            {
                WorldArt2D.CreateSprite("sanctuary", go.transform, new Vector3(0f, .95f, .2f), 2.1f, Color.white, 3);
                WorldPickup2D.AddGlow(go, new Color(.45f, .95f, 1f), 3.2f, 1.1f);
            }
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(2f, 2.4f);
            trigger.offset = new Vector2(0f, .9f);
            return sanctuary;
        }

        public void Interact(CharacterMotor2D actor)
        {
            var director = GameplayDirector2D.Instance;
            if (director == null) return;
            WorldArt2D.Flash("ring_cyan", transform.position + Vector3.up, new Color(.8f, 1f, 1f), 3.2f, .5f);
            director.RestAtSanctuary(Id, (Vector2)transform.position + Vector2.up * .1f, DisplayName, true, true);
        }
    }
}
