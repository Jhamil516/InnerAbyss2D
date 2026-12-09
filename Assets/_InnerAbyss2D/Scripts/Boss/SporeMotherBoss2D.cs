using System.Collections;
using System.Collections.Generic;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    public enum MotherState2D { Dormant, Intro, Observe, Telegraph, Active, Vulnerable, PhaseShift, Dying, Dead }
    public enum MotherAttack2D { None, SporeRain, RootEruption, PetalSweep, ToxicCloud, SporeVolley }

    /// <summary>
    /// Madre de las Esporas (Acto II, D03 · Trono de la Madre): an anchored guardian of the lung, not a villain.
    /// Drawn by the articulated rig <see cref="MotherRig2D"/> (48 production pieces: base, root branches and tentacles in
    /// segments, six petals, receptacle, core, crown, an eight-expression face and four-state nodules) when its art is in
    /// Resources/Npcs/Village/act2/boss_v2; otherwise by the earlier single-piece cut-outs of
    /// 09_docs/Acto_2/ACTO2_Madre_Esporas_Rig_Concept.png (Resources/Npcs/Village/act2/boss/mother_*.png), kept as fallback
    /// and for comparison.
    /// Fight (guion §7): Dormant → Intro → Observe → Telegraph → Active → Vulnerable → Observe; PhaseShift once at
    /// half health; Dying → Dead. Every attack is telegraphed on the floor or by the body and is always followed by a
    /// window in which the buds open and the three nodules (left, right, lower) can be cut. The nodules are the only
    /// damageable parts: their pooled health is the boss bar, a broken nodule stays broken, and the fight resets
    /// completely when the protagonists respawn (no partial damage is ever saved).
    /// She hunts the protagonist, not fixed spots: the next attack is chosen from where the protagonist stands
    /// (close, far, up on a ledge) and never repeats twice in a row; the spore rain adds pods that hover over the
    /// protagonist and follow them before dropping, the root eruption sends follow-up roots that chase their
    /// current position, the volley fires aimed spores at them, and in phase II the petal sweeps both sides.
    /// Every one of those follow-ups still shows a bulb, a hovering pod or a marker before it can hurt.
    /// </summary>
    public sealed class SporeMotherBoss2D : MonoBehaviour, IBossPhases2D, IDamageModifier2D
    {
        public const string DefaultId = "act2.boss.spore_mother";
        public const int NoduleHealth = 7;
        public const int ContactDamage = 1;
        public const int MaxClouds = 2;
        private const string Art = "Village/act2/boss/mother_";

        public static SporeMotherBoss2D Instance { get; private set; }

        public string Id { get; private set; }
        public string IntroSeenFlag => Id + ".intro_seen";
        public MotherState2D State { get; private set; } = MotherState2D.Dormant;
        public MotherAttack2D Attack { get; private set; }
        public bool IsPhaseTwo { get; private set; }
        public int PhaseTransitions { get; private set; }
        public bool Vulnerable => State == MotherState2D.Vulnerable;
        public bool AutoAttacks { get; set; } = true;
        public float ArenaMinX => minX;
        public float ArenaMaxX => maxX;
        public float FloorY => floorY;
        public bool Sealed => entryWall != null && entryWall.enabled;
        public IReadOnlyList<SporeNodule2D> Nodules => nodules;
        public int BrokenNodules { get { int n = 0; foreach (var x in nodules) if (x.Broken) n++; return n; } }
        public string History => string.Join(" > ", history);
        /// <summary>The articulated rig (null with the earlier cut-outs).</summary>
        public MotherRig2D Rig => rig;
        public bool UsesArticulatedRig => rig != null;
        internal float StateTime => stateTime;
        internal float StateDuration => stateDuration;
        internal float TelegraphSide => telegraphSide;
        internal IReadOnlyList<float> AttackTargets => targets;
        private MotherRig2D rig;

        private readonly List<SporeNodule2D> nodules = new List<SporeNodule2D>();
        private readonly List<string> history = new List<string>();
        private CombatHealth2D health;
        private BossEncounter2D encounter;
        private GameplayDirector2D director;
        private float minX, maxX, floorY;
        private float stateTime, stateDuration;
        private int attackCursor;
        private bool routingNoduleDamage;
        private bool introPlayed;

        // rig
        private Transform upper, rootsT;
        private readonly List<Transform> petals = new List<Transform>();
        private readonly List<float> petalBase = new List<float>();
        private readonly List<Transform> tentacles = new List<Transform>();
        private readonly List<SpriteRenderer> tissue = new List<SpriteRenderer>();
        private readonly List<Color> tissueBase = new List<Color>();
        private Transform crown;
        private SpriteRenderer coreGlow;
        private BoxCollider2D entryWall;
        private SpriteRenderer entryVisual;
        private float leanSide, lean, open, droop, sick;
        private float telegraphSide;
        private readonly List<float> targets = new List<float>();

        private MotherAttack2D lastAttack = MotherAttack2D.None, beforeLastAttack = MotherAttack2D.None;
        // 2026-12-08 boss AI: each attack opens its own buds (one or two), a bud kept shut too long opens anyway, attacks
        // that keep missing lose weight, and in phase II a toxic cloud chains into a second, fully telegraphed attack
        private readonly int[] closedFor = new int[3];
        private readonly Dictionary<MotherAttack2D, int> misses = new Dictionary<MotherAttack2D, int>();
        private readonly List<int> opening = new List<int>();
        private bool landedThisAttack, chained;
        /// <summary>Tests and metrics: windows opened, the buds of the last one ("0,2"), phase II combos.</summary>
        public int Windows { get; private set; }
        public string LastOpening { get; private set; } = string.Empty;
        public int Combos { get; private set; }
        /// <summary>A bud that stayed shut this many windows in a row opens with the next one (no surviving nodule is ever out of reach for long).</summary>
        public const int MaxClosedWindows = 2;
        /// <summary>An open bud recoils shut after this many cuts in one window: the rest of the window is for another bud.</summary>
        public const int CutsPerOpening = 3;
        /// <summary>How far (from the attacker's chest) a hit on her body still reaches an open bud.</summary>
        public const float BodyHitReach = 2.0f;
        private readonly List<(MotherAttack2D attack, float weight)> options = new List<(MotherAttack2D, float)>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        // ------------------------------------------------------------------ creation
        /// <summary>Spawns the guardian anchored at <paramref name="floorPoint"/> (centre of her roots on the floor).</summary>
        public static Component Create(string id, string displayName, Vector2 floorPoint, float arenaMinX, float arenaMaxX, int reward)
        {
            if (string.IsNullOrEmpty(id)) id = DefaultId;
            if (GameSession.HasFlag(id))
            {
                // already defeated in this save: the sprout she protected remains
                SpawnSprout(floorPoint);
                return null;
            }
            var go = new GameObject("Madre de las Esporas");
            go.transform.position = floorPoint;
            var boss = go.AddComponent<SporeMotherBoss2D>();
            boss.Id = id;
            boss.minX = arenaMinX;
            boss.maxX = arenaMaxX;
            boss.floorY = floorPoint.y;
            boss.health = go.AddComponent<CombatHealth2D>();
            boss.health.Configure(CombatTeam2D.Hostile, NoduleHealth * 3);
            boss.BuildRig();
            boss.BuildArena();
            boss.health.RefreshRenderers();
            boss.health.Died += boss.OnDied;
            boss.encounter = BossEncounter2D.Attach(go, id, string.IsNullOrEmpty(displayName) ? "Madre de las Esporas" : displayName,
                0, arenaMinX, arenaMaxX, reward);
            if (boss.encounter != null)
            {
                boss.encounter.Subtitle = "GUARDIANA DEL CICLO RESPIRATORIO";
                boss.encounter.PhaseTwoSubtitle = "INFECCIÓN DESCONTROLADA";
            }
            return boss;
        }

        private void Awake()
        {
            Instance = this;
            director = GameplayDirector2D.Instance;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (health != null) health.Died -= OnDied;
            ClearHazards();
        }

        private SpriteRenderer Part(string name, Transform parent, Vector2 pivot, Vector2 local, float worldHeight, int order, bool flip = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var r = go.AddComponent<SpriteRenderer>();
            var tex = Resources.Load<Texture2D>("Npcs/" + Art + name);
            r.sprite = tex != null ? NpcArt2D.Get(Art + name, pivot, tex.height / worldHeight) : WorldArt2D.Get("glow_soft");
            r.sortingOrder = order;
            r.flipX = flip;
            return r;
        }

        private void Tissue(SpriteRenderer r)
        {
            tissue.Add(r);
            tissueBase.Add(r.color);
        }

        private void BuildRig()
        {
            rig = MotherRig2D.TryCreate(this);
            if (rig != null)
            {
                // the articulated guardian; the three nodules keep their places, colliders and health
                rootsT = rig.Roots;
                upper = rig.Upper;
                crown = rig.Crown;
                nodules.Add(SporeNodule2D.CreateArticulated(this, 0, upper, new Vector2(-1.75f, -.55f), rig.NoduleCanvas));
                nodules.Add(SporeNodule2D.CreateArticulated(this, 1, upper, new Vector2(1.75f, -.55f), rig.NoduleCanvas));
                nodules.Add(SporeNodule2D.CreateArticulated(this, 2, rootsT, new Vector2(0f, .95f), rig.NoduleCanvas));
                foreach (var n in nodules) n.SetOpen(false, true);
                return;
            }
            // roots and tentacles anchored in the floor
            rootsT = new GameObject("Roots").transform;
            rootsT.SetParent(transform, false);
            Tissue(Part("roots", rootsT, new Vector2(.5f, .04f), new Vector2(0f, -.2f), 3.4f, 2));
            var tentacleDefs = new (string name, Vector2 at, float h, bool flip, int order)[]
            {
                ("tentacle_1", new Vector2(-2.6f, .2f), 2.4f, false, 1), ("tentacle_2", new Vector2(2.7f, .2f), 2.0f, true, 1),
                ("tentacle_3", new Vector2(-1.6f, .1f), 1.6f, false, 3), ("tentacle_4", new Vector2(1.7f, .1f), 1.4f, true, 3)
            };
            foreach (var t in tentacleDefs)
            {
                var r = Part(t.name, rootsT, new Vector2(.5f, .05f), t.at, t.h, t.order, t.flip);
                tentacles.Add(r.transform);
                Tissue(r);
            }

            // upper body: petals behind, body, crown above, two side nodules
            upper = new GameObject("Upper body").transform;
            upper.SetParent(transform, false);
            upper.localPosition = new Vector3(0f, 4.3f, 0f);
            var petalDefs = new (string name, float angle, bool flip, float h)[]
            {
                ("petal_1", 38f, false, 3.6f), ("petal_3", 72f, false, 3.8f), ("petal_5", 104f, true, 3.4f),
                ("petal_2", -38f, true, 3.6f), ("petal_4", -72f, true, 3.8f), ("petal_6", -104f, false, 3.4f)
            };
            foreach (var p in petalDefs)
            {
                var r = Part(p.name, upper, new Vector2(.5f, .03f), new Vector2(0f, -.2f), p.h, 0, p.flip);
                r.transform.localRotation = Quaternion.Euler(0f, 0f, p.angle);
                petals.Add(r.transform);
                petalBase.Add(p.angle);
                Tissue(r);
            }
            crown = Part("crown", upper, new Vector2(.5f, .08f), new Vector2(0f, 1.25f), 3.0f, 4).transform;
            Tissue(crown.GetComponent<SpriteRenderer>());
            coreGlow = WorldArt2D.CreateSprite("glow_soft", upper, new Vector3(0f, .35f, 0f), 2.6f, new Color(.45f, 1f, .95f, .35f), 4);
            Tissue(Part("body", upper, new Vector2(.5f, .3f), Vector2.zero, 3.4f, 5));
            WorldPickup2D.AddGlow(upper.gameObject, new Color(1f, .55f, .8f), 6f, .55f);

            nodules.Add(SporeNodule2D.Create(this, 0, upper, new Vector2(-1.75f, -.55f), "nodule_a", "pod_a"));
            nodules.Add(SporeNodule2D.Create(this, 1, upper, new Vector2(1.75f, -.55f), "nodule_c", "pod_c"));
            nodules.Add(SporeNodule2D.Create(this, 2, rootsT, new Vector2(0f, .95f), "nodule_b", "pod_b"));
            foreach (var n in nodules) n.SetOpen(false, true);
        }

        internal SpriteRenderer NodulePart(string name, Transform parent, float h, int order) =>
            Part(name, parent, new Vector2(.5f, .5f), Vector2.zero, h, order);

        private void BuildArena()
        {
            // the root curtain that seals the throne behind the protagonists (open until the fight starts)
            var gate = new GameObject("Throne entry roots");
            gate.layer = LevelGeometry2D.GroundLayer;
            gate.transform.SetParent(transform, true);
            gate.transform.position = new Vector3(minX - .3f, floorY + 3.4f, 0f);
            entryWall = gate.AddComponent<BoxCollider2D>();
            entryWall.size = new Vector2(.7f, 6.8f);
            entryWall.enabled = false;
            entryVisual = WorldArt2D.CreateSprite("membrane_gate", gate.transform, Vector3.zero, 7f, new Color(.85f, .62f, 1f, 0f), 2);
        }

        private SpriteRenderer upperSeal;
        private bool upperSealBuilt;

        private void Seal(bool sealedIn)
        {
            if (entryWall == null) return;
            entryWall.enabled = sealedIn;
            // the throne cannot be left over the root curtain: it reaches the ceiling while sealed
            if (sealedIn && !upperSealBuilt) { upperSealBuilt = true; upperSeal = PassageSeal2D.Seal(entryWall, new Color(.85f, .62f, 1f, .8f)); }
            if (upperSeal != null) upperSeal.enabled = sealedIn;
            KeepCompanionInside();
        }

        /// <summary>The companion is never left outside the sealed throne (also after a pending regroup of its follower).</summary>
        private void KeepCompanionInside()
        {
            if (!Sealed || director == null) return;
            var companion = director.Companion;
            if (companion != null && companion.transform.position.x < minX - .05f)
                companion.TryWarpTo(new Vector2(minX + 1.2f, floorY + .1f));
        }

        public static void SpawnSprout(Vector2 floorPoint)
        {
            var go = new GameObject("Madre de las Esporas — brote superviviente");
            go.transform.position = floorPoint;
            var tex = Resources.Load<Texture2D>("Npcs/Village/act2/flora_leaf");
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = tex != null ? NpcArt2D.Get("Village/act2/flora_leaf", new Vector2(.5f, .02f), tex.height / 1.1f) : WorldArt2D.Get("glow_soft");
            r.color = new Color(1f, .82f, .95f, 1f);
            r.sortingOrder = 3;
            WorldPickup2D.AddGlow(go, new Color(.6f, 1f, .85f), 2.2f, .7f);
        }

        // ------------------------------------------------------------------ IBossPhases2D
        public void SetOrigin(Vector2 position) { }

        public void EnterPhaseTwo()
        {
            if (IsPhaseTwo || State == MotherState2D.Dying || State == MotherState2D.Dead) return;
            IsPhaseTwo = true;
            PhaseTransitions++;
            ClearHazards();
            foreach (var n in nodules) n.SetOpen(false);
            Attack = MotherAttack2D.None;
            attackCursor = 0;
            chained = false;
            Enter(MotherState2D.PhaseShift, 2.6f);
            BossCamera2D.Shake(.18f, 1.2f);
            BossAudio2D.Play(BossCue2D.PhaseShift);
            BossAudio2D.SetCombatMusic(2);
            if (gameObject.activeInHierarchy) StartCoroutine(Barks(("Cero", "¡Está empeorando!"), ("Kael", "No está atacando por odio. Tiene miedo.")));
        }

        public void ResetEncounter()
        {
            ClearHazards();
            StopAllCoroutines();
            IsPhaseTwo = false;
            Attack = MotherAttack2D.None;
            attackCursor = 0;
            sick = 0f;
            lastAttack = beforeLastAttack = MotherAttack2D.None;
            for (int i = 0; i < closedFor.Length; i++) closedFor[i] = 0;
            misses.Clear();
            chained = landedThisAttack = false;
            LastOpening = string.Empty;
            foreach (var n in nodules) n.Restore();
            rig?.ResetVisuals();
            Seal(false);
            Enter(MotherState2D.Dormant, 0f);
            BossAudio2D.SetCombatMusic(0);
            BossCamera2D.Release();
        }

        /// <summary>Tests and debugging: start a given attack now.</summary>
        public void ForceAttack(MotherAttack2D attack)
        {
            if (State == MotherState2D.Dying || State == MotherState2D.Dead) return;
            StartTelegraph(attack);
        }

        // ------------------------------------------------------------------ damage routing
        /// <summary>Only the nodules can be hurt; anything else (e.g. a Synchrony wave) is passed to the nearest open nodule.</summary>
        public int ModifyIncomingDamage(int amount, in DamageContext2D context)
        {
            if (routingNoduleDamage) return amount;
            if (context.SourceTeam == CombatTeam2D.Protagonists && Vulnerable)
            {
                // a hit on her body reaches an open bud only from within reach of it (a sword from the floor cannot cut a
                // bud up on her shoulders): where the open buds are is what the player has to read
                Vector2 from = context.Source != null ? (Vector2)context.Source.transform.position + Vector2.up * .9f : (Vector2)transform.position;
                float reach = context.Source is MeleeAttack2D ? BodyHitReach : BodyHitReach + 1.4f;
                SporeNodule2D best = null;
                float bestD = reach * reach;
                foreach (var n in nodules)
                {
                    if (!n.IsOpen || n.Broken) continue;
                    float d = ((Vector2)n.transform.position - from).sqrMagnitude;
                    if (d <= bestD) { bestD = d; best = n; }
                }
                if (best != null) HitNodule(best, amount, context.Source);
            }
            return 0;
        }

        /// <summary>A hit on a nodule: lands only while its bud is open. Returns true when it hurt the guardian.</summary>
        internal bool HitNodule(SporeNodule2D nodule, int amount, Component source)
        {
            if (nodule == null || health == null || health.IsDead) return false;
            if (nodule.Broken) return false;
            if (!nodule.IsOpen || !Vulnerable)
            {
                nodule.Deflect();
                return false;
            }
            if (!nodule.TryTakeHit(amount, out int dealt)) return false;
            rig?.Hurt(nodule.transform.position);
            if (!nodule.Broken && ++nodule.WindowCuts >= CutsPerOpening)
            {
                // the hurt bud snaps shut (seen and heard): the next cuts belong to another open bud, or to the next window
                nodule.SetOpen(false);
                nodule.Deflect();
                BossVfx2D.Ring(nodule.transform.position, new Color(1f, .7f, .85f, .8f), 1.8f, .3f, true);
            }
            routingNoduleDamage = true;
            health.ClearInvulnerability();
            health.ApplyDamage(dealt, CombatTeam2D.Protagonists, Vector2.zero, source);
            health.ClearInvulnerability();
            routingNoduleDamage = false;
            if (nodule.Broken)
            {
                // a nodule bursts: a wet tear and its green spray
                Vector2 np = nodule.transform.position;
                Sfx2D.PlayAt("membrane", np, 1f, .75f);
                Fx2D.Play("fx_burst", np, 2.4f, new Color(.7f, 1f, .45f, .9f), order: 62);
                Fx2D.Play("fx_splash", np, 1.8f, new Color(.75f, 1f, .5f, .9f), order: 62);
            }
            BossAudio2D.Play(BossCue2D.Hurt, .1f);
            if (source is Component c && director != null && director.Active != null && c.gameObject == director.Active.gameObject)
                GameSession.AddEnergyCharge(BalanceConfig.EnergyPerHit);
            if (!introPlayed)
            {
                introPlayed = true;
                if (gameObject.activeInHierarchy) StartCoroutine(Barks(("Cero", "¡Veo los nódulos! ¡Podemos debilitarla!")));
            }
            return true;
        }

        /// <summary>Kael's Corte purificador: cuts an open nodule in reach (2 damage) and dispels toxic clouds.</summary>
        public static bool Purify(Vector2 origin, float range)
        {
            bool any = false;
            foreach (var cloud in FindObjectsByType<MotherSporeCloud2D>())
                if (Vector2.Distance(cloud.transform.position, origin) <= range + cloud.Radius) { cloud.Dispel(); any = true; }
            var boss = Instance;
            if (boss == null) return any;
            foreach (var n in boss.nodules)
                if (Vector2.Distance(n.transform.position, origin) <= range + .5f && boss.HitNodule(n, 2, null)) any = true;
            return any;
        }

        // ------------------------------------------------------------------ state machine
        private void Enter(MotherState2D next, float duration)
        {
            State = next;
            stateTime = 0f;
            stateDuration = duration;
            history.Add(next == MotherState2D.Telegraph || next == MotherState2D.Active ? $"{next}:{Attack}" : next.ToString());
            if (history.Count > 40) history.RemoveAt(0);
        }

        private float breathIn = 2.5f;
        /// <summary>Breaths heard (tests).</summary>
        public int Breaths { get; private set; }

        private void Update()
        {
            float dt = Time.deltaTime;
            Animate(dt);
            if (State == MotherState2D.Dead) return;
            if (State == MotherState2D.Dying)
            {
                stateTime += dt;
                if (stateTime >= stateDuration) FinishDeath();
                return;
            }
            bool engaged = encounter != null && encounter.Engaged && director != null && !director.IsDeathSequence;
            if (State == MotherState2D.Dormant)
            {
                if (engaged) BeginIntro();
                return;
            }
            if (!engaged) return;   // the respawn reset takes care of an abandoned fight
            KeepCompanionInside();
            // her breath, only in the calm between attacks (it never covers a telegraph)
            breathIn -= dt;
            if (breathIn <= 0f && State == MotherState2D.Observe && !director.IsLocked)
            {
                breathIn = Random.Range(6f, 9f);
                if (Sfx2D.PlayAt("boss.breath", (Vector2)transform.position + Vector2.up * 3f, 1f, IsPhaseTwo ? 1.08f : .92f)) Breaths++;
            }
            if (director.IsLocked && State != MotherState2D.Intro && State != MotherState2D.PhaseShift) return;
            stateTime += dt;
            switch (State)
            {
                case MotherState2D.Intro:
                    if (stateTime >= stateDuration) Enter(MotherState2D.Observe, .8f);
                    break;
                case MotherState2D.Observe:
                    if (stateTime >= stateDuration && AutoAttacks) StartTelegraph(NextAttack());
                    break;
                case MotherState2D.Telegraph:
                    if (stateTime >= stateDuration) StartActive();
                    break;
                case MotherState2D.Active:
                    if (stateTime >= stateDuration)
                    {
                        if (IsPhaseTwo && Attack == MotherAttack2D.ToxicCloud && !chained) ChainAfterCloud();
                        else OpenWindow();
                    }
                    break;
                case MotherState2D.Vulnerable:
                    if (stateTime >= stateDuration)
                    {
                        foreach (var n in nodules) n.SetOpen(false);
                        BossAudio2D.Play(BossCue2D.Growl);
                        // fewer buds left, shorter breathers: she fights harder as she weakens
                        Enter(MotherState2D.Observe, (IsPhaseTwo ? .65f : 1.1f) * (1f - .1f * BrokenNodules));
                    }
                    break;
                case MotherState2D.PhaseShift:
                    if (stateTime >= stateDuration) Enter(MotherState2D.Observe, .6f);
                    break;
            }
        }

        private void BeginIntro()
        {
            Seal(true);
            bool full = !GameSession.HasFlag(IntroSeenFlag);
            Enter(MotherState2D.Intro, full ? 3.4f : 1.4f);
            open = 0f;
            BossCamera2D.Frame(6.4f, 1.6f);
            BossCamera2D.Shake(.08f, .8f);
            BossAudio2D.Play(BossCue2D.Roar, .2f);
            BossAudio2D.SetCombatMusic(1);
            if (full)
            {
                GameSession.SetFlag(IntroSeenFlag);
                if (gameObject.activeInHierarchy) StartCoroutine(Barks(("Kael", "¡No te acerques cuando abra sus raíces!")));
            }
        }

        /// <summary>Weighted choice from where the protagonist stands; the same attack never comes twice in a row.</summary>
        private MotherAttack2D NextAttack()
        {
            attackCursor++;
            var a = director != null ? director.Active : null;
            float d = Mathf.Abs(TargetX() - transform.position.x);
            bool near = d < 3.6f;
            bool high = a != null && a.transform.position.y > floorY + 1.6f;
            options.Clear();
            options.Add((MotherAttack2D.SporeRain, near ? 1.4f : 2.4f));
            options.Add((MotherAttack2D.RootEruption, high ? .6f : near ? 2.4f : 2f));
            options.Add((MotherAttack2D.PetalSweep, high ? .4f : near ? 3f : .8f));
            options.Add((MotherAttack2D.SporeVolley, high ? 3.6f : near ? .8f : 2.6f));
            if (IsPhaseTwo) options.Add((MotherAttack2D.ToxicCloud, near ? 1.4f : 2.2f));
            // the body she has left decides how she fights: torn roots (lower bud) weaken the eruptions and she rains from
            // the crown instead; every lost side bud makes the crown fire more; a player up on a lift is answered from above
            bool rootsTorn = nodules.Count > 2 && nodules[2].Broken;
            int sidesLost = (nodules.Count > 0 && nodules[0].Broken ? 1 : 0) + (nodules.Count > 1 && nodules[1].Broken ? 1 : 0);
            for (int i = 0; i < options.Count; i++)
            {
                var (atk, w) = options[i];
                if (rootsTorn && atk == MotherAttack2D.RootEruption) w *= .5f;
                if (rootsTorn && atk == MotherAttack2D.SporeRain) w *= 1.3f;
                if (atk == MotherAttack2D.SporeVolley) w *= 1f + .25f * sidesLost;
                if (high && atk == MotherAttack2D.SporeRain) w *= 1.4f;    // the rain also covers the lifts
                // an attack that missed twice in a row loses half its weight until it lands again
                if (misses.TryGetValue(atk, out int m) && m >= 2) w *= .5f;
                options[i] = (atk, w);
            }
            // never twice in a row, and the one before that weighs less: no learnable A-B-A-B loop
            float Weight((MotherAttack2D attack, float weight) o) => o.attack == lastAttack ? 0f : o.attack == beforeLastAttack ? o.weight * .3f : o.weight;
            float total = 0f;
            foreach (var o in options) total += Weight(o);
            float roll = Random.value * total;
            foreach (var o in options)
            {
                float w = Weight(o);
                if (w <= 0f) continue;
                roll -= w;
                if (roll <= 0f) return o.attack;
            }
            return options[0].attack != lastAttack ? options[0].attack : options[1].attack;
        }

        /// <summary>Where the active protagonist will be in <paramref name="lead"/> seconds (clamped inside the throne).</summary>
        internal float AimX(float lead)
        {
            var a = director != null ? director.Active : null;
            if (a == null) return transform.position.x;
            float x = a.transform.position.x + Mathf.Clamp(a.Velocity.x, -7f, 7f) * lead * .7f;
            return Mathf.Clamp(x, minX + .8f, maxX - .8f);
        }

        /// <summary>Centre of the active protagonist's body (aimed spores).</summary>
        internal Vector2 AimBody(float lead)
        {
            var a = director != null ? director.Active : null;
            if (a == null) return (Vector2)transform.position + Vector2.up;
            Vector2 v = a.Velocity;
            v.x = Mathf.Clamp(v.x, -7f, 7f); v.y = Mathf.Clamp(v.y, -6f, 6f);
            return (Vector2)a.transform.position + Vector2.up * .9f + v * lead * .6f;
        }

        internal Vector2 CrownPoint => crown != null ? (Vector2)crown.position + Vector2.up * .6f : (Vector2)transform.position + Vector2.up * 6f;

        private float TargetX()
        {
            var a = director != null ? director.Active : null;
            return a != null ? Mathf.Clamp(a.transform.position.x, minX + .8f, maxX - .8f) : transform.position.x;
        }

        private void StartTelegraph(MotherAttack2D attack)
        {
            Attack = attack;
            if (attack != lastAttack) beforeLastAttack = lastAttack;
            lastAttack = attack;
            targets.Clear();
            landedThisAttack = false;
            float tele = IsPhaseTwo ? .8f : 1.0f;
            float px = TargetX();
            var spore = new Color(1f, .55f, .85f, .9f);
            switch (attack)
            {
                case MotherAttack2D.SporeRain:
                {
                    // channels across the arena around the protagonist (the pod that hunts them comes on its own,
                    // so the fixed channels leave the protagonist's spot in a gap: one hit at most for standing still)
                    int count = IsPhaseTwo ? 6 : 4;
                    float spacing = (maxX - minX) / (count + (IsPhaseTwo ? 1.2f : 2.2f));
                    float offset = Mathf.Repeat(px - minX + spacing * .5f, spacing);
                    for (float x = minX + offset; x <= maxX - .6f && targets.Count < count; x += spacing)
                        if (x >= minX + .6f) targets.Add(x);
                    foreach (var x in targets) TelegraphMarker2D.Zone(new Vector2(x, floorY), 1.4f, tele + .5f, spore);
                    BossAudio2D.Play(BossCue2D.Swell);
                    break;
                }
                case MotherAttack2D.RootEruption:
                {
                    targets.Add(px);
                    Sfx2D.PlayAt("boss.roots", new Vector2(px, floorY), .75f, .8f);   // the roots strain under the floor
                    int extra = IsPhaseTwo ? 3 : 2;
                    for (int i = 1; targets.Count < 1 + extra && i < 12; i++)
                    {
                        float x = px + (i % 2 == 0 ? 1 : -1) * (2.6f + 1.4f * ((i + 1) / 2));
                        if (x > minX + .7f && x < maxX - .7f && Mathf.Abs(x - transform.position.x) > 1.0f) targets.Add(x);
                    }
                    foreach (var x in targets)
                    {
                        TelegraphMarker2D.Zone(new Vector2(x, floorY), 1.2f, tele + .25f, new Color(1f, .45f, .55f, .9f));
                        MotherRootSpike2D.Bulb(new Vector2(x, floorY), tele);
                    }
                    BossAudio2D.Play(BossCue2D.Windup);
                    BossCamera2D.Shake(.05f, tele);
                    break;
                }
                case MotherAttack2D.PetalSweep:
                {
                    telegraphSide = px < transform.position.x ? -1f : 1f;
                    float edge = telegraphSide < 0 ? minX : maxX;
                    float from = transform.position.x + telegraphSide * .8f;
                    TelegraphMarker2D.Zone(new Vector2((from + edge) * .5f, floorY), Mathf.Abs(edge - from), tele + .4f, new Color(1f, .8f, .9f, .85f));
                    BossAudio2D.Play(BossCue2D.Windup);
                    break;
                }
                case MotherAttack2D.SporeVolley:
                {
                    // the crown swells and glows: aimed spores follow
                    BossVfx2D.Ring(CrownPoint, new Color(1f, .6f, .9f, .85f), 2.6f, tele, true);
                    BossVfx2D.Sparks(CrownPoint, new Color(1f, .7f, .95f, .9f), 10);
                    BossAudio2D.Play(BossCue2D.Charge);
                    break;
                }
                case MotherAttack2D.ToxicCloud:
                {
                    foreach (var old in FindObjectsByType<MotherSporeCloud2D>())
                        if (Mathf.Abs(old.transform.position.x - px) < 3.2f)
                        {
                            float away = px >= old.transform.position.x ? 1f : -1f;
                            float moved = old.transform.position.x + away * 3.4f;
                            if (moved < minX + .9f || moved > maxX - .9f) moved = old.transform.position.x - away * 3.4f;
                            px = Mathf.Clamp(moved, minX + .9f, maxX - .9f);
                        }
                    targets.Add(px);
                    MotherSporeCloud2D.Create(this, new Vector2(px, floorY), tele);
                    // a light rain keeps the arena alive while the cloud matures
                    float off = px > transform.position.x ? -4.5f : 4.5f;
                    float x2 = Mathf.Clamp(px + off, minX + .8f, maxX - .8f);
                    targets.Add(x2);
                    TelegraphMarker2D.Zone(new Vector2(x2, floorY), 1.4f, tele + .5f, spore);
                    BossAudio2D.Play(BossCue2D.Hiss);
                    break;
                }
            }
            Enter(MotherState2D.Telegraph, tele);
        }

        private void StartActive()
        {
            switch (Attack)
            {
                case MotherAttack2D.SporeRain:
                    for (int i = 0; i < targets.Count; i++) MotherSporeDrop2D.Create(this, targets[i], i * .06f);
                    // pods that hover over the protagonist and follow them before they drop
                    MotherSporeDrop2D.CreateAimed(this, .15f);
                    if (IsPhaseTwo) MotherSporeDrop2D.CreateAimed(this, .7f);
                    BossAudio2D.Play(BossCue2D.Burst);
                    Enter(MotherState2D.Active, IsPhaseTwo ? 1.9f : 1.35f);
                    break;
                case MotherAttack2D.RootEruption:
                    for (int i = 0; i < targets.Count; i++) MotherRootSpike2D.Create(this, new Vector2(targets[i], floorY), i == 0 ? 0f : .08f * i);
                    if (targets.Count > 0) Sfx2D.PlayAt("boss.roots", new Vector2(targets[0], floorY), 1f, 1.05f);
                    // follow-up roots chase where the protagonist is now (each with its own bulb first)
                    MotherRootChaser2D.Create(this, IsPhaseTwo ? 3 : 2);
                    BossCamera2D.Shake(.16f, .35f);
                    BossAudio2D.Play(BossCue2D.Impact);
                    Enter(MotherState2D.Active, IsPhaseTwo ? 2.3f : 1.8f);
                    break;
                case MotherAttack2D.PetalSweep:
                {
                    float edge = telegraphSide < 0 ? minX + .3f : maxX - .3f;
                    MotherPetalSweep2D.Create(this, transform.position.x + telegraphSide * .8f, edge, floorY);
                    BossAudio2D.Play(BossCue2D.Swoosh);
                    if (IsPhaseTwo)
                    {
                        // phase II: the other side follows (marked as the first one ends)
                        float other = -telegraphSide;
                        float otherEdge = other < 0 ? minX + .3f : maxX - .3f;
                        float otherFrom = transform.position.x + other * .8f;
                        TelegraphMarker2D.Zone(new Vector2((otherFrom + otherEdge) * .5f, floorY), Mathf.Abs(otherEdge - otherFrom), .85f, new Color(1f, .8f, .9f, .85f));
                        MotherPetalSweep2D.Create(this, otherFrom, otherEdge, floorY, .6f);
                    }
                    Enter(MotherState2D.Active, IsPhaseTwo ? 1.35f : .75f);
                    break;
                }
                case MotherAttack2D.SporeVolley:
                    MotherSporeVolley2D.Create(this, IsPhaseTwo ? 5 : 3, IsPhaseTwo ? .24f : .32f);
                    Enter(MotherState2D.Active, IsPhaseTwo ? 1.6f : 1.3f);
                    break;
                case MotherAttack2D.ToxicCloud:
                    if (targets.Count > 1) MotherSporeDrop2D.Create(this, targets[1], 0f);
                    Enter(MotherState2D.Active, .7f);
                    break;
                default:
                    Enter(MotherState2D.Active, .3f);
                    break;
            }
        }

        private void OpenWindow()
        {
            var from = Attack;
            if (from != MotherAttack2D.None)
                misses[from] = landedThisAttack ? 0 : (misses.TryGetValue(from, out int m) ? m + 1 : 1);
            Attack = MotherAttack2D.None;
            ChooseOpening(from, chained);
            chained = false;
            foreach (var n in nodules) { n.WindowCuts = 0; n.SetOpen(opening.Contains(n.Index)); }
            Windows++;
            LastOpening = string.Join(",", opening);
            BossAudio2D.Play(BossCue2D.Chime);
            Enter(MotherState2D.Vulnerable, IsPhaseTwo ? 2.0f : 2.5f);
        }

        /// <summary>
        /// Which buds open after an attack: what the attack spent. The crown's attacks (rain, volley) open the side buds,
        /// the roots open the lower one, the sweep the bud on the side it swept. Phase II keeps fewer open: the rain opens
        /// only the side bud far from the protagonist, the sweep only its side. A cloud combo opens the lower bud on top of
        /// its follow-up's. Broken buds never count; one kept shut <see cref="MaxClosedWindows"/> windows opens anyway, and a
        /// window never opens nothing while a nodule lives.
        /// </summary>
        private void ChooseOpening(MotherAttack2D from, bool combo)
        {
            opening.Clear();
            float px = TargetX();
            int near = px < transform.position.x ? 0 : 1, far = 1 - near;
            int swept = telegraphSide < 0f ? 0 : 1;
            switch (from)
            {
                case MotherAttack2D.SporeRain: if (IsPhaseTwo) opening.Add(far); else { opening.Add(0); opening.Add(1); } break;
                case MotherAttack2D.SporeVolley: opening.Add(0); opening.Add(1); break;
                case MotherAttack2D.RootEruption: opening.Add(2); break;
                case MotherAttack2D.PetalSweep: opening.Add(swept); if (!IsPhaseTwo) opening.Add(2); break;
                case MotherAttack2D.ToxicCloud: opening.Add(2); break;
                default: opening.Add(0); opening.Add(1); opening.Add(2); break;
            }
            if (combo && !opening.Contains(2)) opening.Add(2);
            opening.RemoveAll(i => i >= nodules.Count || nodules[i].Broken);
            for (int i = 0; i < nodules.Count && i < closedFor.Length; i++)
                if (!nodules[i].Broken && !opening.Contains(i) && closedFor[i] >= MaxClosedWindows) opening.Add(i);
            if (opening.Count == 0)
            {
                int pick = -1;
                for (int i = 0; i < nodules.Count && i < closedFor.Length; i++)
                    if (!nodules[i].Broken && (pick < 0 || closedFor[i] > closedFor[pick])) pick = i;
                if (pick >= 0) opening.Add(pick);
            }
            opening.Sort();
            for (int i = 0; i < nodules.Count && i < closedFor.Length; i++) closedFor[i] = opening.Contains(i) ? 0 : closedFor[i] + 1;
        }

        /// <summary>
        /// Phase II: the cloud is not left alone. The roots answer a protagonist on the floor, the crown one up on a lift
        /// (or the rain when the roots are torn). The follow-up keeps its full telegraph and the window after it is wider.
        /// </summary>
        private void ChainAfterCloud()
        {
            chained = true;
            Combos++;
            var a = director != null ? director.Active : null;
            bool high = a != null && a.transform.position.y > floorY + 1.6f;
            bool rootsTorn = nodules.Count > 2 && nodules[2].Broken;
            var follow = high ? MotherAttack2D.SporeVolley : rootsTorn ? MotherAttack2D.SporeRain : MotherAttack2D.RootEruption;
            StartTelegraph(follow);
        }

        // ------------------------------------------------------------------ hazards
        /// <summary>Hurts the active protagonist if its body overlaps the box (centre/size in world units).</summary>
        // the companion standing in a hazard is hurt too (ProtagonistBodies2D); it never counts as the attack landing on the
        // player (the boss's reading of the fight is unchanged); one hit per blow (≥ 0.9 s apart)
        private float companionHitAt = -10f;

        internal bool HurtActiveIn(Vector2 center, Vector2 size, int amount)
        {
            var mate = ProtagonistBodies2D.ExposedCompanion();
            if (mate != null && Time.time >= companionHitAt + .9f && ProtagonistBodies2D.BodyOverlaps(mate, new Rect(center - size * .5f, size))
                && mate.TryGetComponent(out CombatHealth2D mh)
                && mh.ApplyDamage(amount, CombatTeam2D.Hostile, new Vector2(Mathf.Sign(mate.transform.position.x - center.x) * 3.2f, 3.4f), this))
                companionHitAt = Time.time;
            var a = director != null ? director.Active : null;
            if (a == null || director.IsDeathSequence) return false;
            Vector2 feet = a.transform.position;
            var body = Rect.MinMaxRect(feet.x - .32f, feet.y, feet.x + .32f, feet.y + 1.75f);
            var box = new Rect(center - size * .5f, size);
            if (!body.Overlaps(box)) return false;
            if (!a.TryGetComponent(out CombatHealth2D h)) return false;
            float side = Mathf.Sign(feet.x - center.x);
            bool hurt = h.ApplyDamage(amount, CombatTeam2D.Hostile, new Vector2(side * 3.2f, 3.4f), this);
            if (hurt) landedThisAttack = true;
            return hurt;
        }

        private static void ClearHazards()
        {
            foreach (var h in FindObjectsByType<MotherHazard2D>()) if (h != null) Destroy(h.gameObject);
            foreach (var m in FindObjectsByType<TelegraphMarker2D>()) if (m != null) Destroy(m.gameObject);
        }

        // ------------------------------------------------------------------ death
        private void OnDied(CombatHealth2D h)
        {
            ClearHazards();
            StopAllCoroutines();
            Attack = MotherAttack2D.None;
            foreach (var n in nodules) n.SetOpen(false);
            Enter(MotherState2D.Dying, 3.4f);
            BossCamera2D.Frame(7.2f, .9f);
            BossCamera2D.Shake(.12f, 1.0f);
            BossAudio2D.Play(BossCue2D.Death);
            BossAudio2D.SetCombatMusic(0);
        }

        private void FinishDeath()
        {
            Enter(MotherState2D.Dead, 0f);
            Seal(false);
            BossVfx2D.Ring((Vector2)transform.position + Vector2.up * 4f, new Color(.7f, 1f, .9f, .6f), 7f, 1.4f, false);
            SpawnSprout((Vector2)transform.position + new Vector2(.4f, 0f));
            StartCoroutine(Farewell());
        }

        private IEnumerator Farewell()
        {
            var renderers = GetComponentsInChildren<SpriteRenderer>();
            var start = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) start[i] = renderers[i].color;
            for (float t = 0f; t < 1.6f; t += Time.deltaTime)
            {
                float a = 1f - t / 1.6f;
                for (int i = 0; i < renderers.Length; i++)
                    if (renderers[i] != null) renderers[i].color = new Color(start[i].r, start[i].g, start[i].b, start[i].a * a);
                yield return null;
            }
            foreach (var l in GetComponentsInChildren<Light2D>()) l.enabled = false;
            BossCamera2D.Release();
            var lines = new[]
            {
                Line("Cero", "Solo queríamos salvar el bosque."),
                Line("Kael", "Ella también lo protegía."),
                Line("Cero", "¿Y ahora quién cuidará estas raíces?"),
                Line("Kael", "Nosotros. Hasta que encuentren su propio equilibrio.")
            };
            bool done = false;
            if (director != null) director.PlayDialogue(lines, () => done = true); else done = true;
            while (!done) yield return null;
            GameSession.SetFlag("act2.boss_defeated");
            GameSession.Save(Id);
            director?.ShowMessage("Las raíces del trono se relajan. La Membrana de la Elección espera al este.", 4f);
            Destroy(gameObject, .2f);
        }

        private static DialogueLine2D Line(string speaker, string text) => new DialogueLine2D { speaker = speaker, text = text };

        private IEnumerator Barks(params (string speaker, string text)[] lines)
        {
            foreach (var l in lines)
            {
                director?.ShowMessage($"{l.speaker}: «{l.text}»", 2.8f);
                yield return new WaitForSeconds(2.9f);
            }
        }

        // ------------------------------------------------------------------ animation
        private void Animate(float dt)
        {
            if (rig != null)
            {
                rig.Tick(dt);
                if (entryVisual != null)
                {
                    var gate = entryVisual.color;
                    gate.a = Mathf.MoveTowards(gate.a, Sealed ? .95f : 0f, dt * 2f);
                    entryVisual.color = gate;
                }
                bool over = State == MotherState2D.Dying || State == MotherState2D.Dead;
                if (IsPhaseTwo && !over && Random.value < dt * 2.2f)
                    BossVfx2D.Sparks((Vector2)transform.position + new Vector2(Random.Range(-3.5f, 3.5f), Random.Range(.3f, 3.2f)), new Color(.72f, 1f, .42f, .75f), 2);
                return;
            }
            float t = Time.time;
            float breathRate = IsPhaseTwo ? 2.3f : 1.5f;
            float breath = Mathf.Sin(t * breathRate) + (IsPhaseTwo ? .35f * Mathf.Sin(t * 5.3f) : 0f);
            bool dying = State == MotherState2D.Dying || State == MotherState2D.Dead;
            float targetOpen = State == MotherState2D.Dormant ? .55f : State == MotherState2D.Intro ? Mathf.Clamp01(stateTime / Mathf.Max(.1f, stateDuration)) : 1f;
            float targetLean = State == MotherState2D.Telegraph && Attack == MotherAttack2D.PetalSweep ? telegraphSide * Mathf.Clamp01(stateTime / .4f)
                : State == MotherState2D.Active && Attack == MotherAttack2D.PetalSweep ? telegraphSide * .4f : 0f;
            float raise = State == MotherState2D.Telegraph && (Attack == MotherAttack2D.SporeRain || Attack == MotherAttack2D.ToxicCloud) ? 1f : 0f;
            float exposed = State == MotherState2D.Vulnerable ? 1f : 0f;
            open = Mathf.MoveTowards(open, targetOpen, dt * 1.2f);
            lean = Mathf.MoveTowards(lean, targetLean, dt * 3f);
            droop = Mathf.MoveTowards(droop, dying ? 1f : 0f, dt * .45f);
            sick = Mathf.MoveTowards(sick, IsPhaseTwo ? 1f : 0f, dt * .5f);

            if (upper != null)
            {
                upper.localPosition = new Vector3(lean * .35f, 4.3f + .08f * breath - .35f * exposed - 1.4f * droop, 0f);
                upper.localRotation = Quaternion.Euler(0f, 0f, -lean * 9f + droop * 6f);
                float s = 1f + .025f * breath;
                upper.localScale = new Vector3(s, s, 1f);
            }
            for (int i = 0; i < petals.Count; i++)
            {
                float side = Mathf.Sign(petalBase[i]);
                float spread = Mathf.Lerp(.45f, 1f, open) + .12f * exposed + .1f * raise;
                float angle = petalBase[i] * spread + side * 4f * Mathf.Sin(t * breathRate + i * .7f) - side * 55f * droop;
                if (State == MotherState2D.Telegraph && Attack == MotherAttack2D.PetalSweep && side == telegraphSide)
                    angle += side * 14f * Mathf.Clamp01(stateTime / .4f);
                petals[i].localRotation = Quaternion.Euler(0f, 0f, angle);
            }
            if (crown != null)
            {
                crown.localRotation = Quaternion.Euler(0f, 0f, 3f * Mathf.Sin(t * .9f) + droop * 25f);
                float cs = 1f + .12f * raise + .03f * breath;
                crown.localScale = new Vector3(cs, cs * (1f - .3f * droop), 1f);
            }
            for (int i = 0; i < tentacles.Count; i++)
                tentacles[i].localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 1f : -1f) * (6f * Mathf.Sin(t * 1.8f + i) - 30f * droop));
            if (rootsT != null)
            {
                bool rumble = State == MotherState2D.Telegraph && Attack == MotherAttack2D.RootEruption;
                rootsT.localPosition = new Vector3(rumble ? Mathf.Sin(t * 60f) * .04f : 0f, 0f, 0f);
                rootsT.localScale = new Vector3(1f, 1f + .02f * breath - .12f * droop, 1f);
            }
            // fase II: infected veins spread through the tissue (tint), the core glow turns sickly green
            var sickTint = new Color(.78f, 1f, .74f, 1f);
            for (int i = 0; i < tissue.Count; i++)
            {
                if (tissue[i] == null || dying) continue;
                var b = tissueBase[i];
                var c = Color.Lerp(b, b * sickTint, sick);
                c.a = b.a;
                tissue[i].color = c;
            }
            if (coreGlow != null && !dying)
                coreGlow.color = Color.Lerp(new Color(.45f, 1f, .95f, .3f), new Color(.65f, 1f, .35f, .45f), sick) * new Color(1f, 1f, 1f, .8f + .2f * breath);
            if (entryVisual != null)
            {
                var ec = entryVisual.color;
                ec.a = Mathf.MoveTowards(ec.a, Sealed ? .95f : 0f, dt * 2f);
                entryVisual.color = ec;
            }
            if (IsPhaseTwo && !dying && Random.value < dt * 3f)
                BossVfx2D.Sparks((Vector2)transform.position + new Vector2(Random.Range(-3f, 3f), Random.Range(3f, 7.5f)), new Color(.75f, 1f, .4f, .8f), 2);
        }
    }

    /// <summary>One of the guardian's three vulnerable organs, covered by a spore bud that opens in the windows.</summary>
    public sealed class SporeNodule2D : MonoBehaviour, ISwordCuttable2D
    {
        public int Index { get; private set; }
        public int Health { get; private set; }
        public bool IsOpen { get; private set; }
        /// <summary>Cuts taken since its bud last opened (it recoils shut at <see cref="SporeMotherBoss2D.CutsPerOpening"/>).</summary>
        public int WindowCuts { get; internal set; }
        public bool Broken => Health <= 0;

        private SporeMotherBoss2D boss;
        private SpriteRenderer core, bud, halo;
        // articulated rig: closed, open, damaged, destroyed (one registration, cross-faded) and a crack overlay
        private SpriteRenderer[] states;
        private SpriteRenderer crack;
        private int shown = -1, previous = -1;
        private float stateBlend = 1f, pop;
        /// <summary>Tests: 0 closed, 1 open, 2 damaged, 3 destroyed (articulated rig only; -1 otherwise).</summary>
        public int VisualState => states != null ? shown : -1;
        private Light2D glow;
        private float openT, hitCooldown, deflectCooldown, flash;

        internal static SporeNodule2D Create(SporeMotherBoss2D boss, int index, Transform parent, Vector2 local, string coreArt, string budArt)
        {
            var go = new GameObject($"Nodule {index}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var n = go.AddComponent<SporeNodule2D>();
            n.boss = boss;
            n.Index = index;
            n.Health = SporeMotherBoss2D.NoduleHealth;
            n.halo = WorldArt2D.CreateSprite("glow_soft", go.transform, Vector3.zero, 1.9f, new Color(.4f, 1f, .95f, 0f), 6);
            n.core = boss.NodulePart(coreArt, go.transform, 1.0f, 7);
            n.bud = boss.NodulePart(budArt, go.transform, 1.35f, 8);
            n.glow = WorldPickup2D.AddGlow(go, new Color(.35f, 1f, .95f), 2.2f, 0f);
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = .72f;
            return n;
        }

        /// <summary>A nodule drawn with the four production states (Production_Assets/Nodules), same place, collider and health.</summary>
        internal static SporeNodule2D CreateArticulated(SporeMotherBoss2D boss, int index, Transform parent, Vector2 local, float canvas)
        {
            var go = new GameObject($"Nodule {index}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var n = go.AddComponent<SporeNodule2D>();
            n.boss = boss;
            n.Index = index;
            n.Health = SporeMotherBoss2D.NoduleHealth;
            n.halo = WorldArt2D.CreateSprite("glow_soft", go.transform, Vector3.zero, 2.1f, new Color(.4f, 1f, .95f, 0f), 118);
            var files = new[] { "nodule_cerrado", "nodule_abierto", "nodule_danado", "nodule_destruido" };
            n.states = new SpriteRenderer[files.Length];
            for (int i = 0; i < files.Length; i++)
            {
                n.states[i] = MotherRig2D.Sprite(files[i], go.transform, new Vector2(.5f, .5f), canvas, 120);
                n.states[i].enabled = i == 0;
            }
            n.shown = 0;
            n.crack = MotherRig2D.Sprite("nodule_crack", go.transform, new Vector2(.5f, .5f), canvas * 724f / 1024f, 124);
            n.crack.color = new Color(1f, 1f, 1f, 0f);
            n.glow = WorldPickup2D.AddGlow(go, new Color(.35f, 1f, .95f), 2.2f, 0f);
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = .72f;
            return n;
        }

        public void OnSwordCut(MeleeAttack2D attacker, Vector2 direction) => boss.HitNodule(this, 1, attacker);

        internal void SetOpen(bool open, bool instant = false)
        {
            if (Broken) open = false;
            IsOpen = open;
            if (instant) openT = open ? 1f : 0f;
            if (open) BossVfx2D.Sparks(transform.position, new Color(.5f, 1f, .95f, .9f), 6);
        }

        internal bool TryTakeHit(int amount, out int dealt)
        {
            dealt = 0;
            if (hitCooldown > 0f || Broken) return false;
            hitCooldown = .2f;
            dealt = Mathf.Min(amount, Health);
            Health -= dealt;
            flash = 1f;
            BossVfx2D.Sparks(transform.position, new Color(.6f, 1f, 1f, 1f), 10);
            if (Broken)
            {
                IsOpen = false;
                BossVfx2D.Ring(transform.position, new Color(.6f, 1f, .95f, .8f), 2.4f, .5f, true);
                BossCamera2D.Shake(.1f, .3f);
            }
            return dealt > 0;
        }

        internal void Deflect()
        {
            if (deflectCooldown > 0f) return;
            deflectCooldown = .25f;
            BossVfx2D.Sparks(transform.position, new Color(1f, .8f, .9f, .7f), 4);
            BossAudio2D.Play(BossCue2D.Parry);
        }

        internal void Restore()
        {
            Health = SporeMotherBoss2D.NoduleHealth;
            IsOpen = false;
            WindowCuts = 0;
            openT = 0f;
            if (states != null) { shown = 0; previous = -1; stateBlend = 1f; pop = 0f; }
        }

        /// <summary>The four production states: closed bud, open (vulnerable), damaged (open after taking hits) and
        /// destroyed (for good: a broken nodule never looks whole again, also in phase II). A hit pops it, every change
        /// is a short cross-fade over the previous state, never a bare swap.</summary>
        private void UpdateArticulated(float dt, float pulse, bool sick)
        {
            int target = Broken ? 3 : IsOpen ? (Health < SporeMotherBoss2D.NoduleHealth ? 2 : 1) : 0;
            if (target != shown)
            {
                previous = shown;
                shown = target;
                stateBlend = 0f;
                if (target != 0) pop = 1f;
            }
            stateBlend = Mathf.MoveTowards(stateBlend, 1f, dt / .16f);
            pop = Mathf.MoveTowards(pop, 0f, dt * 3.5f);
            var tint = sick && !Broken ? new Color(.88f, 1f, .84f, 1f) : Color.white;
            for (int i = 0; i < states.Length; i++)
            {
                var r = states[i];
                if (i == shown) { r.enabled = true; r.sortingOrder = 121; r.color = new Color(tint.r, tint.g, tint.b, stateBlend); }
                else if (i == previous && stateBlend < 1f) { r.enabled = true; r.sortingOrder = 120; r.color = tint; }
                else r.enabled = false;
            }
            float s = 1f + .09f * Mathf.Sin(pop * Mathf.PI) + (IsOpen ? .035f * pulse : 0f) - .12f * flash;
            transform.localScale = new Vector3(s, s, 1f);
            // a closed bud that already took hits shows its crack (the damage is never forgotten)
            float crackA = !Broken && !IsOpen && Health < SporeMotherBoss2D.NoduleHealth ? .9f : 0f;
            var cc = crack.color;
            crack.color = new Color(1f, 1f, 1f, Mathf.MoveTowards(cc.a, crackA, dt * 4f));
            if (Broken)
            {
                halo.color = new Color(0f, 0f, 0f, 0f);
                if (glow != null) glow.intensity = 0f;
                return;
            }
            halo.color = (sick ? new Color(.55f, 1f, .6f, 1f) : new Color(.4f, 1f, .95f, 1f)) * new Color(1f, 1f, 1f, (.1f + .5f * openT) * (.6f + .4f * pulse));
            if (glow != null) glow.intensity = .15f + 1.0f * openT * (.7f + .3f * pulse);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            hitCooldown -= dt;
            deflectCooldown -= dt;
            flash = Mathf.MoveTowards(flash, 0f, dt * 5f);
            openT = Mathf.MoveTowards(openT, IsOpen ? 1f : 0f, dt * 4f);
            float pulse = .5f + .5f * Mathf.Sin(Time.time * (2.4f + Index * .9f));   // three distinct heartbeats
            bool sick = boss != null && boss.IsPhaseTwo;
            if (states != null) { UpdateArticulated(dt, pulse, sick); return; }
            var live = sick ? new Color(.7f, 1f, .55f, 1f) : Color.white;
            if (Broken)
            {
                core.color = new Color(.35f, .42f, .4f, .9f);
                core.transform.localScale = Vector3.one * .78f;
                bud.color = new Color(.55f, .45f, .5f, .75f);
                bud.transform.localScale = Vector3.one * .9f;
                halo.color = new Color(0f, 0f, 0f, 0f);
                if (glow != null) glow.intensity = 0f;
                return;
            }
            core.color = Color.Lerp(new Color(.45f, .6f, .65f, 1f), live, .4f + .6f * openT) + new Color(flash, flash, flash, 0f);
            core.transform.localScale = Vector3.one * (Mathf.Lerp(.7f, 1f, openT) + .05f * pulse);
            bud.color = new Color(1f, 1f, 1f, 1f - openT);
            bud.transform.localScale = Vector3.one * Mathf.Lerp(1f, 1.6f, openT);
            halo.color = (sick ? new Color(.6f, 1f, .4f, 1f) : new Color(.4f, 1f, .95f, 1f)) * new Color(1f, 1f, 1f, (.15f + .45f * openT) * (.6f + .4f * pulse));
            if (glow != null) glow.intensity = .2f + .9f * openT * (.7f + .3f * pulse);
        }
    }

    /// <summary>Base of the guardian's hazards (cleared on reset, phase change and death).</summary>
    public abstract class MotherHazard2D : MonoBehaviour
    {
        protected SporeMotherBoss2D Boss;
        protected bool HitDone;
    }

    /// <summary>Spore sac falling along a marked channel; hurts once on its way down or on impact.</summary>
    public sealed class MotherSporeDrop2D : MotherHazard2D
    {
        private float x, delay, age, hover;
        private bool aimed;
        private TelegraphMarker2D marker;
        private SpriteRenderer pod;
        private const float Fall = .45f, Height = 9.5f, Hover = .6f;

        /// <summary>A pod that appears over the protagonist, follows them while it hovers (marked on the floor) and then drops.</summary>
        public static MotherSporeDrop2D CreateAimed(SporeMotherBoss2D boss, float delay)
        {
            var d = Create(boss, boss.AimX(0f), delay);
            d.aimed = true;
            d.hover = Hover;
            return d;
        }

        public static MotherSporeDrop2D Create(SporeMotherBoss2D boss, float x, float delay)
        {
            var go = new GameObject("Spore drop");
            var d = go.AddComponent<MotherSporeDrop2D>();
            d.Boss = boss;
            d.x = x;
            d.delay = delay;
            go.transform.position = new Vector3(x, boss.FloorY + Height, 0f);
            d.pod = go.AddComponent<SpriteRenderer>();
            var tex = Resources.Load<Texture2D>("Npcs/Village/act2/boss/mother_pod_d");
            d.pod.sprite = tex != null ? NpcArt2D.Get("Village/act2/boss/mother_pod_d", new Vector2(.5f, .5f), tex.height / .9f) : WorldArt2D.Get("glow_soft");
            d.pod.sortingOrder = 9;
            d.pod.enabled = false;
            return d;
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age < delay) return;
            pod.enabled = true;
            if (aimed && age < delay + hover)
            {
                // hovering: it follows the protagonist, the floor marker with it; it locks for the last instant
                if (marker == null) marker = TelegraphMarker2D.Zone(new Vector2(x, Boss.FloorY), 1.4f, hover + Fall, new Color(1f, .55f, .85f, .9f));
                if (age < delay + hover - .15f) x = Mathf.MoveTowards(x, Boss.AimX(Fall), 8f * Time.deltaTime);
                transform.position = new Vector3(x, Boss.FloorY + Height, 0f);
                if (marker != null) marker.transform.position = new Vector3(x, Boss.FloorY + .12f, 0f);
                return;
            }
            float u = Mathf.Clamp01((age - delay - (aimed ? hover : 0f)) / Fall);
            float y = Boss.FloorY + Height * (1f - u * u);
            transform.position = new Vector3(x, y, 0f);
            if (!HitDone && Boss.HurtActiveIn(new Vector2(x, y), new Vector2(.9f, .9f), SporeMotherBoss2D.ContactDamage)) HitDone = true;
            if (u < 1f) return;
            if (!HitDone) Boss.HurtActiveIn(new Vector2(x, Boss.FloorY + 1f), new Vector2(1.3f, 2.1f), SporeMotherBoss2D.ContactDamage);
            BossVfx2D.Sparks(new Vector2(x, Boss.FloorY + .3f), new Color(1f, .6f, .9f, .9f), 12);
            BossVfx2D.Ring(new Vector2(x, Boss.FloorY + .4f), new Color(1f, .6f, .85f, .7f), 1.8f, .35f, false);
            Destroy(gameObject);
        }
    }

    /// <summary>A root bursting from a pulsing bulb on the floor; jump or step away and strike after.</summary>
    public sealed class MotherRootSpike2D : MotherHazard2D
    {
        private float delay, age;
        private Transform spike;
        private const float Rise = .12f, Hold = .5f, Retract = .28f, SpikeHeight = 2.7f;

        public static void Bulb(Vector2 at, float seconds)
        {
            var go = new GameObject("Root bulb");
            go.transform.position = at + new Vector2(0f, .15f);
            var b = go.AddComponent<MotherBulb2D>();
            b.Life = seconds;
        }

        public static MotherRootSpike2D Create(SporeMotherBoss2D boss, Vector2 at, float delay)
        {
            var go = new GameObject("Root spike");
            go.transform.position = at;
            var r = go.AddComponent<MotherRootSpike2D>();
            r.Boss = boss;
            r.delay = delay;
            var tex = Resources.Load<Texture2D>("Npcs/Village/act2/boss/mother_tentacle_1");
            var s = new GameObject("Spike");
            s.transform.SetParent(go.transform, false);
            var sr = s.AddComponent<SpriteRenderer>();
            sr.sprite = tex != null ? NpcArt2D.Get("Village/act2/boss/mother_tentacle_1", new Vector2(.5f, .02f), tex.height / SpikeHeight) : WorldArt2D.Get("glow_soft");
            sr.sortingOrder = 9;
            r.spike = s.transform;
            r.spike.localScale = new Vector3(1f, .02f, 1f);
            return r;
        }

        private void Update()
        {
            age += Time.deltaTime;
            float t = age - delay;
            if (t < 0f) return;
            float h = t < Rise ? t / Rise : t < Rise + Hold ? 1f : 1f - (t - Rise - Hold) / Retract;
            spike.localScale = new Vector3(1f, Mathf.Max(.02f, h), 1f);
            if (t < Rise + .02f && t >= 0f && age - Time.deltaTime - delay < 0f)
                BossVfx2D.Debris(transform.position, 0, 6);
            if (!HitDone && h > .55f && t < Rise + Hold)
                HitDone = Boss.HurtActiveIn((Vector2)transform.position + new Vector2(0f, SpikeHeight * .5f * h), new Vector2(1.0f, SpikeHeight * h), SporeMotherBoss2D.ContactDamage);
            if (t >= Rise + Hold + Retract) Destroy(gameObject);
        }
    }

    /// <summary>Pulsing bulb that announces a root eruption.</summary>
    public sealed class MotherBulb2D : MotherHazard2D
    {
        public float Life = 1f;
        private float age;
        private SpriteRenderer sprite;

        private void Start()
        {
            sprite = WorldArt2D.CreateSprite("glow_soft", transform, Vector3.zero, .9f, new Color(1f, .45f, .6f, .9f), 9);
        }

        private void Update()
        {
            age += Time.deltaTime;
            float u = age / Mathf.Max(.1f, Life);
            float s = .5f + .7f * u + .15f * Mathf.Sin(age * (14f + 20f * u));
            transform.localScale = new Vector3(s, s * .7f, 1f);
            if (age >= Life) Destroy(gameObject);
        }
    }

    /// <summary>Great petal sweeping low across one side of the throne: jump over it.</summary>
    public sealed class MotherPetalSweep2D : MotherHazard2D
    {
        private float from, to, floorY, age;
        private const float Duration = .5f;

        public static MotherPetalSweep2D Create(SporeMotherBoss2D boss, float from, float to, float floorY, float delay)
        {
            var p = Create(boss, from, to, floorY);
            p.age = -delay;
            p.GetComponent<SpriteRenderer>().enabled = delay <= 0f;
            return p;
        }

        public static MotherPetalSweep2D Create(SporeMotherBoss2D boss, float from, float to, float floorY)
        {
            var go = new GameObject("Petal sweep");
            var p = go.AddComponent<MotherPetalSweep2D>();
            p.Boss = boss;
            p.from = from;
            p.to = to;
            p.floorY = floorY;
            go.transform.position = new Vector3(from, floorY + .7f, 0f);
            var tex = Resources.Load<Texture2D>("Npcs/Village/act2/boss/mother_petal_5");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = tex != null ? NpcArt2D.Get("Village/act2/boss/mother_petal_5", new Vector2(.5f, .5f), tex.height / 1.5f) : WorldArt2D.Get("glow_soft");
            sr.sortingOrder = 9;
            sr.flipX = to < from;
            sr.color = new Color(1f, .85f, .95f, 1f);
            return p;
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age < 0f) return;
            var sr = GetComponent<SpriteRenderer>();
            if (!sr.enabled) sr.enabled = true;
            float u = Mathf.Clamp01(age / Duration);
            float x = Mathf.Lerp(from, to, u * (2f - u));
            transform.position = new Vector3(x, floorY + .7f, 0f);
            if (!HitDone) HitDone = Boss.HurtActiveIn(new Vector2(x, floorY + .6f), new Vector2(1.6f, 1.2f), SporeMotherBoss2D.ContactDamage);
            if (Random.value < .5f) BossVfx2D.Sparks(new Vector2(x, floorY + .3f), new Color(1f, .7f, .9f, .7f), 1);
            if (u >= 1f) Destroy(gameObject, .1f);
        }
    }

    /// <summary>Follow-up roots: each reads where the protagonist is now, swells a bulb there and erupts a moment later.</summary>
    public sealed class MotherRootChaser2D : MotherHazard2D
    {
        private int remaining;
        private float timer;
        private const float Interval = .5f, Warning = .42f;

        public static MotherRootChaser2D Create(SporeMotherBoss2D boss, int count)
        {
            var go = new GameObject("Root chaser");
            var c = go.AddComponent<MotherRootChaser2D>();
            c.Boss = boss;
            c.remaining = count;
            c.timer = Interval;
            return c;
        }

        private void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = Interval;
            float x = Boss.AimX(Warning);
            if (Mathf.Abs(x - Boss.transform.position.x) > 1f)
            {
                var at = new Vector2(x, Boss.FloorY);
                TelegraphMarker2D.Zone(at, 1.2f, Warning + .2f, new Color(1f, .45f, .55f, .9f));
                MotherRootSpike2D.Bulb(at, Warning);
                MotherRootSpike2D.Create(Boss, at, Warning);
                BossAudio2D.Play(BossCue2D.Windup);
            }
            if (--remaining <= 0) Destroy(gameObject);
        }
    }

    /// <summary>The crown fires spores straight at the protagonist, re-aiming before each one.</summary>
    public sealed class MotherSporeVolley2D : MotherHazard2D
    {
        private int remaining;
        private float interval, timer;

        public static MotherSporeVolley2D Create(SporeMotherBoss2D boss, int count, float interval)
        {
            var go = new GameObject("Spore volley");
            var v = go.AddComponent<MotherSporeVolley2D>();
            v.Boss = boss;
            v.remaining = count;
            v.interval = interval;
            return v;
        }

        private void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = interval;
            Vector2 from = Boss.CrownPoint;
            Vector2 aim = Boss.AimBody(Vector2.Distance(from, Boss.AimBody(0f)) / MotherSporeShot2D.Speed);
            MotherSporeShot2D.Create(Boss, from, aim);
            BossAudio2D.Play(BossCue2D.Orb);
            if (--remaining <= 0) Destroy(gameObject);
        }
    }

    /// <summary>An aimed spore: flies straight, hurts once on contact, bursts on tissue or after a while.</summary>
    public sealed class MotherSporeShot2D : MotherHazard2D
    {
        public const float Speed = 8.5f;
        private Vector2 velocity;
        private float life = 3f;
        private static readonly RaycastHit2D[] hits = new RaycastHit2D[4];

        public static MotherSporeShot2D Create(SporeMotherBoss2D boss, Vector2 from, Vector2 to)
        {
            var go = new GameObject("Aimed spore");
            go.transform.position = from;
            var s = go.AddComponent<MotherSporeShot2D>();
            s.Boss = boss;
            Vector2 dir = to - from;
            s.velocity = (dir.sqrMagnitude > .01f ? dir.normalized : Vector2.down) * Speed;
            var tex = Resources.Load<Texture2D>("Npcs/Village/act2/boss/mother_pod_d");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = tex != null ? NpcArt2D.Get("Village/act2/boss/mother_pod_d", new Vector2(.5f, .5f), tex.height / .55f) : WorldArt2D.Get("glow_soft");
            sr.sortingOrder = 30;
            sr.color = new Color(1f, .8f, .95f, 1f);
            WorldPickup2D.AddGlow(go, new Color(1f, .5f, .85f), 1.4f, .9f);
            return s;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            life -= dt;
            Vector2 p = transform.position;
            Vector2 step = velocity * dt;
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(1 << LevelGeometry2D.GroundLayer);
            int n = Physics2D.Raycast(p, step.normalized, filter, hits, step.magnitude);
            bool wall = false;
            for (int i = 0; i < n; i++)
                if (hits[i].collider != null && !hits[i].collider.usedByEffector && !hits[i].collider.transform.IsChildOf(Boss.transform)) { wall = true; break; }
            p += step;
            transform.position = p;
            transform.Rotate(0f, 0f, 260f * dt);
            if (Random.value < .4f) BossVfx2D.Sparks(p, new Color(1f, .6f, .9f, .6f), 1);
            if (!HitDone && Boss.HurtActiveIn(p, new Vector2(.6f, .6f), SporeMotherBoss2D.ContactDamage)) { HitDone = true; Burst(p); return; }
            if (wall || life <= 0f) Burst(p);
        }

        private void Burst(Vector2 p)
        {
            BossVfx2D.Ring(p, new Color(1f, .6f, .85f, .7f), 1.2f, .25f, false);
            Destroy(gameObject);
        }
    }

    /// <summary>A spore that rises, turns green and expands into a lingering toxic cloud. Kael's purifying cut dispels it.</summary>
    public sealed class MotherSporeCloud2D : MotherHazard2D
    {
        public float Radius => radius;
        private float delay, age, radius, tick, dispel = -1f;
        private SpriteRenderer cloud, seed;
        private const float Life = 5.5f, MaxRadius = 1.7f;

        public static MotherSporeCloud2D Create(SporeMotherBoss2D boss, Vector2 floorPoint, float delay)
        {
            var existing = FindObjectsByType<MotherSporeCloud2D>();
            if (existing.Length >= SporeMotherBoss2D.MaxClouds) Destroy(existing[0].gameObject);
            var go = new GameObject("Toxic spore cloud");
            go.transform.position = floorPoint + new Vector2(0f, 1.1f);
            var c = go.AddComponent<MotherSporeCloud2D>();
            c.Boss = boss;
            c.delay = delay;
            c.cloud = WorldArt2D.CreateSprite("glow_soft", go.transform, Vector3.zero, 1f, new Color(.65f, 1f, .35f, 0f), 9);
            c.seed = WorldArt2D.CreateSprite("glow_soft", go.transform, new Vector3(0f, -.9f, 0f), .5f, new Color(1f, .6f, .9f, .9f), 10);
            return c;
        }

        public void Dispel()
        {
            if (dispel >= 0f) return;
            dispel = 0f;
            BossVfx2D.Ring(transform.position, new Color(.55f, 1f, 1f, .9f), radius * 2.4f + 1f, .4f, true);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (dispel >= 0f)
            {
                dispel += dt;
                radius = Mathf.MoveTowards(radius, 0f, dt * 5f);
                SetSize(radius, .5f * (1f - dispel / .4f));
                if (dispel >= .4f) Destroy(gameObject);
                return;
            }
            if (age < delay)
            {
                // the spore rises and changes colour (pink → green) before it bursts
                float u = age / delay;
                seed.transform.localPosition = new Vector3(0f, -.9f + .9f * u, 0f);
                seed.color = Color.Lerp(new Color(1f, .6f, .9f, .9f), new Color(.7f, 1f, .35f, 1f), u);
                return;
            }
            if (seed != null) { Destroy(seed.gameObject); seed = null; }
            radius = Mathf.MoveTowards(radius, MaxRadius, dt * 4f);
            float fade = age > delay + Life - .6f ? Mathf.Clamp01((delay + Life - age) / .6f) : 1f;
            SetSize(radius, .55f * fade);
            tick -= dt;
            if (tick <= 0f && radius > .8f && fade > .3f && Boss.HurtActiveIn(transform.position, new Vector2(radius * 1.5f, radius * 1.5f), SporeMotherBoss2D.ContactDamage))
                tick = 1.2f;
            if (Random.value < dt * 6f)
                BossVfx2D.Sparks((Vector2)transform.position + Random.insideUnitCircle * radius, new Color(.7f, 1f, .4f, .6f), 1);
            if (age >= delay + Life) Destroy(gameObject);
        }

        private void SetSize(float r, float alpha)
        {
            if (cloud == null) return;
            float h = Mathf.Max(.01f, cloud.sprite.bounds.size.y);
            cloud.transform.localScale = Vector3.one * (r * 2.4f / h);
            cloud.color = new Color(.62f, 1f, .32f, alpha);
        }
    }
}
