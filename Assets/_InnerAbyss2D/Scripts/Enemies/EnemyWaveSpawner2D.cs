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

        private static readonly RaycastHit2D[] groundHits = new RaycastHit2D[8];

        private static float GroundBelow(Vector2 p, float max)
        {
            int n = Physics2D.RaycastNonAlloc(p, Vector2.down, groundHits, max);
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var c = groundHits[i].collider;
                if (c == null || c.isTrigger || c.gameObject.layer != LevelGeometry2D.GroundLayer || c.GetComponentInParent<CombatHealth2D>() != null) continue;
                best = Mathf.Min(best, groundHits[i].distance);
            }
            return best;
        }

        /// <summary>
        /// Wave positions are authored in the scene; after level rebuilds (carved caves) a point may sit
        /// inside living rock or over a long drop, leaving the enemy stuck or falling across the map.
        /// Returns the nearest valid point: hollow, and for walkers with ground at most 2.5 units below.
        /// </summary>
        public static Vector2 SafeSpawnPoint(Vector2 p, bool flyer)
        {
            bool Valid(Vector2 q)
            {
                for (int k = 0; k < 3; k++) if (CaveTerrain2D.IsRock(q + Vector2.up * (.3f + k * .45f))) return false;
                return flyer || GroundBelow(q + Vector2.up * .1f, 2.6f) < 2.6f;
            }
            if (Valid(p)) return SnapToGround(p, flyer);
            for (float r = .5f; r <= 9f; r += .5f)
                for (int a = 0; a < 16; a++)
                {
                    float ang = a / 16f * Mathf.PI * 2f;
                    var q = p + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
                    if (Valid(q)) return SnapToGround(q, flyer);
                }
            return p;
        }

        private static Vector2 SnapToGround(Vector2 p, bool flyer)
        {
            if (flyer) return p;
            float d = GroundBelow(p + Vector2.up * .1f, 2.6f);
            return d < 2.6f ? new Vector2(p.x, p.y + .1f - d + .05f) : p;
        }

        /// <summary>
        /// No scene wave appears between the approach to the Aldea del Flujo and the end of the Sentinel's arena: the
        /// village is a refuge, and the strip and arena after it belong to the boss. Two Act I waves used to spawn at
        /// its door (x 43–47) and inside what is now the arena (x 68–74).
        /// </summary>
        public const float QuietMinX = 40f, QuietMaxX = 87f;

        public static bool InQuietZone(Vector2 p) => p.x >= QuietMinX && p.x <= QuietMaxX && p.y > -12f;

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
                        if (InQuietZone(position)) continue;
                        bool flyer = group.enemyPrefab.TryGetComponent(out WaveEnemy2D proto) && proto.IsAerial;
                        Instantiate(group.enemyPrefab, SafeSpawnPoint(position, flyer), Quaternion.identity);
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
