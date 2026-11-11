using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Memory Core: spends Memory Fragments to reveal the outline of a larger map sector. It does
    /// not reveal secrets or puzzle solutions — only the sector silhouette.
    /// </summary>
    public sealed class MemoryCore2D : MonoBehaviour, IInteractable2D
    {
        public string Id { get; private set; }
        public string SectorName { get; private set; }
        public int Cost { get; private set; } = BalanceConfig.MemoryCoreFragmentCost;
        private SpriteRenderer visual;

        public bool IsActivated => GameSession.HasSession && GameSession.Data.memoryCores.Contains(Id);
        public bool CanInteract => !IsActivated;
        public string Prompt => $"Núcleo de Memoria · {Cost} fragmentos";

        public static MemoryCore2D Create(string id, string sectorName, Vector2 position, int cost)
        {
            var go = new GameObject($"Memory Core [{id}]");
            go.transform.position = position;
            var core = go.AddComponent<MemoryCore2D>();
            core.Id = id;
            core.SectorName = sectorName;
            core.Cost = cost > 0 ? cost : BalanceConfig.MemoryCoreFragmentCost;
            core.visual = WorldArt2D.CreateSprite("memory_core", go.transform, new Vector3(0f, 1f, .1f), 1.5f, Color.white, 4);
            WorldPickup2D.AddGlow(go, new Color(.65f, .95f, 1f), 2.4f, .9f);
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.6f, 2.2f);
            trigger.offset = new Vector2(0f, .9f);
            core.Refresh();
            return core;
        }

        private void Update()
        {
            if (visual != null) visual.transform.Rotate(0f, 0f, (IsActivated ? 25f : 8f) * Time.deltaTime);
        }

        private void Refresh()
        {
            if (visual != null) visual.color = IsActivated ? Color.white : new Color(.7f, .7f, .75f, .8f);
        }

        public void Interact(CharacterMotor2D actor)
        {
            var director = GameplayDirector2D.Instance;
            if (director == null || IsActivated) return;
            if (!GameSession.TryActivateMemoryCore(Id, Cost))
            {
                director.ShowMessage($"El núcleo necesita {Cost} Fragmentos de Memoria (tienes {GameSession.Data.memoryFragments}).", 3f);
                return;
            }
            Refresh();
            WorldArt2D.Flash("ring_cyan", transform.position + Vector3.up, Color.white, 4f, .6f);
            director.ShowMessage($"El contorno de «{SectorName}» se revela en el mapa (M).", 3.5f);
        }
    }
}
