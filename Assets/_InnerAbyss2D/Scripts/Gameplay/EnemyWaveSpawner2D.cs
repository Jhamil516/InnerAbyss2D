using System;
using InnerAbyss2D.Characters;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    [Serializable]
    public sealed class EnemyWaveDefinition2D
    {
        [Min(0f)] public float triggerX;
        public EnemyWaveSpawn2D[] spawns;
        [NonSerialized] public bool hasSpawned;
    }

    [Serializable]
    public sealed class EnemyWaveSpawn2D
    {
        public GameObject enemyPrefab;
        public Vector2 firstPosition;
        [Min(1)] public int count = 1;
        [Min(.1f)] public float horizontalSpacing = 1.25f;
        public bool spawnLeftToRight = true;
    }

    [DisallowMultipleComponent]
    public sealed class EnemyWaveSpawner2D : MonoBehaviour
    {
        [SerializeField] private CharacterSwitcher2D switcher;
        [SerializeField] private EnemyWaveDefinition2D[] waves;
        [SerializeField] private bool showWaveMessages = true;

        private void Awake()
        {
            if (switcher == null) switcher = FindAnyObjectByType<CharacterSwitcher2D>();
        }

        private void Update()
        {
            if (switcher == null || switcher.ActiveCharacter == null || waves == null) return;
            float playerX = switcher.ActiveCharacter.transform.position.x;
            foreach (var wave in waves)
            {
                if (wave == null || wave.hasSpawned || playerX < wave.triggerX) continue;
                wave.hasSpawned = true;
                Spawn(wave);
            }
        }

        /// <summary>
        /// Marks waves whose trigger lies well behind a position as already spawned. Used when a save
        /// is loaded further into the level so earlier waves do not all spawn at once.
        /// </summary>
        public void SkipWavesBehind(float x, float margin = 6f)
        {
            if (waves == null) return;
            foreach (var wave in waves)
                if (wave != null && wave.triggerX < x - margin) wave.hasSpawned = true;
        }

        private void Spawn(EnemyWaveDefinition2D wave)
        {
            int spawnedCount = 0;
            if (wave.spawns != null)
            {
                foreach (var group in wave.spawns)
                {
                    if (group == null || group.enemyPrefab == null) continue;
                    for (int i = 0; i < Mathf.Max(1, group.count); i++)
                    {
                        float direction = group.spawnLeftToRight ? 1f : -1f;
                        Vector2 position = group.firstPosition + Vector2.right * direction * group.horizontalSpacing * i;
                        Instantiate(group.enemyPrefab, position, Quaternion.identity);
                        spawnedCount++;
                    }
                }
            }
            if (showWaveMessages && spawnedCount > 0)
            {
                var hud = FindAnyObjectByType<Act1Hud2D>();
                hud?.ShowMessage($"SEÑAL INMUNE DETECTADA · {spawnedCount} ENEMIGOS", 2.6f);
            }
        }
    }
}
