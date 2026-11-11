using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    public enum CollectibleKind2D { Mutagen, MemoryFragment, HealthCapacity, EnergyCapacity }

    /// <summary>Persistent exploration rewards: Mutagen, Memory Fragments and capacity fragments.</summary>
    public sealed class CollectiblePickup2D : WorldPickup2D
    {
        public CollectibleKind2D Kind { get; private set; }
        public int Amount { get; private set; } = 1;

        public static CollectiblePickup2D Create(CollectibleKind2D kind, string id, Vector2 position, int amount = 1)
        {
            if (GameSession.IsCollected(id)) return null;
            var go = new GameObject($"Pickup - {kind} [{id}]");
            go.transform.position = position;
            var pickup = go.AddComponent<CollectiblePickup2D>();
            pickup.Kind = kind;
            pickup.Amount = Mathf.Max(1, amount);
            switch (kind)
            {
                case CollectibleKind2D.Mutagen:
                    pickup.SetupVisual(id, "pickup_mutagen", .55f, new Color(.4f, 1f, .85f), 1.2f); break;
                case CollectibleKind2D.MemoryFragment:
                    pickup.SetupVisual(id, "pickup_memory", .8f, new Color(.6f, .95f, 1f), 1.8f); break;
                case CollectibleKind2D.HealthCapacity:
                    pickup.SetupVisual(id, "pickup_capacity_health", .75f, new Color(1f, .4f, .35f), 1.8f); break;
                default:
                    pickup.SetupVisual(id, "pickup_capacity_energy", .75f, new Color(.4f, .95f, 1f), 1.8f); break;
            }
            return pickup;
        }

        protected override void OnCollected(CharacterMotor2D motor, GameplayDirector2D director)
        {
            switch (Kind)
            {
                case CollectibleKind2D.Mutagen:
                    GameSession.AddMutagen(Amount);
                    break;
                case CollectibleKind2D.MemoryFragment:
                    GameSession.AddMemoryFragment();
                    director.ShowMessage($"Fragmento de Memoria ({GameSession.Data.memoryFragments}). Un Núcleo de Memoria puede revelar el sector.", 3.5f);
                    break;
                case CollectibleKind2D.HealthCapacity:
                    if (GameSession.IncreaseMaxHealth())
                        foreach (var m in new[] { director.Cero, director.Kael }) director.HealthOf(m)?.Heal(1);
                    director.ShowMessage("Fragmento vital: la vida máxima compartida aumenta.", 3f);
                    break;
                case CollectibleKind2D.EnergyCapacity:
                    GameSession.IncreaseMaxEnergy();
                    director.ShowMessage("Fragmento de energía: la energía máxima aumenta.", 3f);
                    break;
            }
        }
    }
}
