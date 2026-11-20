using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>Creates fully configured enemies from code (layout-placed encounters).</summary>
    public static class EnemyFactory2D
    {
        public static WaveEnemy2D Spawn(WaveEnemyKind2D kind, Vector2 position, float zoneRadius, int maxHealth)
        {
            var go = new GameObject($"Enemy - {kind}");
            go.transform.position = position;
            var body = go.AddComponent<Rigidbody2D>();
            body.freezeRotation = true;
            var capsule = go.AddComponent<CapsuleCollider2D>();
            switch (kind)
            {
                case WaveEnemyKind2D.ImmuneSentinel:
                    capsule.size = new Vector2(.85f, 1.45f); capsule.offset = new Vector2(0f, .72f); break;
                case WaveEnemyKind2D.FloatingParasite:
                    capsule.size = new Vector2(.85f, .85f); capsule.offset = new Vector2(0f, .7f); break;
                case WaveEnemyKind2D.MacrophageTracker:   // ground hunter (GDD v4.0)
                    capsule.size = new Vector2(1.15f, 1.25f); capsule.offset = new Vector2(0f, .625f); break;
                case WaveEnemyKind2D.SporeWisp:           // rooted fungal turret
                    capsule.size = new Vector2(1.1f, 1.45f); capsule.offset = new Vector2(0f, .725f); break;
                default:
                    capsule.size = new Vector2(.9f, 1.15f); capsule.offset = new Vector2(0f, .57f); break;
            }
            var health = go.AddComponent<CombatHealth2D>();
            health.Configure(CombatTeam2D.Hostile, Mathf.Max(1, maxHealth));
            var enemy = go.AddComponent<WaveEnemy2D>();
            enemy.Configure(kind, zoneRadius, null);
            go.AddComponent<WorldHealthBar2D>();
            return enemy;
        }

        public static bool TryParse(string name, out WaveEnemyKind2D kind)
        {
            switch (name)
            {
                case "fragment": kind = WaveEnemyKind2D.CorruptedFragment; return true;
                case "macrophage": kind = WaveEnemyKind2D.MacrophageTracker; return true;
                case "spore": kind = WaveEnemyKind2D.SporeWisp; return true;
                case "immune": kind = WaveEnemyKind2D.ImmuneSentinel; return true;
                case "parasite": kind = WaveEnemyKind2D.FloatingParasite; return true;
                default: kind = default; return false;
            }
        }
    }
}
