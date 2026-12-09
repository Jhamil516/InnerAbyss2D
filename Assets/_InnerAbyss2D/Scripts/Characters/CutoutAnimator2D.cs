using System.Collections.Generic;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Drives a <see cref="CutoutRig2D"/> from gameplay state with data-driven clips
    /// (Resources/Characters/abyss_clips.json). Locomotion: idle, run (phase advances with distance
    /// travelled to avoid foot sliding), jump, fall, land, dash, air flip. One-shots triggered by
    /// gameplay events: attack fwd/up/down (timed to MeleeAttack2D's wind-up/active window), hurt,
    /// death (held while downed), interact, evade (Cero), block/parry (Kael), power poses.
    /// Secondary motion on cape/tails/skirt reacts to velocity. Variant hooks (act-based
    /// instability) prepare Cero's infection and Kael's loss of control on the same rig.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(50)]
    public sealed class CutoutAnimator2D : MonoBehaviour
    {
        private CutoutRig2D rig;
        private CharacterMotor2D motor;
        private CombatHealth2D health;
        private ProtagonistDefense2D defense;
        private bool isKael;

        private CutoutClip2D current;
        private float time;
        private float runPhase;
        private CutoutClip2D oneShot;
        private float oneShotTime;
        private readonly Dictionary<string, float> sampled = new Dictionary<string, float>();
        private readonly Dictionary<string, float> output = new Dictionary<string, float>();
        private readonly Dictionary<string, float> blendFrom = new Dictionary<string, float>();
        private float blendRemaining, blendDuration;
        private bool wasGrounded = true;
        private float lastVy;
        private float landLock;
        private float hurtLock;
        private float sway;
        private float afterimageTimer;

        // secondary motion: damped springs per flexible part (overlap / follow-through)
        private sealed class Spring { public float K, D, Accel, Lift, Turn, Max, Angle, Vel; }
        private readonly Dictionary<string, Spring> springs = new Dictionary<string, Spring>
        {
            { "crest",   new Spring { K = 70f, D = 9f,   Accel = .9f, Lift = 1.2f, Turn = .35f, Max = 7f } },
            { "scarf",   new Spring { K = 42f, D = 6f,   Accel = 1.6f, Lift = 2.2f, Turn = .5f, Max = 26f } },
            { "cape",    new Spring { K = 28f, D = 4.6f, Accel = 2.2f, Lift = 3.2f, Turn = .7f, Max = 40f } },
            { "tail_a",  new Spring { K = 24f, D = 4.2f, Accel = 2.6f, Lift = 3.6f, Turn = .8f, Max = 48f } },
            { "tail_b",  new Spring { K = 20f, D = 3.8f, Accel = 2.8f, Lift = 3.8f, Turn = .9f, Max = 50f } },
            { "skirt_f", new Spring { K = 60f, D = 8f,   Accel = 1.1f, Lift = 1.6f, Turn = .3f, Max = 16f } },
            { "skirt_b", new Spring { K = 50f, D = 7f,   Accel = 1.3f, Lift = 2f,   Turn = .35f, Max = 20f } },
        };
        private float lastVx, lastVy2, lastTorso;
        private int lastFacing = 1, lastSpringFacing = 1;
        private string lastLoop;
        private float alertTimer, hostileScan, lastHurtTime = -10f;
        private static readonly Collider2D[] scanBuffer = new Collider2D[12];
        /// <summary>Diagnostics: current offset of a secondary-motion spring (degrees).</summary>
        public float SpringAngle(string part) => springs.TryGetValue(part, out var sp) ? sp.Angle : 0f;

        /// <summary>0 = stable. Raises tremor and alters tint (Cero infection / Kael loss of control).</summary>
        public float Instability { get; set; }
        public string CurrentClipName => oneShot != null ? Logical(oneShot) : Logical(current);

        /// <summary>
        /// The clip held while the body is down: "death" for the player; an incapacitated companion kneels
        /// ("kneel_pain") with the same articulated rig. Set by the game flow, restored when it rises.
        /// </summary>
        public string DownedClip { get; set; } = "death";
        private bool IsDownedClip(CutoutClip2D clip) => clip != null && (Logical(clip) == "death" || Logical(clip) == "kneel_pain" || Logical(clip) == DownedClip);

        // Per-character variants: a clip named "kael.<name>" replaces "<name>" for Kael (heavier gait).
        // The rest of the animator (and callers) keep using the logical name without the prefix.
        private const string KaelPrefix = "kael.";

        private CutoutClip2D Resolve(string clipName) =>
            (isKael ? CutoutClipLibrary2D.Get(KaelPrefix + clipName) : null) ?? CutoutClipLibrary2D.Get(clipName);

        private static string Logical(CutoutClip2D clip) =>
            clip == null ? null : clip.Name.StartsWith(KaelPrefix) ? clip.Name.Substring(KaelPrefix.Length) : clip.Name;
        public float StrideLength { get; set; } = 2.3f;
        /// <summary>Diagnostics (tests / debugging).</summary>
        public int UpdateCount { get; private set; }
        public Vector2 LastVelocity { get; private set; }
        public string DebugState => $"clip={CurrentClipName} updates={UpdateCount} v={LastVelocity} grounded={(motor != null && motor.IsGrounded)} dt={Time.deltaTime:0.000} ts={Time.timeScale} rig={(rig != null && rig.IsBuilt)}";

        public static CutoutAnimator2D Attach(CharacterMotor2D motor, string kind)
        {
            var rig = UnityObjectExtensions2D.GetOrAdd<CutoutRig2D>(motor.gameObject);
            if (!rig.Build(kind)) return null;
            var animator = UnityObjectExtensions2D.GetOrAdd<CutoutAnimator2D>(motor.gameObject);
            animator.Initialize(rig, motor, kind == "Kael");
            ContactShadow2D.Attach(motor.gameObject, kind == "Kael" ? 1.0f : .9f);
            return animator;
        }

        private void Initialize(CutoutRig2D cutout, CharacterMotor2D characterMotor, bool kael)
        {
            rig = cutout;
            motor = characterMotor;
            isKael = kael;
            StrideLength = kael ? 2.5f : 2.3f;
            health = GetComponent<CombatHealth2D>();
            defense = GetComponent<ProtagonistDefense2D>();
            if (health != null)
            {
                health.RefreshRenderers();
                health.Damaged += (_, _, _) =>
                {
                    if (health.IsDead) return;
                    bool repeated = Time.time - lastHurtTime < .9f;
                    lastHurtTime = Time.time;
                    Play(repeated && motor != null && motor.IsGrounded ? "stagger" : "hurt", .05f);
                    hurtLock = repeated ? .45f : .25f;
                    alertTimer = 4f;
                };
            }
            if (TryGetComponent(out MeleeAttack2D melee))
                melee.SwingStarted += direction => alertTimer = 4f;
            if (TryGetComponent(out MeleeAttack2D meleeAnim))
                meleeAnim.SwingStarted += direction => Play(direction == MeleeDirection2D.Up ? "attack_up" : direction == MeleeDirection2D.Down ? "attack_down" : "attack_fwd", .04f);
            if (TryGetComponent(out CharacterPower2D power)) power.Activated += () => Play(isKael ? "barrier" : "pulse", .05f);
            if (defense != null)
                defense.DefenseEvent += (kind, _) =>
                {
                    if (kind == "evade" || kind == "precise") Play("evade", .04f);
                    else if (kind == "parry") Play("parry", .03f);
                };
            if (TryGetComponent(out CharacterInteraction2D interaction)) interaction.Interacted += () => Play("interact", .08f);
            current = Resolve("idle");
        }

        /// <summary>Plays a one-shot clip (falls back silently if the clip does not exist).</summary>
        public void Play(string clipName, float blend = .08f)
        {
            var clip = Resolve(clipName);
            if (clip == null) return;
            BeginBlend(blend);
            oneShot = clip;
            oneShotTime = 0f;
            held = false;
        }

        /// <summary>
        /// Holds a clip (looping or not, the last pose is kept) until <see cref="Release"/>: used by
        /// scripted scenes such as the sister-sword hand-off.
        /// </summary>
        public void Hold(string clipName, float blend = .2f)
        {
            Play(clipName, blend);
            if (oneShot != null) held = true;
        }

        /// <summary>Ends a held or playing one-shot and blends back to locomotion.</summary>
        public void Release(float blend = .25f)
        {
            held = false;
            if (oneShot == null || IsDownedClip(oneShot)) return;
            oneShot = null;
            BeginBlend(blend);
        }

        public bool IsHolding => held && oneShot != null;
        private bool held;

        private void BeginBlend(float seconds)
        {
            blendFrom.Clear();
            foreach (var kv in output) blendFrom[kv.Key] = kv.Value;
            blendDuration = blendRemaining = Mathf.Max(.0001f, seconds);
        }

        private void SetLoop(string clipName, float blend)
        {
            if (current != null && Logical(current) == clipName) return;
            var clip = Resolve(clipName);
            if (clip == null) return;
            BeginBlend(blend);
            current = clip;
            time = 0f;
        }

        private void LateUpdate()
        {
            if (rig == null || !rig.IsBuilt || motor == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return; // paused
            Vector2 v = motor.Velocity;
            UpdateCount++;
            LastVelocity = v;
            bool grounded = motor.IsGrounded;
            rig.SetFacing(motor.FacingDirection);

            bool dead = health != null && health.IsDead;
            if (dead)
            {
                if (oneShot == null || !IsDownedClip(oneShot)) Play(DownedClip, DownedClip == "death" ? .08f : .25f);
            }
            else if (oneShot != null && IsDownedClip(oneShot))
            {
                oneShot = null; // revived
                BeginBlend(.2f);
            }

            // air flip for double / triple jumps (Act II/III); detected as an upward impulse in the air
            if (!dead && !grounded && wasGrounded == false && v.y > 4f && lastVy < 1.5f && !motor.IsDashing && motor.ExtraAirJumps > 0)
                Play("flip", .03f);
            // landing
            if (!dead && grounded && !wasGrounded && lastVy < -3f)
            {
                bool hard = lastVy < -11.5f;
                if (oneShot == null || Logical(oneShot) == "flip" || Logical(oneShot) == "jump") Play(hard ? "land_hard" : "land", .03f);
                landLock = hard ? .3f : .12f;
            }
            wasGrounded = grounded;
            lastVy = v.y;
            landLock -= dt;
            hurtLock -= dt;

            // locomotion layer
            alertTimer -= dt;
            hostileScan -= dt;
            if (hostileScan <= 0f)
            {
                hostileScan = .35f;
                if (HostileNear(5f)) alertTimer = Mathf.Max(alertTimer, 1.2f);
            }
            float speed = Mathf.Abs(v.x);
            string loop;
            if (motor.IsDashing) loop = "dash";
            else if (!grounded) loop = v.y > 1.6f ? "jump" : v.y > -1.6f ? "apex" : "fall";
            else if (defense != null && defense.IsGuarding) loop = "block";
            else if (speed > 3.4f) loop = "run";
            else if (speed > .15f) loop = "walk";
            else loop = alertTimer > 0f ? "idle_alert" : "idle";
            if (!dead && loop == "jump" && lastLoop != "jump" && oneShot == null) Play("jump", .03f);
            // grounded transitions (only when no action owns the body)
            if (grounded && !dead && oneShot == null && !motor.ControlLocked)
            {
                if ((loop == "run" || loop == "walk") && (lastLoop == "idle" || lastLoop == "idle_alert") && speed > 1.2f) Play("run_start", .05f);
                else if ((loop == "idle" || loop == "idle_alert") && lastLoop == "run" && Mathf.Abs(lastVx) > 3.6f) Play("brake", .05f);
                else if (motor.FacingDirection != lastFacing && speed > .6f) Play("turn", .03f);
            }
            StrideLength = loop == "walk" ? (isKael ? 1.5f : 1.4f) : (isKael ? 2.5f : 2.3f);
            SetLoop(loop, loop == "apex" ? .18f : loop == "walk" || loop == "run" ? .12f : .15f);
            lastLoop = loop;
            lastFacing = motor.FacingDirection;

            if (current != null)
            {
                if (current.PhaseDriven)
                {
                    runPhase += Mathf.Abs(v.x) * dt / Mathf.Max(.2f, StrideLength);
                    current.Sample(runPhase, sampled);
                }
                else
                {
                    time += dt;
                    current.Sample(time, sampled);
                }
            }
            CopyInto(sampled, output);

            // one-shot layer overrides the channels it animates
            if (oneShot != null)
            {
                oneShotTime += dt;
                oneShot.Sample(oneShotTime, sampled);
                foreach (var kv in sampled) output[kv.Key] = kv.Value;
                if (!held && !oneShot.Loop && oneShotTime >= oneShot.Length && !IsDownedClip(oneShot))
                {
                    oneShot = null;
                    BeginBlend(.1f);
                }
            }

            // secondary motion: cloth trails opposite to horizontal speed, lifts when falling
            float targetSway = Mathf.Clamp(Mathf.Abs(v.x) * 1.6f - Mathf.Min(0f, v.y) * 1.8f, 0f, 24f);
            sway = Mathf.Lerp(sway, targetSway, 1f - Mathf.Exp(-dt * 5f));
            float flutter = Mathf.Sin(Time.time * 9f) * Mathf.Clamp01(Mathf.Abs(v.x) / 6f) * 2.2f;
            UpdateSprings(dt, v);
            foreach (var kv in springs)
            {
                float statik = kv.Key switch
                {
                    "cape" => sway * .5f + flutter,
                    "tail_a" => sway * .8f + flutter,
                    "tail_b" => sway * .75f - flutter,
                    "skirt_b" => sway * .2f,
                    "scarf" => sway * .3f,
                    _ => 0f
                };
                Add(kv.Key, statik + kv.Value.Angle);
            }

            if (Instability > 0f)
            {
                float n = Time.time * 13f;
                Add("head", (Mathf.PerlinNoise(n, 1f) - .5f) * 8f * Instability);
                Add("arm_f", (Mathf.PerlinNoise(n, 7f) - .5f) * 10f * Instability);
                Add("torso", (Mathf.PerlinNoise(n, 3f) - .5f) * 4f * Instability);
            }

            if (blendRemaining > 0f)
            {
                blendRemaining -= dt;
                float w = 1f - Mathf.Clamp01(blendRemaining / blendDuration);
                w = w * w * (3f - 2f * w);
                foreach (var kv in blendFrom)
                {
                    output.TryGetValue(kv.Key, out float to);
                    output[kv.Key] = Mathf.LerpAngle(kv.Value, to, w);
                }
            }
            ApplyOverlap(dt, dead);
            rig.ApplyPose(output);
            ApplySquash(dt, grounded, v);

            if (motor.IsDashing)
            {
                afterimageTimer -= dt;
                if (afterimageTimer <= 0f)
                {
                    afterimageTimer = .045f;
                    rig.SpawnAfterimage(isKael ? new Color(1f, .55f, .6f, .38f) : new Color(.45f, 1f, .65f, .38f), .22f);
                }
            }
        }

        /// <summary>
        /// Damped springs driven by the body forward acceleration, vertical speed changes and torso
        /// rotation: flexible parts lag behind, overshoot and settle (overlap / follow-through).
        /// </summary>
        private void UpdateSprings(float dt, Vector2 v)
        {
            // a long frame (loading, GC hitch) must not blow the explicit integration up: it would turn the
            // angles into NaN and break the rig for good
            dt = Mathf.Min(dt, 1f / 30f);
            float facing = motor.FacingDirection == 0 ? 1f : motor.FacingDirection;
            float ax = Mathf.Clamp((v.x - lastVx) / Mathf.Max(dt, .001f) * facing, -90f, 90f);
            float ay = Mathf.Clamp((v.y - lastVy2) / Mathf.Max(dt, .001f), -120f, 120f);
            output.TryGetValue("torso", out float torso);
            float torsoVel = Mathf.Clamp((torso - lastTorso) / Mathf.Max(dt, .001f), -400f, 400f);
            if (motor.FacingDirection != lastSpringFacing)
                foreach (var sp in springs.Values) sp.Vel += sp.Turn * 60f;   // a turn whips the loose parts
            lastSpringFacing = motor.FacingDirection;
            float sub = Mathf.Min(dt, 1f / 60f);
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt / sub), 1, 8);
            sub = dt / steps;
            foreach (var sp in springs.Values)
            {
                float drive = ax * sp.Accel - ay * sp.Lift * .25f - torsoVel * .25f;
                for (int i = 0; i < steps; i++)
                {
                    float acc = -sp.K * sp.Angle - sp.D * sp.Vel + drive;
                    sp.Vel += acc * sub;
                    sp.Angle += sp.Vel * sub;
                }
                if (Mathf.Abs(sp.Angle) > sp.Max) { sp.Angle = Mathf.Sign(sp.Angle) * sp.Max; sp.Vel *= -.3f; }
                if (float.IsNaN(sp.Angle) || float.IsNaN(sp.Vel)) { sp.Angle = 0f; sp.Vel = 0f; }
            }
            lastVx = v.x;
            lastVy2 = v.y;
            lastTorso = torso;
        }

        // ------------------------------------------------------------------ overlapping action
        // Clips key every joint on the same frames, which reads as a puppet: shoulder, elbow, wrist and
        // head all arrive together. Distal joints therefore chase their keyed angle with a slightly
        // under-damped spring (lower frequency the further from the torso), so motion breaks along the
        // chain, overshoots a little and settles. Attacks/parries stiffen the chain so the blade still
        // reaches the hit window on time; legs are never filtered (feet must stay planted).
        private sealed class Follow { public float X, V; public bool Ready; }
        private readonly Dictionary<string, Follow> follow = new Dictionary<string, Follow>();
        private static readonly string[] FollowChannels = { "neck", "head", "arm_f", "arm_b", "fore_f", "fore_b", "hand_f", "hand_b", "sword" };
        private const float FollowDamping = .6f;

        private static float FollowHz(string channel)
        {
            switch (channel)
            {
                case "neck": return 10f;
                case "head": return 6.5f;
                case "arm_f": case "arm_b": return 11f;
                case "fore_f": case "fore_b": return 8.5f;
                case "hand_f": case "hand_b": return 7.5f;
                case "sword": return 9.5f;
                default: return 0f;
            }
        }

        private void ApplyOverlap(float dt, bool dead)
        {
            dt = Mathf.Min(dt, 1f / 30f);   // stable explicit integration (w·h < 1) even after a long frame
            string action = oneShot != null ? Logical(oneShot) : null;
            bool fast = action != null && (action.StartsWith("attack") || action == "parry" || action == "purify_cut" || action == "evade");
            float stiffness = fast ? 2.4f : dead ? .8f : 1f;
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt * 240f), 1, 8);
            float h = dt / steps;
            foreach (var channel in FollowChannels)
            {
                if (!output.TryGetValue(channel, out float target)) continue;
                if (!follow.TryGetValue(channel, out var f)) follow[channel] = f = new Follow();
                if (!f.Ready) { f.X = target; f.V = 0f; f.Ready = true; }
                float w = 2f * Mathf.PI * FollowHz(channel) * stiffness;
                for (int i = 0; i < steps; i++)
                {
                    float acc = w * w * Mathf.DeltaAngle(f.X, target) - 2f * FollowDamping * w * f.V;
                    f.V += acc * h;
                    f.X += f.V * h;
                }
                if (float.IsNaN(f.X) || float.IsNaN(f.V) || float.IsInfinity(f.X)) { f.X = target; f.V = 0f; }
                output[channel] = f.X;
            }
        }

        // ------------------------------------------------------------------ squash & stretch (about the feet)
        private float squash, squashVel;

        private void ApplySquash(float dt, bool grounded, Vector2 v)
        {
            dt = Mathf.Min(dt, 1f / 30f);
            if (rig.Body == null) return;
            // landing compresses in proportion to impact speed; take-off and fast rising stretch
            if (grounded && !wasGroundedSquash && lastVySquash < -3f) squashVel -= Mathf.Clamp(-lastVySquash * .9f, 0f, 9f);
            if (!grounded && wasGroundedSquash && v.y > 3f) squashVel += 5f;
            wasGroundedSquash = grounded;
            lastVySquash = v.y;
            const float k = 260f, d = 16f;   // quick, slightly bouncy recovery
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt * 240f), 1, 8);
            float h = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                squashVel += (-k * squash - d * squashVel) * h;
                squash += squashVel * h;
            }
            if (float.IsNaN(squash) || float.IsNaN(squashVel)) { squash = 0f; squashVel = 0f; }
            float s = Mathf.Clamp(squash, -.09f, .07f) * (isKael ? .8f : 1f);   // Kael is denser: less squash
            rig.Body.localScale = new Vector3(1f - s * .55f, 1f + s, 1f);
        }

        private bool wasGroundedSquash = true;
        private float lastVySquash;

        private bool HostileNear(float radius)
        {
            int n = Physics2D.OverlapCircle(transform.position, radius, ContactFilter2D.noFilter, scanBuffer);
            for (int i = 0; i < n; i++)
            {
                var h = scanBuffer[i] != null ? scanBuffer[i].GetComponentInParent<CombatHealth2D>() : null;
                if (h != null && h.Team == CombatTeam2D.Hostile && !h.IsDead) return true;
            }
            return false;
        }

        private void Add(string channel, float value)
        {
            output.TryGetValue(channel, out float v);
            output[channel] = v + value;
        }

        private static void CopyInto(Dictionary<string, float> from, Dictionary<string, float> to)
        {
            // keep keys from previous frames at 0 so blends never jump
            var keys = new List<string>(to.Keys);
            foreach (var k in keys) to[k] = 0f;
            foreach (var kv in from) to[kv.Key] = kv.Value;
        }
    }
}
