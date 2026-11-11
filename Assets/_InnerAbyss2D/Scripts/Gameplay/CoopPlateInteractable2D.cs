using InnerAbyss2D.Characters;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    public sealed class CoopPlateInteractable2D : MonoBehaviour, IInteractable2D
    {
        public CoopBarrierPuzzle2D Puzzle;
        public bool CanInteract => Puzzle != null && Puzzle.CanAskHold;
        public string Prompt
        {
            get
            {
                var d = GameplayDirector2D.Instance;
                string name = d != null && d.Companion == d.Kael ? "Kael" : "Cero";
                return $"Pedir a {name} que sostenga la placa";
            }
        }
        public void Interact(CharacterMotor2D actor) => Puzzle.AskCompanionToHold();
    }
}
