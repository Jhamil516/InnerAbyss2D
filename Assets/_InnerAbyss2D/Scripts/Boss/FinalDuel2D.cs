using System;
using System.Collections;
using System.Collections.Generic;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    public enum DuelState2D { Dormant, Intro, Stalk, Telegraph, Active, Recover, Guard, GuardOpen, Riposte, Stunned, PhaseShift, FinalOpen, Defeated }

    public enum DuelAttack2D
    {
        None,
        // Kael (route of Cero): las espadas hermanas · mandato impuesto
        ProtectiveCut, ShieldCharge, Guard, GroundSlam, ContainmentDome, ImpactRing,
        // Cero (route of Kael): la movilidad aprendida · virus consciente
        DashCut, PogoFall, InfectPulse, Infiltrate, RuptureLane, Resonance,
        // Cero, phase II: the triple jump and the dash in the air (a mark on the floor, then a diagonal dive)
        SkyDash,
        // both: the last clash (dodge / parry / normal hit — never a QTE)
        FinalClash
    }

    /// <summary>
    /// Acto IV · B01, the Cámara de las Espadas Hermanas (guion §7, F01–F03): the only final boss is the other protagonist.
    /// The companion hidden since D2 comes back as the rival — the real Cero or Kael, with their own rig, sword and (Kael)
    /// the injection — never a clone. Stable floor, a seal behind, the boss bar, two phases; a death repeats the duel only
    /// (checkpoint at the arena mouth), with a full reset. The narrative route decides the ending, not the fight.
    /// </summary>
    public sealed class FinalDuel2D : MonoBehaviour
    {
        public const string BossId = "act4.boss.final_duel";
        public const string WonFlag = "FinalDuelWon";
        public const string IntroSeenFlag = "FinalDuelIntroSeen";
        public const string PhaseTwoSeenFlag = "FinalDuelPhaseTwoSeen";

        public static FinalDuel2D Instance { get; private set; }

        private float minX, maxX, floorY;
        private DialogueLine2D[] lines;
        private GameplayDirector2D director;
        private BoxCollider2D seal, sealEast;
        private SpriteRenderer sealVisual, sealEastVisual;
        private bool running;

        public DuelRival2D Rival { get; private set; }
        public BossEncounter2D Encounter { get; private set; }
        public bool Sealed => seal != null && seal.enabled;
        public bool Running => running;
        public float MinX => minX;
        public float MaxX => maxX;
        public float FloorY => floorY;
        public event Action Won;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        public static FinalDuel2D Create(float x0, float x1, float floor, DialogueLine2D[] lines)
        {
            var go = new GameObject("[INNER ABYSS] B01 · Cámara de las Espadas Hermanas");
            var d = go.AddComponent<FinalDuel2D>();
            d.minX = Mathf.Min(x0, x1); d.maxX = Mathf.Max(x0, x1); d.floorY = floor; d.lines = lines;
            var gate = new GameObject("Duel seal");
            gate.layer = LevelGeometry2D.GroundLayer;
            gate.transform.SetParent(go.transform, false);
            gate.transform.position = new Vector3(d.minX - .3f, floor + 11f, 0f);
            d.seal = gate.AddComponent<BoxCollider2D>();
            d.seal.size = new Vector2(.7f, 22f);
            d.seal.enabled = false;
            d.sealVisual = WorldArt2D.CreateSprite("membrane_gate", gate.transform, new Vector3(0f, -11f + 4f, 0f), 8f, new Color(1f, .6f, .75f, .9f), 2);
            d.sealVisual.enabled = false;
            // the east mouth (the route of Cero arrives from the Antesala de la Espada at floor level)
            var east = new GameObject("Duel seal (east)");
            east.layer = LevelGeometry2D.GroundLayer;
            east.transform.SetParent(go.transform, false);
            east.transform.position = new Vector3(d.maxX + 1f, floor + 3f, 0f);
            d.sealEast = east.AddComponent<BoxCollider2D>();
            d.sealEast.size = new Vector2(.7f, 6f);
            d.sealEast.enabled = false;
            d.sealEastVisual = WorldArt2D.CreateSprite("membrane_gate", east.transform, Vector3.zero, 6f, new Color(1f, .6f, .75f, .9f), 2);
            d.sealEastVisual.enabled = false;
            return d;
        }

        private void Awake() => Instance = this;

        private void Start()
        {
            director = GameplayDirector2D.Instance;
            if (director != null) director.PlayerRespawned += OnRespawned;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (director != null) director.PlayerRespawned -= OnRespawned;
        }

        private void Update()
        {
            if (director != null && !running && GameSession.HasFlag(WonFlag) && !GameSession.HasFlag(FinalEnding2D.SeenFlag)
                && FinalEnding2D.Instance == null && PlayerInside()) { StartCoroutine(ResumeEnding()); return; }
            if (running || director == null || GameSession.HasFlag(WonFlag) || !FinalRoute2D.Committed) return;
            var a = director.Active;
            if (a == null || director.IsLocked || director.IsDeathSequence) return;
            Vector2 p = a.transform.position;
            if (p.x < minX + 1.5f || p.x > maxX - 1f || p.y < floorY - 1f || p.y > floorY + 3f || !a.IsGrounded) return;
            StartCoroutine(Begin());
        }

        private bool PlayerInside()
        {
            var a = director.Active;
            if (a == null || director.IsLocked || director.IsDeathSequence) return false;
            Vector2 p = a.transform.position;
            return p.x >= minX + 1.5f && p.x <= maxX - 1f && p.y >= floorY - 1f && p.y <= floorY + 3f;
        }

        /// <summary>A save left after the duel and before the end of the ending: the ending plays again from FC-01 / FK-01.</summary>
        private IEnumerator ResumeEnding()
        {
            running = true;
            var rivalMotor = director.ReleaseRival();
            if (rivalMotor == null) yield break;
            SetSeal(true);
            bool fromEast = director.Active != null && director.Active.transform.position.x > (minX + maxX) * .5f;
            Vector2 origin = new Vector2(fromEast ? minX + 4f : maxX - 4f, floorY);
            rivalMotor.TryWarpTo(origin + Vector2.up * .1f);
            Rival = DuelRival2D.Install(rivalMotor, this, origin);
            yield return new WaitForFixedUpdate();
            Rival.ShowDefeated();
            FinalEnding2D.Play(this);
        }

        /// <summary>Lines of this route: sections "##cero" (the rival is Kael), "##kael" (the rival is Cero), "##phase2"; inside a
        /// section, lines whose speaker starts with a single '#' are directions for <see cref="CinematicScript2D"/>.</summary>
        public DialogueLine2D[] Section(string name)
        {
            var list = new List<DialogueLine2D>();
            string current = null;
            if (lines != null)
                foreach (var l in lines)
                {
                    if (l == null) continue;
                    if (!string.IsNullOrEmpty(l.speaker) && l.speaker.StartsWith("##")) { current = l.speaker.Substring(2); continue; }
                    if (current == name) list.Add(l);
                }
            return list.ToArray();
        }

        private IEnumerator Begin()
        {
            running = true;
            var route = FinalRoute2D.Route ?? CharacterId.Cero;
            var player = route == CharacterId.Kael ? director.Kael : director.Cero;
            var rivalMotor = director.ReleaseRival();
            if (rivalMotor == null) { running = false; yield break; }
            director.Lock("duel-intro", true);
            SetSeal(true);
            // the rival waits on the far side from the mouth the player came through
            bool fromEast = player.transform.position.x > (minX + maxX) * .5f;
            director.SetRetryCheckpoint(BossId + ".mouth", new Vector2(fromEast ? maxX - 1.2f : minX + 1.2f, floorY), false);
            Vector2 origin = new Vector2(fromEast ? minX + 4f : maxX - 4f, floorY);
            rivalMotor.TryWarpTo(origin + Vector2.up * .1f);
            Rival = DuelRival2D.Install(rivalMotor, this, origin);
            rivalMotor.FaceDirection(fromEast ? 1 : -1);
            player.FaceDirection(fromEast ? -1 : 1);
            BossCamera2D.Frame(7.4f, 1.4f);
            var cam = FindAnyObjectByType<CharacterCameraTarget2D>();
            if (cam != null)
            {
                // two distant silhouettes: the camera holds the whole arena while they speak
                cam.OverrideSmoothTime = .9f;
                cam.OverridePosition = new Vector3((player.transform.position.x + origin.x) * .5f, floorY + 2.8f, 0f);
                cam.FocusPoint = new Vector3((minX + maxX) * .5f, floorY + 2.6f, 0f);
            }
            BossAudio2D.Play(BossCue2D.FriendshipPhrase);
            bool full = !GameSession.HasFlag(IntroSeenFlag);
            if (full)
            {
                // IV-C07 / IV-K07: the friend in front of me — silences, close-ups of Kael, the hand of the Act I (skippable)
                CinematicScript2D.ResetSkip();
                if (cam != null) cam.OverridePosition = new Vector3((player.transform.position.x + origin.x) * .5f, floorY + 2.4f, 0f);
                BossCamera2D.Frame(5.2f, 1.2f);
                yield return CinematicScript2D.Run(Section(route == CharacterId.Cero ? "cero" : "kael"));
                BossCamera2D.Frame(7.4f, 1.4f);
                GameSession.SetFlag(IntroSeenFlag);
            }
            else yield return new WaitForSeconds(.8f);
            if (cam != null) cam.OverridePosition = null;
            if (Encounter == null)
            {
                Encounter = BossEncounter2D.Attach(rivalMotor.gameObject, BossId, route == CharacterId.Cero ? "Kael" : "Cero", DuelRival2D.MaxHealth,
                    minX, maxX, 0);
                if (Encounter != null)
                {
                    Encounter.Subtitle = route == CharacterId.Cero ? "LAS ESPADAS HERMANAS" : "LA MOVILIDAD APRENDIDA";
                    Encounter.PhaseTwoSubtitle = route == CharacterId.Cero ? "MANDATO IMPUESTO" : "VIRUS CONSCIENTE";
                    Encounter.DefeatMessage = "{0} CAE";
                }
            }
            director.Unlock("duel-intro");
            BossAudio2D.SetCombatMusic(1);
            Rival.Begin(full);
        }

        /// <summary>A brief close-up of Kael (his expression) over the fight; it never stops the game.</summary>
        public void CutIn(string mood, float seconds = 1.4f)
        {
            // 2026-12-10: the painted faces of Kael are of another style and were removed at the user's request
            if (!PaintedFaces) return;
            var face = CinematicScript2D.KaelExpression(mood);
            var cinema = FindAnyObjectByType<InnerAbyss2D.UI.AbyssUiRoot>()?.Cinema;
            if (face == null || cinema == null) return;
            var cam = Camera.main;
            bool rivalOnRight = Rival != null && cam != null && Rival.transform.position.x > cam.transform.position.x;
            StartCoroutine(CutInRoutine(cinema, face, seconds, rivalOnRight));
        }

        public int CutIns { get; private set; }

        /// <summary>Kael's painted expression sheet over the fight (off since 2026-12-10: another art style).</summary>
        public static bool PaintedFaces => false;

        private IEnumerator CutInRoutine(InnerAbyss2D.UI.AbyssCinemaOverlay cinema, Sprite face, float seconds, bool left)
        {
            CutIns++;
            cinema.Inset(face, left, 330f, seconds + .6f);
            yield return new WaitForSeconds(seconds);
            cinema.Clear();
        }

        public void SetSeal(bool on)
        {
            if (seal != null) seal.enabled = on;
            if (sealVisual != null) sealVisual.enabled = on;
            if (sealEast != null) sealEast.enabled = on;
            if (sealEastVisual != null) sealEastVisual.enabled = on;
        }

        /// <summary>F02: the phase-II exchange (once per save; a retry only shows the change).</summary>
        public void PhaseTwoScene()
        {
            if (GameSession.HasFlag(PhaseTwoSeenFlag)) return;
            GameSession.SetFlag(PhaseTwoSeenFlag);
            CinematicScript2D.ResetSkip();
            StartCoroutine(CinematicScript2D.Run(Section("phase2")));
        }

        /// <summary>F03 resolved by the fight itself: the rival falls (the endings are increment 7).</summary>
        public void OnRivalDefeated()
        {
            GameSession.SetFlag(WonFlag);
            director?.SnapshotHealthToSave();
            GameSession.Save(WonFlag);
            BossAudio2D.SetCombatMusic(0);
            BossCamera2D.Release();
            var cam = FindAnyObjectByType<CharacterCameraTarget2D>();
            if (cam != null) cam.FocusPoint = null;
            if (director != null && director.ActiveBoss == Encounter) director.ActiveBoss = null;
            Won?.Invoke();
            FinalEnding2D.Play(this);   // the route decides the ending (increment 7)
        }

        private void OnRespawned()
        {
            if (!running || GameSession.HasFlag(WonFlag)) return;
            // a defeat repeats the duel only, with everything reset (the BossEncounter restores its health)
            running = false;
            SetSeal(false);
            BossAudio2D.SetCombatMusic(0);
            BossCamera2D.Release();
            var cam = FindAnyObjectByType<CharacterCameraTarget2D>();
            if (cam != null) cam.FocusPoint = null;
        }
    }

    /// <summary>
    /// The rival of the final duel: the hidden protagonist, driven by an AI that only uses techniques the player knows
    /// (guion §7.2 / §7.3). Every attack has a pose + colour + sound tell, an active window with real hitboxes (the source is
    /// this rival, so Kael's guard/parry and Cero's evade work as always) and a recovery the player can punish. No input
    /// reading, no teleport without marked points, no invulnerability outside the intro, the single phase shift and the
    /// fall. The last clash is fought with normal mechanics, never a QTE.
    /// </summary>
    public sealed class DuelRival2D : MonoBehaviour, IBossPhases2D, IStaggerable2D, IDamageModifier2D
    {
        // the last boss of the game: 28 (the Act III guardian has 26) fell in 6-8 sword hits; 48 asks for ~15-22
        public const int MaxHealth = 48;
        public const int FinalThreshold = 4;     // the last clash starts here (the rival never falls before it)
        private static readonly Color Cyan = new Color(.39f, .87f, .84f), Green = new Color(.55f, 1f, .45f), Magenta = new Color(.78f, .3f, .58f);

        public DuelState2D State { get; private set; } = DuelState2D.Dormant;
        public DuelAttack2D Attack { get; private set; }
        public bool IsPhaseTwo { get; private set; }
        public bool IsKael { get; private set; }
        public bool AutoAttacks { get; set; } = true;
        public bool FinalClashActive { get; private set; }
        public int FinalClashes { get; private set; }
        public int PhaseTransitions { get; private set; }
        public float StateTime => stateTime;
        public float TelegraphSeconds { get; private set; }
        public Vector2 InfiltrateTarget { get; private set; }
        public bool Invulnerable => State == DuelState2D.Dormant || State == DuelState2D.Intro || State == DuelState2D.PhaseShift
                                    || State == DuelState2D.Defeated || hidden;
        public string History => string.Join(" > ", history);

        private readonly List<string> history = new List<string>();
        private CharacterMotor2D motor;
        private CutoutAnimator2D anim;
        private CombatHealth2D health;
        private FinalDuel2D arena;
        private GameplayDirector2D director;
        private Vector2 origin;
        private float minX, maxX, floorY, stateTime, stateDuration, nextFinalAt;
        private bool hitDone, secondDone, hidden, resonanceSecond, phaseScenePlayed;
        private float lockedX, ringRadius;
        private DuelAttack2D last, beforeLast;
        private readonly List<(DuelAttack2D attack, float weight)> options = new List<(DuelAttack2D, float)>();
        // 2026-12-08 boss AI: a short memory and a cooldown per technique, a reading of what the player has been doing
        // (positions and the blows it took — never buttons), bounded answers to relentless pressure, and phase II pairs
        private readonly Dictionary<DuelAttack2D, float> readyAt = new Dictionary<DuelAttack2D, float>();
        private readonly List<DuelAttack2D> memory = new List<DuelAttack2D>();
        private float highTime, farTime, outsideTimer, answerReadyAt, comboReadyAt;
        private int outsideHits, recoverHits;
        private DuelAttack2D answerNext = DuelAttack2D.None;
        private TelegraphMarker2D skyMark;
        private bool skyLocked;
        /// <summary>Damage it takes outside its openings (within 3 s) before it answers (guard for Kael, a slip away for Cero).</summary>
        public const int FreeDamage = 3;
        /// <summary>Blows taken in one recovery before it cuts the recovery short.</summary>
        public const int RecoverBlows = 3;
        /// <summary>Tests and metrics.</summary>
        public int Answers { get; private set; }
        public int Combos { get; private set; }
        public float SkyDashMarkX => lockedX;
        public bool SkyDashMarkLocked => skyLocked;
        private Light2D aura;
        private SpriteRenderer shimmer;
        private int dashDir;

        public static DuelRival2D Install(CharacterMotor2D motor, FinalDuel2D arena, Vector2 origin)
        {
            var r = UnityObjectExtensions2D.GetOrAdd<DuelRival2D>(motor.gameObject);
            r.motor = motor;
            r.arena = arena;
            r.origin = origin;
            r.minX = arena.MinX; r.maxX = arena.MaxX; r.floorY = arena.FloorY;
            r.anim = motor.GetComponent<CutoutAnimator2D>();
            r.health = motor.GetComponent<CombatHealth2D>();
            r.director = GameplayDirector2D.Instance;
            r.IsKael = motor == r.director.Kael;
            r.health.Configure(CombatTeam2D.Hostile, MaxHealth);
            r.health.ClearInvulnerability();
            if (r.shimmer == null)
            {
                r.shimmer = WorldArt2D.CreateSprite("shield_arc", motor.transform, new Vector3(.8f, 1.1f, 0f), 2.4f, new Color(.7f, 1f, 1f, 0f), 40);
                r.shimmer.sortingLayerName = "Characters";
            }
            r.State = DuelState2D.Dormant;
            return r;
        }

        public void Begin(bool fullIntro)
        {
            Enter(DuelState2D.Intro, fullIntro ? .9f : .5f);
            nextFinalAt = 0f;
        }

        // ------------------------------------------------------------------ IBossPhases2D
        public void SetOrigin(Vector2 position) => origin = position;

        public void EnterPhaseTwo()
        {
            if (IsPhaseTwo || State == DuelState2D.Defeated) return;
            IsPhaseTwo = true;
            PhaseTransitions++;
            Attack = DuelAttack2D.None;
            Show(true);
            Enter(DuelState2D.PhaseShift, 1.8f);
            motor.SetAutomatedInput(0f);
            BossCamera2D.Shake(.18f, .9f);
            BossAudio2D.Play(BossCue2D.PhaseShift);
            BossAudio2D.SetCombatMusic(2);
            if (IsKael)
            {
                // the magenta/cyan rift opens in his body (without erasing the ivory and red)
                var inj = KaelInjection2D.Ensure(motor);
                if (inj != null) inj.Surge();
            }
            else GreenSurge();
            anim?.Play("stagger", .06f);
            arena?.PhaseTwoScene();
        }

        public void ResetEncounter()
        {
            StopAllCoroutines();
            emerging = false;
            Show(true);
            IsPhaseTwo = false;
            FinalClashActive = false;
            Attack = DuelAttack2D.None;
            last = beforeLast = answerNext = DuelAttack2D.None;
            readyAt.Clear();
            memory.Clear();
            highTime = farTime = outsideTimer = answerReadyAt = comboReadyAt = 0f;
            outsideHits = recoverHits = 0;
            resonanceSecond = hitDone = secondDone = skyLocked = false;
            nextFinalAt = 0f;
            skyMark = null;
            motor.SetAutomatedInput(0f);
            motor.TryWarpTo(origin + Vector2.up * .1f);
            anim?.Release(.1f);
            Enter(DuelState2D.Dormant, 0f);
        }

        public void ForceAttack(DuelAttack2D attack)
        {
            if (State == DuelState2D.Defeated || attack == DuelAttack2D.None) return;
            StartAttack(attack);
        }

        // ------------------------------------------------------------------ damage
        public int ModifyIncomingDamage(int amount, in DamageContext2D context)
        {
            if (context.SourceTeam != CombatTeam2D.Protagonists) return amount;
            if (Invulnerable) return 0;
            int side = context.SideRelativeTo(transform.position);
            bool frontal = side == 0 || side == motor.FacingDirection;
            if (State == DuelState2D.Guard && frontal)
            {
                // Kael's announced guard: a strike on it is parried and answered (never input reading)
                BossVfx2D.Sparks((Vector2)transform.position + new Vector2(motor.FacingDirection * .7f, 1.2f), new Color(.7f, 1f, 1f), 10);
                BossAudio2D.Play(BossCue2D.Parry);
                StartRiposte();
                return 0;
            }
            if (State == DuelState2D.Active && Attack == DuelAttack2D.ShieldCharge && frontal) { BossAudio2D.Play(BossCue2D.Parry); return 0; }
            if (State == DuelState2D.Active && Attack == DuelAttack2D.ContainmentDome)
            {
                // the wider barrier: a power (Infiltración / Ruptura) breaks it; a sword only rings on it — or wait it out
                if (context.Source is CharacterPower2D)
                {
                    BossVfx2D.Ring((Vector2)transform.position + Vector2.up, Green, 4f, .5f, false);
                    BossAudio2D.Play(BossCue2D.Stun);
                    ClearDome();
                    Enter(DuelState2D.Stunned, 1.8f);
                    return Mathf.Max(1, amount);
                }
                BossAudio2D.Play(BossCue2D.Parry);
                return 0;
            }
            if (State == DuelState2D.FinalOpen)
            {
                // F03: the clash is decided by a normal hit
                Defeat();
                return 0;
            }
            if (State == DuelState2D.Stunned || State == DuelState2D.GuardOpen) amount = Mathf.CeilToInt(amount * 1.5f);
            if (amount > 0 && !FinalClashActive)
            {
                bool opening = State == DuelState2D.Recover || State == DuelState2D.GuardOpen || State == DuelState2D.Stunned;
                if (!opening)
                {
                    outsideTimer = 3f;
                    outsideHits += amount;
                    if (outsideHits >= FreeDamage && Time.time >= answerReadyAt) { outsideHits = 0; QueueAnswer(); }
                }
                else if (State == DuelState2D.Recover && ++recoverHits >= RecoverBlows && Time.time >= answerReadyAt)
                {
                    // three clean blows in one recovery: it does not wait for a fourth
                    recoverHits = 0;
                    QueueAnswer();
                    stateDuration = Mathf.Min(stateDuration, stateTime + .1f);
                }
            }
            if (health.CurrentHealth - amount <= FinalThreshold)
            {
                amount = Mathf.Max(0, health.CurrentHealth - FinalThreshold);
                if (!FinalClashActive) StartCoroutine(BeginFinalClash());
            }
            return amount;
        }

        private IEnumerator BeginFinalClash()
        {
            FinalClashActive = true;
            yield return null;   // after the hit resolves
            if (State == DuelState2D.Defeated) yield break;
            if (State == DuelState2D.PhaseShift) yield return new WaitUntil(() => State != DuelState2D.PhaseShift);
            Show(true);
            ClearDome();
            StartAttack(DuelAttack2D.FinalClash);
            arena?.CutIn(IsKael ? "ira_contenida" : "preocupacion");
            director?.ShowMessage(IsKael ? "Kael reúne lo que queda de sí: el último choque." : "Cero reúne todo su pulso: el último choque.", 2.4f);
        }

        public void Stagger(float seconds)
        {
            if (Invulnerable || State == DuelState2D.Stunned) return;
            if (State != DuelState2D.Active && State != DuelState2D.Telegraph && State != DuelState2D.Riposte) return;
            if (Attack == DuelAttack2D.FinalClash) return;   // the last clash is survived and then punished, not cancelled
            Attack = DuelAttack2D.None;
            Show(true);
            ClearDome();
            BossAudio2D.Play(BossCue2D.Stun);
            BossVfx2D.Sparks((Vector2)transform.position + Vector2.up * 1.4f, new Color(.7f, 1f, 1f), 12);
            anim?.Play("stagger", .05f);
            Enter(DuelState2D.Stunned, Mathf.Max(1.3f, seconds + .4f));
        }

        // ------------------------------------------------------------------ state machine
        private void Enter(DuelState2D next, float duration)
        {
            State = next;
            stateTime = 0f;
            stateDuration = duration;
            history.Add(next == DuelState2D.Telegraph || next == DuelState2D.Active ? $"{next}:{Attack}" : next.ToString());
            if (history.Count > 64) history.RemoveAt(0);
        }

        private CharacterMotor2D Target
        {
            get
            {
                var a = director != null ? director.Active : null;
                return a == null || a.IsDowned ? null : a;
            }
        }

        private int Facing => motor.FacingDirection == 0 ? 1 : motor.FacingDirection;
        private float Tell(float s) => IsPhaseTwo ? Mathf.Max(.4f, s * .85f) : s;
        private void FaceTo(float dx) { if (Mathf.Abs(dx) > .05f) motor.FaceDirection(dx > 0f ? 1 : -1); }

        private void Update()
        {
            if (motor == null || State == DuelState2D.Dormant || State == DuelState2D.Defeated) { UpdateShimmer(); return; }
            if (director == null || director.IsDeathSequence) { motor.SetAutomatedInput(0f); return; }
            if (director.IsLocked && State != DuelState2D.PhaseShift) { motor.SetAutomatedInput(0f); UpdateShimmer(); return; }
            float dt = Time.deltaTime;
            stateTime += dt;
            var target = Target;
            KeepInside();
            ReadPlayer(target, dt);
            switch (State)
            {
                case DuelState2D.Intro:
                    motor.SetAutomatedInput(0f);
                    if (stateTime >= stateDuration) Enter(DuelState2D.Stalk, .7f);
                    break;
                case DuelState2D.PhaseShift:
                    motor.SetAutomatedInput(0f);
                    if (stateTime >= stateDuration && !director.IsLocked) Enter(DuelState2D.Stalk, .4f);
                    break;
                case DuelState2D.Stalk:
                    if (target != null)
                    {
                        float dx = target.transform.position.x - transform.position.x;
                        FaceTo(dx);
                        float want = Mathf.Abs(dx) > 4.2f ? Mathf.Sign(dx) : Mathf.Abs(dx) < 1.8f ? -Mathf.Sign(dx) : 0f;
                        motor.SetAutomatedInput(want * (IsKael ? .55f : .7f));
                        if (want < 0f) FaceTo(dx);
                    }
                    if (stateTime >= stateDuration && AutoAttacks && answerNext != DuelAttack2D.None && target != null && !FinalClashActive)
                    {
                        var answer = answerNext;
                        answerNext = DuelAttack2D.None;
                        Answers++;
                        StartAttack(answer);
                    }
                    else if (stateTime >= stateDuration && AutoAttacks && target != null) StartAttack(NextAttack());
                    break;
                case DuelState2D.Telegraph:
                    motor.SetAutomatedInput(0f);
                    UpdateTelegraph(target);
                    break;
                case DuelState2D.Active:
                    UpdateActive(target, dt);
                    break;
                case DuelState2D.Riposte:
                    motor.SetAutomatedInput(0f);
                    if (!hitDone && stateTime >= .22f && stateTime < .36f)
                        if (HurtActive((Vector2)transform.position + new Vector2(Facing * 1.3f, 1.1f), new Vector2(2.4f, 2.0f), 1, new Vector2(Facing * 6f, 3f))) hitDone = true;
                    if (stateTime >= stateDuration) { Attack = DuelAttack2D.None; Enter(DuelState2D.Recover, .6f); }
                    break;
                case DuelState2D.Guard:
                    motor.SetAutomatedInput(0f);
                    if (target != null) FaceTo(target.transform.position.x - transform.position.x);
                    if (stateTime >= stateDuration)
                    {
                        anim?.Release(.15f);
                        BossAudio2D.Play(BossCue2D.Step);
                        Enter(DuelState2D.GuardOpen, IsPhaseTwo ? .9f : 1.2f);   // waited out: an opening
                        Sfx2D.PlayAt("guard.break", (Vector2)transform.position + Vector2.up * 1f);   // the guard breaks open
                        Fx2D.Play("fx_flash", (Vector2)transform.position + Vector2.up * 1f, 1.2f, new Color(1f, .95f, .9f, .8f), life: .18f, grow: 1.5f, order: 62, flash: true);
                    }
                    break;
                case DuelState2D.GuardOpen:
                case DuelState2D.Recover:
                case DuelState2D.Stunned:
                    motor.SetAutomatedInput(0f);
                    if (stateTime >= stateDuration) Enter(DuelState2D.Stalk, IsPhaseTwo ? .35f : .55f);
                    break;
                case DuelState2D.FinalOpen:
                    motor.SetAutomatedInput(0f);
                    if (stateTime >= stateDuration)
                    {
                        // not punished in time: it rises and tries again (the clash repeats; no QTE, no fail state)
                        anim?.Release(.2f);
                        FinalClashActive = false;
                        Enter(DuelState2D.Stalk, .6f);
                        nextFinalAt = Time.time + .5f;
                        StartCoroutine(BeginFinalClash());
                    }
                    break;
            }
            UpdateShimmer();
        }

        private void KeepInside()
        {
            var p = transform.position;
            if (p.x < minX + .5f || p.x > maxX - .5f || p.y < floorY - 3f)
                motor.TryWarpTo(new Vector2(Mathf.Clamp(p.x, minX + .8f, maxX - .8f), Mathf.Max(p.y, floorY + .1f)));
        }

        private DuelAttack2D NextAttack()
        {
            var t = Target;
            float dist = t != null ? Mathf.Abs(t.transform.position.x - transform.position.x) : 3f;
            bool high = t != null && t.transform.position.y > floorY + 1.6f;
            options.Clear();
            if (IsKael)
            {
                if (dist < 2.8f) { options.Add((DuelAttack2D.ProtectiveCut, 3f)); options.Add((DuelAttack2D.Guard, 2f)); options.Add((DuelAttack2D.GroundSlam, 1.2f)); }
                else { options.Add((DuelAttack2D.ShieldCharge, 2.6f)); options.Add((DuelAttack2D.GroundSlam, 1.6f)); options.Add((DuelAttack2D.Guard, 1f)); }
                if (high) options.Add((DuelAttack2D.GroundSlam, 1.5f));
                if (IsPhaseTwo) { options.Add((DuelAttack2D.ContainmentDome, 1.6f)); options.Add((DuelAttack2D.ImpactRing, 2.2f)); }
            }
            else
            {
                if (dist > 4f) { options.Add((DuelAttack2D.DashCut, 3f)); options.Add((DuelAttack2D.Infiltrate, 1.4f)); options.Add((DuelAttack2D.PogoFall, 1.6f)); }
                else { options.Add((DuelAttack2D.InfectPulse, 2.6f)); options.Add((DuelAttack2D.PogoFall, 2f)); options.Add((DuelAttack2D.DashCut, 1.2f)); }
                if (IsPhaseTwo) { options.Add((DuelAttack2D.RuptureLane, 2.2f)); options.Add((DuelAttack2D.Resonance, 1.8f)); options.Add((DuelAttack2D.SkyDash, 2.0f)); }
            }
            // what the player has been doing (where it stands, never which buttons): up in the air, or keeping away
            bool airborne = highTime > 1.2f, distant = farTime > 2.2f;
            for (int i = 0; i < options.Count; i++)
            {
                var (a, w) = options[i];
                if (IsKael)
                {
                    if (airborne && (a == DuelAttack2D.GroundSlam || a == DuelAttack2D.ImpactRing || a == DuelAttack2D.ShieldCharge)) w *= .45f;
                    if (airborne && a == DuelAttack2D.ProtectiveCut) w *= 1.5f;   // its second beat is high
                    if (distant && a == DuelAttack2D.ShieldCharge) w *= 1.8f;
                }
                else
                {
                    if (airborne && (a == DuelAttack2D.PogoFall || a == DuelAttack2D.SkyDash || a == DuelAttack2D.InfectPulse)) w *= 1.5f;
                    if (airborne && (a == DuelAttack2D.DashCut || a == DuelAttack2D.RuptureLane)) w *= .5f;
                    if (distant && (a == DuelAttack2D.DashCut || a == DuelAttack2D.Infiltrate || a == DuelAttack2D.SkyDash)) w *= 1.5f;
                }
                // a technique on its cooldown is not chosen; one of the last three weighs less (no loop to learn)
                if (readyAt.TryGetValue(a, out float until) && Time.time < until) w = 0f;
                else if (memory.Contains(a)) w *= .45f;
                options[i] = (a, w);
            }
            float Weight((DuelAttack2D attack, float weight) o) => o.attack == last && o.attack == beforeLast ? 0f : o.attack == last ? o.weight * .35f : o.weight;
            float total = 0f;
            foreach (var o in options) total += Weight(o);
            if (total <= 0f) return IsKael ? DuelAttack2D.ProtectiveCut : DuelAttack2D.DashCut;   // everything resting: its basic cut
            float roll = UnityEngine.Random.value * total;
            foreach (var o in options)
            {
                float w = Weight(o);
                if (w <= 0f) continue;
                roll -= w;
                if (roll <= 0f) return o.attack;
            }
            return options[0].attack;
        }

        /// <summary>Seconds before a technique can be chosen again (phase II: shorter).</summary>
        private float CooldownOf(DuelAttack2D a)
        {
            float s = a switch
            {
                DuelAttack2D.ProtectiveCut => 1.6f, DuelAttack2D.ShieldCharge => 3.5f, DuelAttack2D.Guard => 3.5f,
                DuelAttack2D.GroundSlam => 4f, DuelAttack2D.ContainmentDome => 8f, DuelAttack2D.ImpactRing => 6f,
                DuelAttack2D.DashCut => 1.8f, DuelAttack2D.PogoFall => 3.5f, DuelAttack2D.InfectPulse => 4f,
                DuelAttack2D.Infiltrate => 6f, DuelAttack2D.RuptureLane => 5f, DuelAttack2D.Resonance => 7f, DuelAttack2D.SkyDash => 7f,
                _ => 0f
            };
            return IsPhaseTwo ? s * .8f : s;
        }

        /// <summary>Time the player spent up in the air and far away (decays when it stops).</summary>
        private void ReadPlayer(CharacterMotor2D target, float dt)
        {
            outsideTimer -= dt;
            if (outsideTimer <= 0f) outsideHits = 0;
            if (target == null) return;
            bool up = target.transform.position.y > floorY + 1.6f;
            bool far = Mathf.Abs(target.transform.position.x - transform.position.x) > 6f;
            highTime = up ? Mathf.Min(4f, highTime + dt) : Mathf.Max(0f, highTime - dt * 1.5f);
            farTime = far ? Mathf.Min(5f, farTime + dt) : Mathf.Max(0f, farTime - dt * 1.5f);
        }

        /// <summary>
        /// Its answer to a player that keeps striking outside its openings (or lands three blows in one recovery):
        /// Kael raises his guard (frontal — a step round it still finds him), Cero slips away by infiltration (both
        /// points marked). Bounded: at most once every 5 s.
        /// </summary>
        private void QueueAnswer()
        {
            answerReadyAt = Time.time + 5f;
            answerNext = IsKael ? DuelAttack2D.Guard : DuelAttack2D.Infiltrate;
        }

        private void StartAttack(DuelAttack2D attack)
        {
            if (attack != DuelAttack2D.FinalClash)
            {
                readyAt[attack] = Time.time + CooldownOf(attack);
                memory.Add(attack);
                if (memory.Count > 3) memory.RemoveAt(0);
            }
            beforeLast = last;
            last = attack;
            Attack = attack;
            hitDone = false;
            secondDone = false;
            var target = Target;
            if (target != null) FaceTo(target.transform.position.x - transform.position.x);
            motor.SetAutomatedInput(0f);
            Vector2 at = transform.position;
            switch (attack)
            {
                case DuelAttack2D.ProtectiveCut:
                    TelegraphSeconds = Tell(.65f);
                    anim?.Hold("sword_raise", .08f);
                    BossVfx2D.Sparks(at + new Vector2(Facing * .4f, 1.9f), Color.white, 6);
                    BossAudio2D.Play(BossCue2D.Windup);
                    break;
                case DuelAttack2D.ShieldCharge:
                    TelegraphSeconds = Tell(.6f);
                    anim?.Hold("barrier", .08f);
                    TelegraphMarker2D.Zone(new Vector2(at.x + Facing * 2.2f, floorY), 4.2f, TelegraphSeconds, Cyan);
                    BossAudio2D.Play(BossCue2D.GuardRing);
                    break;
                case DuelAttack2D.Guard:
                    Attack = DuelAttack2D.Guard;
                    anim?.Hold("block", .08f);
                    BossAudio2D.Play(BossCue2D.GuardRing);
                    Enter(DuelState2D.Guard, IsPhaseTwo ? 1.1f : 1.4f);
                    return;
                case DuelAttack2D.GroundSlam:
                    TelegraphSeconds = Tell(.75f);
                    anim?.Hold("sword_raise", .08f);
                    TelegraphMarker2D.Zone(new Vector2(at.x, floorY), 9f, TelegraphSeconds + .2f, new Color(1f, .55f, .5f));
                    BossAudio2D.Play(BossCue2D.Windup);
                    motor.ApplyImpulseVelocity(new Vector2(0f, 7f));
                    break;
                case DuelAttack2D.ContainmentDome:
                    TelegraphSeconds = Tell(.85f);
                    anim?.Hold("barrier", .08f);
                    BossVfx2D.Ring(at + Vector2.up, Cyan, 4.4f, TelegraphSeconds, true);
                    BossAudio2D.Play(BossCue2D.Swell);
                    break;
                case DuelAttack2D.ImpactRing:
                    TelegraphSeconds = Tell(.95f);
                    anim?.Hold("containment_impact", .08f);
                    BossVfx2D.Ring(at + Vector2.up * .3f, Cyan, 6f, TelegraphSeconds, true);
                    TelegraphMarker2D.Zone(new Vector2(at.x, floorY), 12f, TelegraphSeconds + .5f, Cyan);
                    BossAudio2D.Play(BossCue2D.Swell);
                    break;
                case DuelAttack2D.DashCut:
                    TelegraphSeconds = Tell(resonanceSecond ? .42f : .55f);
                    anim?.Hold("run_start", .06f);
                    TelegraphMarker2D.Zone(new Vector2(at.x + Facing * 2.8f, floorY), 5.6f, TelegraphSeconds, Green);
                    BossAudio2D.Play(BossCue2D.BladeShing);
                    break;
                case DuelAttack2D.PogoFall:
                    TelegraphSeconds = Tell(.75f);
                    anim?.Play("jump", .05f);
                    motor.ApplyImpulseVelocity(new Vector2(0f, 15f));
                    BossAudio2D.Play(BossCue2D.Swoosh);
                    lockedX = target != null ? target.transform.position.x : at.x;
                    break;
                case DuelAttack2D.InfectPulse:
                    TelegraphSeconds = Tell(.8f);
                    anim?.Hold("pulse", .08f);
                    BossVfx2D.Ring(at + Vector2.up, Green, 3.6f, TelegraphSeconds, true);
                    TelegraphMarker2D.Zone(new Vector2(at.x, floorY), 8f, TelegraphSeconds + .5f, Green);
                    BossAudio2D.Play(BossCue2D.Swell);
                    break;
                case DuelAttack2D.Infiltrate:
                    TelegraphSeconds = Tell(.65f);
                    anim?.Hold("infiltration", .08f);
                    float px = target != null ? target.transform.position.x : (minX + maxX) * .5f;
                    // B: the far side from the player (never on top of the player), both points marked
                    float bx = px > (minX + maxX) * .5f ? minX + 2.4f : maxX - 2.4f;
                    if (Mathf.Abs(bx - px) < 3f) bx = Mathf.Clamp(px + (px > at.x ? 4f : -4f), minX + 1.5f, maxX - 1.5f);
                    InfiltrateTarget = new Vector2(bx, floorY);
                    TelegraphMarker2D.Zone(new Vector2(at.x, floorY), 1.4f, TelegraphSeconds + .4f, Green);
                    TelegraphMarker2D.Zone(InfiltrateTarget, 1.4f, TelegraphSeconds + .6f, Green);
                    BossAudio2D.Play(BossCue2D.Hiss);
                    break;
                case DuelAttack2D.RuptureLane:
                    TelegraphSeconds = Tell(.9f);
                    anim?.Hold("rupture_charge", .08f);
                    TelegraphMarker2D.Zone(new Vector2(at.x + Facing * 3.8f, floorY), 7.2f, TelegraphSeconds + .3f, Green);
                    BossAudio2D.Play(BossCue2D.Swell);
                    break;
                case DuelAttack2D.SkyDash:
                    // three hops up (the triple jump the player knows), the mark of the dive locks on the floor
                    TelegraphSeconds = Tell(1.05f);
                    anim?.Play("jump", .05f);
                    motor.ApplyImpulseVelocity(new Vector2(0f, 10f));
                    BossAudio2D.Play(BossCue2D.Swoosh);
                    lockedX = Mathf.Clamp(target != null ? target.transform.position.x : at.x, minX + 1.2f, maxX - 1.2f);
                    skyLocked = false;
                    StartCoroutine(TripleHop());
                    skyMark = TelegraphMarker2D.Zone(new Vector2(lockedX, floorY), 2.6f, TelegraphSeconds + .35f, Green);
                    break;
                case DuelAttack2D.Resonance:
                    resonanceSecond = false;
                    Attack = DuelAttack2D.DashCut;
                    StartAttack(DuelAttack2D.DashCut);
                    last = DuelAttack2D.Resonance;
                    resonanceSecond = true;   // a second dash follows (bounded: once)
                    return;
                case DuelAttack2D.FinalClash:
                    FinalClashes++;
                    TelegraphSeconds = 1.2f;   // the longest, universal tell
                    anim?.Hold(IsKael ? "sword_raise" : "run_start", .08f);
                    TelegraphMarker2D.Zone(new Vector2((minX + maxX) * .5f, floorY), maxX - minX, TelegraphSeconds + .2f, IsKael ? Cyan : Green);
                    BossVfx2D.Ring(at + Vector2.up, Color.white, 5f, TelegraphSeconds, true);
                    BossAudio2D.Play(BossCue2D.GuardianVoice);
                    break;
            }
            Enter(DuelState2D.Telegraph, TelegraphSeconds);
        }

        private void UpdateTelegraph(CharacterMotor2D target)
        {
            if (Attack == DuelAttack2D.SkyDash && !skyLocked)
            {
                // the dive's mark follows the player during the hops (8 u/s at most), then locks with a flash: the last
                // ~45 % of the tell is for getting out of it — the dive never homes after the lock
                if (stateTime < TelegraphSeconds * .55f && target != null)
                {
                    lockedX = Mathf.MoveTowards(lockedX, Mathf.Clamp(target.transform.position.x, minX + 1.2f, maxX - 1.2f), 8f * Time.deltaTime);
                    if (skyMark != null) skyMark.transform.position = new Vector3(lockedX, skyMark.transform.position.y, 0f);
                }
                else
                {
                    skyLocked = true;
                    TelegraphMarker2D.Zone(new Vector2(lockedX, floorY), 2.0f, .6f, Green);
                    BossAudio2D.Play(BossCue2D.BladeShing);
                }
            }
            if (Attack == DuelAttack2D.PogoFall)
            {
                // the mark follows until the apex, then LOCKS — no homing after that
                if (stateTime < TelegraphSeconds * .6f && target != null) lockedX = Mathf.Clamp(target.transform.position.x, minX + 1f, maxX - 1f);
                if (stateTime >= TelegraphSeconds * .6f && !secondDone)
                {
                    secondDone = true;
                    TelegraphMarker2D.Zone(new Vector2(lockedX, floorY), 1.8f, .6f, Green);
                }
            }
            if (stateTime < stateDuration) return;
            anim?.Release(.05f);
            Vector2 at = transform.position;
            switch (Attack)
            {
                case DuelAttack2D.ProtectiveCut: anim?.Play("attack_fwd", .04f); BossAudio2D.Play(BossCue2D.BladeWhoosh); Enter(DuelState2D.Active, .95f); break;
                case DuelAttack2D.ShieldCharge: anim?.Hold("barrier", .04f); dashDir = Facing; BossAudio2D.Play(BossCue2D.Charge); Enter(DuelState2D.Active, .38f); break;
                case DuelAttack2D.GroundSlam:
                    anim?.Play("containment_impact", .04f);
                    BossCamera2D.Shake(.12f, .3f);
                    BossAudio2D.Play(BossCue2D.Impact);
                    GroundWave2D.SpawnFor(new Vector2(at.x, floorY), 1, 6.5f, this);
                    GroundWave2D.SpawnFor(new Vector2(at.x, floorY), -1, 6.5f, this);
                    Enter(DuelState2D.Recover, 1.0f);
                    Attack = DuelAttack2D.None;
                    break;
                case DuelAttack2D.ContainmentDome:
                    ShowDome(true);
                    BossAudio2D.Play(BossCue2D.GuardRing);
                    Enter(DuelState2D.Active, 1.6f);
                    break;
                case DuelAttack2D.ImpactRing:
                    anim?.Play("containment_impact", .04f);
                    BossCamera2D.Shake(.14f, .35f);
                    BossAudio2D.Play(BossCue2D.Burst);
                    ringRadius = 0f;
                    Enter(DuelState2D.Active, .7f);
                    break;
                case DuelAttack2D.DashCut: anim?.Play("dash", .04f); dashDir = Facing; BossAudio2D.Play(BossCue2D.BladeWhoosh); Enter(DuelState2D.Active, .32f); break;
                case DuelAttack2D.PogoFall: anim?.Play("attack_down", .04f); BossAudio2D.Play(BossCue2D.Swoosh); Enter(DuelState2D.Active, .7f); break;
                case DuelAttack2D.InfectPulse: anim?.Play("pulse", .04f); BossAudio2D.Play(BossCue2D.Burst); ringRadius = 0f; Enter(DuelState2D.Active, .55f); break;
                case DuelAttack2D.Infiltrate: Show(false); BossAudio2D.Play(BossCue2D.Hiss); Enter(DuelState2D.Active, .4f); break;
                case DuelAttack2D.SkyDash:
                    anim?.Play("dash", .04f);
                    dashDir = lockedX >= at.x ? 1 : -1;
                    FaceTo(dashDir);
                    BossAudio2D.Play(BossCue2D.BladeWhoosh);
                    Enter(DuelState2D.Active, .8f);
                    break;
                case DuelAttack2D.RuptureLane:
                    anim?.Play("rupture_burst", .04f);
                    BossAudio2D.Play(BossCue2D.Burst);
                    BossCamera2D.Shake(.12f, .3f);
                    for (int i = 0; i < 6; i++) BossVfx2D.Sparks(new Vector2(at.x + Facing * (1f + i * 1.2f), floorY + .4f), Green, 4);
                    Enter(DuelState2D.Active, .3f);
                    break;
                case DuelAttack2D.FinalClash:
                    anim?.Play(IsKael ? "attack_fwd" : "dash", .04f);
                    dashDir = Facing;
                    BossAudio2D.Play(BossCue2D.BladeShing);
                    Enter(DuelState2D.Active, .6f);
                    break;
            }
        }

        private void UpdateActive(CharacterMotor2D target, float dt)
        {
            Vector2 at = transform.position;
            switch (Attack)
            {
                case DuelAttack2D.ProtectiveCut:
                    motor.SetAutomatedInput(0f);
                    // two beats: low and forward, then high (a different rhythm) — jump over the first, step back from the second
                    if (!hitDone && stateTime >= .08f && stateTime < .22f && HurtActive(at + new Vector2(Facing * 1.3f, .7f), new Vector2(2.4f, 1.4f), 1, new Vector2(Facing * 5f, 3f))) hitDone = true;
                    if (stateTime >= .45f && stateTime - dt < .45f) { anim?.Play("attack_up", .04f); BossAudio2D.Play(BossCue2D.BladeWhoosh); hitDone = false; secondDone = true; }
                    if (secondDone && !hitDone && stateTime >= .53f && stateTime < .66f && HurtActive(at + new Vector2(Facing * 1.2f, 1.9f), new Vector2(2.4f, 2.0f), 1, new Vector2(Facing * 5f, 4f))) hitDone = true;
                    if (stateTime >= stateDuration) EndAttack(1.0f);
                    break;
                case DuelAttack2D.ShieldCharge:
                case DuelAttack2D.DashCut:
                case DuelAttack2D.FinalClash:
                {
                    float speed = Attack == DuelAttack2D.ShieldCharge ? 10f : Attack == DuelAttack2D.DashCut ? 14f : 16f;
                    motor.ApplyImpulseVelocity(new Vector2(dashDir * speed, Mathf.Min(0f, motor.Velocity.y)));
                    if (!hitDone && HurtActive(at + new Vector2(dashDir * .7f, 1.0f), new Vector2(1.8f, 2.0f), 1, new Vector2(dashDir * 7f, 4f))) hitDone = true;
                    bool wall = (dashDir > 0 && at.x >= maxX - 1.2f) || (dashDir < 0 && at.x <= minX + 1.2f);
                    if (stateTime >= stateDuration || wall)
                    {
                        motor.ApplyImpulseVelocity(Vector2.zero);
                        if (Attack == DuelAttack2D.FinalClash)
                        {
                            // survived: it stays open (kneeling under its own momentum) — a normal hit decides
                            Attack = DuelAttack2D.None;
                            anim?.Hold("kneel", .12f);
                            BossAudio2D.Play(BossCue2D.Stun);
                            director?.ShowMessage("¡Ahora!", 1.2f);
                            Enter(DuelState2D.FinalOpen, 3.2f);
                        }
                        else if (Attack == DuelAttack2D.DashCut && resonanceSecond && target != null && Mathf.Abs(target.transform.position.x - at.x) < 9f)
                        {
                            resonanceSecond = false;
                            StartAttack(DuelAttack2D.DashCut);   // the second dash of the resonance (only one)
                        }
                        else
                        {
                            resonanceSecond = false;
                            // the charge ends past him: the back is exposed
                            EndAttack(Attack == DuelAttack2D.ShieldCharge ? 1.1f : .9f);
                        }
                    }
                    break;
                }
                case DuelAttack2D.ContainmentDome:
                    motor.SetAutomatedInput(0f);
                    if (!hitDone && HurtActive(at + Vector2.up * 1.1f, new Vector2(4.2f, 3.2f), 1, new Vector2(Mathf.Sign((target != null ? target.transform.position.x : at.x + 1) - at.x) * 7f, 5f))) hitDone = true;
                    if (stateTime >= stateDuration) { ClearDome(); EndAttack(1.2f); }
                    break;
                case DuelAttack2D.ImpactRing:
                case DuelAttack2D.InfectPulse:
                {
                    motor.SetAutomatedInput(0f);
                    float maxR = Attack == DuelAttack2D.ImpactRing ? 6f : 4f;
                    ringRadius = Mathf.Min(maxR, ringRadius + maxR / stateDuration * dt);
                    if (Attack == DuelAttack2D.ImpactRing && UnityEngine.Random.value < .5f)
                    {
                        BossVfx2D.Dust(new Vector2(at.x + ringRadius, floorY), 1, .3f);
                        BossVfx2D.Dust(new Vector2(at.x - ringRadius, floorY), 1, .3f);
                    }
                    if (!hitDone && target != null)
                    {
                        Vector2 tp = target.transform.position;
                        float d = Mathf.Abs(tp.x - at.x);
                        bool lowEnough = Attack == DuelAttack2D.ImpactRing ? tp.y < floorY + .9f : tp.y < floorY + 2.4f;   // the ring rides the floor: jump it
                        if (lowEnough && d <= ringRadius + .3f && d >= ringRadius - .7f)
                        {
                            var h = target.GetComponent<CombatHealth2D>();
                            if (h != null && h.ApplyDamage(1, CombatTeam2D.Hostile, new Vector2(Mathf.Sign(tp.x - at.x) * 6f, 4f), this)) hitDone = true;
                            else hitDone = true;   // guarded or evaded: it does not hit twice
                        }
                    }
                    if (stateTime >= stateDuration) EndAttack(Attack == DuelAttack2D.ImpactRing ? 1.0f : .8f);
                    break;
                }
                case DuelAttack2D.SkyDash:
                {
                    // the dive: diagonal, onto the locked mark — it never homes in after the lock
                    Vector2 goal = new Vector2(lockedX, floorY);
                    Vector2 step = Vector2.MoveTowards(at, goal, 19f * dt);
                    motor.TryWarpTo(step);
                    motor.ApplyImpulseVelocity(Vector2.zero);
                    if (!hitDone && HurtActive(at + new Vector2(dashDir * .5f, .9f), new Vector2(1.8f, 1.8f), 1, new Vector2(dashDir * 6f, 4f))) hitDone = true;
                    if ((step - goal).sqrMagnitude < .02f || stateTime >= stateDuration)
                    {
                        BossVfx2D.Dust(new Vector2(at.x, floorY), 8, 1f);
                        BossVfx2D.Ring(new Vector2(at.x, floorY + .4f), Green, 2.4f, .35f, false);
                        BossCamera2D.Shake(.1f, .25f);
                        BossAudio2D.Play(BossCue2D.Impact);
                        EndAttack(1.15f);   // the landing leaves her open
                    }
                    break;
                }
                case DuelAttack2D.PogoFall:
                    // a straight drop on the locked mark
                    motor.TryWarpTo(new Vector2(Mathf.MoveTowards(at.x, lockedX, 18f * dt), at.y));
                    motor.ApplyImpulseVelocity(new Vector2(0f, -22f));
                    if (motor.IsGrounded || at.y <= floorY + .05f || stateTime >= stateDuration)
                    {
                        BossVfx2D.Dust(new Vector2(at.x, floorY), 8, 1f);
                        BossCamera2D.Shake(.1f, .25f);
                        BossAudio2D.Play(BossCue2D.Impact);
                        HurtActive(new Vector2(at.x, floorY + .8f), new Vector2(2.2f, 1.6f), 1, new Vector2(Facing * 5f, 5f));
                        EndAttack(1.0f);
                    }
                    break;
                case DuelAttack2D.Infiltrate:
                    motor.SetAutomatedInput(0f);
                    if (stateTime >= stateDuration && !emerging)
                    {
                        emerging = true;
                        motor.TryWarpTo(InfiltrateTarget + Vector2.up * .1f);
                        Show(true);
                        BossVfx2D.Ring(InfiltrateTarget + Vector2.up, Green, 2.4f, .4f, false);
                        if (target != null) FaceTo(target.transform.position.x - InfiltrateTarget.x);
                        StartCoroutine(Emerge());
                    }
                    break;
                case DuelAttack2D.RuptureLane:
                    motor.SetAutomatedInput(0f);
                    if (!hitDone && target != null)
                    {
                        Vector2 tp = target.transform.position;
                        float along = (tp.x - at.x) * Facing;
                        if (along > .2f && along < 7.6f && tp.y < floorY + 1.4f)
                        {
                            var h = target.GetComponent<CombatHealth2D>();
                            h?.ApplyDamage(1, CombatTeam2D.Hostile, new Vector2(Facing * 6f, 5f), this);
                            hitDone = true;
                        }
                    }
                    if (stateTime >= stateDuration) EndAttack(1.1f);
                    break;
                default:
                    EndAttack(.6f);
                    break;
            }
        }

        private bool emerging;

        /// <summary>The marked dash starts once the body stands at the second point (after a physics step).</summary>
        public int SkyDashes { get; private set; }

        private IEnumerator TripleHop()
        {
            SkyDashes++;
            for (int i = 0; i < 2; i++)
            {
                yield return new WaitForSeconds(.3f);
                if (Attack != DuelAttack2D.SkyDash || State != DuelState2D.Telegraph) yield break;
                motor.ApplyImpulseVelocity(new Vector2(0f, 9f - i));
                anim?.Play("flip", .04f);
                BossVfx2D.Sparks((Vector2)transform.position + Vector2.up * .3f, Green, 5);
                BossAudio2D.Play(BossCue2D.Swoosh);
            }
        }

        private IEnumerator Emerge()
        {
            yield return new WaitForFixedUpdate();
            yield return null;
            emerging = false;
            if (State == DuelState2D.Active && Attack == DuelAttack2D.Infiltrate) StartAttack(DuelAttack2D.DashCut);
        }

        private void EndAttack(float recover)
        {
            recoverHits = 0;
            if (TryCombo()) return;
            Attack = DuelAttack2D.None;
            motor.SetAutomatedInput(0f);
            anim?.Release(.12f);
            Enter(DuelState2D.Recover, recover);
        }

        /// <summary>
        /// Phase II pairs, each with its full tell and at most one every 5 s: Kael's charge that stops at the player's side
        /// turns into his protective cut, his dome into the ring; Cero's dash leapt over becomes a pogo, a pogo landed
        /// beside the player becomes the pulse. The recovery after the second one is the usual opening.
        /// </summary>
        private bool TryCombo()
        {
            var target = Target;
            if (!AutoAttacks || !IsPhaseTwo || target == null || Time.time < comboReadyAt || FinalClashActive || resonanceSecond) return false;
            float dx = Mathf.Abs(target.transform.position.x - transform.position.x);
            bool up = target.transform.position.y > floorY + 1.4f;
            var next = DuelAttack2D.None;
            if (IsKael)
            {
                if (Attack == DuelAttack2D.ShieldCharge && dx < 2.6f) next = DuelAttack2D.ProtectiveCut;
                else if (Attack == DuelAttack2D.ContainmentDome && dx < 5.5f) next = DuelAttack2D.ImpactRing;
            }
            else
            {
                if (Attack == DuelAttack2D.DashCut && up) next = DuelAttack2D.PogoFall;
                else if (Attack == DuelAttack2D.PogoFall && dx < 3.5f) next = DuelAttack2D.InfectPulse;
            }
            if (next == DuelAttack2D.None) return false;
            comboReadyAt = Time.time + 5f;
            Combos++;
            anim?.Release(.06f);
            StartAttack(next);
            return true;
        }

        private void StartRiposte()
        {
            Attack = DuelAttack2D.Guard;
            hitDone = false;
            anim?.Release(.04f);
            anim?.Play("attack_fwd", .04f);
            Enter(DuelState2D.Riposte, .62f);
        }

        /// <summary>The fallen pose without the fall's events (an ending resumed from a save).</summary>
        public void ShowDefeated()
        {
            motor.SetAutomatedInput(0f);
            anim?.Hold("kneel", .05f);
            health.GrantInvulnerability(1e6f);
            Enter(DuelState2D.Defeated, 0f);
        }

        private void Defeat()
        {
            Attack = DuelAttack2D.None;
            FinalClashActive = false;
            StopAllCoroutines();
            Show(true);
            ClearDome();
            motor.SetAutomatedInput(0f);
            motor.ApplyImpulseVelocity(Vector2.zero);   // the fall stops the momentum of the clash
            anim?.Hold("kneel", .2f);
            BossCamera2D.Shake(.2f, .6f);
            BossAudio2D.Play(BossCue2D.Death);
            Enter(DuelState2D.Defeated, 0f);
            health.GrantInvulnerability(1e6f);
            arena?.OnRivalDefeated();
        }

        /// <summary>Hurts the player if its body overlaps the box (the source is this rival: guard, parry and evade apply).</summary>
        internal bool HurtActive(Vector2 center, Vector2 size, int amount, Vector2 knockback)
        {
            var a = Target;
            if (a == null || director == null || director.IsDeathSequence) return false;
            Vector2 feet = a.transform.position;
            var body = Rect.MinMaxRect(feet.x - .32f, feet.y, feet.x + .32f, feet.y + 1.75f);
            var box = new Rect(center - size * .5f, size);
            if (!body.Overlaps(box)) return false;
            if (!a.TryGetComponent(out CombatHealth2D h)) return false;
            h.ApplyDamage(amount, CombatTeam2D.Hostile, knockback, this);
            return true;   // a guarded or evaded hit still counts as used
        }

        // ------------------------------------------------------------------ visuals
        private void Show(bool visible)
        {
            hidden = !visible;
            var rig = GetComponent<CutoutRig2D>();
            if (rig != null)
                foreach (var r in rig.Renderers)
                    if (r != null) { var c = r.color; c.a = visible ? 1f : .12f; r.color = c; }
        }

        private SpriteRenderer dome;

        private void ShowDome(bool on)
        {
            if (on && dome == null)
            {
                dome = WorldArt2D.CreateSprite("ring_cyan", transform, new Vector3(0f, 1.2f, 0f), 4.4f, new Color(.6f, 1f, 1f, .75f), 41);
                dome.sortingLayerName = "Characters";
            }
            if (dome != null) dome.enabled = on;
        }

        private void ClearDome() => ShowDome(false);

        private void UpdateShimmer()
        {
            if (shimmer == null || motor == null) return;
            bool guard = State == DuelState2D.Guard || (State == DuelState2D.Active && Attack == DuelAttack2D.ShieldCharge)
                         || (State == DuelState2D.Telegraph && Attack == DuelAttack2D.ShieldCharge);
            var c = shimmer.color;
            c.a = Mathf.MoveTowards(c.a, guard ? .8f + .15f * Mathf.Sin(Time.time * 16f) : 0f, 6f * Time.deltaTime);
            shimmer.color = c;
            shimmer.transform.localPosition = new Vector3(Facing * .75f, 1.1f, 0f);
            var s = shimmer.transform.localScale;
            shimmer.transform.localScale = new Vector3(Mathf.Abs(s.x) * Facing * Mathf.Sign(transform.lossyScale.x), s.y, 1f);
            if (aura != null) aura.intensity = .6f + .25f * Mathf.Sin(Time.time * 4.1f) + .15f * Mathf.Sin(Time.time * 9.3f);
        }

        /// <summary>Cero, phase II: brighter, greener marks — the same silhouette and personality.</summary>
        private void GreenSurge()
        {
            if (aura == null)
            {
                var go = new GameObject("Infection aura (phase II)");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, .9f, 0f);
                aura = WorldPickup2D.AddGlow(go, Green, 2.6f, .8f);
                var rig = GetComponent<CutoutRig2D>();
                var torso = rig != null ? rig.Bone("torso") : null;
                if (torso != null)
                    foreach (var (angle, length) in new[] { (70f, .45f), (125f, .38f), (25f, .3f) })
                    {
                        var f = GreenFracture2D.Create(torso, (Vector2)torso.position, angle, length, 0f, new Color(.85f, 1f, .75f, 1f), new Color(.45f, 1f, .4f, .4f), 33, .55f);
                        f.Grow(1f);
                    }
            }
            BossVfx2D.Ring((Vector2)transform.position + Vector2.up, Green, 5f, .9f, false);
        }
    }
}
