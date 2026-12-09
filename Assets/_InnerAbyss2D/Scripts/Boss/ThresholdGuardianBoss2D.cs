using System.Collections;
using System.Collections.Generic;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    public enum GuardianState2D { Dormant, Intro, Stalk, Telegraph, Active, Recover, Guard, GuardOpen, Riposte, Stunned, PhaseShift, Dying, Dead }
    public enum GuardianAttack2D { None, DashCut, PiercingFall, CrossCuts, Guard, Execution }

    /// <summary>
    /// Guardián del Umbral (Acto III, C20 · Arena del Guardián): the defender of the records that hide Cero's origin.
    /// A fast organic duelist, 1.6–1.9 × Cero's height. Drawn by the articulated rig <see cref="GuardianRig2D"/> (Codex's
    /// production pieces in Resources/Enemies/act3/guardian_v2: pelvis, torso, head and visor, red core, arms and legs in
    /// three segments, three-link blade-wings, phase II visor/core/torn tips and cracks) when its art is present; otherwise
    /// by the earlier reference figure cut into a body and two blade-wing groups (Resources/Enemies/act3/guardian_*.png),
    /// kept as fallback and for comparison. Script §7:
    ///  1. Corte de avance: shoulder back + blade flash → a fast line → recovery with its back exposed.
    ///  2. Caída perforante: leaps, marks its landing on the floor (the mark follows the protagonist, then LOCKS), drops
    ///     straight down on the mark — never homing after the lock.
    ///  3. Cortes cruzados inversos: two cuts with different rhythm; the second comes back on a different path (high/behind).
    ///  4. Contraataque / guardia: a very visible guard. Striking it triggers a riposte (Kael can parry it); waiting it out
    ///     opens a window (×1.5 damage).
    ///  5. Ejecución del Umbral (phase II): long universal tell (flash, sound, lane across the arena) and a lunge that
    ///     crosses the arena; survived with Cero's evade or Kael's parry (real collisions), punished afterwards.
    /// Phase I (100–50 %): the three cuts + guard. Phase II (50–0 %): faster, Execution (its first tell is the longest).
    /// Closing: when it is about to fall it launches a last, desperate Execution and stays open afterwards; the final blow
    /// is a normal hit, not a QTE. Difficulty comes from patterns, not health. It never targets the companion.
    /// </summary>
    public sealed class ThresholdGuardianBoss2D : MonoBehaviour, IBossPhases2D, IStaggerable2D, IDamageModifier2D
    {
        public const string DefaultId = "act3.boss.threshold_guardian";
        public const int MaxHealth = 26;
        public const float BodyHeight = 3.3f;
        private const string Art = "Enemies/act3/guardian_";

        public static ThresholdGuardianBoss2D Instance { get; private set; }

        public string Id { get; private set; }
        public string IntroSeenFlag => Id + ".intro_seen";
        public GuardianState2D State { get; private set; } = GuardianState2D.Dormant;
        public GuardianAttack2D Attack { get; private set; }
        public bool IsPhaseTwo { get; private set; }
        public int PhaseTransitions { get; private set; }
        public bool AutoAttacks { get; set; } = true;
        public bool DesperateDone { get; private set; }
        public bool DesperateActive { get; private set; }
        public int ExecutionCount { get; private set; }
        public int Facing { get; private set; } = -1;
        public float ArenaMinX => minX;
        public float ArenaMaxX => maxX;
        public float FloorY => floorY;
        public bool Sealed => entryWall != null && entryWall.enabled;
        public bool Vulnerable => State == GuardianState2D.Recover || State == GuardianState2D.GuardOpen || State == GuardianState2D.Stunned;
        public bool Invulnerable => State == GuardianState2D.Dormant || State == GuardianState2D.Intro || State == GuardianState2D.PhaseShift
                                    || State == GuardianState2D.Dying || State == GuardianState2D.Dead;
        /// <summary>Where the piercing fall will land (valid while it is telegraphed or falling).</summary>
        public float FallMarkX { get; private set; }
        public bool FallMarkLocked { get; private set; }
        public float StateTime => stateTime;
        public string History => string.Join(" > ", history);
        /// <summary>The articulated rig (null with the earlier cut-out figure).</summary>
        public GuardianRig2D Rig => rig;
        public bool UsesArticulatedRig => rig != null;
        internal float StateDuration => stateDuration;
        internal float Hover => hover;
        /// <summary>Cortes cruzados: the second cut (high, over the shoulder) has started.</summary>
        public bool SecondCut => secondCut;
        private GuardianRig2D rig;

        private readonly List<string> history = new List<string>();
        private CombatHealth2D health;
        private BossEncounter2D encounter;
        private GameplayDirector2D director;
        private float minX, maxX, floorY;
        private Vector2 origin;
        private float stateTime, stateDuration;
        private float hover;                 // height above the floor (piercing fall)
        private float dashTarget, dashSpeed, dashFrom;
        private bool hitDone, secondCut;
        private GuardianAttack2D last, beforeLast;
        private float executionReadyAt;
        // 2026-12-08 boss AI: a reflex guard against blows outside its openings, a frontal guard that turns late, the
        // fall that pierces the whole marked column, a bounded desperate Execution and phase II pursuits
        private int outsideHits, desperateInterrupts;
        private float outsideHitsTimer, reflexReadyAt, behindTime, comboReadyAt, reflexQueuedAt;
        private bool reflexQueued, desperateRetry;
        private float fallMarkY;
        /// <summary>Damage it takes outside its recoveries, openings and stuns (within 3 s) before the reflex guard.</summary>
        public const int FreeDamage = 2;
        /// <summary>How many times the desperate Execution can be interrupted before the Guardián is spent.</summary>
        public const int DesperateInterruptsMax = 2;
        /// <summary>Tests and metrics.</summary>
        public int ReflexGuards { get; private set; }
        public int BackHitsOnGuard { get; private set; }
        public int Combos { get; private set; }
        public int DesperateInterrupts => desperateInterrupts;
        private readonly List<(GuardianAttack2D attack, float weight)> options = new List<(GuardianAttack2D, float)>();

        // rig
        private Transform visual, bodyT, wingLT, wingRT;
        private SpriteRenderer bodyR, wingLR, wingRR;
        private Light2D coreLight;
        private SpriteRenderer guardShimmer;
        private TelegraphMarker2D marker;
        private BoxCollider2D entryWall;
        private SpriteRenderer upperSeal;
        private float lean, crouch, wingL, wingR, glow, afterimageTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        // ------------------------------------------------------------------ creation
        public static Component Create(string id, string displayName, Vector2 floorPoint, float arenaMinX, float arenaMaxX, int reward)
        {
            if (string.IsNullOrEmpty(id)) id = DefaultId;
            if (GameSession.HasFlag(id)) return null;   // already defeated in this save: the way to the records stays open
            var go = new GameObject("Guardián del Umbral");
            go.transform.position = floorPoint;
            var boss = go.AddComponent<ThresholdGuardianBoss2D>();
            boss.Id = id;
            boss.minX = arenaMinX;
            boss.maxX = arenaMaxX;
            boss.floorY = floorPoint.y;
            boss.origin = floorPoint;
            boss.health = go.AddComponent<CombatHealth2D>();
            boss.health.Configure(CombatTeam2D.Hostile, MaxHealth);
            var hurt = go.AddComponent<BoxCollider2D>();
            hurt.isTrigger = true;
            hurt.size = new Vector2(1.1f, 2.6f);
            hurt.offset = new Vector2(0f, 1.35f);
            boss.BuildRig();
            boss.BuildArena();
            boss.health.RefreshRenderers();
            boss.health.Died += boss.OnDied;
            boss.encounter = BossEncounter2D.Attach(go, id, string.IsNullOrEmpty(displayName) ? "Guardián del Umbral" : displayName,
                0, arenaMinX, arenaMaxX, reward);
            if (boss.encounter != null)
            {
                boss.encounter.Subtitle = "DEFENSOR DE LOS REGISTROS";
                boss.encounter.PhaseTwoSubtitle = "EL UMBRAL SE CIERRA";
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

        private static Sprite Load(string name, Vector2 pivot, float ppu)
        {
            var tex = Resources.Load<Texture2D>(Art + name);
            if (tex == null) return null;
            var normal = Resources.Load<Texture2D>(Art + name + "_n");
            var secondary = normal != null ? new[] { new SecondarySpriteTexture { name = "_NormalMap", texture = normal } } : System.Array.Empty<SecondarySpriteTexture>();
            var s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, ppu, 0, SpriteMeshType.FullRect, Vector4.zero, false, secondary);
            s.name = name;
            return s;
        }

        private SpriteRenderer Part(string name, Transform parent, Vector2 pivotPx, Vector2 local, float ppu, int order)
        {
            var tex = Resources.Load<Texture2D>(Art + name);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var r = go.AddComponent<SpriteRenderer>();
            if (tex != null) r.sprite = Load(name, new Vector2(pivotPx.x / tex.width, pivotPx.y / tex.height), ppu);
            else r.sprite = WorldArt2D.Get("glow_soft");
            r.sortingOrder = order;
            return r;
        }

        private void BuildRig()
        {
            // the three layers share one canvas: the figure's feet stand at its bottom, its body column centred at 62 %
            var body = Resources.Load<Texture2D>(Art + "body");
            float w = body != null ? body.width : 1480f, h = body != null ? body.height : 770f;
            float ppu = h / (BodyHeight * 1.08f);
            float cx = w * .62f;
            visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);
            rig = GuardianRig2D.TryCreate(this, visual);
            if (rig != null)
            {
                coreLight = WorldPickup2D.AddGlow(rig.CoreAnchor.gameObject, new Color(1f, .3f, .4f), 1.6f, .9f);
                ContactShadow2D.Attach(gameObject, 1.4f, 0f, .6f);
                return;
            }
            Vector2 shoulderL = new Vector2(w * .57f, h * .78f), shoulderR = new Vector2(w * .68f, h * .78f);
            wingLR = Part("wing_l", visual, shoulderL, new Vector2((shoulderL.x - cx) / ppu, shoulderL.y / ppu), ppu, 13);
            wingRR = Part("wing_r", visual, shoulderR, new Vector2((shoulderR.x - cx) / ppu, shoulderR.y / ppu), ppu, 13);
            bodyR = Part("body", visual, new Vector2(cx, 0f), Vector2.zero, ppu, 14);
            wingLT = wingLR.transform; wingRT = wingRR.transform; bodyT = bodyR.transform;
            var core = new GameObject("Core light");
            core.transform.SetParent(bodyT, false);
            core.transform.localPosition = new Vector3(0f, BodyHeight * .86f, 0f);
            coreLight = WorldPickup2D.AddGlow(core, new Color(1f, .3f, .4f), 1.6f, .9f);
            guardShimmer = WorldArt2D.CreateSprite("shield_arc", visual, new Vector3(.9f, 1.5f, 0f), 2.6f, new Color(.7f, 1f, 1f, 0f), 16);
            ContactShadow2D.Attach(gameObject, 1.4f, 0f, .6f);
        }

        private void BuildArena()
        {
            var gate = new GameObject("Threshold seal");
            gate.layer = LevelGeometry2D.GroundLayer;
            gate.transform.SetParent(transform.parent, true);
            gate.transform.position = new Vector3(minX - .3f, floorY + 3.4f, 0f);
            entryWall = gate.AddComponent<BoxCollider2D>();
            entryWall.size = new Vector2(.7f, 6.8f);
            entryWall.enabled = false;
            WorldArt2D.CreateSprite("membrane_gate", gate.transform, Vector3.zero, 7f, new Color(1f, .55f, .7f, .9f), 2).enabled = false;
        }

        private void Seal(bool sealedIn)
        {
            if (entryWall == null) return;
            entryWall.enabled = sealedIn;
            var visualGate = entryWall.GetComponentInChildren<SpriteRenderer>(true);
            if (visualGate != null && visualGate != upperSeal) visualGate.enabled = sealedIn;
            if (sealedIn && upperSeal == null) upperSeal = PassageSeal2D.Seal(entryWall, new Color(1f, .55f, .7f, .8f));
            if (upperSeal != null) upperSeal.enabled = sealedIn;
            KeepCompanionInside();
        }

        private void KeepCompanionInside()
        {
            if (!Sealed || director == null) return;
            var companion = director.Companion;
            if (companion != null && companion.transform.position.x < minX - .05f)
                companion.TryWarpTo(new Vector2(minX + 1.2f, floorY + .1f));
        }

        // ------------------------------------------------------------------ IBossPhases2D
        public void SetOrigin(Vector2 position) { origin = position; }

        public void EnterPhaseTwo()
        {
            if (IsPhaseTwo || State == GuardianState2D.Dying || State == GuardianState2D.Dead) return;
            IsPhaseTwo = true;
            PhaseTransitions++;
            ClearHazards();
            hover = 0f;
            Attack = GuardianAttack2D.None;
            executionReadyAt = Time.time + 2.5f;
            Enter(GuardianState2D.PhaseShift, 1.9f);
            BossCamera2D.Shake(.2f, 1.1f);
            BossAudio2D.Play(BossCue2D.PhaseShift);
            BossAudio2D.SetCombatMusic(2);
            if (gameObject.activeInHierarchy) StartCoroutine(Barks(("Guardián del Umbral", "El umbral se cierra sobre lo que no figura en los registros.")));
        }

        public void ResetEncounter()
        {
            ClearHazards();
            StopAllCoroutines();
            IsPhaseTwo = false;
            DesperateDone = false;
            DesperateActive = false;
            ExecutionCount = 0;
            Attack = GuardianAttack2D.None;
            last = beforeLast = GuardianAttack2D.None;
            outsideHits = desperateInterrupts = 0;
            outsideHitsTimer = reflexReadyAt = behindTime = comboReadyAt = 0f;
            reflexQueued = desperateRetry = false;
            hover = 0f;
            transform.position = origin;
            rig?.ResetVisuals();
            Seal(false);
            Enter(GuardianState2D.Dormant, 0f);
            BossAudio2D.SetCombatMusic(0);
            BossCamera2D.Release();
        }

        /// <summary>Tests and debugging: start a given attack now.</summary>
        public void ForceAttack(GuardianAttack2D attack)
        {
            if (State == GuardianState2D.Dying || State == GuardianState2D.Dead || attack == GuardianAttack2D.None) return;
            hover = 0f;
            StartAttack(attack);
        }

        // ------------------------------------------------------------------ damage
        public int ModifyIncomingDamage(int amount, in DamageContext2D context)
        {
            if (context.SourceTeam != CombatTeam2D.Protagonists) return amount;
            if (Invulnerable) return 0;
            if (State == GuardianState2D.Guard)
            {
                // the guard is frontal (forearms and blade-wings crossed in front, the glow on that side): a blow on it is
                // answered with a riposte (Kael can parry it); a blow from behind lands, and it wheels round at once
                int side = context.SideRelativeTo(transform.position);
                if (side == 0 || side == Facing)
                {
                    BossVfx2D.Sparks((Vector2)transform.position + new Vector2(Facing * .8f, 1.6f), new Color(.7f, 1f, 1f, 1f), 10);
                    BossAudio2D.Play(BossCue2D.Parry);
                    StartRiposte();
                    return 0;
                }
                BackHitsOnGuard++;
                FaceTo(side);
                behindTime = 0f;
            }
            if (State == GuardianState2D.Riposte && stateTime < .34f)
            {
                // mid-riposte its blades are still crossed in front: a blow traded against its counter is turned aside
                // (no second riposte); the recovery after it is the opening
                int rside = context.SideRelativeTo(transform.position);
                if (rside == 0 || rside == Facing)
                {
                    BossVfx2D.Sparks((Vector2)transform.position + new Vector2(Facing * .8f, 1.6f), new Color(.7f, 1f, 1f, 1f), 6);
                    BossAudio2D.Play(BossCue2D.Parry);
                    return 0;
                }
            }
            bool opening = State == GuardianState2D.Recover || State == GuardianState2D.GuardOpen || State == GuardianState2D.Stunned;
            if (!opening && amount > 0)
            {
                // blows outside its openings: two land, then it snaps into its guard (heard and seen) — at once while it
                // stalks or winds up, after the cut while it attacks; never during the Execution
                outsideHitsTimer = 3f;
                outsideHits += amount;
                if (outsideHits >= FreeDamage && Time.time >= reflexReadyAt && !DesperateActive)
                {
                    outsideHits = 0;
                    reflexReadyAt = Time.time + 3.5f;
                    reflexQueued = true;
                    reflexQueuedAt = Time.time;
                }
            }
            if (State == GuardianState2D.Stunned || State == GuardianState2D.GuardOpen) amount = Mathf.CeilToInt(amount * 1.5f);
            // the closing: it never falls before its last, desperate Execution
            if (!DesperateDone && health != null && health.CurrentHealth - amount < 1)
            {
                amount = Mathf.Max(0, health.CurrentHealth - 1);
                if (!DesperateActive) StartCoroutine(BeginDesperate());
            }
            return amount;
        }

        private IEnumerator BeginDesperate()
        {
            DesperateActive = true;
            yield return null;   // after the hit resolves
            if (State == GuardianState2D.Dying || State == GuardianState2D.Dead) yield break;
            ClearHazards();
            hover = 0f;
            StartAttack(GuardianAttack2D.Execution);
            director?.ShowMessage("El Guardián reúne lo que le queda: ¡una última Ejecución!", 2.4f);
            BossAudio2D.Play(BossCue2D.GuardianVoice);
        }

        /// <summary>Kael's parry (or a heavy impact) during an attack staggers the duelist.</summary>
        public void Stagger(float seconds)
        {
            if (Invulnerable || State == GuardianState2D.Stunned) return;
            if (State != GuardianState2D.Active && State != GuardianState2D.Riposte && State != GuardianState2D.Telegraph) return;
            if (DesperateActive && !DesperateDone && Attack == GuardianAttack2D.Execution)
            {
                // its last Execution broken: it gathers itself once more, then it is spent (the next blow ends it)
                if (++desperateInterrupts >= DesperateInterruptsMax)
                {
                    DesperateDone = true;
                    director?.ShowMessage("El Guardián se quiebra: no le queda otra Ejecución.", 2.2f);
                }
                else desperateRetry = true;
            }
            ClearMarker();
            hover = 0f;
            Attack = GuardianAttack2D.None;
            BossAudio2D.Play(BossCue2D.Stun);
            BossVfx2D.Sparks((Vector2)transform.position + Vector2.up * 1.8f, new Color(.7f, 1f, 1f, 1f), 14);
            Enter(GuardianState2D.Stunned, Mathf.Max(1.4f, seconds + .5f));
        }

        // ------------------------------------------------------------------ state machine
        private void Enter(GuardianState2D next, float duration)
        {
            State = next;
            stateTime = 0f;
            stateDuration = duration;
            history.Add(next == GuardianState2D.Telegraph || next == GuardianState2D.Active ? $"{next}:{Attack}" : next.ToString());
            if (history.Count > 48) history.RemoveAt(0);
        }

        private CharacterMotor2D Target
        {
            get
            {
                var a = director != null ? director.Active : null;
                if (a == null || a.IsDowned) return null;
                return a;
            }
        }

        private float TargetX() => Target != null ? Mathf.Clamp(Target.transform.position.x, minX + .8f, maxX - .8f) : transform.position.x;
        private float Tell(float seconds) => IsPhaseTwo ? Mathf.Max(.35f, seconds * .85f) : seconds;

        private void Update()
        {
            float dt = Time.deltaTime;
            Animate(dt);
            if (State == GuardianState2D.Dead) return;
            if (State == GuardianState2D.Dying)
            {
                stateTime += dt;
                if (stateTime >= stateDuration) FinishDeath();
                return;
            }
            bool engaged = encounter != null && encounter.Engaged && director != null && !director.IsDeathSequence;
            if (State == GuardianState2D.Dormant)
            {
                if (engaged) BeginIntro();
                return;
            }
            if (!engaged) return;   // the respawn reset takes care of an abandoned fight
            KeepCompanionInside();
            if (director.IsLocked && State != GuardianState2D.Intro && State != GuardianState2D.PhaseShift) return;
            stateTime += dt;
            var target = Target;
            outsideHitsTimer -= dt;
            if (outsideHitsTimer <= 0f) outsideHits = 0;
            if (reflexQueued && (Time.time - reflexQueuedAt > 1.5f || DesperateActive)) reflexQueued = false;   // stale: the moment passed
            if (reflexQueued && AutoAttacks && (State == GuardianState2D.Stalk || (State == GuardianState2D.Telegraph && Attack != GuardianAttack2D.Execution && hover < .2f)))
            {
                reflexQueued = false;
                ReflexGuards++;
                ClearMarker();
                hover = 0f;
                StartAttack(GuardianAttack2D.Guard);
            }
            switch (State)
            {
                case GuardianState2D.Intro:
                    if (stateTime >= stateDuration) Enter(GuardianState2D.Stalk, .6f);
                    break;
                case GuardianState2D.PhaseShift:
                    if (stateTime >= stateDuration) Enter(GuardianState2D.Stalk, .4f);
                    break;
                case GuardianState2D.Stalk:
                    if (target != null)
                    {
                        float dx = target.transform.position.x - transform.position.x;
                        FaceTo(dx);
                        float want = Mathf.Abs(dx) > 3.6f ? Mathf.Sign(dx) : Mathf.Abs(dx) < 1.6f ? -Mathf.Sign(dx) : 0f;
                        MoveX(want * (IsPhaseTwo ? 3.3f : 2.7f) * dt);
                    }
                    if (stateTime >= stateDuration && desperateRetry && target != null) { desperateRetry = false; StartAttack(GuardianAttack2D.Execution); }
                    else if (stateTime >= stateDuration && AutoAttacks && target != null) StartAttack(NextAttack());
                    break;
                case GuardianState2D.Telegraph:
                    UpdateTelegraph(target, dt);
                    break;
                case GuardianState2D.Active:
                    UpdateActive(target, dt);
                    break;
                case GuardianState2D.Riposte:
                    UpdateRiposte(target);
                    break;
                case GuardianState2D.Guard:
                    if (target != null)
                    {
                        // it turns its guard to a protagonist behind it, but not at once: a quick step round finds its back
                        float gdx = target.transform.position.x - transform.position.x;
                        behindTime = Mathf.Abs(gdx) > .3f && Mathf.Sign(gdx) != Facing ? behindTime + dt : 0f;
                        if (behindTime >= (IsPhaseTwo ? .2f : .35f)) { FaceTo(gdx); behindTime = 0f; }
                    }
                    if (stateTime >= stateDuration)
                    {
                        // waited out: the guard drops and leaves an opening
                        BossAudio2D.Play(BossCue2D.Parry);
                        Enter(GuardianState2D.GuardOpen, IsPhaseTwo ? .9f : 1.2f);
                    }
                    break;
                case GuardianState2D.GuardOpen:
                case GuardianState2D.Recover:
                case GuardianState2D.Stunned:
                    if (stateTime >= stateDuration)
                    {
                        if (DesperateActive && DesperateDone) DesperateActive = false;
                        Enter(GuardianState2D.Stalk, IsPhaseTwo ? .35f : .55f);
                    }
                    break;
            }
        }

        private void BeginIntro()
        {
            Seal(true);
            bool full = !GameSession.HasFlag(IntroSeenFlag);
            Enter(GuardianState2D.Intro, full ? 2.8f : 1.0f);
            BossCamera2D.Frame(6.2f, 1.6f);
            BossAudio2D.Play(BossCue2D.GuardianVoice, .2f);
            BossAudio2D.SetCombatMusic(1);
            if (full)
            {
                GameSession.SetFlag(IntroSeenFlag);
                if (gameObject.activeInHierarchy)
                    StartCoroutine(Barks(("Guardián del Umbral", "Una irregularidad cruza el umbral."), ("Guardián del Umbral", "Los registros no se abren para lo que no figura en ellos.")));
            }
        }

        private GuardianAttack2D NextAttack()
        {
            var t = Target;
            float dist = t != null ? Mathf.Abs(t.transform.position.x - transform.position.x) : 3f;
            bool high = t != null && t.transform.position.y > floorY + 1.4f;
            options.Clear();
            if (high)
            {
                options.Add((GuardianAttack2D.PiercingFall, 4f));
                options.Add((GuardianAttack2D.DashCut, .8f));
            }
            else if (dist > 5f)
            {
                options.Add((GuardianAttack2D.DashCut, 3f));
                options.Add((GuardianAttack2D.PiercingFall, 2f));
                options.Add((GuardianAttack2D.Guard, .6f));
            }
            else if (dist > 2.4f)
            {
                options.Add((GuardianAttack2D.CrossCuts, 2.5f));
                options.Add((GuardianAttack2D.DashCut, 2f));
                options.Add((GuardianAttack2D.Guard, 1.5f));
                options.Add((GuardianAttack2D.PiercingFall, 1.4f));
            }
            else
            {
                options.Add((GuardianAttack2D.CrossCuts, 3f));
                options.Add((GuardianAttack2D.Guard, 2.4f));
                options.Add((GuardianAttack2D.PiercingFall, 1f));
            }
            // the lane covers the floor and a low ledge: worth it against a protagonist far off or up high, rarely up close
            if (IsPhaseTwo && Time.time >= executionReadyAt) options.Add((GuardianAttack2D.Execution, high || dist > 4f ? 3f : 1.1f));
            float Weight((GuardianAttack2D attack, float weight) o) => o.attack == last && o.attack == beforeLast ? 0f : o.attack == last ? o.weight * .35f : o.weight;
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
            return options[0].attack;
        }

        private void StartAttack(GuardianAttack2D attack)
        {
            beforeLast = last;
            last = attack;
            Attack = attack;
            hitDone = false;
            secondCut = false;
            ClearMarker();
            var target = Target;
            if (target != null) FaceTo(target.transform.position.x - transform.position.x);
            switch (attack)
            {
                case GuardianAttack2D.DashCut:
                {
                    // shoulder back, the blade flashes: the line it will take is marked
                    float reach = Mathf.Min(7f, Facing > 0 ? maxX - .6f - transform.position.x : transform.position.x - (minX + .6f));
                    dashTarget = transform.position.x + Facing * Mathf.Max(1.5f, reach);
                    marker = TelegraphMarker2D.Zone(new Vector2((transform.position.x + dashTarget) * .5f, floorY), Mathf.Abs(dashTarget - transform.position.x), Tell(.55f) + .25f, new Color(1f, .45f, .6f, .85f));
                    BossVfx2D.Sparks(BladeTip(), new Color(1f, .9f, .95f, 1f), 10);
                    BossAudio2D.Play(BossCue2D.BladeShing);
                    Enter(GuardianState2D.Telegraph, Tell(.55f));
                    break;
                }
                case GuardianAttack2D.PiercingFall:
                    FallMarkX = TargetX();
                    FallMarkLocked = false;
                    fallMarkY = target != null && target.IsGrounded ? Mathf.Max(floorY, target.transform.position.y) : floorY;
                    marker = TelegraphMarker2D.Zone(new Vector2(FallMarkX, floorY), 1.8f, 2f, new Color(1f, .35f, .5f, .9f));
                    BossAudio2D.Play(BossCue2D.BladeWhoosh);
                    Enter(GuardianState2D.Telegraph, Tell(.95f));
                    break;
                case GuardianAttack2D.CrossCuts:
                    marker = TelegraphMarker2D.Zone(new Vector2(transform.position.x + Facing * 1.4f, floorY), 2.8f, Tell(.45f) + .2f, new Color(1f, .5f, .65f, .85f));
                    BossAudio2D.Play(BossCue2D.BladeShing);
                    Enter(GuardianState2D.Telegraph, Tell(.45f));
                    break;
                case GuardianAttack2D.Guard:
                    BossAudio2D.Play(BossCue2D.GuardRing);
                    Enter(GuardianState2D.Guard, IsPhaseTwo ? 1.3f : 1.6f);
                    break;
                case GuardianAttack2D.Execution:
                {
                    // the longest, universal tell: the whole lane across the arena, a flash and a rising sound
                    Sfx2D.PlayAt("enemy.windup.blade", (Vector2)transform.position + Vector2.up * 1.6f, 1f, .75f);
                    Fx2D.Play("fx_glow", (Vector2)transform.position + Vector2.up * 1.6f, 1.6f, new Color(1f, .82f, .55f, 1f), order: 62, flash: true);
                    float tell = DesperateActive ? 1.4f : ExecutionCount == 0 ? 1.6f : 1.15f;
                    dashTarget = Facing > 0 ? maxX - .6f : minX + .6f;
                    marker = TelegraphMarker2D.Zone(new Vector2((minX + maxX) * .5f, floorY), maxX - minX, tell + .3f, new Color(1f, .25f, .35f, .95f));
                    BossVfx2D.Ring((Vector2)transform.position + Vector2.up * 2.2f, new Color(1f, .35f, .45f, .9f), 5f, tell, true);
                    BossCamera2D.Shake(.08f, tell);
                    BossAudio2D.Play(BossCue2D.GuardianCry);
                    BossAudio2D.Play(BossCue2D.Swell, .3f);
                    Enter(GuardianState2D.Telegraph, tell);
                    break;
                }
            }
        }

        private void UpdateTelegraph(CharacterMotor2D target, float dt)
        {
            float left = stateDuration - stateTime;
            if (Attack == GuardianAttack2D.PiercingFall)
            {
                // it rises; the mark follows the protagonist, then locks for the last instant — no homing after
                hover = Mathf.MoveTowards(hover, 5.2f, 14f * dt);
                if (left > .3f && target != null)
                {
                    FallMarkX = Mathf.MoveTowards(FallMarkX, TargetX(), 7f * dt);
                    MoveXTo(FallMarkX, 9f * dt);
                    if (target.IsGrounded) fallMarkY = Mathf.MoveTowards(fallMarkY, Mathf.Max(floorY, target.transform.position.y), 9f * dt);
                }
                else if (!FallMarkLocked)
                {
                    FallMarkLocked = true;
                    BossAudio2D.Play(BossCue2D.BladeShing);
                }
                if (marker != null) marker.transform.position = new Vector3(FallMarkX, fallMarkY + .12f, 0f);
            }
            if (stateTime < stateDuration) return;
            switch (Attack)
            {
                case GuardianAttack2D.DashCut:
                    dashFrom = transform.position.x;
                    dashSpeed = IsPhaseTwo ? 15f : 13f;
                    BossAudio2D.Play(BossCue2D.BladeWhoosh);
                    Enter(GuardianState2D.Active, 1.2f);
                    break;
                case GuardianAttack2D.PiercingFall:
                    transform.position = new Vector3(FallMarkX, transform.position.y, 0f);
                    Enter(GuardianState2D.Active, 1.2f);
                    break;
                case GuardianAttack2D.CrossCuts:
                    BossAudio2D.Play(BossCue2D.BladeWhoosh);
                    SlashArc(new Vector2(1.4f, 1.1f), -30f, 2.6f, new Color(1f, .85f, .92f, .95f));   // low, forward
                    Enter(GuardianState2D.Active, Tell(.38f) + .45f);
                    break;
                case GuardianAttack2D.Execution:
                    Sfx2D.PlayAt("sword.swing", (Vector2)transform.position + Vector2.up * 1.4f, 1f, .7f);
                    Fx2D.Play("fx_slash", (Vector2)transform.position + new Vector2(Facing * 1.4f, 1.3f), 2.2f, new Color(1f, .85f, .6f, .9f), 0f, Facing < 0, speed: .9f, order: 62);
                    dashFrom = transform.position.x;
                    dashSpeed = DesperateActive ? 19f : 18f;
                    ExecutionCount++;
                    executionReadyAt = Time.time + 11f;
                    BossAudio2D.Play(BossCue2D.GuardianVoice);
                    BossAudio2D.Play(BossCue2D.BladeWhoosh, .05f);
                    Enter(GuardianState2D.Active, 2f);
                    break;
            }
        }

        private void UpdateActive(CharacterMotor2D target, float dt)
        {
            switch (Attack)
            {
                case GuardianAttack2D.DashCut:
                case GuardianAttack2D.Execution:
                {
                    float before = transform.position.x;
                    MoveXTo(dashTarget, dashSpeed * dt);
                    bool exec = Attack == GuardianAttack2D.Execution;
                    afterimageTimer -= dt;
                    if (afterimageTimer <= 0f) { afterimageTimer = .04f; Afterimage(exec ? new Color(1f, .35f, .45f, .55f) : new Color(1f, .7f, .8f, .45f)); }
                    if (!hitDone)
                    {
                        float x0 = Mathf.Min(before, transform.position.x) - .6f, x1 = Mathf.Max(before, transform.position.x) + .6f;
                        if (HurtActive(new Vector2((x0 + x1) * .5f, floorY + (exec ? 1.6f : 1.2f)), new Vector2(x1 - x0, exec ? 3.2f : 2.2f), exec ? 2 : 1, new Vector2(Facing * 7f, 4f)))
                            hitDone = true;
                    }
                    if (Mathf.Abs(transform.position.x - dashTarget) < .05f || stateTime >= stateDuration)
                    {
                        Streak(dashFrom, transform.position.x, floorY + (exec ? 1.7f : 1.3f), exec ? new Color(1f, .3f, .4f, .9f) : new Color(1f, .8f, .88f, .8f), exec ? 1.4f : .7f);
                        SlashArc(new Vector2(.6f, 1.4f), -20f, exec ? 3.4f : 2.4f, exec ? new Color(1f, .4f, .5f, 1f) : new Color(1f, .9f, .95f, .95f));
                        ClearMarker();
                        BossVfx2D.Dust((Vector2)transform.position, 10, 1.2f);
                        // its back is exposed: the dash ends facing away
                        if (exec)
                        {
                            BossCamera2D.Shake(.3f, .3f);
                            if (DesperateActive) DesperateDone = true;
                            Enter(GuardianState2D.Recover, DesperateDone && DesperateActive ? 2.8f : 1.4f);
                        }
                        else Enter(GuardianState2D.Recover, IsPhaseTwo ? .65f : .85f);
                        Attack = GuardianAttack2D.None;
                    }
                    break;
                }
                case GuardianAttack2D.PiercingFall:
                    hover = Mathf.MoveTowards(hover, 0f, 26f * dt);
                    // the blade pierces the whole marked column on its way down (a ledge under the mark is no shelter)
                    if (!hitDone && hover > .5f)
                        hitDone = HurtActive(new Vector2(FallMarkX, floorY + hover + 1.0f), new Vector2(2.0f, 2.2f), 1, new Vector2(Mathf.Sign(TargetX() - FallMarkX + .001f) * 5f, 5f));
                    if (hover <= .001f)
                    {
                        Vector2 p = new Vector2(FallMarkX, floorY);
                        if (!hitDone) hitDone = HurtActive(p + Vector2.up * 1.1f, new Vector2(2.0f, 2.2f), 1, new Vector2(Mathf.Sign(TargetX() - p.x + .001f) * 5f, 5f));
                        GroundWave2D.SpawnFor(p, 1, IsPhaseTwo ? 4f : 3f, this);
                        GroundWave2D.SpawnFor(p, -1, IsPhaseTwo ? 4f : 3f, this);
                        BossVfx2D.Dust(p, 14, 1.6f);
                        if (rig != null) GuardianRig2D.Impact(p);
                        BossCamera2D.Shake(.35f, .3f);
                        BossAudio2D.Play(BossCue2D.Impact);
                        ClearMarker();
                        FallMarkLocked = false;
                        Attack = GuardianAttack2D.None;
                        Enter(GuardianState2D.Recover, IsPhaseTwo ? .75f : .95f);
                    }
                    break;
                case GuardianAttack2D.CrossCuts:
                {
                    // first cut: low and forward; second (different rhythm): high and back over its shoulder
                    float second = Tell(.38f);
                    if (!secondCut && !hitDone && stateTime < .14f)
                    {
                        if (HurtActive((Vector2)transform.position + new Vector2(Facing * 1.5f, 1.0f), new Vector2(2.8f, 1.8f), 1, new Vector2(Facing * 5f, 3f))) hitDone = true;
                    }
                    if (!secondCut && stateTime >= second)
                    {
                        secondCut = true;
                        hitDone = false;
                        BossAudio2D.Play(BossCue2D.BladeWhoosh);
                        BossVfx2D.Sparks((Vector2)transform.position + new Vector2(-Facing * .8f, 2.6f), new Color(1f, .85f, .95f, 1f), 8);
                        SlashArc(new Vector2(.2f, 2.4f), 70f, 3.0f, new Color(1f, .75f, .88f, .95f));       // high, back over the shoulder
                    }
                    if (secondCut && !hitDone && stateTime < second + .16f)
                    {
                        if (HurtActive((Vector2)transform.position + new Vector2(Facing * .2f, 2.3f), new Vector2(4.2f, 1.6f), 1, new Vector2(Facing * 4f, 5f))) hitDone = true;
                    }
                    if (stateTime >= stateDuration)
                    {
                        ClearMarker();
                        Attack = GuardianAttack2D.None;
                        if (IsPhaseTwo && AutoAttacks && !hitDone && target != null && Time.time >= comboReadyAt
                            && Mathf.Abs(target.transform.position.x - transform.position.x) > 3.2f && !DesperateActive)
                        {
                            // phase II: it does not let a protagonist that stepped out of the cuts breathe — the advance
                            // cut follows, with its whole tell (once every 6 s)
                            comboReadyAt = Time.time + 6f;
                            Combos++;
                            StartAttack(GuardianAttack2D.DashCut);
                        }
                        else Enter(GuardianState2D.Recover, IsPhaseTwo ? .55f : .7f);
                    }
                    break;
                }
            }
        }

        private void StartRiposte()
        {
            Attack = GuardianAttack2D.Guard;
            hitDone = false;
            Enter(GuardianState2D.Riposte, .62f);
        }

        private void UpdateRiposte(CharacterMotor2D target)
        {
            // a fast answer (.22 s), but a real hit: Kael can parry it
            if (target != null && stateTime < .1f) FaceTo(target.transform.position.x - transform.position.x);
            if (stateTime >= .22f && stateTime - Time.deltaTime < .22f)
            {
                SlashArc(new Vector2(1.3f, 1.3f), -10f, 2.6f, new Color(.75f, 1f, 1f, 1f));
                BossAudio2D.Play(BossCue2D.BladeWhoosh);
            }
            if (!hitDone && stateTime >= .22f && stateTime < .34f)
                if (HurtActive((Vector2)transform.position + new Vector2(Facing * 1.4f, 1.3f), new Vector2(2.6f, 2.2f), 1, new Vector2(Facing * 6f, 3f))) hitDone = true;
            if (stateTime >= stateDuration)
            {
                Attack = GuardianAttack2D.None;
                Enter(GuardianState2D.Recover, .5f);
            }
        }

        /// <summary>Hurts the active protagonist if its body overlaps the box. The source is this duelist, so Kael's guard
        /// and parry and Cero's evade apply to every cut (real collisions, no input reading).</summary>
        // the companion standing in a cut is hurt too (ProtagonistBodies2D); it never counts as the cut landing on the
        // player (the duelist's reading of the fight is unchanged); one hit per cut (≥ 0.9 s apart)
        private float companionHitAt = -10f;

        internal bool HurtActive(Vector2 center, Vector2 size, int amount, Vector2 knockback)
        {
            var mate = ProtagonistBodies2D.ExposedCompanion();
            if (mate != null && Time.time >= companionHitAt + .9f && ProtagonistBodies2D.BodyOverlaps(mate, new Rect(center - size * .5f, size))
                && mate.TryGetComponent(out CombatHealth2D mh) && mh.ApplyDamage(amount, CombatTeam2D.Hostile, knockback, this))
                companionHitAt = Time.time;
            var a = Target;
            if (a == null || director == null || director.IsDeathSequence) return false;
            Vector2 feet = a.transform.position;
            var body = Rect.MinMaxRect(feet.x - .32f, feet.y, feet.x + .32f, feet.y + 1.75f);
            var box = new Rect(center - size * .5f, size);
            if (!body.Overlaps(box)) return false;
            if (!a.TryGetComponent(out CombatHealth2D h)) return false;
            return h.ApplyDamage(amount, CombatTeam2D.Hostile, knockback, this);
        }

        // ------------------------------------------------------------------ motion helpers
        private void FaceTo(float dx)
        {
            if (Mathf.Abs(dx) < .05f) return;
            Facing = dx > 0f ? 1 : -1;
        }

        private void MoveX(float delta)
        {
            float x = Mathf.Clamp(transform.position.x + delta, minX + .6f, maxX - .6f);
            transform.position = new Vector3(x, floorY + hover, 0f);
        }

        private void MoveXTo(float x, float maxDelta)
        {
            float nx = Mathf.MoveTowards(transform.position.x, Mathf.Clamp(x, minX + .6f, maxX - .6f), maxDelta);
            transform.position = new Vector3(nx, floorY + hover, 0f);
        }

        private Vector2 BladeTip() => (Vector2)transform.position + new Vector2(Facing * 1.4f, 2.4f);

        private void Afterimage(Color tint)
        {
            if (rig != null) { rig.Afterimage(tint); return; }
            if (bodyR == null || bodyR.sprite == null) return;
            var go = new GameObject("Guardian afterimage");
            go.transform.position = bodyT.position;
            go.transform.rotation = bodyT.rotation;
            go.transform.localScale = bodyT.lossyScale;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = bodyR.sprite;
            r.sortingOrder = 12;
            r.color = tint;
            go.AddComponent<GuardianAfterimage2D>();
        }

        /// <summary>A blade arc drawn as its own sprite (never painted on the body): flipped by facing, rotated per cut, fading fast.</summary>
        private void SlashArc(Vector2 local, float angle, float size, Color tint)
        {
            if (rig != null)
            {
                // the painted cut arc, centred where every cut's hit box is (same local point, size and angle)
                GuardianRig2D.SlashArc((Vector2)transform.position + new Vector2(local.x * Facing, local.y), angle, size, tint, Facing);
                return;
            }
            var go = new GameObject("Guardian slash");
            go.transform.position = (Vector2)transform.position + new Vector2(local.x * Facing, local.y);
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle * Facing);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = WorldArt2D.Get("shield_arc");
            r.sortingOrder = 18;
            r.color = tint;
            float h = r.sprite != null ? Mathf.Max(.01f, r.sprite.bounds.size.y) : 1f;
            go.transform.localScale = new Vector3(Facing * size / h, size / h, 1f);
            go.AddComponent<GuardianAfterimage2D>();
        }

        /// <summary>A long streak along a dash (corte de avance, Ejecución).</summary>
        private void Streak(float fromX, float toX, float y, Color tint, float thickness)
        {
            if (rig != null) { GuardianRig2D.Streak(fromX, toX, y, tint, thickness); return; }
            var go = new GameObject("Guardian streak");
            go.transform.position = new Vector3((fromX + toX) * .5f, y, 0f);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = WorldArt2D.Get("glow_soft");
            r.sortingOrder = 17;
            r.color = tint;
            var b = r.sprite != null ? r.sprite.bounds.size : Vector3.one;
            go.transform.localScale = new Vector3(Mathf.Max(.5f, Mathf.Abs(toX - fromX)) / Mathf.Max(.01f, b.x), thickness / Mathf.Max(.01f, b.y), 1f);
            go.AddComponent<GuardianAfterimage2D>();
        }

        private void ClearMarker()
        {
            if (marker != null) Destroy(marker.gameObject);
            marker = null;
        }

        private void ClearHazards()
        {
            ClearMarker();
            foreach (var w in FindObjectsByType<GroundWave2D>()) if (w != null) Destroy(w.gameObject);
            foreach (var a in FindObjectsByType<GuardianAfterimage2D>()) if (a != null) Destroy(a.gameObject);
        }

        // ------------------------------------------------------------------ death
        private void OnDied(CombatHealth2D h)
        {
            ClearHazards();
            hover = 0f;
            transform.position = new Vector3(transform.position.x, floorY, 0f);
            Attack = GuardianAttack2D.None;
            Enter(GuardianState2D.Dying, 2.4f);
            BossCamera2D.Shake(.25f, .8f);
            BossAudio2D.Play(BossCue2D.GuardianDeath);
            BossAudio2D.SetCombatMusic(0);
        }

        private void FinishDeath()
        {
            Enter(GuardianState2D.Dead, 0f);
            Seal(false);
            BossCamera2D.Release();
            GameSession.SetFlag("A3_GuardianDefeated");
            if (director != null) director.ShowMessage("El Guardián cae. El acceso a los Registros del Origen queda abierto.", 3.5f);
            GameSession.Save("act3.guardian");
            foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
        }

        private IEnumerator Barks(params (string speaker, string text)[] lines)
        {
            foreach (var l in lines)
            {
                director?.ShowMessage($"{l.speaker}: «{l.text}»", 2.6f);
                yield return new WaitForSeconds(2.7f);
            }
        }

        // ------------------------------------------------------------------ animation (pose by state)
        private void Animate(float dt)
        {
            if (visual == null) return;
            if (rig != null)
            {
                visual.localScale = new Vector3(Facing, 1f, 1f);
                transform.position = new Vector3(transform.position.x, floorY + hover, 0f);
                rig.Tick(dt);
                if (coreLight != null) coreLight.intensity = Mathf.Max(0f, rig.Glow);
                if (State == GuardianState2D.Dead && stateTime > .1f) visual.gameObject.SetActive(false);
                return;
            }
            float t = Time.time;
            float tLean = 0f, tCrouch = 0f, tWingL = 0f, tWingR = 0f, tGlow = .9f;
            bool tell = State == GuardianState2D.Telegraph;
            switch (State)
            {
                case GuardianState2D.Dormant:
                    tCrouch = .06f; tWingL = -14f; tWingR = 14f; tGlow = .35f; break;
                case GuardianState2D.Intro:
                    tWingL = 18f * Mathf.Sin(Mathf.Min(1f, stateTime / .6f) * Mathf.PI * .5f); tWingR = -tWingL; tGlow = 1.6f; break;
                case GuardianState2D.Stalk:
                    tLean = 5f; tWingL = 4f * Mathf.Sin(t * 2.2f); tWingR = -4f * Mathf.Sin(t * 2.2f + .6f); break;
                case GuardianState2D.Telegraph:
                    switch (Attack)
                    {
                        case GuardianAttack2D.DashCut: tLean = -12f; tWingL = -26f; tWingR = -26f; tGlow = 1.6f; break;   // shoulder back
                        case GuardianAttack2D.PiercingFall: tCrouch = hover < .2f ? .12f : 0f; tWingL = 30f; tWingR = -30f; tGlow = 1.4f; break;
                        case GuardianAttack2D.CrossCuts: tLean = -6f; tWingL = -38f; tWingR = 10f; tGlow = 1.3f; break;
                        case GuardianAttack2D.Execution: tLean = -4f; tWingL = 34f; tWingR = -34f; tGlow = 2.6f + .8f * Mathf.Sin(t * 18f); break;
                    }
                    break;
                case GuardianState2D.Active:
                    switch (Attack)
                    {
                        case GuardianAttack2D.DashCut: tLean = 16f; tWingL = -40f; tWingR = -40f; tGlow = 1.4f; break;
                        case GuardianAttack2D.Execution: tLean = 20f; tWingL = -38f; tWingR = -38f; tGlow = 2.4f; break;
                        case GuardianAttack2D.PiercingFall: tWingL = -10f; tWingR = 10f; tCrouch = -.06f; break;
                        case GuardianAttack2D.CrossCuts:
                            if (!secondCut) { tLean = 10f; tWingL = 42f; tWingR = -6f; }
                            else { tLean = -8f; tWingL = -24f; tWingR = 46f; }
                            tGlow = 1.3f;
                            break;
                    }
                    break;
                case GuardianState2D.Guard:
                    tCrouch = .08f; tWingL = 44f; tWingR = 44f; tGlow = 1.2f; break;   // wings folded in front
                case GuardianState2D.Riposte:
                    tLean = 14f; tWingL = 46f; tWingR = -16f; tGlow = 1.8f; break;
                case GuardianState2D.GuardOpen:
                case GuardianState2D.Recover:
                    tLean = 10f; tCrouch = .08f; tWingL = -18f; tWingR = 18f; tGlow = .5f; break;
                case GuardianState2D.Stunned:
                    tLean = 16f; tCrouch = .14f; tWingL = -28f + 4f * Mathf.Sin(t * 9f); tWingR = 28f; tGlow = .3f; break;
                case GuardianState2D.PhaseShift:
                    tWingL = 40f * Mathf.Sin(stateTime * 6f); tWingR = -tWingL; tGlow = 2.2f; break;
                case GuardianState2D.Dying:
                case GuardianState2D.Dead:
                    tLean = 24f; tCrouch = .32f; tWingL = -46f; tWingR = 46f; tGlow = 0f; break;
            }
            float k = 1f - Mathf.Exp(-dt * (State == GuardianState2D.Active ? 22f : 10f));
            lean = Mathf.Lerp(lean, tLean, k);
            crouch = Mathf.Lerp(crouch, tCrouch, k);
            wingL = Mathf.Lerp(wingL, tWingL, k);
            wingR = Mathf.Lerp(wingR, tWingR, k);
            glow = Mathf.Lerp(glow, tGlow, k);
            float breath = State == GuardianState2D.Dead ? 0f : .015f * Mathf.Sin(t * 2.1f);
            visual.localScale = new Vector3(Facing, 1f, 1f);
            transform.position = new Vector3(transform.position.x, floorY + hover, 0f);
            bodyT.localRotation = Quaternion.Euler(0f, 0f, -lean);
            bodyT.localScale = new Vector3(1f + crouch * .3f, 1f - crouch + breath, 1f);
            // wings: positive angles swing forward (towards the facing side)
            wingLT.localRotation = Quaternion.Euler(0f, 0f, -wingL - lean * .5f);
            wingRT.localRotation = Quaternion.Euler(0f, 0f, -wingR - lean * .5f);
            float sick = IsPhaseTwo ? 1f : 0f;
            var tint = Color.Lerp(Color.white, new Color(1f, .82f, .88f), sick);
            if (State == GuardianState2D.Dying || State == GuardianState2D.Dead)
                tint = Color.Lerp(tint, new Color(.45f, .4f, .45f, State == GuardianState2D.Dead ? .0f : 1f), Mathf.Clamp01(stateTime / 2.2f));
            if (tell) tint = Color.Lerp(tint, new Color(1f, .7f, .78f), .35f + .25f * Mathf.Sin(t * 20f));
            bodyR.color = tint; wingLR.color = tint; wingRR.color = tint;
            if (coreLight != null) coreLight.intensity = Mathf.Max(0f, glow);
            if (guardShimmer != null)
            {
                float target = State == GuardianState2D.Guard ? .75f + .2f * Mathf.Sin(t * 12f) : 0f;
                var c = guardShimmer.color;
                guardShimmer.color = new Color(c.r, c.g, c.b, Mathf.MoveTowards(c.a, target, dt * 4f));
            }
            if (State == GuardianState2D.Dead && stateTime > .1f) visual.gameObject.SetActive(false);
        }
    }

    /// <summary>Fading copy of the Guardian's body left behind by its fast cuts.</summary>
    public sealed class GuardianAfterimage2D : MonoBehaviour
    {
        private SpriteRenderer r;
        private float age;

        private void Awake() => r = GetComponent<SpriteRenderer>();

        private void Update()
        {
            age += Time.deltaTime;
            if (r != null) { var c = r.color; c.a = Mathf.Max(0f, c.a - Time.deltaTime * 2.6f); r.color = c; }
            if (age > .35f) Destroy(gameObject);
        }
    }
}
