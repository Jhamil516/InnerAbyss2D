using System.Collections.Generic;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Talkable community member (E). Provisional visual: a generated cell-being sprite tinted per NPC.
    /// After the first conversation it repeats a short idle line.
    /// </summary>
    public sealed class NpcSpeaker2D : MonoBehaviour, IInteractable2D
    {
        public string NpcName { get; private set; }
        private DialogueLine2D[] lines;
        private string repeatLine;
        private string flagId;
        private SpriteRenderer visual;
        private float phase;

        public bool CanInteract => GameplayDirector2D.Instance != null && !GameplayDirector2D.Instance.IsLocked;

        // speaker name → art folder under Resources/Npcs (Citizen, CityGuard, Healer…): the dialogue box finds the
        // portrait of an inhabitant whose name has no folder of its own (most people of the Acts II and III)
        private static readonly System.Collections.Generic.Dictionary<string, string> artBySpeaker =
            new System.Collections.Generic.Dictionary<string, string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetArtRegistry() => artBySpeaker.Clear();

        /// <summary>Art folder (under Resources/Npcs) of the inhabitant called <paramref name="speaker"/>, or null.</summary>
        public static string ArtFolderOf(string speaker) =>
            !string.IsNullOrEmpty(speaker) && artBySpeaker.TryGetValue(speaker.Trim(), out var folder) ? folder : null;
        public string Prompt => $"Hablar · {NpcName}";

        public static NpcSpeaker2D Create(string id, string npcName, Vector2 position, Color tint, DialogueLine2D[] lines, string repeatLine) =>
            Create(id, npcName, position, tint, lines, repeatLine, null, 0f, 0f, 0f);

        /// <summary>
        /// <paramref name="art"/>: folder under Resources/Npcs with a concept[_n].png (city inhabitants of the Act III);
        /// <paramref name="height"/> its body height; a route x0 &lt; x1 makes it walk (porters, patrols) until someone is near.
        /// </summary>
        public static NpcSpeaker2D Create(string id, string npcName, Vector2 position, Color tint, DialogueLine2D[] lines, string repeatLine,
                                          string art, float height, float routeX0, float routeX1)
        {
            var go = new GameObject($"NPC - {npcName}");
            go.transform.position = position;
            var npc = go.AddComponent<NpcSpeaker2D>();
            npc.NpcName = npcName;
            npc.lines = lines;
            npc.repeatLine = repeatLine;
            npc.flagId = id;
            npc.phase = Random.Range(0f, 6f);
            npc.home = position;
            npc.persona = id != null && id.EndsWith("luma") ? Persona.Luma : id != null && id.EndsWith("daren") ? Persona.Daren
                : id != null && id.EndsWith("sira") ? Persona.Sira : id != null && id.EndsWith("orven") ? Persona.Orven : Persona.Villager;
            if (!string.IsNullOrEmpty(art))
            {
                npc.persona = Persona.Custom;
                npc.artFolder = art;
                if (!string.IsNullOrEmpty(npcName)) artBySpeaker[npcName.Trim()] = art;
                npc.customHeight = height > 0f ? height : 1.5f;
                npc.guard = art.Contains("Guard");
                npc.routeX0 = routeX0;
                npc.routeX1 = routeX1;
            }
            npc.BuildBody(tint);
            if (!npc.articulated) WorldPickup2D.AddGlow(go, tint, 1.4f, .5f);
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.2f, 1.6f);
            trigger.offset = new Vector2(0f, .6f);
            return npc;
        }

        // ------------------------------------------------------------------ personalities (GDD v4.0 §2.4, Act I script)
        // Each inhabitant gets its own silhouette and idle life instead of four identical tinted cells:
        // Luma small and bouncy, Daren tall with guard plates pacing his post, Sira floating with memory
        // filaments, Orven wide and slow with a root staff. All turn toward the protagonist nearby.
        private enum Persona { Villager, Luma, Daren, Sira, Orven, Custom }
        private string artFolder;
        private float customHeight = 1.5f, routeX0, routeX1;
        private bool guard;
        public bool Walks => routeX1 > routeX0 + .1f;
        private Persona persona;
        private Vector2 home;
        private Transform body;
        private Vector3 bodyBase;
        private SpriteRenderer[] filaments;
        private int facing = 1;

        private void BuildBody(Color tint)
        {
            if (BuildArticulated()) return;
            body = new GameObject("Body").transform;
            body.SetParent(transform, false);
            float height = persona switch { Persona.Luma => .8f, Persona.Daren => 1.45f, Persona.Sira => 1.05f, Persona.Orven => 1.15f, _ => 1.1f };
            visual = WorldArt2D.CreateSprite("npc_cell", body, new Vector3(0f, height * .5f, .1f), height, tint, 4);
            switch (persona)
            {
                case Persona.Daren:
                    body.localScale = new Vector3(.82f, 1.15f, 1f);   // tall, narrow guardian
                    WorldArt2D.CreateSprite("shield_arc", body, new Vector3(.36f, .7f, 0f), .8f, new Color(1f, .78f, .62f, .85f), 5);
                    WorldArt2D.CreateSprite("deco_lantern", transform, new Vector3(-1.1f, 1.6f, .2f), .9f, Color.white, 3);
                    break;
                case Persona.Orven:
                    body.localScale = new Vector3(1.25f, .95f, 1f);   // broad elder
                    var staff = WorldArt2D.CreateSprite("deco_tendrils", body, new Vector3(.55f, .55f, 0f), 1.3f, new Color(.85f, .7f, .55f, 1f), 3);
                    staff.transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
                    break;
                case Persona.Sira:
                    filaments = new SpriteRenderer[3];
                    for (int i = 0; i < 3; i++)
                        filaments[i] = WorldArt2D.CreateSprite("glow_soft", transform, new Vector3((i - 1) * .35f, .2f, 0f), .35f, new Color(.6f, 1f, .95f, .7f), 5);
                    break;
                case Persona.Luma:
                    for (int i = 0; i < 2; i++)
                        WorldArt2D.CreateSprite("glow_soft", body, new Vector3((i - .5f) * .3f, height + .12f, 0f), .22f, new Color(1f, .85f, .95f, .9f), 5);
                    break;
            }
            bodyBase = body.localPosition;
        }

        private void Update()
        {
            if (body == null) return;
            if (articulated) { UpdateArticulated(); return; }
            float t = Time.time + phase;
            var director = GameplayDirector2D.Instance;
            var active = director != null ? director.Active : null;
            float toPlayer = active != null ? active.transform.position.x - transform.position.x : 0f;
            bool near = active != null && Mathf.Abs(toPlayer) < 4.5f && Mathf.Abs(active.transform.position.y - transform.position.y) < 3f;
            float breathe = 1f + .04f * Mathf.Sin(t * 2.4f);
            Vector3 offset = Vector3.zero;
            switch (persona)
            {
                case Persona.Luma:
                    // little hops of excitement, faster when someone is near
                    float hop = Mathf.Max(0f, Mathf.Sin(t * (near ? 7f : 3.2f)));
                    offset = new Vector3(0f, hop * hop * (near ? .28f : .12f), 0f);
                    breathe = 1f + .08f * Mathf.Sin(t * 5f);
                    break;
                case Persona.Daren:
                    // paces his watch post unless someone is talking to him
                    if (!near) transform.position = new Vector3(home.x + Mathf.Sin(t * .45f) * 1.2f, transform.position.y, transform.position.z);
                    if (!near) facing = Mathf.Cos(t * .45f) >= 0f ? 1 : -1;
                    break;
                case Persona.Sira:
                    offset = new Vector3(0f, .25f + .12f * Mathf.Sin(t * 1.3f), 0f);
                    if (filaments != null)
                        for (int i = 0; i < filaments.Length; i++)
                            filaments[i].transform.localPosition = new Vector3((i - 1) * .35f + .08f * Mathf.Sin(t * 2f + i), .05f + .15f * Mathf.Sin(t * 1.7f + i * 2f), 0f);
                    break;
                case Persona.Orven:
                    breathe = 1f + .03f * Mathf.Sin(t * 1.1f);
                    offset = new Vector3(0f, -.02f * Mathf.Abs(Mathf.Sin(t * .55f)), 0f);
                    break;
            }
            if (near) facing = toPlayer >= 0f ? 1 : -1;
            body.localPosition = bodyBase + offset;
            var s = body.localScale;
            body.localScale = new Vector3(Mathf.Abs(s.x) * facing, s.y, 1f);
            if (visual != null) visual.transform.localScale = new Vector3(Mathf.Abs(visual.transform.localScale.y) * breathe, visual.transform.localScale.y, 1f);
        }

        // ------------------------------------------------------------------ illustrated inhabitants (2026-11-15)
        // The approved character sheets (09_docs/references/npcs_aldea_2026-11-15) cut out with rembg and
        // normal-mapped (Resources/Npcs/<Name>/concept[_n].png), rendered as a WarpSprite2D mesh so the
        // painting itself moves without seams: breathing, a weight-shifting sway, antennae that wiggle
        // and whip, petals that flutter at the hem, a nod while talking. Each one keeps its own idle life.
        private bool articulated;
        private Transform torso;
        private WarpSprite2D warp;
        private float talkTimer, hopPhase, lastX, vx, antennaKick;
        private float worldHeight = 1.4f;

        public bool IsArticulated => articulated;
        private string Folder => persona == Persona.Custom ? artFolder : persona.ToString();

        private static Material SpriteMaterial()
        {
            foreach (var r in FindObjectsByType<SpriteRenderer>())
                if (r.sharedMaterial != null && r.sharedMaterial.shader != null && r.sharedMaterial.shader.name.Contains("Lit")) return r.sharedMaterial;
            foreach (var r in FindObjectsByType<SpriteRenderer>())
                if (r.sharedMaterial != null) return r.sharedMaterial;
            return new Material(Shader.Find("Sprites/Default"));
        }

        private static WarpDeformer2D Bend(string channel, float v0, float v1, float pivotV, float feather) =>
            new WarpDeformer2D { Type = "bend", Channel = channel, U0 = -.1f, U1 = 1.1f, V0 = v0, V1 = v1, PivotU = .5f, PivotV = pivotV, Feather = feather };

        private bool BuildArticulated()
        {
            string path = $"{Folder}/concept";
            if (persona == Persona.Villager || !NpcArt2D.Exists(path)) return false;
            var texture = Resources.Load<Texture2D>("Npcs/" + path);
            worldHeight = persona switch { Persona.Luma => 1.0f, Persona.Orven => 1.5f, Persona.Sira => 1.6f, Persona.Custom => customHeight, _ => 1.65f };
            var sprite = NpcArt2D.Get(path, new Vector2(.5f, .01f), texture.height / worldHeight);
            articulated = true;
            body = new GameObject("Body").transform;
            body.SetParent(transform, false);
            torso = new GameObject("Torso").transform;
            torso.SetParent(body, false);
            int layer = SortingLayer.NameToID("Default");
            warp = WarpSprite2D.Create(torso, sprite, SpriteMaterial(), layer, 12, 14, 22, Resources.Load<Texture2D>("Npcs/" + path + "_n"));

            // where the antennae start (fraction of the height) differs per silhouette
            float antennaV = persona switch { Persona.Luma => .74f, Persona.Orven => .86f, Persona.Sira => .84f, _ => .86f };
            float headV = persona switch { Persona.Luma => .5f, Persona.Orven => .66f, Persona.Sira => .7f, _ => .72f };
            warp.Deformers.Add(Bend("sway", .08f, 1.2f, .05f, .3f));                       // whole body shifts its weight
            warp.Deformers.Add(Bend("nod", headV, 1.2f, headV, .12f));                     // head (and antennae) nod
            warp.Deformers.Add(Bend("antenna", antennaV, 1.2f, antennaV, .06f));           // antennae wiggle / whip
            warp.Deformers.Add(new WarpDeformer2D { Type = "inflate", Channel = "breath", PivotU = .5f, PivotV = headV * .7f, Radius = .45f });
            warp.Deformers.Add(new WarpDeformer2D { Type = "wave", Channel = "flutter", U0 = 0f, U1 = 1f, V0 = 0f, V1 = headV * .9f, Feather = .15f,
                Vertical = true, TipRamp = true, Frequency = 1.2f, Speed = 3.2f });         // petals at the hem flutter

            lastX = transform.position.x;
            bodyBase = body.localPosition;
            float shadow = persona switch { Persona.Luma => .7f, Persona.Orven => 1.2f, _ => .9f };
            ContactShadow2D.Attach(gameObject, shadow, 0f, .5f);
            var glow = new GameObject("Heart glow");
            glow.transform.SetParent(torso, false);
            glow.transform.localPosition = new Vector3(0f, worldHeight * (persona == Persona.Luma ? .3f : .5f), 0f);
            WorldPickup2D.AddGlow(glow, persona == Persona.Orven ? new Color(1f, .78f, .4f) : new Color(.55f, 1f, .95f), worldHeight * .8f, .45f);
            return true;
        }

        private void UpdateArticulated()
        {
            float dt = Time.deltaTime;
            float t = Time.time + phase;
            var director = GameplayDirector2D.Instance;
            var active = director != null ? director.Active : null;
            Vector2 me = transform.position;
            float toPlayer = active != null ? active.transform.position.x - me.x : 0f;
            bool near = active != null && Mathf.Abs(toPlayer) < 4.5f && Mathf.Abs(active.transform.position.y - me.y) < 3f;
            talkTimer -= dt;
            bool talking = talkTimer > 0f;

            float squash = 0f, sway = 0f, nod = 0f, antenna = 0f, breath = 0f, flutter = 0f;
            Vector3 offset = Vector3.zero;
            switch (persona)
            {
                case Persona.Luma:
                {
                    // excited hops when someone is near: anticipation squash, stretch in the air, landing squash
                    hopPhase += dt * (near || talking ? 2.1f : .8f);
                    float c = Mathf.Repeat(hopPhase, 1f);
                    if (c < .18f) squash = -.14f * Mathf.Sin(c / .18f * Mathf.PI);
                    else if (c < .62f)
                    {
                        float a = (c - .18f) / .44f;
                        offset.y = Mathf.Sin(a * Mathf.PI) * (near || talking ? .3f : .1f);
                        squash = .08f * Mathf.Cos(a * Mathf.PI);
                    }
                    else if (c < .74f) { squash = -.1f * Mathf.Sin((c - .62f) / .12f * Mathf.PI); antennaKick = 1f; }
                    sway = 2.5f * Mathf.Sin(t * 1.7f);
                    antenna = 6f * Mathf.Sin(t * 3.1f);
                    breath = .02f * Mathf.Sin(t * 2.6f);
                    flutter = .006f;
                    break;
                }
                case Persona.Orven:
                {
                    // the elder (GDD: Orven, by the living sanctuary): slow deep breaths, a heavy sway, antennae drifting
                    breath = .028f * Mathf.Sin(t * 1.1f);
                    sway = 1.6f * Mathf.Sin(t * .55f);
                    antenna = 4f * Mathf.Sin(t * 1.4f);
                    flutter = .004f;
                    break;
                }
                case Persona.Sira:
                {
                    // the memory keeper: a graceful, swaying stillness; her veil-petals never stop moving
                    sway = 2.2f * Mathf.Sin(t * .8f);
                    nod = 2f * Mathf.Sin(t * .45f);
                    antenna = 5f * Mathf.Sin(t * 2.2f + 1f);
                    breath = .015f * Mathf.Sin(t * 1.6f);
                    flutter = .012f;
                    break;
                }
                case Persona.Custom:
                {
                    if (Walks && !near && !talking)
                    {
                        // porters and patrols walk their route at an unhurried pace, turning at each end
                        float span = routeX1 - routeX0;
                        float u = Mathf.PingPong(t * .55f, span);
                        transform.position = new Vector3(routeX0 + u, transform.position.y, transform.position.z);
                    }
                    vx = Mathf.Lerp(vx, (transform.position.x - lastX) / Mathf.Max(dt, 1e-4f), .2f);
                    lastX = transform.position.x;
                    if (!near && Mathf.Abs(vx) > .05f) facing = vx > 0f ? 1 : -1;
                    float stride = Mathf.Clamp01(Mathf.Abs(vx) / .5f);
                    if (guard)
                    {
                        // a portico guard: planted, alert, a slow breath and a weight shift; perks up when someone comes
                        sway = 1.2f * Mathf.Sin(t * .7f) - 2.5f * stride;
                        antenna = 2f * Mathf.Sin(t * 1.6f) + (near ? 3f : 0f);
                        breath = .012f * Mathf.Sin(t * 1.5f);
                        offset.y = Mathf.Abs(Mathf.Sin(t * 6f)) * .03f * stride;
                    }
                    else
                    {
                        // a city cell: floats a hand above the floor, bobbing, little arms swinging
                        offset.y = .12f + .07f * Mathf.Sin(t * 2.2f);
                        sway = 3f * Mathf.Sin(t * 1.3f) - 4f * stride;
                        antenna = 7f * Mathf.Sin(t * 2.8f);
                        breath = .025f * Mathf.Sin(t * 2.2f);
                        squash = .03f * Mathf.Sin(t * 2.2f + 1f);
                    }
                    flutter = .004f;
                    break;
                }
                case Persona.Daren:
                {
                    // the watchful guard (GDD: Daren, watching the darkened pipe): paces his post, stops and faces whoever approaches
                    if (!near && !talking)
                        transform.position = new Vector3(home.x + Mathf.Sin(t * .4f) * 1.3f, transform.position.y, transform.position.z);
                    vx = Mathf.Lerp(vx, (transform.position.x - lastX) / Mathf.Max(dt, 1e-4f), .2f);
                    lastX = transform.position.x;
                    if (!near && Mathf.Abs(vx) > .05f) facing = vx > 0f ? 1 : -1;
                    float stride = Mathf.Clamp01(Mathf.Abs(vx) / .5f);
                    offset.y = Mathf.Abs(Mathf.Sin(t * 6f)) * .035f * stride;
                    sway = -3f * stride + 1.2f * Mathf.Sin(t * 6f) * stride;
                    antenna = 4f * Mathf.Sin(t * 2.4f) + (near ? 3f : 0f);   // antennae perk up when alert
                    breath = .012f * Mathf.Sin(t * 1.9f);
                    flutter = .005f + .006f * stride;
                    break;
                }
            }
            if (talking)
            {
                nod += 3.5f * Mathf.Sin(t * 5.5f);
                antenna += 5f * Mathf.Sin(t * 7f);
            }
            antennaKick = Mathf.MoveTowards(antennaKick, 0f, dt * 3f);
            antenna += antennaKick * 10f * Mathf.Sin(t * 18f);
            if (near || talking) facing = toPlayer >= 0f ? 1 : -1;

            body.localPosition = bodyBase + offset;
            body.localScale = new Vector3(facing, 1f, 1f);   // the art faces right
            torso.localScale = new Vector3(1f - squash * .7f, 1f + squash, 1f);
            warp.SetChannel("sway", sway);
            warp.SetChannel("nod", nod);
            warp.SetChannel("antenna", antenna);
            warp.SetChannel("breath", breath);
            warp.SetChannel("flutter", flutter);
        }

        public void Interact(CharacterMotor2D actor)
        {
            var director = GameplayDirector2D.Instance;
            if (director == null) return;
            talkTimer = 4f;
            if (GameSession.HasFlag(flagId) && !string.IsNullOrEmpty(repeatLine))
            {
                director.PlayDialogue(new[] { new DialogueLine2D { speaker = NpcName, text = repeatLine } });
                return;
            }
            director.PlayDialogue(lines, () => GameSession.SetFlag(flagId));
        }
    }
}
