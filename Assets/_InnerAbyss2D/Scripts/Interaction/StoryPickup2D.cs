using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// A story object picked up once (entry type "story"): sets its id as a flag and shows a short
    /// message. Used by optional errands such as Luma's lumen flower. Its look can be any illustrated
    /// piece (style = file under Resources/Npcs/Village), with the usual floating glow of pickups.
    /// </summary>
    public sealed class StoryPickup2D : WorldPickup2D
    {
        private string message;

        public static StoryPickup2D Create(string id, Vector2 position, string message, string style)
        {
            if (GameSession.IsCollected(id) || GameSession.HasFlag(id)) return null;
            var go = new GameObject($"Story pickup [{id}]");
            go.transform.position = position;
            var pickup = go.AddComponent<StoryPickup2D>();
            pickup.message = message;
            pickup.SetupVisual(id, "shard", .8f, new Color(.6f, 1f, .92f), 2.1f);
            if (VillagePiece2D.Exists(style))
            {
                var tex = Resources.Load<Texture2D>("Npcs/Village/" + style);
                pickup.Visual.sprite = NpcArt2D.Get("Village/" + style, new Vector2(.5f, .5f), tex.height / .95f);
                pickup.Visual.transform.localScale = Vector3.one;
            }
            return pickup;
        }

        protected override void OnCollected(CharacterMotor2D motor, GameplayDirector2D director)
        {
            GameSession.SetFlag(PersistentId);
            if (!string.IsNullOrEmpty(message)) director?.ShowMessage(message, 3.5f);
        }
    }
}
