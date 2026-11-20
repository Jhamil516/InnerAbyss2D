using InnerAbyss2D.Characters;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    public sealed class CoopValveInteractable2D : MonoBehaviour, IInteractable2D
    {
        public CoopBarrierPuzzle2D Puzzle;
        public bool CanInteract => Puzzle != null && !Puzzle.Stabilized;
        public string Prompt => "Estabilizar la barrera";
        public void Interact(CharacterMotor2D actor) => Puzzle.Stabilize();
    }
}
