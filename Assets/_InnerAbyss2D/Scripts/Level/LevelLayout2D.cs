using System;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    [Serializable]
    public sealed class LayoutEntry2D
    {
        public string type;    // sanctuary | checkpoint | mutagen | memory | capacity_health | capacity_energy | node_health | node_energy | memory_core | npc | blocked | sync_node | story | spore_mother | membrane_choice | diseased_root | threshold_guardian | healing_attempt | vein_conduit | echo | injection_scene | final_snapshot | final_threshold | crumble | collapse_chase | collapse_section | falling_hazard | pressure_gate | final_duel | spit_pod | collapse_wave
        public string id;
        public string label;
        public float x;
        public float y;
        public int amount = 1;
        public string color;   // npc tint as hex
        public string repeat;  // npc idle line
        public DialogueLine2D[] lines;
        public string style;   // sanctuary: illustrated shrine in Resources/Npcs/Village · npc: art folder in Resources/Npcs (e.g. "Citizen")
        public float x0, x1;   // spore_mother: arena range (amount = Mutagen reward) · npc: walking route (x1 > x0)
        public float h;        // npc: body height in units (0 = default for its art)
        public string requiresFlag; // present only once this story flag exists (refugees after the disaster)
        public string hideFlag;     // gone once this story flag exists (patients evacuated, a family that moved on)
        public float tx, ty;        // vein_conduit: where it leads (ground point)
        // npc: the same inhabitant once the story reaches stateFlag (Acto III, the Aldea after the healing disaster): its
        // conversation (stateLines, said once, then stateRepeat) and its body ("ill" Luma, "protective" Daren). No second NPC.
        public string stateFlag, stateRepeat, statePose;
        public DialogueLine2D[] stateLines;
        // collapse_section (Acto IV escapes): trigger size (w × h is taken from w and the span), axis (dx, dy), span across the
        // axis (s0..s1), finish point (fx, fy), a fall below kill is a hit, camera zoom, front lead, group (the escape), final, chained
        public float w, dx, dy, s0, s1, fx, fy, kill, zoom, lead;
        public string group;
        public bool final, chained;
    }

    [Serializable]
    public sealed class LayoutArea2D
    {
        public string id;
        public string name;
        public float minX;
        public float maxX;
        public string color;   // map / backdrop tint of the region
        public string rockTint; // living-rock tint of the region (multiplies the cave colours); none = Mar Carmesí
        public string terrain;  // terrain texture set of the region (e.g. "act2" -> World/Terrain/mass_act2...); none = Mar Carmesí
        public float backdropMix; // how strongly the region colour tints the distant backdrop (0 = default .3/.45)
        public string tendrils;   // colour of the tendrils hanging from the region's cave ceilings (none = crimson)
    }

    [Serializable]
    public sealed class LayoutRoom2D
    {
        public string id;
        public string name;
        public string area;
        public bool secret;    // optional room (hidden reward / future ability)
        public float x0, x1, y0, y1;
        public Rect Rect => Rect.MinMaxRect(Mathf.Min(x0, x1), Mathf.Min(y0, y1), Mathf.Max(x0, x1), Mathf.Max(y0, y1));
    }

    [Serializable]
    public sealed class LayoutLink2D
    {
        public string a;
        public string b;
        public string kind;          // path | vertical | shortcut | secret
        public string requiresFlag;  // shortcuts appear on the map once opened
    }

    [Serializable]
    public sealed class LayoutSpawn2D
    {
        public float x, y;
        /// <summary>The companion waits at its scene position until this flag is set (first meeting).</summary>
        public string holdCompanionUntil;
        /// <summary>Where the companion waits before the meeting (0,0 = keep its scene position).</summary>
        public float companionX, companionY;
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
        public string sequence;      // scripted scene instead of a plain conversation ("sister_sword", "prologue", "reveal")
        public float focusX, focusY, zoom;   // camera framing for "reveal" moments
        public string requiresFlag;          // plays only once this story flag exists
        public string grantFlag;             // story/ability flag granted when the conversation ends (e.g. ability.double_jump)
        public string message;               // HUD message shown when it ends (e.g. «Doble salto desbloqueado para ambos»)
        public bool autosave;                // writes the save slot when it ends (safe milestone)
        public string cue;                   // "reveal": BossCue2D name of its sound (e.g. FriendshipPhrase)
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
        public string requiresFlag; // appears only once the story reaches this flag (e.g. after the sword)
        public string hideFlag;     // gone once this story flag exists (C23 after the healing disaster: an evacuated district)
        public string variant;      // armored | agile | hunter (regional behaviour of the same species)
        public string profile;      // regional look (enemy_profiles.json, e.g. a2_sporeling); empty = the species' default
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
        /// <summary>Story route steps (Ori-style guidance: HUD line, map marker, guide arrow).</summary>
        public LayoutObjective2D[] objectives;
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

        /// <summary>
        /// Living-rock tint at x: the rockTint of the area that contains x (white where none), cross-faded
        /// over 6 units at area borders so the Mar Carmesí melts into the next region instead of a cut.
        /// </summary>
        public Color RockTintAt(float x)
        {
            if (areas == null) return Color.white;
            const float blend = 3f;
            Color sum = Color.black; float weight = 0f;
            foreach (var area in areas)
            {
                float w = Mathf.Clamp01((Mathf.Min(x - area.minX, area.maxX - x) + blend) / (2f * blend));
                if (w <= 0f) continue;
                Color c = !string.IsNullOrEmpty(area.rockTint) && ColorUtility.TryParseHtmlString(area.rockTint, out var t) ? t : Color.white;
                sum += c * w; weight += w;
            }
            return weight > 0f ? sum / weight : Color.white;
        }

        /// <summary>Texture-set suffix of the region at x ("_act2"), or null for the Mar Carmesí set.</summary>
        public string TerrainVariantAt(float x)
        {
            if (areas == null) return null;
            foreach (var area in areas)
                if (x >= area.minX && x < area.maxX) return string.IsNullOrEmpty(area.terrain) ? null : "_" + area.terrain;
            return null;
        }

        /// <summary>The area containing x (null outside every area).</summary>
        public LayoutArea2D AreaAt(float x)
        {
            if (areas == null) return null;
            foreach (var area in areas) if (x >= area.minX && x < area.maxX) return area;
            return null;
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
            LoadTiming2D.Begin();
            LevelGeometry2D.Build(geometry, root, this);
            BuildChambers(root);
            LoadTiming2D.Mark("chambers");
            if (entries != null)
                foreach (var entry in entries)
                {
                    var spawned = SpawnEntry(entry);
                    if (spawned == null) continue;
                    spawned.transform.SetParent(root, true);
                    if (!string.IsNullOrEmpty(entry.requiresFlag) || !string.IsNullOrEmpty(entry.hideFlag))
                        FlagPresence2D.Wrap(spawned, entry.requiresFlag, entry.hideFlag);
                }
            LoadTiming2D.Mark("entries");
            if (dialogues != null)
                foreach (var dialogue in dialogues)
                {
                    var area = new Rect(dialogue.x - dialogue.w / 2f, dialogue.y - dialogue.h / 2f, dialogue.w, dialogue.h);
                    if (dialogue.sequence == "prologue")
                    {
                        var prologue = PrologueCinematic2D.Create(director, new Vector2(dialogue.x, dialogue.y), dialogue.lines, dialogue.id);
                        if (prologue != null) prologue.transform.SetParent(root, true);
                        continue;
                    }
                    if (dialogue.sequence == "reveal")
                    {
                        var reveal = RevealMoment2D.Create(area, dialogue.id, new Vector2(dialogue.focusX, dialogue.focusY), dialogue.zoom, dialogue.lines);
                        reveal.RequiresFlag = dialogue.requiresFlag;
                        reveal.CompleteMessage = dialogue.message;
                        reveal.Autosave = dialogue.autosave;
                        if (!string.IsNullOrEmpty(dialogue.cue) && Enum.TryParse(dialogue.cue, out BossCue2D cue)) reveal.Cue = cue;
                        reveal.transform.SetParent(root, true);
                        continue;
                    }
                    if (dialogue.sequence == "sister_sword")
                    {
                        var ceremony = SisterSwordCeremony2D.Create(area, dialogue.lines);
                        if (ceremony != null) ceremony.transform.SetParent(root, true);
                        continue;
                    }
                    var trigger = DialogueTrigger2D.Create(dialogue.id, new Rect(dialogue.x - dialogue.w / 2f, dialogue.y - dialogue.h / 2f, dialogue.w, dialogue.h),
                        dialogue.lines, dialogue.unlockPower);
                    if (trigger != null)
                    {
                        trigger.RequiresFlag = dialogue.requiresFlag;
                        trigger.GrantFlag = dialogue.grantFlag;
                        trigger.CompleteMessage = dialogue.message;
                        trigger.Autosave = dialogue.autosave;
                        trigger.transform.SetParent(root, true);
                    }
                }
            LoadTiming2D.Mark("dialogues");
            if (enemies != null)
                foreach (var e in enemies)
                {
                    if (!EnemyFactory2D.TryParse(e.kind, out var kind)) { Debug.LogWarning($"[LevelLayout2D] Unknown enemy kind '{e.kind}'."); continue; }
                    // the story already removed it (loading after the disaster): it is never created
                    if (!string.IsNullOrEmpty(e.hideFlag) && Core.GameSession.HasFlag(e.hideFlag)) continue;
                    if (!string.IsNullOrEmpty(e.requiresFlag) && !Core.GameSession.HasFlag(e.requiresFlag))
                    {
                        DeferredEnemy2D.Create(e, kind, root);
                        continue;
                    }
                    var placed = SpawnEnemy(e, kind);
                    placed.transform.SetParent(root, true);
                    StoryRetire2D.Attach(placed, e.hideFlag);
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
            LoadTiming2D.End("world " + scene);
        }

        private void BuildChambers(Transform root)
        {
            if (rooms == null || geometry?.chamberAreas == null || geometry.chamberAreas.Length == 0) return;
            var wanted = new System.Collections.Generic.HashSet<string>(geometry.chamberAreas);
            var parent = new GameObject("Anatomical chambers").transform;
            parent.SetParent(root, false);
            for (int i = 0; i < rooms.Length; i++)
            {
                var room = rooms[i];
                if (room.secret || !wanted.Contains(room.area)) continue;
                var others = new System.Collections.Generic.List<Rect>();
                foreach (var other in rooms) if (other != room) others.Add(other.Rect);
                OrganicTerrain2D.BuildChamber(parent, room.Rect, others, 31 + i * 17);
            }
        }

        public static WaveEnemy2D SpawnEnemy(LayoutEnemy2D e, WaveEnemyKind2D kind)
        {
            // the caves are carved before enemies spawn: never start inside rock or over a long drop
            Vector2 at = EnemyWaveSpawner2D.SafeSpawnPoint(new Vector2(e.x, e.y), kind == WaveEnemyKind2D.FloatingParasite);
            var enemy = EnemyFactory2D.Spawn(kind, at, e.zone, e.health);
            if (!string.IsNullOrEmpty(e.variant)) enemy.SetVariant(e.variant);
            if (!string.IsNullOrEmpty(e.profile)) enemy.AnimationProfile = e.profile;
            return enemy;
        }

        private static Component SpawnEntry(LayoutEntry2D e)
        {
            var p = new Vector2(e.x, e.y);
            switch (e.type)
            {
                case "sanctuary": return Sanctuary2D.Create(e.id, e.label, p, e.style);
                case "checkpoint": return Checkpoint2D.Create(e.id, p);
                case "mutagen": return CollectiblePickup2D.Create(CollectibleKind2D.Mutagen, e.id, p, e.amount);
                case "memory": return CollectiblePickup2D.Create(CollectibleKind2D.MemoryFragment, e.id, p);
                case "capacity_health": return CollectiblePickup2D.Create(CollectibleKind2D.HealthCapacity, e.id, p);
                case "capacity_energy": return CollectiblePickup2D.Create(CollectibleKind2D.EnergyCapacity, e.id, p);
                case "node_health": return ResourceNode2D.Create(ResourceNodeKind2D.Health, p);
                case "node_energy": return ResourceNode2D.Create(ResourceNodeKind2D.Energy, p);
                case "memory_core": return MemoryCore2D.Create(e.id, e.label, p, e.amount);
                case "sync_node": return SyncNode2D.Create(e.id, p, e.amount);
                case "story": return StoryPickup2D.Create(e.id, p, e.label, e.style);
                case "spore_mother": return SporeMotherBoss2D.Create(e.id, e.label, p, e.x0, e.x1, e.amount);
                case "threshold_guardian": return ThresholdGuardianBoss2D.Create(e.id, e.label, p, e.x0, e.x1, e.amount);
                case "membrane_choice": return MembraneChoice2D.Create(p);
                case "healing_attempt": return HealingAttempt2D.Create(e.id, p, e.x0, e.x1, e.lines);
                case "echo": return EchoInteractable2D.Create(e.id, e.label, p, e.lines, e.style, e.h);
                // Acto IV · the injection and the decision D2
                case "injection_scene": return InjectionScene2D.Create(Rect.MinMaxRect(e.x0, e.y - .5f, e.x1, e.y + 4f), new Vector2(e.tx, e.ty), e.lines);
                case "final_snapshot": return FinalChoiceSnapshot2D.Create(Rect.MinMaxRect(e.x0, e.y - .5f, e.x1, e.y + 6f));
                case "final_threshold": return FinalThreshold2D.Create(e.style, e.label, p, new Vector2(e.tx, e.ty), e.lines);
                // Acto IV · the routes: platforms that give way, chases by collapse (x0..x1 = start..finish, tx = front start,
                // ty = finish floor, h = speed, style = green | cyan)
                case "crumble": return Crumble2D.Create(e.id, e.x0, e.x1, e.y, e.style, e.h, e.final);   // final = a solid slab
                case "collapse_chase": return CollapseChase2D.Create(e.id, e.x0, e.x1, e.y, e.tx, e.ty, e.h, e.style, e.lines);
                case "collapse_section":
                    return CollapseChase2D.CreateSection(e.id, e.group, p, new Vector2(e.w > 0f ? e.w : 2f, e.amount > 1 ? e.amount : 5f),
                        new Vector2(e.dx, e.dy), e.s0, e.s1, new Vector2(e.tx, e.ty), new Vector2(e.fx, e.fy), e.h, e.style, e.lines,
                        e.final, e.chained, e.kill, e.zoom, e.lead);
                case "falling_hazard": return FallingHazard2D.Create(e.style, p, e.h);
                // the escape of Kael: a pod that spits at the active character while its section runs (style = section id,
                // h = period, w = range); a wave of the collapse that only the guard stops (style = section, h = height,
                // w = range, tx = period, dx < 0 = travels west, final = the great wave, label = a one-time hint)
                case "spit_pod": return SpitPod2D.Create(e.style, p, e.h, e.w);
                case "collapse_wave": return CollapseWave2D.Create(e.style, p, e.h, e.w, e.dx < 0f ? "west" : "east", e.tx, e.final, e.label);
                // a containment membrane that exhales pressure waves (h = height, tx = period, ty = wave range, style = east | west,
                // label = a one-time hint)
                case "pressure_gate": return PressureGate2D.Create(e.id, p, e.h, e.tx, e.ty, e.style, e.label);
                // B01 · the final duel (x0..x1 = arena, y = floor; lines in sections #cero / #kael / #phase2)
                case "final_duel": return FinalDuel2D.Create(e.x0, e.x1, e.y, e.lines);
                // the outer mouth's id is the flag of the vein; an inner mouth names that flag in style and waits for it
                case "vein_conduit": return VeinConduit2D.Create(string.IsNullOrEmpty(e.style) ? e.id : e.style, e.label, p, new Vector2(e.tx, e.ty), !string.IsNullOrEmpty(e.style));
                case "diseased_root": return DiseasedRoot2D.Create(e.id, p, e.amount);
                case "npc":
                    ColorUtility.TryParseHtmlString(string.IsNullOrEmpty(e.color) ? "#FFD9C8" : e.color, out var tint);
                    var npc = NpcSpeaker2D.Create(e.id, e.label, p, tint, e.lines, e.repeat, e.style, e.h, e.x0, e.x1);
                    if (!string.IsNullOrEmpty(e.stateFlag)) npc.SetStoryState(e.stateFlag, e.stateLines, e.stateRepeat, e.statePose);
                    return npc;
                case "blocked":
                    return null; // map-only marker, read by MapSystem2D
                default:
                    Debug.LogWarning($"[LevelLayout2D] Unknown entry type '{e.type}'.");
                    return null;
            }
        }
    }

    /// <summary>
    /// Enemy that joins the world once the story flag exists (the Cavities fill with life after
    /// Cero receives the sword). It never appears in view of the active protagonist.
    /// </summary>
    public sealed class DeferredEnemy2D : MonoBehaviour
    {
        private LayoutEnemy2D def;
        private WaveEnemyKind2D kind;
        private float timer;

        public static DeferredEnemy2D Create(LayoutEnemy2D def, WaveEnemyKind2D kind, Transform root)
        {
            var go = new GameObject($"Deferred enemy ({def.kind}) until {def.requiresFlag}");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(def.x, def.y, 0f);
            var d = go.AddComponent<DeferredEnemy2D>();
            d.def = def;
            d.kind = kind;
            return d;
        }

        private void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = .5f;
            if (!string.IsNullOrEmpty(def.hideFlag) && Core.GameSession.HasFlag(def.hideFlag)) { Destroy(gameObject); return; }
            if (!Core.GameSession.HasFlag(def.requiresFlag)) return;
            var active = GameplayDirector2D.Instance != null ? GameplayDirector2D.Instance.Active : null;
            if (active != null && Vector2.Distance(active.transform.position, transform.position) < 11f) return;
            var placed = LevelLayout2D.SpawnEnemy(def, kind);
            placed.transform.SetParent(transform.parent, true);
            StoryRetire2D.Attach(placed, def.hideFlag);
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// A placed enemy the story takes away (C23 after the healing disaster, 2026-12-07): once its hide flag exists it
    /// leaves quietly — never in front of the player (only while no camera sees it), never as a kill (no death, no
    /// reward). Loading after the flag, it is not created at all (LevelLayout2D).
    /// </summary>
    public sealed class StoryRetire2D : MonoBehaviour
    {
        public string HideFlag { get; private set; }
        private float poll;

        public static void Attach(Component enemy, string hideFlag)
        {
            if (enemy == null || string.IsNullOrEmpty(hideFlag)) return;
            enemy.gameObject.AddComponent<StoryRetire2D>().HideFlag = hideFlag;
        }

        private void Update()
        {
            poll -= Time.deltaTime;
            if (poll > 0f) return;
            poll = .5f;
            if (!Core.GameSession.HasFlag(HideFlag)) return;
            if (ViewCull2D.InView(transform.position + Vector3.up * .8f, 2f)) return;   // never vanishes on screen
            Destroy(gameObject);
        }
    }
}
