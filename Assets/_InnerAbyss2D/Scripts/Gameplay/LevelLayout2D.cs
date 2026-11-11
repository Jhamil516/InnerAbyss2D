using System;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    [Serializable]
    public sealed class LayoutEntry2D
    {
        public string type;    // sanctuary | checkpoint | mutagen | memory | capacity_health | capacity_energy | node_health | node_energy | memory_core | npc | blocked
        public string id;
        public string label;
        public float x;
        public float y;
        public int amount = 1;
        public string color;   // npc tint as hex
        public string repeat;  // npc idle line
        public DialogueLine2D[] lines;
    }

    [Serializable]
    public sealed class LayoutArea2D
    {
        public string id;
        public string name;
        public float minX;
        public float maxX;
        public string color;   // map / backdrop tint of the region
    }

    [Serializable]
    public sealed class LayoutRoom2D
    {
        public string id;
        public string name;
        public string area;
        public float x0, x1, y0, y1;
        public Rect Rect => Rect.MinMaxRect(Mathf.Min(x0, x1), Mathf.Min(y0, y1), Mathf.Max(x0, x1), Mathf.Max(y0, y1));
    }

    [Serializable]
    public sealed class LayoutLink2D
    {
        public string a;
        public string b;
    }

    [Serializable]
    public sealed class LayoutSpawn2D
    {
        public float x, y;
        /// <summary>The companion waits at its scene position until this flag is set (first meeting).</summary>
        public string holdCompanionUntil;
    }

    [Serializable]
    public sealed class LayoutSector2D
    {
        public string id;
        public string name;
        public string coreId;
        public float x;
        public float y;
        public float w;
        public float h;
    }

    [Serializable]
    public sealed class LayoutDialogue2D
    {
        public string id;
        public float x;
        public float y;
        public float w = 2f;
        public float h = 4f;
        public string unlockPower;
        public DialogueLine2D[] lines;
    }

    [Serializable]
    public sealed class LayoutBoss2D
    {
        public string objectName;
        public string id;
        public string name;
        public int maxHealth;
        public float arenaMinX;
        public float arenaMaxX;
        public int reward;
        public bool relocate;
        public float x;
        public float y;
    }

    [Serializable]
    public sealed class LayoutEnemy2D
    {
        public string kind;     // fragment | macrophage | spore | immune | parasite
        public float x, y;
        public float zone = 6f; // flying enemies stay inside this radius around their home
        public int health = 5;
    }

    [Serializable]
    public sealed class LayoutCoopPuzzle2D
    {
        public string id;
        public float plateX, plateY;
        public float gateX, gateY, gateHeight = 10f;
        public float valveX, valveY;
    }

    /// <summary>
    /// Data-driven level content loaded from Resources/Levels/&lt;scene&gt;.json and instantiated at
    /// runtime, so content can be iterated without rewriting large scene files. Coordinates are
    /// world units of the scene.
    /// </summary>
    [Serializable]
    public sealed class LevelLayout2D
    {
        public string scene;
        public int act = 1;
        public string regionName;
        public LayoutArea2D[] areas;
        public LayoutSector2D[] sectors;
        public LayoutEntry2D[] entries;
        public LayoutDialogue2D[] dialogues;
        public LayoutBoss2D boss;
        public LayoutCoopPuzzle2D[] coopPuzzles;
        public LayoutEnemy2D[] enemies;
        public GeoSet2D geometry;
        public LayoutRoom2D[] rooms;
        public LayoutLink2D[] links;
        public LayoutSpawn2D spawn;

        public static LevelLayout2D Load(string sceneName)
        {
            var asset = Resources.Load<TextAsset>("Levels/" + sceneName);
            if (asset == null) return null;
            try
            {
                return JsonUtility.FromJson<LevelLayout2D>(asset.text);
            }
            catch (Exception exception)
            {
                Debug.LogError($"[LevelLayout2D] Invalid layout for {sceneName}: {exception.Message}");
                return null;
            }
        }

        public string AreaColorAt(float x)
        {
            if (areas == null) return null;
            foreach (var area in areas)
                if (x >= area.minX && x < area.maxX) return area.color;
            return null;
        }

        public LayoutRoom2D RoomAt(Vector2 p)
        {
            if (rooms == null) return null;
            foreach (var room in rooms)
                if (room.Rect.Contains(p)) return room;
            return null;
        }

        public string AreaNameAt(float x)
        {
            if (areas == null) return regionName;
            foreach (var area in areas)
                if (x >= area.minX && x < area.maxX) return area.name;
            return regionName;
        }

        public void Spawn(GameplayDirector2D director)
        {
            var root = new GameObject($"[INNER ABYSS] Level content ({scene})").transform;
            LevelGeometry2D.Build(geometry, root);
            if (entries != null)
                foreach (var entry in entries)
                {
                    var spawned = SpawnEntry(entry);
                    if (spawned != null) spawned.transform.SetParent(root, true);
                }
            if (dialogues != null)
                foreach (var dialogue in dialogues)
                {
                    var trigger = DialogueTrigger2D.Create(dialogue.id, new Rect(dialogue.x - dialogue.w / 2f, dialogue.y - dialogue.h / 2f, dialogue.w, dialogue.h),
                        dialogue.lines, dialogue.unlockPower);
                    if (trigger != null) trigger.transform.SetParent(root, true);
                }
            if (enemies != null)
                foreach (var e in enemies)
                {
                    if (!EnemyFactory2D.TryParse(e.kind, out var kind)) { Debug.LogWarning($"[LevelLayout2D] Unknown enemy kind '{e.kind}'."); continue; }
                    EnemyFactory2D.Spawn(kind, new Vector2(e.x, e.y), e.zone, e.health).transform.SetParent(root, true);
                }
            if (coopPuzzles != null)
                foreach (var c in coopPuzzles)
                    CoopBarrierPuzzle2D.Create(c.id, new Vector2(c.plateX, c.plateY), new Vector2(c.gateX, c.gateY), c.gateHeight,
                        new Vector2(c.valveX, c.valveY)).transform.SetParent(root, true);
            if (boss != null && !string.IsNullOrEmpty(boss.objectName))
            {
                var target = GameObject.Find(boss.objectName);
                if (target == null) Debug.LogWarning($"[LevelLayout2D] Boss object '{boss.objectName}' not found.");
                else
                {
                    if (boss.relocate && !Core.GameSession.HasFlag(boss.id))
                    {
                        target.transform.position = new Vector3(boss.x, boss.y, target.transform.position.z);
                        if (target.TryGetComponent(out Rigidbody2D body)) body.position = new Vector2(boss.x, boss.y);
                    }
                    BossEncounter2D.Attach(target, boss.id, boss.name, boss.maxHealth, boss.arenaMinX, boss.arenaMaxX, boss.reward);
                }
            }
        }

        private static Component SpawnEntry(LayoutEntry2D e)
        {
            var p = new Vector2(e.x, e.y);
            switch (e.type)
            {
                case "sanctuary": return Sanctuary2D.Create(e.id, e.label, p);
                case "checkpoint": return Checkpoint2D.Create(e.id, p);
                case "mutagen": return CollectiblePickup2D.Create(CollectibleKind2D.Mutagen, e.id, p, e.amount);
                case "memory": return CollectiblePickup2D.Create(CollectibleKind2D.MemoryFragment, e.id, p);
                case "capacity_health": return CollectiblePickup2D.Create(CollectibleKind2D.HealthCapacity, e.id, p);
                case "capacity_energy": return CollectiblePickup2D.Create(CollectibleKind2D.EnergyCapacity, e.id, p);
                case "node_health": return ResourceNode2D.Create(ResourceNodeKind2D.Health, p);
                case "node_energy": return ResourceNode2D.Create(ResourceNodeKind2D.Energy, p);
                case "memory_core": return MemoryCore2D.Create(e.id, e.label, p, e.amount);
                case "npc":
                    ColorUtility.TryParseHtmlString(string.IsNullOrEmpty(e.color) ? "#FFD9C8" : e.color, out var tint);
                    return NpcSpeaker2D.Create(e.id, e.label, p, tint, e.lines, e.repeat);
                case "blocked":
                    return null; // map-only marker, read by MapSystem2D
                default:
                    Debug.LogWarning($"[LevelLayout2D] Unknown entry type '{e.type}'.");
                    return null;
            }
        }
    }
}
