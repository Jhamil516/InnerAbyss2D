using System;
using System.Collections;
using System.Collections.Generic;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Scene-level orchestrator created automatically in any scene that contains a
    /// <see cref="CharacterSwitcher2D"/>. Owns: session bootstrap, protagonist resources, retry
    /// checkpoints and respawn, hazard recovery, control locks (dialogue/pause/death), upgrade
    /// effects, map discovery, level content from Resources/Levels/&lt;scene&gt;.json and the UI layer.
    /// It modifies nothing on disk except through explicit saves (sanctuaries / infectious links).
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class GameplayDirector2D : MonoBehaviour
    {
        public static GameplayDirector2D Instance { get; private set; }

        /// <summary>UI layer hooks (set by InnerAbyss2D.UI so Gameplay does not depend on UI).</summary>
        public static Action<GameplayDirector2D> UiFactory;

        public CharacterSwitcher2D Switcher { get; private set; }
        public CharacterMotor2D Cero { get; private set; }
        public CharacterMotor2D Kael { get; private set; }
        public CharacterMotor2D Active => Switcher != null ? Switcher.ActiveCharacter : null;
        public CharacterMotor2D Companion => Switcher != null ? Switcher.Companion : null;
        public string SceneName { get; private set; }
        public LevelLayout2D Layout { get; private set; }
        public MapSystem2D Map { get; private set; }
        public BossEncounter2D ActiveBoss { get; internal set; }
        public bool IsDeathSequence { get; private set; }
        public bool IsLocked => locks.Count > 0;

        public event Action<string, float> MessageRequested;
        public event Action PlayerRespawned;
        public event Action DeathStarted;
        public event Action<string> ResultsRequested;
        public event Action<DialogueLine2D[], Action> DialogueRequested;
        /// <summary>Themed yes/no confirmation (title, body, yes label, no label, answer). UI subscribes (Acto IV: D2).</summary>
        public event Action<string, string, string, string, Action<bool>> ConfirmRequested;
        public event Action<bool> UpgradeScreenRequested;   // true = purchases allowed (sanctuary)
        public event Action<string> InteractionPromptChanged;
        public event Action<float> LinkChannelProgress;     // 0..1, <0 hides

        private readonly HashSet<string> locks = new HashSet<string>();
        private bool switchingAllowedBeforeLock = true;
        private Vector2 sceneStart;
        private readonly Queue<Vector2> safeGround = new Queue<Vector2>();
        private float safeGroundTimer;
        private float promptTimer;
        private string lastPrompt;
        private Act1Hud2D legacyHud;
        private string companionHoldFlag;

        /// <summary>True while the companion has not been met yet (Act I: Cero awakens alone).</summary>
        public bool CompanionHeld => !string.IsNullOrEmpty(companionHoldFlag) && !GameSession.HasFlag(companionHoldFlag);

        private void EnforceCompanionHold()
        {
            if (string.IsNullOrEmpty(companionHoldFlag)) return;
            if (!CompanionHeld)
            {
                companionHoldFlag = null;
                if (Switcher != null && !IsLocked) Switcher.SetSwitchingAllowed(true);
                if (Kael != null && Kael.TryGetComponent(out CompanionFollower2D f) && Active != Kael) f.enabled = true;
                ShowMessage("Kael te acompaña. Cambia de protagonista con Tab.", 3f);
                return;
            }
            if (Switcher != null && Switcher.SwitchingAllowed) Switcher.SetSwitchingAllowed(false);
            var waiting = Active == Cero ? Kael : Cero;
            if (waiting != null && waiting.TryGetComponent(out CompanionFollower2D follower) && follower.enabled)
            {
                follower.enabled = false;
                waiting.SetAutomatedInput(0f);
            }
        }

        private static bool hooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            if (hooked) SceneManager.sceneLoaded -= OnSceneLoaded;
            hooked = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (!hooked)
            {
                SceneManager.sceneLoaded += OnSceneLoaded;
                hooked = true;
            }
            TryCreate();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => TryCreate();

        private static void TryCreate()
        {
            if (Instance != null) return;
            if (FindAnyObjectByType<CharacterSwitcher2D>() == null) return;
            new GameObject("[INNER ABYSS] Gameplay Director").AddComponent<GameplayDirector2D>();
        }

        // ------------------------------------------------------------------ lifecycle
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            SceneName = SceneManager.GetActiveScene().name;
            GameSession.EnsureSession();
            Switcher = FindAnyObjectByType<CharacterSwitcher2D>();
            foreach (var identity in FindObjectsByType<CharacterIdentity2D>())
            {
                var motor = identity.GetComponent<CharacterMotor2D>();
                if (motor == null) continue;
                CharacterFeedback2D.Attach(identity.gameObject);   // sound and effects of movement, sword, defence, powers
                ActAmbience2D.Ensure(transform);                   // the ambient life of the act around the camera
                if (identity.Id == CharacterId.Cero) Cero = motor;
                else Kael = motor;
            }
            Layout = LevelLayout2D.Load(SceneName);
            Map = gameObject.AddComponent<MapSystem2D>();
            CompanionFollower2D.Context = new CompanionServices2D(this);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            GameSession.ResourcesChanged -= OnResourcesChanged;
            GameSession.ProgressChanged -= ApplyUpgradeEffects;
            Act1Hud2D.MessageRequested -= OnLegacyMessage;
            if (Time.timeScale == 0f) Time.timeScale = 1f;
        }

        private void Start()
        {
            var data = GameSession.Data;
            data.sceneName = SceneName;
            if (Layout != null) data.act = Mathf.Max(data.act, Layout.act);
            // The switcher initializes in its own Start (after ours), so fall back to Cero's spawn.
            var startMotor = Active != null ? Active : Cero;
            sceneStart = startMotor != null ? (Vector2)startMotor.transform.position : Vector2.zero;

            PrepareProtagonist(Cero, data.ceroHealth);
            PrepareProtagonist(Kael, data.kaelHealth);
            if (Cero != null && Kael != null) Synchrony2D.Install(this, Cero.GameplayActions);
            // The protagonists never block each other: the companion can pass the player and never
            // ends up standing on top of them.
            if (Cero != null && Kael != null)
                foreach (var a in Cero.GetComponents<Collider2D>())
                    foreach (var b in Kael.GetComponents<Collider2D>())
                        Physics2D.IgnoreCollision(a, b, true);

            if (GameSession.PendingSpawnFromSave && data.sceneName == SceneName && data.hasRespawn)
            {
                GameSession.PendingSpawnFromSave = false;
                var spawn = new Vector2(data.respawnX, data.respawnY);
                PlaceProtagonists(spawn);
                if (Switcher != null)
                {
                    var wanted = data.activeCharacter == "Kael" ? Kael : Cero;
                    if (wanted != null) Switcher.SetActiveCharacter(wanted);
                }
                foreach (var spawner in FindObjectsByType<EnemyWaveSpawner2D>()) spawner.SkipWavesBehind(spawn.x);
                GameSession.SetRetryCheckpoint(SceneName, data.respawnId, spawn);
            }
            bool freshStart = !GameSession.RetryCheckpoint.valid || GameSession.RetryCheckpoint.scene != SceneName;
            if (freshStart && Layout?.spawn != null && !data.hasRespawn)
            {
                sceneStart = new Vector2(Layout.spawn.x, Layout.spawn.y);
                Cero?.TryWarpTo(sceneStart);
            }
            if (Layout?.spawn != null && !string.IsNullOrEmpty(Layout.spawn.holdCompanionUntil) && !GameSession.HasFlag(Layout.spawn.holdCompanionUntil))
            {
                companionHoldFlag = Layout.spawn.holdCompanionUntil;
                // before the meeting the companion waits at its story spot (e.g. Kael on a ledge, watching)
                if (Kael != null && (Layout.spawn.companionX != 0f || Layout.spawn.companionY != 0f) && !GameSession.PendingSpawnFromSave)
                    Kael.TryWarpTo(new Vector2(Layout.spawn.companionX, Layout.spawn.companionY + .05f));
            }
            if (freshStart)
                GameSession.SetRetryCheckpoint(SceneName, "scene.start", sceneStart);

            if (Layout != null) Layout.Spawn(this);
            ApplyWorldState();
            ApplyUpgradeEffects();
            HideLegacyHud();

            GameSession.ResourcesChanged += OnResourcesChanged;
            GameSession.ProgressChanged += ApplyUpgradeEffects;
            Act1Hud2D.MessageRequested += OnLegacyMessage;
            if (Switcher != null) Switcher.ActiveCharacterChanged += OnActiveChanged;

            UpdateDrawOrder();
            DepthLighting2D.Install();
            ObjectiveGuide2D.Ensure();
            GuideTips2D.Ensure(this);
            UiFactory?.Invoke(this);
            if (UiFactory == null) Debug.LogWarning("[GameplayDirector2D] No UI factory registered; themed UI unavailable.");
        }

        private void PrepareProtagonist(CharacterMotor2D motor, int savedHealth)
        {
            if (motor == null) return;
            var actions = motor.GameplayActions;
            var defense = UnityObjectExtensions2D.GetOrAdd<ProtagonistDefense2D>(motor.gameObject);
            defense.Initialize(actions);
            var loadout = UnityObjectExtensions2D.GetOrAdd<PowerLoadout2D>(motor.gameObject);
            loadout.Initialize(actions);
            UnityObjectExtensions2D.GetOrAdd<CompanionCommand2D>(motor.gameObject);
            UnityObjectExtensions2D.GetOrAdd<CompanionGrit2D>(motor.gameObject);   // kneels only in boss fights
            if (motor == Cero)
            {
                var caster = UnityObjectExtensions2D.GetOrAdd<InfectiousLinkCaster2D>(motor.gameObject);
                caster.Initialize(this, actions);
            }
            AttachArticulatedVisuals(motor);
            if (motor.TryGetComponent(out MeleeAttack2D melee) && motor == Cero)
                melee.AttackRefusedNoWeapon += OnUnarmedAttack;
            var health = motor.GetComponent<CombatHealth2D>();
            if (health != null)
            {
                health.SetMaximumHealth(GameSession.MaxHealth, true);
                health.RestoreTo(Mathf.Clamp(savedHealth, 1, GameSession.MaxHealth), 0f);
            }
        }

        /// <summary>
        /// Replaces the legacy single-sprite visuals with the articulated cutout rig and aligns the
        /// sword hitbox with the new reach. Colliders and the Rigidbody2D are not changed.
        /// </summary>
        private void AttachArticulatedVisuals(CharacterMotor2D motor)
        {
            string kind = motor == Kael ? "Kael" : "Cero";
            var animator = CutoutAnimator2D.Attach(motor, kind);
            if (animator == null) return;
            if (motor.TryGetComponent(out MeleeAttack2D melee))
            {
                if (motor == Kael) melee.ConfigureHitbox(new Vector2(1.45f, 1.05f), new Vector2(.85f, .95f), new Vector2(1.1f, 1.25f), .95f);
                else melee.ConfigureHitbox(new Vector2(1.3f, 1f), new Vector2(.8f, .95f), new Vector2(1f, 1.2f), .95f);
            }
            int act = GameSession.Data != null ? GameSession.Data.act : 1;
            // Prepared progression hooks: Cero grows unstable from Act III; Kael after the Act IV treatment.
            animator.Instability = motor == Cero ? (act >= 4 ? .35f : act >= 3 ? .15f : 0f)
                                                 : (GameSession.HasFlag("act4.kael.injected") ? .45f : 0f);
        }

        private void UpdateDrawOrder()
        {
            foreach (var motor in new[] { Cero, Kael })
            {
                if (motor == null || !motor.TryGetComponent(out CutoutRig2D rig) || rig.Sorting == null) continue;
                rig.Sorting.sortingOrder = motor == Active ? 20 : 10;
            }
        }

        private void OnResourcesChanged()
        {
            foreach (var motor in new[] { Cero, Kael })
            {
                if (motor == null) continue;
                var health = motor.GetComponent<CombatHealth2D>();
                // the rival of B01 is not a protagonist while it fights: its boss health (DuelRival2D.MaxHealth) must not be
                // cut to a protagonist's maximum each time the resources change (every sword hit charges energy) — that
                // brought the duel to its last clash in two blows (QA 2026-12-10)
                if (health == null || health.Team != CombatTeam2D.Protagonists) continue;
                if (health.MaximumHealth != GameSession.MaxHealth)
                    health.SetMaximumHealth(GameSession.MaxHealth, false);
            }
        }

        private void OnActiveChanged(CharacterMotor2D active)
        {
            UpdateDrawOrder();
            if (GameSession.HasSession)
            {
                GameSession.Data.activeCharacter = active == Kael ? "Kael" : "Cero";
                GameSession.MirrorActiveEnergy();
                GameSession.NotifyResourcesChanged();
            }
            if (IsLocked && active != null) active.ControlLocked = true;
        }

        private void Update()
        {
            if (GameSession.HasSession && Time.timeScale > 0f) GameSession.Data.playTimeSeconds += Time.unscaledDeltaTime;
            TrackSafeGround();
            WatchActiveDowned();
            WatchWorldBounds();
            UpdatePrompt();
            EnforceCompanionHold();
            EnforceFinalRoute();
        }

        // ------------------------------------------------------------------ Acto IV · after the decision D2
        /// <summary>After D2 the other protagonist is gone for the rest of this save (no Tab, no commands, not in the world).</summary>
        public bool CompanionAbsent => FinalRoute2D.Committed;
        private CharacterMotor2D hiddenCompanion;
        private readonly List<Renderer> hiddenRenderers = new List<Renderer>();
        private readonly List<Collider2D> hiddenColliders = new List<Collider2D>();

        /// <summary>Keeps the post-decision state: only the chosen protagonist, Tab off, the other one hidden and inert.</summary>
        public void EnforceFinalRoute()
        {
            // the injection is irreversible and visible in both routes (overlay on Kael's own design)
            if (Kael != null && GameSession.HasFlag(KaelInjection2D.Flag)) KaelInjection2D.Ensure(Kael);
            if (!FinalRoute2D.Committed || Cero == null || Kael == null || Switcher == null)
            {
                if (hiddenCompanion != null) ShowHiddenCompanion();
                return;
            }
            var chosen = FinalRoute2D.Route == CharacterId.Kael ? Kael : Cero;
            var other = chosen == Cero ? Kael : Cero;
            if (Switcher.ActiveCharacter != chosen && !locks.Contains("separation")) Switcher.SetActiveCharacter(chosen);
            if (Switcher.SwitchingAllowed) Switcher.SetSwitchingAllowed(false);
            // a save left during the separation (route committed, membrane not yet opened) is completed on load
            if (!locks.Contains("separation") && !GameSession.HasFlag(FinalRoute2D.SeparationFlag)) GameSession.SetFlag(FinalRoute2D.SeparationFlag);
            if (rivalReleased) { if (hiddenCompanion != null) ShowHiddenCompanion(); return; }   // B01: the other one is the rival
            if (hiddenCompanion == other || locks.Contains("separation")) return;
            hiddenCompanion = other;
            if (other.TryGetComponent(out CompanionFollower2D follower)) follower.enabled = false;
            other.SetAutomatedInput(0f);
            hiddenRenderers.Clear();
            foreach (var r in other.GetComponentsInChildren<Renderer>(true)) if (r.enabled) { r.enabled = false; hiddenRenderers.Add(r); }
            hiddenColliders.Clear();
            foreach (var c in other.GetComponentsInChildren<Collider2D>(true)) if (c.enabled) { c.enabled = false; hiddenColliders.Add(c); }
            if (other.TryGetComponent(out Rigidbody2D body)) { body.linearVelocity = Vector2.zero; body.simulated = false; }
            HealthOf(other)?.GrantInvulnerability(1e6f);
        }

        private bool rivalReleased;
        /// <summary>The duel of B01 is on: the hidden protagonist stands in the world again (as the rival, not as a companion).</summary>
        public bool RivalReleased => rivalReleased;

        /// <summary>
        /// Acto IV · B01: the other protagonist returns as the final rival. Tab, the companion commands and the HUD portrait
        /// stay off (CompanionAbsent); only its body comes back. Returns it, or null before the decision.
        /// </summary>
        public CharacterMotor2D ReleaseRival()
        {
            if (!FinalRoute2D.Committed) return null;
            var other = FinalRoute2D.Route == CharacterId.Kael ? Cero : Kael;
            if (other == null) return null;
            rivalReleased = true;
            if (hiddenCompanion != null) ShowHiddenCompanion();
            if (other.TryGetComponent(out CompanionFollower2D follower)) follower.enabled = false;
            if (other.TryGetComponent(out Rigidbody2D body)) body.simulated = true;
            HealthOf(other)?.ClearInvulnerability();
            return other;
        }

        private void ShowHiddenCompanion()
        {
            foreach (var r in hiddenRenderers) if (r != null) r.enabled = true;
            foreach (var c in hiddenColliders) if (c != null) c.enabled = true;
            if (hiddenCompanion.TryGetComponent(out Rigidbody2D body)) body.simulated = true;
            hiddenRenderers.Clear();
            hiddenColliders.Clear();
            hiddenCompanion = null;
        }

        /// <summary>Asks the player to confirm (themed UI); without a UI the answer is no.</summary>
        public void RequestConfirm(string title, string body, string yes, string no, Action<bool> answered)
        {
            if (ConfirmRequested == null) { answered?.Invoke(false); return; }
            Lock("confirm");
            ConfirmRequested.Invoke(title, body, yes, no, ok =>
            {
                Unlock("confirm");
                answered?.Invoke(ok);
            });
        }

        // ------------------------------------------------------------------ helpers for content
        public bool IsActiveProtagonist(Component component)
        {
            if (component == null || Active == null) return false;
            var motor = component.GetComponentInParent<CharacterMotor2D>();
            return motor != null && motor == Active;
        }

        public CombatHealth2D HealthOf(CharacterMotor2D motor) => motor != null ? motor.GetComponent<CombatHealth2D>() : null;

        public void ShowMessage(string text, float seconds = 3f) => MessageRequested?.Invoke(text, seconds);

        private void OnLegacyMessage(string text, float seconds) => MessageRequested?.Invoke(text, seconds);

        public void ReportLinkChannel(float progress) => LinkChannelProgress?.Invoke(progress);

        // ------------------------------------------------------------------ control locks
        public void Lock(string reason, bool freezeCompanion = false)
        {
            if (!locks.Add(reason)) return;
            if (locks.Count == 1 && Switcher != null)
            {
                switchingAllowedBeforeLock = Switcher.SwitchingAllowed;
                Switcher.SetSwitchingAllowed(false);
            }
            foreach (var motor in new[] { Cero, Kael })
                if (motor != null) motor.ControlLocked = true;
            if (freezeCompanion)
                foreach (var follower in FindObjectsByType<CompanionFollower2D>()) follower.enabled = false;
        }

        public void Unlock(string reason)
        {
            if (!locks.Remove(reason) || locks.Count > 0) return;
            foreach (var motor in new[] { Cero, Kael })
                if (motor != null) motor.ControlLocked = false;
            if (Switcher != null)
            {
                Switcher.SetSwitchingAllowed(switchingAllowedBeforeLock && !CompanionAbsent);
                var companion = Companion;
                if (companion != null && companion.TryGetComponent(out CompanionFollower2D follower))
                {
                    var health = HealthOf(companion);
                    follower.enabled = !CompanionAbsent && (health == null || !health.IsDead);
                }
            }
        }

        // ------------------------------------------------------------------ checkpoints & respawn
        public void SetRetryCheckpoint(string id, Vector2 position, bool announce)
        {
            var current = GameSession.RetryCheckpoint;
            if (current.valid && current.id == id && current.scene == SceneName) return;
            GameSession.SetRetryCheckpoint(SceneName, id, position);
            if (announce) ShowMessage("Pulso de control registrado.", 2f);
        }

        public void RestAtSanctuary(string id, Vector2 position, string displayName, bool restore, bool openUpgrades)
        {
            if (restore)
            {
                foreach (var motor in new[] { Cero, Kael })
                    HealthOf(motor)?.RestoreFull(.5f);
                GameSession.RestoreEnergyFull();
            }
            SnapshotHealthToSave();
            GameSession.SetPersistentRespawn(SceneName, id, position);
            GameSession.SetRetryCheckpoint(SceneName, id, position);
            bool saved = GameSession.Save(displayName);
            string slotText = GameSession.Slot == SaveSystem.DebugSlot ? " (partida de prueba)" : string.Empty;
            ShowMessage(saved ? $"{displayName}: progreso guardado{slotText}." : "No se pudo guardar la partida.", 3f);
            if (openUpgrades) UpgradeScreenRequested?.Invoke(true);
        }

        public void SnapshotHealthToSave()
        {
            if (!GameSession.HasSession) return;
            var c = HealthOf(Cero);
            var k = HealthOf(Kael);
            // the rival of B01 is not a protagonist while it fights: its health is not saved as theirs
            if (c != null && c.Team == CombatTeam2D.Protagonists) GameSession.Data.ceroHealth = Mathf.Max(1, c.CurrentHealth);
            if (k != null && k.Team == CombatTeam2D.Protagonists) GameSession.Data.kaelHealth = Mathf.Max(1, k.CurrentHealth);
        }

        public void HandleActiveDeath()
        {
            if (IsDeathSequence) return;
            IsDeathSequence = true;
            Lock("death", true);
            foreach (var motor in new[] { Cero, Kael })
                if (motor != null) motor.SetAutomatedInput(0f);
            DeathStarted?.Invoke();
        }

        /// <summary>
        /// Safety net: if the active protagonist is downed by any path that did not raise the death flow (health set
        /// to zero by a script, an event subscribed too late), the death sequence still starts and control stops.
        /// </summary>
        private void WatchActiveDowned()
        {
            if (IsDeathSequence) return;
            var active = Active;
            if (active == null || !active.IsDowned) return;
            HandleActiveDeath();
        }

        private Rect worldBounds;
        private bool worldBoundsReady;
        private float outOfBoundsTimer;

        /// <summary>The playable world (every room of the layout); outside it the protagonist is returned to safe ground.</summary>
        public Rect WorldBounds
        {
            get
            {
                if (!worldBoundsReady && Layout?.rooms != null && Layout.rooms.Length > 0)
                {
                    float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
                    foreach (var r in Layout.rooms)
                    {
                        x0 = Mathf.Min(x0, Mathf.Min(r.x0, r.x1)); x1 = Mathf.Max(x1, Mathf.Max(r.x0, r.x1));
                        y0 = Mathf.Min(y0, Mathf.Min(r.y0, r.y1)); y1 = Mathf.Max(y1, Mathf.Max(r.y0, r.y1));
                    }
                    worldBounds = Rect.MinMaxRect(x0, y0, x1, y1);
                    worldBoundsReady = true;
                }
                return worldBounds;
            }
        }

        /// <summary>True when the point lies in (or just around) any room of the layout. Margins keep jumps, ledges and
        /// the doorways between rooms legal; a body standing on top of the world's outer tissue is outside.</summary>
        public bool InsideAnyRoom(Vector2 p)
        {
            if (Layout?.rooms == null || Layout.rooms.Length == 0) return true;
            foreach (var r in Layout.rooms)
            {
                var rect = r.Rect;
                if (p.x >= rect.xMin - 1.6f && p.x <= rect.xMax + 1.6f && p.y >= rect.yMin - 1.5f && p.y <= rect.yMax + 4.5f) return true;
            }
            return false;
        }

        private float companionOutTimer;

        private void WatchWorldBounds()
        {
            if (IsDeathSequence || Layout?.rooms == null || Layout.rooms.Length == 0) return;
            var b = WorldBounds;
            foreach (var motor in new[] { Cero, Kael })
            {
                if (motor == null) continue;
                Vector2 p = motor.transform.position;
                // far outside the map: immediate; outside every room (on top of the outer tissue, inside a wall): after a beat.
                // The abyss below the map keeps its own fall zones, so falling is never treated here.
                bool far = p.x < b.xMin - 2.5f || p.x > b.xMax + 2.5f || p.y > b.yMax + 9f || p.y < b.yMin - 16f;
                // a falling body belongs to the abyss fall zones (they hurt and return); here only bodies at rest
                bool falling = motor.Velocity.y < -.5f && !motor.IsGrounded;
                bool outside = far || (!falling && !InsideAnyRoom(p));
                if (motor != Active)
                {
                    companionOutTimer = outside ? companionOutTimer + Time.deltaTime : 0f;
                    if (CompanionAbsent) { companionOutTimer = 0f; continue; }
                    if (companionOutTimer > 1.2f && Active != null && !CompanionHeld && InsideAnyRoom(Active.transform.position))
                    {
                        companionOutTimer = 0f;
                        PlaceCompanionSafely(motor);
                    }
                    continue;
                }
                if (!outside) { outOfBoundsTimer = 0f; continue; }
                outOfBoundsTimer += Time.deltaTime;
                if (outOfBoundsTimer < (far ? .25f : 1.2f)) continue;
                outOfBoundsTimer = 0f;
                Vector2 target = safeGround.Count > 0 ? safeGround.Peek() : GameSession.RetryCheckpoint.valid ? GameSession.RetryCheckpoint.position : sceneStart;
                motor.TryWarpTo(target);
                if (motor.TryGetComponent(out Rigidbody2D rb)) rb.linearVelocity = Vector2.zero;
                ShowMessage("El organismo te devuelve al último tejido firme.", 2f);
            }
        }

        /// <summary>
        /// Puts the companion back beside the player through the follower's validated regroup (fade, ground, room for the
        /// body, no wall in between, inside the map). Only if no spot validates — and the player is standing on solid
        /// ground — does it share the player's own footing, which is valid by definition. Never anywhere else.
        /// </summary>
        public bool PlaceCompanionSafely(CharacterMotor2D motor)
        {
            if (motor == null || Active == null || motor == Active) return false;
            if (motor.TryGetComponent(out CompanionFollower2D follower) && follower.FollowTarget != null && follower.ForceSafeRejoin()) return true;
            if (!Active.IsGrounded) return false;
            motor.TryWarpTo((Vector2)Active.transform.position + Vector2.up * .05f);
            return true;
        }

        /// <summary>Respawns both protagonists at the retry checkpoint without reloading the scene.</summary>
        public void RespawnAtCheckpoint()
        {
            var checkpoint = GameSession.RetryCheckpoint;
            Vector2 position = checkpoint.valid && checkpoint.scene == SceneName ? checkpoint.position : sceneStart;
            PlaceProtagonists(position);
            foreach (var motor in new[] { Cero, Kael })
                HealthOf(motor)?.RestoreFull(1.2f);
            safeGround.Clear();
            IsDeathSequence = false;
            Unlock("death");
            PlayerRespawned?.Invoke();
        }

        private void PlaceProtagonists(Vector2 position)
        {
            // after D2 the protagonist of the route is placed (on load the switcher still starts on Cero)
            var active = FinalRoute2D.Committed ? (FinalRoute2D.Route == CharacterId.Kael ? Kael : Cero) : (Active ?? Cero);
            var other = active == Cero ? Kael : Cero;
            active?.TryWarpTo(position);
            if (!CompanionHeld && !CompanionAbsent) other?.TryWarpTo(position + Vector2.left * .9f);
        }

        /// <summary>Fall hazard: active takes damage and returns to last safe ground; companion rejoins.</summary>
        public void HandleProtagonistFell(CombatHealth2D health)
        {
            if (health == null || IsDeathSequence) return;
            var motor = health.GetComponent<CharacterMotor2D>();
            if (motor != Active)
            {
                PlaceCompanionSafely(motor);
                return;
            }
            Vector2 target = safeGround.Count > 0 ? safeGround.Peek() : GameSession.RetryCheckpoint.position;
            // Always leave the pit first; if the damage is lethal the death sequence takes over from there.
            motor.TryWarpTo(target);
            health.ApplyDamage(BalanceConfig.FallDamage, CombatTeam2D.Hostile, Vector2.zero, this);
            if (health.IsDead) return;
            if (Companion != null && Companion.TryGetComponent(out CompanionFollower2D companionFollower) && companionFollower.enabled)
                companionFollower.ForceSafeRejoin();
            ShowMessage("El abismo te devuelve al último tejido firme.", 2f);
        }

        private void TrackSafeGround()
        {
            var active = Active;
            if (active == null || IsDeathSequence) return;
            safeGroundTimer -= Time.deltaTime;
            if (safeGroundTimer > 0f) return;
            safeGroundTimer = .35f;
            if (!active.IsGrounded || active.IsDashing || Mathf.Abs(active.Velocity.y) > .1f) return;
            // Require solid ground slightly to both sides so we do not record ledge tips.
            Vector2 p = active.transform.position;
            bool left = Physics2D.Raycast(p + new Vector2(-.45f, .2f), Vector2.down, 1.2f).collider != null;
            bool right = Physics2D.Raycast(p + new Vector2(.45f, .2f), Vector2.down, 1.2f).collider != null;
            if (!left || !right || !InsideAnyRoom(p)) return;
            safeGround.Enqueue(p);
            while (safeGround.Count > 3) safeGround.Dequeue();
        }

        // ------------------------------------------------------------------ dialogue / results / prompts
        public void PlayDialogue(DialogueLine2D[] lines, Action onComplete = null)
        {
            if (lines == null || lines.Length == 0) { onComplete?.Invoke(); return; }
            if (DialogueRequested == null)
            {
                foreach (var line in lines) ShowMessage($"{line.speaker}: {line.text}", 3f);
                onComplete?.Invoke();
                return;
            }
            Lock("dialogue");
            DialogueRequested.Invoke(lines, () =>
            {
                Unlock("dialogue");
                onComplete?.Invoke();
            });
        }

        public void RequestResults(string body)
        {
            Lock("results", true);
            ResultsRequested?.Invoke(body);
        }

        public void OpenUpgradeScreen(bool allowPurchase) => UpgradeScreenRequested?.Invoke(allowPurchase);

        private void UpdatePrompt()
        {
            promptTimer -= Time.unscaledDeltaTime;
            if (promptTimer > 0f) return;
            promptTimer = .15f;
            string prompt = null;
            var active = Active;
            if (active != null && !IsLocked && active.TryGetComponent(out CharacterInteraction2D interaction))
                if (interaction.FindNearest(out string p) != null) prompt = p;
            if (prompt == lastPrompt) return;
            lastPrompt = prompt;
            InteractionPromptChanged?.Invoke(prompt);
        }

        // ------------------------------------------------------------------ progression effects
        public void ApplyUpgradeEffects()
        {
            if (!GameSession.HasSession) return;
            bool U(string id) => GameSession.HasUpgrade(id);
            if (Cero != null)
            {
                Cero.DashCooldownMultiplier = U("cero.movilidad.1") ? .8f : 1f;
                Cero.DashSpeedMultiplier = U("cero.movilidad.2") ? 1.15f : 1f;
                if (Cero.TryGetComponent(out CharacterPower2D power))
                {
                    power.PulseDamageBonus = U("cero.evolucion.1") ? 1 : 0;
                    power.PulseRadiusMultiplier = U("cero.evolucion.2") ? 1.25f : 1f;
                }
                if (Cero.TryGetComponent(out ProtagonistDefense2D defense))
                {
                    defense.PreciseWindowBonus = U("cero.supervivencia.1") ? .06f : 0f;
                    defense.PreciseEnergyMultiplier = U("cero.supervivencia.2") ? 2f : 1f;
                }
                Cero.ExtraAirJumps = GameSession.HasFlag("ability.triple_jump") ? 2 : GameSession.HasFlag("ability.double_jump") ? 1 : 0;
            }
            if (Kael != null)
            {
                if (Kael.TryGetComponent(out ProtagonistDefense2D defense))
                {
                    defense.ParryWindowBonus = U("kael.defensa.1") ? .06f : 0f;
                    defense.ParryStaggerBonus = U("kael.defensa.2") ? .6f : 0f;
                }
                if (Kael.TryGetComponent(out MeleeAttack2D melee)) melee.DamageBonus = U("kael.combate.1") ? 1 : 0;
                if (Kael.TryGetComponent(out CharacterPower2D power)) power.WardDurationBonus = U("kael.combate.2") ? 1f : 0f;
                if (Kael.TryGetComponent(out CombatHealth2D health)) health.InvulnerabilityBonus = U("kael.resistencia.1") ? .25f : 0f;
                Kael.ExtraAirJumps = GameSession.HasFlag("ability.double_jump") ? 1 : 0;
            }
            ApplyWeaponState();
        }

        /// <summary>
        /// Cero is unarmed until Kael hands him a sister sword (flag <see cref="GameSession.CeroSwordFlag"/>):
        /// attacks are refused at the source and the sword part is hidden. Kael always carries his.
        /// </summary>
        public void ApplyWeaponState()
        {
            bool armed = GameSession.CeroHasSisterSword;
            if (Cero != null)
            {
                if (Cero.TryGetComponent(out MeleeAttack2D melee)) melee.WeaponAvailable = armed;
                if (Cero.TryGetComponent(out CutoutRig2D rig)) rig.SetBoneVisible("sword", armed);
                foreach (var r in Cero.GetComponentsInChildren<SpriteRenderer>(true))
                    if (r.name == "WeaponBlade") r.enabled = false; // legacy blade stays hidden either way
            }
            if (Kael != null && Kael.TryGetComponent(out MeleeAttack2D kaelMelee)) kaelMelee.WeaponAvailable = true;
        }

        public bool CeroArmed => Cero != null && Cero.TryGetComponent(out MeleeAttack2D m) && m.WeaponAvailable;

        private float unarmedHintTime = -10f;

        private void OnUnarmedAttack()
        {
            if (Time.unscaledTime - unarmedHintTime < 4f) return;
            unarmedHintTime = Time.unscaledTime;
            ShowMessage("Cero no tiene arma. Puede correr, saltar, esquivar con K e interactuar con E.", 3f);
        }

        public int HealthNodeBonusFor(CharacterMotor2D motor) =>
            motor == Kael && GameSession.HasUpgrade("kael.resistencia.2") ? 1 : 0;

        // ------------------------------------------------------------------ world state persistence
        private void ApplyWorldState()
        {
            var objectives = FindAnyObjectByType<Act1ObjectiveController2D>();
            if (objectives != null)
            {
                if (GameSession.HasFlag("act1.sample"))
                {
                    objectives.RegisterSample();
                    foreach (var sample in FindObjectsByType<BiologicalSamplePickup2D>()) Destroy(sample.gameObject);
                }
                objectives.ProgressChanged += () =>
                {
                    if (objectives.HasSample) GameSession.SetFlag("act1.sample");
                };
            }
        }

        private void HideLegacyHud()
        {
            legacyHud = FindAnyObjectByType<Act1Hud2D>();
            var canvas = GameObject.Find("Act1 Canvas");
            if (canvas == null) return;
            foreach (string child in new[] { "HUD - Character and Objective", "INNER ABYSS - Active power",
                         "INNER ABYSS - Companion vitality", "Controls Hint", "Context Message Panel", "Defeat Panel", "Victory Panel", "Act Title" })
            {
                var t = canvas.transform.Find(child);
                if (t != null) t.gameObject.SetActive(false);
            }
        }

        public string CurrentObjective
        {
            get
            {
                // story route from the level data first (where to go now), legacy controller otherwise
                var story = StoryObjectives2D.Current(Layout);
                if (story != null) return story.text;
                // a level with a story route never shows the first prototype's objectives («Encuentra la muestra
                // biológica»): between two steps, or after the last one, there is simply no objective line
                if (Layout?.objectives != null && Layout.objectives.Length > 0) return null;
                var objectives = FindAnyObjectByType<Act1ObjectiveController2D>();
                return objectives != null ? objectives.CurrentObjective : null;
            }
        }

        public void ReturnToMenu()
        {
            Time.timeScale = 1f;
            SnapshotHealthToSave();
            if (Application.CanStreamedLevelBeLoaded("SC_MainMenu")) SceneManager.LoadScene("SC_MainMenu");
            else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public IEnumerator Wait(float seconds) { yield return new WaitForSeconds(seconds); }
    }
}
