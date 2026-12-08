using System.Collections.Generic;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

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
            npc.style = art;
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

        // ------------------------------------------------------------------ story state (GDD v4 §2.4: the Act III return)
        // The same inhabitant after a story flag: Luma ill, Daren standing guard over the others. Its own talk flag
        // (<id>.after) so the new conversation plays once even if the Act I one was never heard.
        private string stateFlag, stateRepeat, statePose;
        private DialogueLine2D[] stateLines;
        private float stateCheck;
        private bool stateApplied;
        /// <summary>The story state (<see cref="SetStoryState"/>) is in effect: its lines and its pose.</summary>
        public bool InStoryState { get; private set; }
        /// <summary>The flag of the conversation of the story state.</summary>
        public string StoryTalkFlag => flagId + ".after";
        /// <summary>Standing guard (the protective Daren): he holds his post, facing the east vein, instead of pacing.</summary>
        public bool HoldsPost => InStoryState && statePose == "protective";

        /// <summary>From <paramref name="flag"/> on, <paramref name="lines"/> (once) and <paramref name="repeat"/> replace the
        /// usual conversation and <paramref name="pose"/> ("ill" | "protective") shapes the rig.</summary>
        public void SetStoryState(string flag, DialogueLine2D[] lines, string repeat, string pose)
        {
            stateFlag = flag;
            stateLines = lines;
            stateRepeat = repeat;
            statePose = pose;
            stateCheck = 0f;
            stateApplied = false;
            RefreshStoryState(0f);
        }

        private void RefreshStoryState(float dt)
        {
            if (string.IsNullOrEmpty(stateFlag) || (stateCheck -= dt) > 0f) return;
            stateCheck = .5f;
            bool on = GameSession.HasFlag(stateFlag);
            // only on a change of the flag (or the first check): the rig stays free for other callers in between
            if (stateApplied && on == InStoryState) return;
            stateApplied = true;
            InStoryState = on;
            if (rig != null)
            {
                rig.SetIll(on && statePose == "ill");
                rig.SetProtective(on && statePose == "protective");
            }
            if (on && statePose == "protective") transform.position = new Vector3(home.x, transform.position.y, transform.position.z);
        }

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
            RefreshStoryState(Time.deltaTime);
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
                    // paces his watch post unless someone is talking to him (or he stands guard over the others)
                    if (!near && !HoldsPost) transform.position = new Vector3(home.x + Mathf.Sin(t * .45f) * 1.2f, transform.position.y, transform.position.z);
                    if (!near) facing = HoldsPost ? 1 : Mathf.Cos(t * .45f) >= 0f ? 1 : -1;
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
            if (BuildRig()) return true;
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
                    // ill (Act III return): no hops at all, she rests on the ground (a frozen phase left her floating mid-hop)
                    if (rig != null && rig.Ill) hopPhase = 0f;
                    else hopPhase += dt * (near || talking ? 2.1f : .8f);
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
                    walkStride = stride;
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
                    // after the healing disaster he stands guard instead: planted between the east vein and the others
                    if (!near && !talking && !HoldsPost)
                        transform.position = new Vector3(home.x + Mathf.Sin(t * .4f) * 1.3f, transform.position.y, transform.position.z);
                    vx = Mathf.Lerp(vx, (transform.position.x - lastX) / Mathf.Max(dt, 1e-4f), .2f);
                    lastX = transform.position.x;
                    if (!near && Mathf.Abs(vx) > .05f) facing = vx > 0f ? 1 : -1;
                    if (!near && !talking && HoldsPost) facing = 1;
                    float stride = Mathf.Clamp01(Mathf.Abs(vx) / .5f);
                    walkStride = stride;
                    offset.y = Mathf.Abs(Mathf.Sin(t * 6f)) * .035f * stride;
                    sway = -3f * stride + 1.2f * Mathf.Sin(t * 6f) * stride;
                    antenna = 4f * Mathf.Sin(t * 2.4f) + (near ? 3f : 0f);   // antennae perk up when alert
                    breath = .012f * Mathf.Sin(t * 1.9f);
                    flutter = .005f + .006f * stride;
                    break;
                }
            }
            if (rig != null)
            {
                DriveRig(dt, offset, squash, near, talking, toPlayer);
                return;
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

        // ------------------------------------------------------------------ articulated rigs (2026-12-05)
        // Codex's separated pieces (Resources/Npcs/Rig) animated by NpcRig2D: the four villagers with their own poses,
        // the 23 people of the Ciudad de Carne with the Citizen / Healer / Guard anatomy of their role (npc_cast.json).
        // This component keeps everything else: trigger, lines, routes, flags, presence. The warp above is the fallback.
        public const string LumaFlowerDelivered = "act1.quest.luma_flower.done";
        private static readonly List<NpcSpeaker2D> live = new List<NpcSpeaker2D>();
        private static Material spriteMaterial;
        private NpcRig2D rig;
        private NpcLook2D look;
        private string style;
        private Light2D heartGlow;
        private float walkStride, cueGrace, flagCheck, lastHop;
        private bool cueing;

        /// <summary>The inhabitant in conversation with the protagonists (null when nobody is).</summary>
        public static NpcSpeaker2D Speaking { get; private set; }
        public NpcRig2D Rig => rig;
        public NpcLook2D Look => look;

        private void OnEnable() => live.Add(this);

        private void OnDisable()
        {
            live.Remove(this);
            if (Speaking == this) Speaking = null;
        }

        private void EndTalk()
        {
            if (Speaking == this) Speaking = null;
        }

        private bool BuildRig()
        {
            string rigId = persona == Persona.Custom ? null : persona == Persona.Villager ? null : persona.ToString();
            float scale = 1f;
            if (persona == Persona.Custom)
            {
                look = NpcCast2D.LookOf(flagId, style);
                if (look == null) return false;
                rigId = look.rig;
                scale = look.scale > 0f ? look.scale : 1f;
            }
            if (rigId == null || !NpcRig2D.Available(rigId)) return false;
            worldHeight = persona switch { Persona.Luma => 1.0f, Persona.Orven => 1.5f, Persona.Sira => 1.6f, Persona.Custom => customHeight * scale, _ => 1.65f };
            if (spriteMaterial == null) spriteMaterial = SpriteMaterial();
            articulated = true;
            body = new GameObject("Body").transform;
            body.SetParent(transform, false);
            torso = new GameObject("Torso").transform;
            torso.SetParent(body, false);
            rig = NpcRig2D.Create(torso, rigId, worldHeight, 12, spriteMaterial, look?.accessories, look?.behaviour);
            if (rig == null)
            {
                Destroy(body.gameObject);
                body = torso = null;
                articulated = false;
                return false;
            }
            if (!string.IsNullOrEmpty(look?.face)) rig.SetFace(look.face);
            lastX = transform.position.x;
            bodyBase = body.localPosition;
            float shadow = persona switch { Persona.Luma => .7f, Persona.Orven => 1.2f, Persona.Custom => Mathf.Clamp(worldHeight * .6f, .5f, 1.1f), _ => .9f };
            ContactShadow2D.Attach(gameObject, shadow, 0f, .5f);
            var glow = new GameObject("Heart glow");
            glow.transform.SetParent(torso, false);
            glow.transform.localPosition = new Vector3(0f, worldHeight * (persona == Persona.Luma ? .3f : .5f), 0f);
            // the pale city cells would wash out under the full inner light: theirs is softer and warmer
            bool cell = rigId == "Citizen";
            heartGlow = WorldPickup2D.AddGlow(glow, persona == Persona.Orven ? new Color(1f, .78f, .4f) : cell ? new Color(1f, .62f, .74f) : new Color(.55f, 1f, .95f),
                                              worldHeight * .8f, cell ? .22f : .45f);
            rig.AttachGlow(heartGlow);
            return true;
        }

        private void DriveRig(float dt, Vector3 offset, float squash, bool near, bool talking, float toPlayer)
        {
            // Luma's hops move the body (the rig tucks the legs and lands); everyone else floats / walks inside the rig
            bool hops = persona == Persona.Luma;
            float hop = hops ? offset.y : 0f;
            if (hops && lastHop > .02f && hop <= .001f) rig.Land();
            lastHop = hop;
            if (near || talking) facing = toPlayer >= 0f ? 1 : -1;
            body.localPosition = bodyBase + new Vector3(0f, hop, 0f);
            body.localScale = new Vector3(facing, 1f, 1f);   // the art faces right
            torso.localScale = Vector3.one;

            // the conversation: while a line of it is on screen the pose holds; it eases back a moment after
            var director = GameplayDirector2D.Instance;
            if (director != null && director.IsLocked && (cueing || Speaking == this)) cueGrace = 1f;
            else if (cueing && (cueGrace -= dt) <= 0f)
            {
                cueing = false;
                rig.ClearCue();
            }
            if (persona == Persona.Luma && (flagCheck -= dt) <= 0f)
            {
                flagCheck = 1f;
                rig.SetHoldingFlower(GameSession.HasFlag(LumaFlowerDelivered));
            }
            // off screen only the walk goes on (no pose work)
            if (!ViewCull2D.InView(transform.position, 2.5f)) return;
            rig.SetNear(near || talking);
            rig.SetMotion(persona == Persona.Daren || persona == Persona.Custom ? walkStride : 0f,
                          hops ? Mathf.Clamp01(hop / .3f) : 0f, hops ? squash : 0f);
            rig.Tick(dt);
        }

        /// <summary>The nearest inhabitant called <paramref name="name"/> (the one in conversation first).</summary>
        public static NpcSpeaker2D Find(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            name = name.Trim();
            if (Speaking != null && Speaking.isActiveAndEnabled && Speaking.NpcName == name) return Speaking;
            var director = GameplayDirector2D.Instance;
            Vector2 from = director != null && director.Active != null ? (Vector2)director.Active.transform.position
                : Camera.main != null ? (Vector2)Camera.main.transform.position : Vector2.zero;
            NpcSpeaker2D best = null;
            float bestD = 30f * 30f;
            foreach (var n in live)
            {
                if (n == null || n.NpcName != name) continue;
                float d = ((Vector2)n.transform.position - from).sqrMagnitude;
                if (d < bestD)
                {
                    best = n;
                    bestD = d;
                }
            }
            return best;
        }

        /// <summary>The role portrait (Resources/Npcs/Rig/City/portraits) of the city inhabitant called <paramref name="speaker"/>.</summary>
        public static string RolePortraitOf(string speaker)
        {
            var npc = Find(speaker);
            return npc != null && npc.rig != null && npc.look != null && !string.IsNullOrEmpty(npc.look.portrait) ? npc.look.portrait : null;
        }

        /// <summary>
        /// A line of a conversation is on screen (raised by the dialogue box, whoever started it): its speaker takes the
        /// emotion and gesture of the line, the inhabitant in conversation listens to the others.
        /// </summary>
        public static void CueLine(DialogueLine2D line, string mood, string gesture)
        {
            if (line == null) return;
            var speaker = Find(line.speaker);
            var emotion = NpcRig2D.EmotionOf(mood);
            var g = NpcRig2D.GestureOf(gesture);
            float seconds = Mathf.Clamp((line.text != null ? line.text.Length : 0) * .03f + .6f, 1f, 4.5f);
            if (speaker != null && speaker.rig != null)
            {
                speaker.rig.Cue(emotion, g, true, seconds);
                speaker.cueing = true;
                speaker.cueGrace = 1f;
                speaker.talkTimer = Mathf.Max(speaker.talkTimer, seconds + 1f);
            }
            if (Speaking != null && Speaking != speaker && Speaking.rig != null)
            {
                Speaking.rig.Cue(emotion, g, false, 0f);
                Speaking.cueing = true;
                Speaking.cueGrace = 1f;
                Speaking.talkTimer = Mathf.Max(Speaking.talkTimer, 2f);
            }
        }

        public void Interact(CharacterMotor2D actor)
        {
            var director = GameplayDirector2D.Instance;
            if (director == null) return;
            talkTimer = 4f;
            Speaking = this;
            if (InStoryState)
            {
                string talked = StoryTalkFlag;
                if ((GameSession.HasFlag(talked) || stateLines == null || stateLines.Length == 0) && !string.IsNullOrEmpty(stateRepeat))
                {
                    director.PlayDialogue(new[] { new DialogueLine2D { speaker = NpcName, text = stateRepeat } }, EndTalk);
                    return;
                }
                if (stateLines != null && stateLines.Length > 0)
                {
                    director.PlayDialogue(stateLines, () =>
                    {
                        GameSession.SetFlag(talked);
                        EndTalk();
                    });
                    return;
                }
            }
            if (GameSession.HasFlag(flagId) && !string.IsNullOrEmpty(repeatLine))
            {
                director.PlayDialogue(new[] { new DialogueLine2D { speaker = NpcName, text = repeatLine } }, EndTalk);
                return;
            }
            director.PlayDialogue(lines, () =>
            {
                GameSession.SetFlag(flagId);
                EndTalk();
            });
        }
    }
}
