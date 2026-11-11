using System;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class Act1ObjectiveController2D : MonoBehaviour
    {
        public bool HasSample { get; private set; }
        public bool EnemyDefeated { get; private set; }
        public bool IsComplete => HasSample && EnemyDefeated;
        public string CurrentObjective => IsComplete ? "Llega a la salida" : !HasSample ? "Encuentra la muestra biológica" : "Derrota al centinela";
        public event Action ProgressChanged;

        public void RegisterSample()
        {
            if (HasSample) return;
            HasSample = true;
            ProgressChanged?.Invoke();
        }

        public void RegisterEnemyDefeated()
        {
            if (EnemyDefeated) return;
            EnemyDefeated = true;
            ProgressChanged?.Invoke();
        }
    }
}
